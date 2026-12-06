using Godot;
using static AlbinRonnkvist.BandyTheGame.Scripts.Ball;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// A simple goalkeeper that slides laterally inside the crease to track the
/// ball's Z position. Lateral motion is capped at <see cref="MaxLateralSpeed"/>
/// and clamped to stay between the goal posts.
/// </summary>
public partial class Goalie : CharacterBody3D
{
    /// <summary>
    /// Goalie body radius in metres (slightly wider than an outfield skater).
    /// </summary>
    public const float BodyRadius = 0.35f;

    /// <summary>
    /// Goalie body height in metres.
    /// </summary>
    public const float BodyHeight = 1.8f;

    /// <summary>
    /// Half the width of the goal mouth, minus a body radius so the goalie
    /// stays inside the posts.
    /// </summary>
    private const float LateralLimit = 1.75f - BodyRadius;

    /// <summary>
    /// Maximum lateral tracking speed in metres per second.
    /// </summary>
    [Export]
    public float MaxLateralSpeed { get; set; } = 6f;

    /// <summary>
    /// Minimum speed the ball is sent out at on a save, so weak shots don't
    /// dribble back into the net.
    /// </summary>
    [Export]
    public float MinSaveSpeed { get; set; } = 8f;

    /// <summary>
    /// Multiplier applied to the incoming ball speed on a save.
    /// </summary>
    [Export]
    public float SaveSpeedMultiplier { get; set; } = 1.2f;

    /// <summary>
    /// Vertical velocity added to a saved ball so it clears sticks.
    /// </summary>
    [Export]
    public float SaveLift { get; set; } = 0.5f;

    /// <summary>
    /// Ball speed at or below which an inward shot is caught instead of
    /// reflected. Faster shots are saved with a rebound.
    /// </summary>
    [Export]
    public float CatchSpeedThreshold { get; set; } = 12f;

    /// <summary>
    /// How long the goalie holds a caught ball before releasing it.
    /// </summary>
    [Export]
    public double HoldSeconds { get; set; } = 1.0;

    /// <summary>
    /// Speed the ball is sent out at on release.
    /// </summary>
    [Export]
    public float ReleaseSpeed { get; set; } = 18f;

    /// <summary>
    /// Distance from the goalie's chest to the held ball (forward offset).
    /// </summary>
    [Export]
    public float HoldLead { get; set; } = 0.2f;

    /// <summary>
    /// Height above the body origin where a caught ball is pinned.
    /// </summary>
    [Export]
    public float HoldHeight { get; set; } = 1.2f;

    /// <summary>
    /// Vertical component added to the ball on release.
    /// </summary>
    [Export]
    public float ReleaseLift { get; set; } = 0.3f;

    private double _holdRemaining;

    private bool IsHolding => _holdRemaining > 0.0;

    /// <summary>
    /// -1 for the west goal, +1 for the east goal.
    /// </summary>
    public int Side { get; set; }

    /// <summary>
    /// The ball the goalie tracks.
    /// </summary>
    public Ball? Ball { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
        Rotation = new Vector3(0f, Side > 0 ? Mathf.Pi / 2f : -Mathf.Pi / 2f, 0f);

        CreateModel();
        CreateCollision();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Ball is null)
        {
            return;
        }

        if (IsHolding)
        {
            _holdRemaining -= delta;
            PinHeldBall();

            if (_holdRemaining <= 0.0)
            {
                ReleaseHeldBall();
            }

            return;
        }

        var targetZ = Mathf.Clamp(Ball.GlobalPosition.Z, -LateralLimit, LateralLimit);
        var error = targetZ - GlobalPosition.Z;
        var desiredVz = Mathf.Clamp(error / (float)delta, -MaxLateralSpeed, MaxLateralSpeed);

        Velocity = new Vector3(0f, 0f, desiredVz);
        MoveAndSlide();

        TryCatchOrSave();
    }

    /// <summary>
    /// Decides between catching and saving when the ball is in contact and
    /// heading inward: slow shots are caught, faster ones reflected.
    /// </summary>
    private void TryCatchOrSave()
    {
        if (Ball is null)
        {
            return;
        }

        var toBall = Ball.GlobalPosition - GlobalPosition;
        var horizontal = new Vector3(toBall.X, 0f, toBall.Z);
        var contactDistance = BodyRadius + BallRadius + 0.05f;

        if (horizontal.LengthSquared() > contactDistance * contactDistance)
        {
            return;
        }

        if (horizontal.LengthSquared() < Mathf.Epsilon)
        {
            return;
        }

        var normal = horizontal.Normalized();
        var velocity = Ball.LinearVelocity;

        if (velocity.Dot(normal) >= 0f)
        {
            return;
        }

        if (velocity.Length() <= CatchSpeedThreshold)
        {
            BeginHold();
            return;
        }

        var reflected = velocity - 2f * velocity.Dot(normal) * normal;
        var outward = reflected.Length() > 0.1f ? reflected.Normalized() : normal;

        var inwardSign = -Side;
        if (Mathf.Sign(outward.X) != inwardSign)
        {
            outward.X = Mathf.Abs(outward.X) * inwardSign;
            outward = outward.Normalized();
        }

        var speed = Mathf.Max(velocity.Length() * SaveSpeedMultiplier, MinSaveSpeed);

        Ball.LinearVelocity = outward * speed + Vector3.Up * SaveLift;
        Ball.AngularVelocity = Vector3.Zero;
    }

    private void BeginHold()
    {
        if (Ball is null)
        {
            return;
        }

        _holdRemaining = HoldSeconds;
        Ball.IsLocked = true;
        Ball.LinearVelocity = Vector3.Zero;
        Ball.AngularVelocity = Vector3.Zero;
    }

    private void PinHeldBall()
    {
        if (Ball is null)
        {
            return;
        }

        var forward = -GlobalTransform.Basis.Z;
        Ball.GlobalPosition = GlobalPosition + forward * HoldLead + Vector3.Up * HoldHeight;
        Ball.LinearVelocity = Vector3.Zero;
        Ball.AngularVelocity = Vector3.Zero;
    }

    private void ReleaseHeldBall()
    {
        if (Ball is null)
        {
            return;
        }

        _holdRemaining = 0.0;
        Ball.IsLocked = false;

        var forward = -GlobalTransform.Basis.Z;
        Ball.LinearVelocity = forward * ReleaseSpeed + Vector3.Up * ReleaseLift;
        Ball.AngularVelocity = Vector3.Zero;
    }

    private void CreateModel()
    {
        AddChild(
            new MeshInstance3D
            {
                Position = Vector3.Up * (BodyHeight / 2f),
                Mesh = new CapsuleMesh { Radius = BodyRadius, Height = BodyHeight },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Yellow },
            }
        );
    }

    private void CreateCollision()
    {
        AddChild(
            new CollisionShape3D
            {
                Position = Vector3.Up * (BodyHeight / 2f),
                Shape = new CapsuleShape3D { Radius = BodyRadius, Height = BodyHeight },
            }
        );
    }
}
