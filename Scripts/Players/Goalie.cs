using Godot;
using static AlbinRonnkvist.BandyTheGame.Scripts.Arena.Ball;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// Goalkeeper. Slides laterally inside the crease to track the ball's Z
/// position, reflects fast inward shots as saves, and pins slow ones in
/// a brief hold before releasing them downfield.
/// </summary>
public partial class Goalie : Player
{
    /// <summary>Goalie body radius in metres (slightly wider than an outfielder).</summary>
    protected override float BodyRadius => 0.35f;

    /// <summary>Half the width of the goal mouth, minus a body radius so the goalie stays inside the posts.</summary>
    private float LateralLimit => 1.75f - BodyRadius;

    /// <summary>Maximum lateral tracking speed in metres per second.</summary>
    [Export]
    public float MaxLateralSpeed { get; set; } = 6f;

    /// <summary>Minimum speed the ball is sent out at on a save, so weak shots don't dribble back in.</summary>
    [Export]
    public float MinSaveSpeed { get; set; } = 8f;

    /// <summary>Multiplier applied to the incoming ball speed on a save.</summary>
    [Export]
    public float SaveSpeedMultiplier { get; set; } = 1.2f;

    /// <summary>Vertical velocity added to a saved ball so it clears sticks.</summary>
    [Export]
    public float SaveLift { get; set; } = 0.5f;

    /// <summary>Ball speed at or below which an inward shot is caught instead of reflected.</summary>
    [Export]
    public float CatchSpeedThreshold { get; set; } = 12f;

    /// <summary>How long the goalie holds a caught ball before releasing it.</summary>
    [Export]
    public double HoldSeconds { get; set; } = 1.0;

    /// <summary>Speed the ball is sent out at on release.</summary>
    [Export]
    public float ReleaseSpeed { get; set; } = 18f;

    /// <summary>Distance from the goalie's chest to the held ball (forward offset).</summary>
    [Export]
    public float HoldLead { get; set; } = 0.2f;

    /// <summary>Height above the body origin where a caught ball is pinned.</summary>
    [Export]
    public float HoldHeight { get; set; } = 1.2f;

    /// <summary>Vertical component added to the ball on release.</summary>
    [Export]
    public float ReleaseLift { get; set; } = 0.3f;

    /// <summary>-1 for the west goal, +1 for the east goal.</summary>
    public int Side { get; set; }

    private double _holdRemaining;

    private bool IsHolding => _holdRemaining > 0.0;

    /// <summary>Initialises Goalie-specific defaults.</summary>
    public Goalie()
    {
        TeamColor = Colors.Yellow;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();

        Rotation = new Vector3(0f, Side > 0 ? Mathf.Pi / 2f : -Mathf.Pi / 2f, 0f);
    }

    /// <inheritdoc />
    protected override void BuildEquipment(Node3D model)
    {
        System.ArgumentNullException.ThrowIfNull(model);

        var padMat = new StandardMaterial3D
        {
            AlbedoColor = new Color("#f0e4b8"),
            Roughness = 0.65f,
        };
        var gloveMat = new StandardMaterial3D
        {
            AlbedoColor = new Color("#d84a2c"),
            Roughness = 0.5f,
        };

        // Thick leg pads covering the front of each leg from skate to thigh.
        foreach (var xOff in new[] { -0.12f, 0.12f })
        {
            model.AddChild(
                new MeshInstance3D
                {
                    Position = new Vector3(xOff, 0.5f, -0.16f),
                    Mesh = new BoxMesh { Size = new Vector3(0.28f, 0.95f, 0.12f) },
                    MaterialOverride = padMat,
                }
            );
        }

        // Big catching glove on the left hand, blocker-like glove on the right.
        var glove = new BoxMesh { Size = new Vector3(0.22f, 0.22f, 0.18f) };

        model.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(-0.3f, 0.9f, -0.05f),
                Mesh = glove,
                MaterialOverride = gloveMat,
            }
        );

        model.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0.3f, 0.9f, -0.05f),
                Mesh = glove,
                MaterialOverride = gloveMat,
            }
        );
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

        Ball.LastTouchedBy = Side;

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
}
