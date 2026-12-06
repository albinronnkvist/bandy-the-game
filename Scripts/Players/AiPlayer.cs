using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// AI-controlled skater. Steers toward a role-weighted blend of its
/// <see cref="HomePosition"/> and the ball, and drives toward <see cref="AttackGoalX"/>
/// when carrying. Momentum-limited acceleration gives a crude pursuit arc.
/// </summary>
public partial class AiPlayer : OutfieldPlayer
{
    /// <summary>Horizontal distance at which the AI coasts to a stop near the target.</summary>
    [Export]
    public float ArrivalRadius { get; set; } = 0.8f;

    /// <summary>X coordinate the AI dribbles toward when carrying the ball.</summary>
    [Export]
    public float AttackGoalX { get; set; } = -55f;

    /// <summary>Positional role used to weight home vs ball pursuit.</summary>
    [Export]
    public PlayerRole Role { get; set; } = PlayerRole.Mid;

    /// <summary>
    /// Home anchor pulled back to when off-ball. Falls back to the current position when null.
    /// </summary>
    public Vector3? HomePosition { get; set; }

    /// <summary>Initialises AI-specific defaults.</summary>
    public AiPlayer()
    {
        MaxSpeed = 8f;
        Acceleration = 3f;
        Deceleration = 1.5f;
        TurnRate = Mathf.Pi * 1.2f;
        TeamColor = Colors.Red;
    }

    /// <inheritdoc />
    protected override void UpdateVelocity(float delta)
    {
        var target = ChooseTarget();
        var horizontal = new Vector3(target.X - GlobalPosition.X, 0f, target.Z - GlobalPosition.Z);
        var distance = horizontal.Length();

        if (distance > ArrivalRadius && distance > Mathf.Epsilon)
        {
            var desired = horizontal.Normalized() * MaxSpeed;
            Velocity = Velocity.MoveToward(desired, Acceleration * delta);
        }
        else
        {
            Velocity = Velocity.MoveToward(Vector3.Zero, Deceleration * delta);
        }
    }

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

    private static float BallAttraction(PlayerRole role) =>
        role switch
        {
            PlayerRole.Back => 0.2f,
            PlayerRole.Mid => 0.6f,
            PlayerRole.Forward => 0.4f,
            _ => 0.5f,
        };
}
