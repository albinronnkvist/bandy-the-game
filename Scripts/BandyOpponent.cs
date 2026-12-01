using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// A simple AI skater that chases the ball. Momentum-limited acceleration
/// means it curves toward the target rather than snapping to a straight line,
/// giving a crude pursuit arc.
/// </summary>
public partial class BandyOpponent : CharacterBody3D
{
    /// <summary>
    /// Maximum skating speed in metres per second.
    /// </summary>
    [Export]
    public float MaxSpeed { get; set; } = 8f;

    /// <summary>
    /// Skating acceleration in metres per second squared.
    /// </summary>
    [Export]
    public float Acceleration { get; set; } = 3f;

    /// <summary>
    /// Deceleration applied when inside the arrival radius.
    /// </summary>
    [Export]
    public float Deceleration { get; set; } = 1.5f;

    /// <summary>
    /// Maximum turning rate in radians per second when facing the direction of travel.
    /// </summary>
    [Export]
    public float TurnRate { get; set; } = Mathf.Pi * 1.2f;

    /// <summary>
    /// Horizontal distance to the ball at which the opponent coasts to a stop.
    /// </summary>
    [Export]
    public float ArrivalRadius { get; set; } = 0.8f;

    /// <summary>
    /// The ball being pursued.
    /// </summary>
    public BandyBall? Ball { get; set; }

    private const float FacingSpeedThreshold = 0.1f;

    /// <inheritdoc />
    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;

        CreateModel();
        CreateCollision();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;

        if (Ball is not null)
        {
            var toBall = Ball.GlobalPosition - GlobalPosition;
            var horizontal = new Vector3(toBall.X, 0f, toBall.Z);
            var distance = horizontal.Length();

            if (distance > ArrivalRadius && distance > Mathf.Epsilon)
            {
                var desired = horizontal.Normalized() * MaxSpeed;
                Velocity = Velocity.MoveToward(desired, Acceleration * dt);
            }
            else
            {
                Velocity = Velocity.MoveToward(Vector3.Zero, Deceleration * dt);
            }
        }
        else
        {
            Velocity = Velocity.MoveToward(Vector3.Zero, Deceleration * dt);
        }

        MoveAndSlide();

        UpdateFacing(dt);
    }

    private void UpdateFacing(float delta)
    {
        var horizontalSpeedSquared = Velocity.X * Velocity.X + Velocity.Z * Velocity.Z;
        if (horizontalSpeedSquared < FacingSpeedThreshold * FacingSpeedThreshold)
        {
            return;
        }

        var targetYaw = Mathf.Atan2(-Velocity.X, -Velocity.Z);
        var currentYaw = Rotation.Y;
        var yawDelta = Mathf.AngleDifference(currentYaw, targetYaw);
        var step = TurnRate * delta;
        var appliedDelta = Mathf.Clamp(yawDelta, -step, step);

        Rotation = new Vector3(0f, currentYaw + appliedDelta, 0f);
    }

    private void CreateModel()
    {
        AddChild(
            new MeshInstance3D
            {
                Position = Vector3.Up * 0.9f,
                Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.8f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Red },
            }
        );
    }

    private void CreateCollision()
    {
        AddChild(
            new CollisionShape3D
            {
                Position = Vector3.Up * 0.9f,
                Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.8f },
            }
        );
    }
}
