using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Represents a controllable bandy player with momentum-based skating.
/// </summary>
public partial class BandyPlayer : CharacterBody3D, IBallCarrier
{
    /// <summary>
    /// Maximum skating speed in metres per second.
    /// </summary>
    [Export]
    public float MaxSpeed { get; set; } = 10f;

    /// <summary>
    /// Multiplier applied to <see cref="MaxSpeed"/> while the sprint input is held.
    /// </summary>
    [Export]
    public float SprintMultiplier { get; set; } = 1.5f;

    /// <summary>
    /// Skating acceleration in metres per second squared.
    /// </summary>
    [Export]
    public float Acceleration { get; set; } = 4f;

    /// <summary>
    /// Deceleration when no movement input is provided.
    /// </summary>
    [Export]
    public float Deceleration { get; set; } = 2f;

    /// <summary>
    /// Deceleration applied while the brake input is held.
    /// </summary>
    [Export]
    public float BrakeDeceleration { get; set; } = 8f;

    /// <summary>
    /// Maximum turning rate in radians per second when facing the direction of travel.
    /// </summary>
    [Export]
    public float TurnRate { get; set; } = Mathf.Pi * 2f;

    /// <summary>
    /// Distance from the body to the carry point ahead of the stick.
    /// </summary>
    [Export]
    public float CarryLead { get; set; } = 0.7f;

    /// <summary>
    /// Maximum horizontal distance at which the ball can be picked up.
    /// </summary>
    [Export]
    public float PickupRadius { get; set; } = 1.0f;

    /// <summary>
    /// Extra lead distance applied at full speed, added on top of <see cref="CarryLead"/>.
    /// </summary>
    [Export]
    public float DribbleExtraLead { get; set; } = 0.4f;

    /// <summary>
    /// Lateral jitter amplitude in metres applied to the carry point.
    /// </summary>
    [Export]
    public float DribbleNoiseAmplitude { get; set; } = 0.05f;

    /// <summary>
    /// Lateral jitter frequency in oscillations per second.
    /// </summary>
    [Export]
    public float DribbleNoiseFrequency { get; set; } = 4f;

    /// <summary>
    /// Spring stiffness that pulls the carried ball toward the stick-end.
    /// Higher values hug the stick more tightly.
    /// </summary>
    [Export]
    public float DribbleSpringStrength { get; set; } = 15f;

    /// <summary>
    /// Minimum pass release speed in metres per second (tap pass).
    /// </summary>
    [Export]
    public float MinPassSpeed { get; set; } = 8f;

    /// <summary>
    /// Maximum pass release speed in metres per second (fully charged).
    /// </summary>
    [Export]
    public float MaxPassSpeed { get; set; } = 18f;

    /// <summary>
    /// Time in seconds required to reach <see cref="MaxPassSpeed"/>.
    /// </summary>
    [Export]
    public float MaxPassChargeTime { get; set; } = 0.6f;

    /// <summary>
    /// Minimum shot release speed in metres per second (tap shot).
    /// </summary>
    [Export]
    public float MinShotSpeed { get; set; } = 15f;

    /// <summary>
    /// Maximum shot release speed in metres per second (fully charged).
    /// Comparable to the upper end of real bandy shots.
    /// </summary>
    [Export]
    public float MaxShotSpeed { get; set; } = 35f;

    /// <summary>
    /// Time in seconds required to reach <see cref="MaxShotSpeed"/>.
    /// </summary>
    [Export]
    public float MaxShotChargeTime { get; set; } = 0.8f;

    /// <summary>
    /// Time in seconds the ball is unpickable after release so the player
    /// can't instantly re-stick it.
    /// </summary>
    [Export]
    public float PickupCooldownSeconds { get; set; } = 0.3f;

    /// <summary>
    /// Pickup penalty applied to a player who commits a foul (from-behind
    /// contact with the carrier). Longer than the normal pickup cooldown.
    /// </summary>
    [Export]
    public float FoulPenaltySeconds { get; set; } = 2f;

    /// <summary>
    /// Ball the player can pick up and carry. Set by the scene before use.
    /// </summary>
    public BandyBall? Ball { get; set; }

    /// <summary>
    /// True while the player is carrying the ball.
    /// </summary>
    public bool HasPossession { get; private set; }

    /// <summary>
    /// Drops possession without releasing the ball with velocity. Resets charges
    /// and applies the pickup cooldown so the player can't instantly re-stick
    /// a ball that has been externally relocated (face-off, out of bounds)
    /// or stolen by another carrier.
    /// </summary>
    public void DropPossession()
    {
        HasPossession = false;
        _passChargeTime = 0f;
        _shotChargeTime = 0f;
        _pickupCooldown = PickupCooldownSeconds;
        Ball?.ReleaseFrom(this);
    }

    /// <summary>
    /// Horizontal speed below which the body keeps its current facing.
    /// </summary>
    private const float FacingSpeedThreshold = 0.1f;

