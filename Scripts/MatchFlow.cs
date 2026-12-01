using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Owns match-wide game flow: handles goals by crediting the HUD,
/// resetting the ball to the centre spot and briefly announcing the goal.
/// </summary>
public partial class MatchFlow : Node
{
    /// <summary>
    /// Centre spot resting position for the ball.
    /// </summary>
    private static readonly Vector3 CentreSpot = new(0f, 0.1f, 0f);

    /// <summary>
    /// Seconds the GOAL banner is shown after a scored goal.
    /// </summary>
    [Export]
    public double GoalBannerSeconds { get; set; } = 2.0;

    /// <summary>Field whose goal signal drives the flow.</summary>
    public BandyField Field { get; set; } = null!;

    /// <summary>Ball that gets reset to the centre spot on a goal.</summary>
    public BandyBall Ball { get; set; } = null!;

    /// <summary>Player whose possession is dropped on a goal.</summary>
    public BandyPlayer Player { get; set; } = null!;

    /// <summary>Opponent whose possession is dropped on a goal.</summary>
    public BandyOpponent? Opponent { get; set; }

    /// <summary>HUD that reflects the score and face-off banner.</summary>
    public MatchHud Hud { get; set; } = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        Field.GoalScored += OnGoalScored;
    }

    private void OnGoalScored(int side)
    {
        Hud.RegisterGoal(side);
        Hud.ShowBanner("GOAL!", GoalBannerSeconds);

        Player.DropPossession();
        Opponent?.DropPossession();

        Ball.IsLocked = false;
        Ball.LinearVelocity = Vector3.Zero;
        Ball.AngularVelocity = Vector3.Zero;
        Ball.GlobalPosition = CentreSpot;
    }
}
