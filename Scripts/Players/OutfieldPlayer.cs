using Godot;
using static AlbinRonnkvist.BandyTheGame.Scripts.Arena.Ball;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// Shared base for outfield skaters (non-goalie). Owns momentum movement,
/// facing, ball pickup, dribble servoing, contact-steal and foul detection.
/// Subclasses implement <see cref="UpdateVelocity"/> (input or AI steering)
/// and optionally override <see cref="ComputeCarryPoint"/> and
/// <see cref="TryReleaseAction"/>.
/// </summary>
public abstract partial class OutfieldPlayer : Player, IBallCarrier
{
    /// <summary>Maximum skating speed in metres per second.</summary>
    [Export]
    public float MaxSpeed { get; set; } = 10f;

    /// <summary>Skating acceleration in metres per second squared.</summary>
    [Export]
    public float Acceleration { get; set; } = 4f;

    /// <summary>Deceleration when no movement input or steering target is active.</summary>
    [Export]
    public float Deceleration { get; set; } = 2f;

    /// <summary>Maximum turning rate in radians per second.</summary>
    [Export]
    public float TurnRate { get; set; } = Mathf.Pi * 2f;

    /// <summary>Distance from the body to the stick-end carry point.</summary>
    [Export]
    public float CarryLead { get; set; } = 0.7f;

    /// <summary>Maximum horizontal distance at which a loose ball can be picked up.</summary>
    [Export]
    public float PickupRadius { get; set; } = 1f;

    /// <summary>Spring stiffness that pulls the carried ball toward the stick-end.</summary>
    [Export]
    public float DribbleSpringStrength { get; set; } = 15f;

    /// <summary>Time in seconds the ball is unpickable after a drop or release.</summary>
    [Export]
    public float PickupCooldownSeconds { get; set; } = 0.3f;

    /// <summary>Pickup penalty applied when this skater fouls the carrier from behind.</summary>
    [Export]
    public float FoulPenaltySeconds { get; set; } = 2f;

    /// <summary>Which team this player belongs to: -1 west, +1 east.</summary>
    [Export]
    public int TeamSide { get; set; }

    /// <summary>X coordinate of the goal this player's team attacks.</summary>
    [Export]
    public float AttackGoalX { get; set; } = 55f;

    /// <summary>True while this skater is carrying the ball.</summary>
    public bool HasPossession { get; protected set; }

    /// <summary>Horizontal speed below which the body keeps its current facing.</summary>
    protected const float FacingSpeedThreshold = 0.1f;

    /// <summary>Minimum cosine between facing and the pickup direction (~60 degree cone).</summary>
    protected const float PickupFacingDot = 0.5f;

    /// <summary>Seconds remaining before this skater can pick the ball up again.</summary>
    protected float PickupCooldown { get; set; }

    /// <summary>Accumulated time since the current carry began, for dribble animation.</summary>
    protected float DribbleTime { get; set; }

    /// <inheritdoc />
    public virtual void DropPossession()
    {
        HasPossession = false;
        PickupCooldown = PickupCooldownSeconds;
        Ball?.ReleaseFrom(this);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();

        AddToGroup(PlayerGroups.For(TeamSide));
    }

    /// <inheritdoc />
    protected override void BuildEquipment(Node3D model)
    {
        System.ArgumentNullException.ThrowIfNull(model);

        var shaftMat = new StandardMaterial3D
        {
            AlbedoColor = new Color("#8b5a2b"),
            Roughness = 0.75f,
        };
        var bladeMat = new StandardMaterial3D
        {
            AlbedoColor = new Color("#2b1a0e"),
            Roughness = 0.6f,
        };

        // Pivot at the right hand, tilted forward-down so the blade ends near
        // the stick-end carry point just in front of the player.
        var stick = new Node3D
        {
            Name = "Stick",
            Position = new Vector3(0.28f, 1.1f, -0.1f),
            RotationDegrees = new Vector3(65f, 0f, 15f),
        };
        model.AddChild(stick);

        stick.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0f, -0.6f, 0f),
                Mesh = new CylinderMesh
                {
                    TopRadius = 0.015f,
                    BottomRadius = 0.018f,
                    Height = 1.2f,
                },
                MaterialOverride = shaftMat,
            }
        );

        stick.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0f, -1.2f, 0.04f),
                RotationDegrees = new Vector3(0f, 0f, 20f),
                Mesh = new BoxMesh { Size = new Vector3(0.18f, 0.04f, 0.08f) },
                MaterialOverride = bladeMat,
            }
        );
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;

        if (PickupCooldown > 0f)
        {
            PickupCooldown = Mathf.Max(0f, PickupCooldown - dt);
        }

        UpdateVelocity(dt);
        MoveAndSlide();

        UpdateFacing(dt);
        TryStealOnContact();
        UpdatePossession(dt);
    }

    /// <summary>
    /// Subclass computes and assigns <see cref="CharacterBody3D.Velocity"/> based
    /// on input or AI steering.
    /// </summary>
    protected abstract void UpdateVelocity(float delta);

    /// <summary>
    /// Compute where the carried ball should sit this frame. Override to add
    /// speed-based lead, lateral jitter, etc.
    /// </summary>
    protected virtual Vector3 ComputeCarryPoint(Vector3 forward)
    {
        return GlobalPosition + forward * CarryLead + Vector3.Up * BallRadius;
    }

    /// <summary>
    /// Hook called every carrying frame before dribbling. Return true to
    /// short-circuit this frame (e.g. after releasing a pass or shot).
    /// </summary>
    protected virtual bool TryReleaseAction(Vector3 forward, float delta) => false;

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

        // Pick up externally-assigned possession (e.g. kickoff via Ball.TryClaim).
        if (Ball.Carrier == this && !HasPossession)
        {
            HasPossession = true;
        }

        var forward = -GlobalTransform.Basis.Z;

        if (HasPossession)
        {
            DribbleTime += delta;
            if (TryReleaseAction(forward, delta))
            {
                return;
            }

            Ball.DribbleTo(ComputeCarryPoint(forward), Velocity, DribbleSpringStrength);
            return;
        }

        if (PickupCooldown > 0f)
        {
            return;
        }

        if (Ball.Carrier is not null && Ball.Carrier != this)
        {
            return;
        }

        var toBall = Ball.GlobalPosition - GlobalPosition;
        var horizontal = new Vector3(toBall.X, 0f, toBall.Z);
        if (horizontal.LengthSquared() > PickupRadius * PickupRadius)
        {
            return;
        }

        if (horizontal.LengthSquared() < Mathf.Epsilon)
        {
            return;
        }

        if (forward.Dot(horizontal.Normalized()) < PickupFacingDot)
        {
            return;
        }

        if (Ball.TryClaim(this))
        {
            HasPossession = true;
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
                    PickupCooldown = Mathf.Max(PickupCooldown, FoulPenaltySeconds);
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

        Rotation = new Vector3(0f, currentYaw + appliedDelta, 0f);
    }
}