    /// <summary>
    /// Minimum cosine between facing and the direction to the ball for a pickup.
    /// Roughly a 60 degree cone in front of the player.
    /// </summary>
    private const float PickupFacingDot = 0.5f;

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
        if (Input.IsActionPressed("move_brake"))
        {
            Velocity = Velocity.MoveToward(Vector3.Zero, BrakeDeceleration * (float)delta);
        }
        else
        {
            var input = Input.GetVector("move_left", "move_right", "move_forward", "move_backward");

            var currentMaxSpeed = Input.IsActionPressed("move_sprint")
                ? MaxSpeed * SprintMultiplier
                : MaxSpeed;

            var direction = new Vector3(input.X, 0, input.Y);
            var targetVelocity = direction * currentMaxSpeed;
            var rate = input.LengthSquared() > 0 ? Acceleration : Deceleration;

            Velocity = Velocity.MoveToward(targetVelocity, rate * (float)delta);
        }

        MoveAndSlide();

        UpdateFacing((float)delta);
        TryStealOnContact();
        UpdatePossession((float)delta);
    }

    /// <summary>
    /// Scans the frame's slide collisions for the current ball carrier.
    /// A contact from behind is a foul (penalty, no steal); from the front
    /// or side is a clean tackle and takes possession.
    /// </summary>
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

    /// <summary>
    /// True when this body is roughly behind <paramref name="carrier"/> relative
    /// to the carrier's facing direction.
    /// </summary>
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

    private float _dribbleTime;
    private float _passChargeTime;
    private float _shotChargeTime;
    private float _pickupCooldown;

    /// <summary>
    /// Picks up the ball when it enters the forward pickup cone within range,
    /// dribbles a carried ball around a speed-scaled stick-end carry point,
    /// and releases the ball when the pass input is triggered.
    /// </summary>
    private void UpdatePossession(float delta)
    {
        if (Ball is null)
        {
            return;
        }

        if (Ball.IsLocked)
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
            _dribbleTime += delta;

            if (Input.IsActionPressed("action_pass"))
            {
                _passChargeTime += delta;
            }

            if (Input.IsActionPressed("action_shoot"))
            {
                _shotChargeTime += delta;
            }

            if (Input.IsActionJustReleased("action_pass"))
            {
                ReleaseBall(
                    forward,
                    MinPassSpeed,
                    MaxPassSpeed,
                    MaxPassChargeTime,
                    _passChargeTime
                );
                _passChargeTime = 0f;
                _shotChargeTime = 0f;
                return;
            }

            if (Input.IsActionJustReleased("action_shoot"))
            {
                ReleaseBall(
                    forward,
                    MinShotSpeed,
                    MaxShotSpeed,
                    MaxShotChargeTime,
                    _shotChargeTime
                );
                _passChargeTime = 0f;
                _shotChargeTime = 0f;
                return;
            }

            var speedFraction = Velocity.Length() / MaxSpeed;
            var lead = CarryLead + speedFraction * DribbleExtraLead;

            var right = forward.Cross(Vector3.Up);
            var lateralNoise =
                Mathf.Sin(_dribbleTime * DribbleNoiseFrequency * Mathf.Tau) * DribbleNoiseAmplitude;

            var carryPoint =
                GlobalPosition
                + forward * lead
                + right * lateralNoise
                + Vector3.Up * BandyBall.BallRadius;

            Ball.DribbleTo(carryPoint, Velocity, DribbleSpringStrength);
            return;
        }

        if (_pickupCooldown > 0f)
        {
            _pickupCooldown -= delta;
            return;
        }

        if (Ball.Carrier is not null && Ball.Carrier != this)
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

    /// <summary>
    /// Releases the carried ball along <paramref name="forward"/> at a speed
    /// interpolated from <paramref name="minSpeed"/> to <paramref name="maxSpeed"/>
    /// by <paramref name="charge"/> relative to <paramref name="maxCharge"/>.
    /// </summary>
    private void ReleaseBall(
        Vector3 forward,
        float minSpeed,
        float maxSpeed,
        float maxCharge,
        float charge
    )
    {
        if (Ball is null)
        {
            return;
        }

        var fraction = Mathf.Clamp(charge / maxCharge, 0f, 1f);
        var speed = Mathf.Lerp(minSpeed, maxSpeed, fraction);

        Ball.ReleaseFrom(this);
        Ball.LinearVelocity = forward * speed;
        Ball.AngularVelocity = Vector3.Zero;

        HasPossession = false;
        _pickupCooldown = PickupCooldownSeconds;
    }

    /// <summary>
    /// Rotates the body around Y toward its current horizontal velocity direction,
    /// limited by <see cref="TurnRate"/>. Preserves current facing when nearly stationary.
    /// </summary>
    private void UpdateFacing(float delta)
    {
        var horizontalSpeedSquared = Velocity.X * Velocity.X + Velocity.Z * Velocity.Z;
        if (horizontalSpeedSquared < FacingSpeedThreshold * FacingSpeedThreshold)
        {
            return;
        }

        // Godot's default forward is -Z, so face the velocity by solving for yaw.
        var targetYaw = Mathf.Atan2(-Velocity.X, -Velocity.Z);
        var currentYaw = Rotation.Y;
        var yawDelta = Mathf.AngleDifference(currentYaw, targetYaw);
        var step = TurnRate * delta;
        var appliedDelta = Mathf.Clamp(yawDelta, -step, step);

        Rotation = new Vector3(0, currentYaw + appliedDelta, 0);
    }

    /// <summary>
    /// Creates a temporary player model.
    /// </summary>
    private void CreateModel()
    {
        AddChild(
            new MeshInstance3D
            {
                Position = Vector3.Up * 0.9f,
                Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.8f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Blue },
            }
        );
    }

    /// <summary>
    /// Creates the player's physical collision shape.
    /// </summary>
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
