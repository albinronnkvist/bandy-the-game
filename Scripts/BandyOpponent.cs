using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// A simple AI skater that chases the ball. Momentum-limited acceleration
/// means it curves toward the target rather than snapping to a straight line,
/// giving a crude pursuit arc.
/// </summary>
public partial class BandyOpponent : CharacterBody3D, IBallCarrier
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
    /// Distance from the body to the carry point ahead of the stick while carrying.
    /// </summary>
    [Export]
    public float CarryLead { get; set; } = 0.7f;

    /// <summary>
    /// Maximum horizontal distance at which a loose ball can be picked up.
    /// </summary>
    [Export]
    public float PickupRadius { get; set; } = 1.0f;

    /// <summary>
    /// Spring stiffness that pulls the carried ball toward the stick-end.
    /// </summary>
    [Export]
    public float DribbleSpringStrength { get; set; } = 15f;

    /// <summary>
    /// Target X the opponent dribbles toward when in possession (their attack goal).
    /// </summary>
    [Export]
    public float AttackGoalX { get; set; } = -55f;

    /// <summary>
    /// Positional role used to weight home vs ball pursuit.
    /// </summary>
    [Export]
    public SkaterRole Role { get; set; } = SkaterRole.Mid;

    /// <summary>
    /// Home anchor the skater is pulled back to when not chasing the ball.
    /// Set externally (typically by <see cref="BandyTeam"/>); falls back to
    /// the current position when null.
    /// </summary>
    public Vector3? HomePosition { get; set; }

    /// <summary>
    /// Time in seconds the ball is unpickable after a drop so the opponent
    /// can't instantly re-stick a ball they just lost.
    /// </summary>
    [Export]
    public float PickupCooldownSeconds { get; set; } = 0.3f;

    /// <summary>
    /// Pickup penalty applied to an opponent who commits a foul.
    /// </summary>
    [Export]
    public float FoulPenaltySeconds { get; set; } = 2f;

    /// <summary>
    /// The ball being pursued.
    /// </summary>
    public BandyBall? Ball { get; set; }

    /// <summary>
    /// True while the opponent is carrying the ball.
    /// </summary>
    public bool HasPossession { get; private set; }

    private const float FacingSpeedThreshold = 0.1f;
    private const float PickupFacingDot = 0.5f;

    private float _pickupCooldown;

    /// <summary>
    /// Drops possession and starts the pickup cooldown. Called when the ball
    /// is stolen or externally relocated.
    /// </summary>
    public void DropPossession()
    {
        HasPossession = false;
        _pickupCooldown = PickupCooldownSeconds;
        Ball?.ReleaseFrom(this);
    }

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

        if (_pickupCooldown > 0f)
        {
            _pickupCooldown -= dt;
        }

        var target = ChooseTarget();
        SteerToward(target, dt);

        MoveAndSlide();

        UpdateFacing(dt);
        TryStealOnContact();
        UpdatePossession();
    }

    /// <summary>
    /// Picks a steering target based on possession and role.
    /// Carrier: attack goal. Off-ball: blend between home anchor and ball by role weight.
    /// </summary>
    private Vector3 ChooseTarget()
    {
        if (Ball is null)
        {
            return GlobalPosition;
        }

        if (HasPossession)
        {
            return new Vector3(AttackGoalX, 0f, 0f);
        }

        var home = HomePosition ?? GlobalPosition;
        return home.Lerp(Ball.GlobalPosition, BallAttraction(Role));
    }

    private static float BallAttraction(SkaterRole role) =>
        role switch
        {
            SkaterRole.Back => 0.2f,
            SkaterRole.Mid => 0.6f,
            SkaterRole.Forward => 0.4f,
            _ => 0.5f,
        };

    private void SteerToward(Vector3 target, float dt)
    {
        var horizontal = new Vector3(target.X - GlobalPosition.X, 0f, target.Z - GlobalPosition.Z);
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

    private void TryStealOnContact()
    {
        if (Ball is null || HasPossession || Ball.Carrier is null || Ball.IsLocked)
        {
            return;
        }

        for (var i = 0; i < GetSlideCollisionCount(); i++)
        {
            var collider = GetSlideCollision(i).GetCollider();
            if (collider is IBallCarrier carrier && carrier == Ball.Carrier && carrier != this)
            {
                if (IsApproachFromBehind(carrier))
                {
                    _pickupCooldown = Mathf.Max(_pickupCooldown, FoulPenaltySeconds);
                    Ball.ReportFoul();
                    return;
                }

                if (Ball.TryClaim(this))
                {
                    HasPossession = true;
                }

                return;
            }
        }
    }

    private bool IsApproachFromBehind(IBallCarrier carrier)
    {
        if (carrier is not Node3D node)
        {
            return false;
        }

        var toCarrier = carrier.GlobalPosition - GlobalPosition;
        if (toCarrier.LengthSquared() < Mathf.Epsilon)
        {
            return false;
        }

        var carrierForward = -node.GlobalTransform.Basis.Z;
        return toCarrier.Normalized().Dot(carrierForward) > 0.3f;
    }

    private void UpdatePossession()
    {
        if (Ball is null || Ball.IsLocked)
        {
            if (HasPossession)
            {
                DropPossession();
            }

            return;
        }

        var forward = -GlobalTransform.Basis.Z;

        if (HasPossession)
        {
            var carryPoint =
                GlobalPosition + forward * CarryLead + Vector3.Up * BandyBall.BallRadius;
            Ball.DribbleTo(carryPoint, Velocity, DribbleSpringStrength);
            return;
        }

        if (_pickupCooldown > 0f || Ball.Carrier is not null)
        {
            return;
        }

        var toBall = Ball.GlobalPosition - GlobalPosition;
        var horizontalToBall = new Vector3(toBall.X, 0f, toBall.Z);
        if (horizontalToBall.LengthSquared() > PickupRadius * PickupRadius)
        {
            return;
        }

        if (horizontalToBall.LengthSquared() < Mathf.Epsilon)
        {
            return;
        }

        if (forward.Dot(horizontalToBall.Normalized()) < PickupFacingDot)
        {
            return;
        }

        if (Ball.TryClaim(this))
        {
            HasPossession = true;
        }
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
