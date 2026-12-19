using Godot;
using static AlbinRonnkvist.BandyTheGame.Scripts.Arena.Ball;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// Human-controlled skater. Reads move/brake/sprint/pass/shoot input and
/// dribbles with a speed-scaled lead and a small lateral jitter.
/// </summary>
public partial class HumanPlayer : OutfieldPlayer
{
    /// <summary>Multiplier applied to <see cref="Player.MaxSpeed"/> while sprint is held.</summary>
    [Export]
    public float SprintMultiplier { get; set; } = 1.5f;

    /// <summary>Deceleration applied while the brake input is held.</summary>
    [Export]
    public float BrakeDeceleration { get; set; } = 8f;

    /// <summary>Extra lead distance applied at full speed, on top of <see cref="Player.CarryLead"/>.</summary>
    [Export]
    public float DribbleExtraLead { get; set; } = 0.4f;

    /// <summary>Lateral jitter amplitude in metres applied to the carry point.</summary>
    [Export]
    public float DribbleNoiseAmplitude { get; set; } = 0.05f;

    /// <summary>Lateral jitter frequency in oscillations per second.</summary>
    [Export]
    public float DribbleNoiseFrequency { get; set; } = 4f;

    /// <summary>Minimum pass release speed in metres per second (tap pass).</summary>
    [Export]
    public float MinPassSpeed { get; set; } = 8f;

    /// <summary>Maximum pass release speed in metres per second (fully charged).</summary>
    [Export]
    public float MaxPassSpeed { get; set; } = 18f;

    /// <summary>Time in seconds required to reach <see cref="MaxPassSpeed"/>.</summary>
    [Export]
    public float MaxPassChargeTime { get; set; } = 0.6f;

    /// <summary>Minimum shot release speed in metres per second (tap shot).</summary>
    [Export]
    public float MinShotSpeed { get; set; } = 15f;

    /// <summary>Maximum shot release speed in metres per second (fully charged).</summary>
    [Export]
    public float MaxShotSpeed { get; set; } = 35f;

    /// <summary>Time in seconds required to reach <see cref="MaxShotSpeed"/>.</summary>
    [Export]
    public float MaxShotChargeTime { get; set; } = 0.8f;

    /// <summary>
    /// How strongly a pass or shot is nudged toward its assist target.
    /// 0 is raw facing, 1 is exactly at the target.
    /// </summary>
    [Export]
    public float AimAssistStrength { get; set; } = 0.4f;

    /// <summary>Maximum horizontal distance for a pass-assist teammate pick.</summary>
    [Export]
    public float PassAssistRange { get; set; } = 20f;

    /// <summary>Minimum cosine between facing and the teammate direction (~60 degree cone).</summary>
    [Export]
    public float PassAssistConeDot { get; set; } = 0.5f;

    private float _passChargeTime;
    private float _shotChargeTime;

    /// <summary>Initialises HumanPlayer-specific defaults.</summary>
    public HumanPlayer()
    {
        TeamColor = Colors.Blue;
    }

    /// <inheritdoc />
    public override void DropPossession()
    {
        base.DropPossession();
        _passChargeTime = 0f;
        _shotChargeTime = 0f;
    }

    /// <inheritdoc />
    protected override void UpdateVelocity(float delta)
    {
        if (Input.IsActionPressed(InputActions.MoveBrake))
        {
            Velocity = Velocity.MoveToward(Vector3.Zero, BrakeDeceleration * delta);
            return;
        }

        var input = Input.GetVector(
            InputActions.MoveLeft,
            InputActions.MoveRight,
            InputActions.MoveForward,
            InputActions.MoveBackward
        );

        var currentMaxSpeed = Input.IsActionPressed(InputActions.MoveSprint)
            ? MaxSpeed * SprintMultiplier
            : MaxSpeed;

        var direction = new Vector3(input.X, 0f, input.Y);
        var targetVelocity = direction * currentMaxSpeed;
        var rate = input.LengthSquared() > 0f ? Acceleration : Deceleration;

        Velocity = Velocity.MoveToward(targetVelocity, rate * delta);
    }

    /// <inheritdoc />
    protected override bool TryReleaseAction(Vector3 forward, float delta)
    {
        if (Input.IsActionPressed(InputActions.ActionPass))
        {
            _passChargeTime += delta;
        }

        if (Input.IsActionPressed(InputActions.ActionShoot))
        {
            _shotChargeTime += delta;
        }

        if (Input.IsActionJustReleased(InputActions.ActionPass))
        {
            var aim = AssistToward(forward, FindPassTarget(forward));
            Release(aim, MinPassSpeed, MaxPassSpeed, MaxPassChargeTime, _passChargeTime);
            return true;
        }

        if (Input.IsActionJustReleased(InputActions.ActionShoot))
        {
            var aim = AssistToward(forward, GoalDirection());
            Release(aim, MinShotSpeed, MaxShotSpeed, MaxShotChargeTime, _shotChargeTime);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Blends <paramref name="forward"/> with <paramref name="target"/> by
    /// <see cref="AimAssistStrength"/>. When no target is found, returns forward.
    /// </summary>
    private Vector3 AssistToward(Vector3 forward, Vector3? target)
    {
        if (target is not Vector3 dir)
        {
            return forward;
        }

        var blended = forward.Lerp(dir, AimAssistStrength);
        return blended.LengthSquared() < Mathf.Epsilon ? forward : blended.Normalized();
    }

    /// <summary>
    /// Finds the best teammate inside the forward cone within range.
    /// Returns the horizontal direction to them, or null if nothing qualifies.
    /// </summary>
    private Vector3? FindPassTarget(Vector3 forward)
    {
        var teammates = GetTree().GetNodesInGroup(PlayerGroups.For(TeamSide));

        Vector3? best = null;
        var bestScore = float.MinValue;

        foreach (var node in teammates)
        {
            if (node is not OutfieldPlayer mate || mate == this)
            {
                continue;
            }

            var to = mate.GlobalPosition - GlobalPosition;
            var horizontal = new Vector3(to.X, 0f, to.Z);
            var distance = horizontal.Length();
            if (distance > PassAssistRange || distance < Mathf.Epsilon)
            {
                continue;
            }

            var dir = horizontal / distance;
            var dot = forward.Dot(dir);
            if (dot < PassAssistConeDot)
            {
                continue;
            }

            var score = dot - distance * 0.02f;
            if (score > bestScore)
            {
                bestScore = score;
                best = dir;
            }
        }

        return best;
    }

    /// <summary>Returns the horizontal direction from here to the attacked goal.</summary>
    private Vector3? GoalDirection()
    {
        var to = new Vector3(AttackGoalX, 0f, 0f) - GlobalPosition;
        var horizontal = new Vector3(to.X, 0f, to.Z);
        return horizontal.LengthSquared() < Mathf.Epsilon ? null : horizontal.Normalized();
    }

    /// <inheritdoc />
    protected override Vector3 ComputeCarryPoint(Vector3 forward)
    {
        var speedFraction = Velocity.Length() / MaxSpeed;
        var lead = CarryLead + speedFraction * DribbleExtraLead;

        var right = forward.Cross(Vector3.Up);
        var lateralNoise =
            Mathf.Sin(DribbleTime * DribbleNoiseFrequency * Mathf.Tau) * DribbleNoiseAmplitude;

        return GlobalPosition + forward * lead + right * lateralNoise + Vector3.Up * BallRadius;
    }

    private void Release(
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
        _passChargeTime = 0f;
        _shotChargeTime = 0f;
        PickupCooldown = PickupCooldownSeconds;
    }
}
