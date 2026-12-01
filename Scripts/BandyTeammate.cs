using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// A simple AI teammate that holds open space ahead of the ball toward the
/// opposing goal and on the far side of the field, so it's available for a pass.
/// </summary>
public partial class BandyTeammate : CharacterBody3D
{
    /// <summary>
    /// Maximum skating speed in metres per second.
    /// </summary>
    [Export]
    public float MaxSpeed { get; set; } = 7f;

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
    /// Maximum turning rate in radians per second.
    /// </summary>
    [Export]
    public float TurnRate { get; set; } = Mathf.Pi * 1.2f;

    /// <summary>
    /// Horizontal distance to the support point at which the teammate coasts.
    /// </summary>
    [Export]
    public float ArrivalRadius { get; set; } = 1.5f;

    /// <summary>
    /// Sign of the X axis the team attacks: +1 attacks east, -1 attacks west.
    /// </summary>
    [Export]
    public int AttackDirection { get; set; } = 1;

    /// <summary>
    /// Distance ahead of the ball to anchor the support position, in metres.
    /// </summary>
    [Export]
    public float LeadDistance { get; set; } = 10f;

    /// <summary>
    /// Lateral offset held on the opposite side of the field from the ball.
    /// </summary>
    [Export]
    public float LateralOffset { get; set; } = 6f;

    /// <summary>
    /// Maximum absolute X of the support point so it does not drift off field.
    /// </summary>
    [Export]
    public float MaxX { get; set; } = 45f;

    /// <summary>
    /// Maximum absolute Z of the support point so it stays inside the sidelines.
    /// </summary>
    [Export]
    public float MaxZ { get; set; } = 25f;

    /// <summary>
    /// The ball used to derive the support point.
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

        var target = ComputeSupportTarget();
        var toTarget = target - GlobalPosition;
        var horizontal = new Vector3(toTarget.X, 0f, toTarget.Z);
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

        MoveAndSlide();

        UpdateFacing(dt);
    }

    private Vector3 ComputeSupportTarget()
    {
        if (Ball is null)
        {
            return GlobalPosition;
        }

        var ballPos = Ball.GlobalPosition;
        var targetX = Mathf.Clamp(ballPos.X + AttackDirection * LeadDistance, -MaxX, MaxX);

        float ballSide = Mathf.Sign(ballPos.Z);
        if (ballSide == 0f)
        {
            ballSide = 1f;
        }

        var targetZ = Mathf.Clamp(-ballSide * LateralOffset, -MaxZ, MaxZ);

        return new Vector3(targetX, 0f, targetZ);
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
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Cyan },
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
