using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Owns match-wide game flow: runs the clock across two halves, resets the
/// ball on goals and transitions, and drives the HUD.
/// </summary>
public partial class MatchFlow : Node
{
    /// <summary>
    /// Centre spot resting position for the ball.
    /// </summary>
    private static readonly Vector3 CentreSpot = new(0f, 0.1f, 0f);

    /// <summary>
    /// Length of each half in minutes. Default is intentionally short for prototyping.
    /// </summary>
    [Export]
    public double HalfLengthMinutes { get; set; } = 2.0;

    /// <summary>
    /// Duration of the half-time break in seconds.
    /// </summary>
    [Export]
    public double HalfTimeSeconds { get; set; } = 5.0;

    /// <summary>
    /// Seconds the GOAL banner is shown after a scored goal.
    /// </summary>
    [Export]
    public double GoalBannerSeconds { get; set; } = 2.0;

    /// <summary>Field whose goal signal drives the flow.</summary>
    public BandyField Field { get; set; } = null!;

    /// <summary>Ball that gets reset to the centre spot on a goal or half transition.</summary>
    public BandyBall Ball { get; set; } = null!;

    /// <summary>Player whose possession is dropped on a goal or half transition.</summary>
    public BandyPlayer Player { get; set; } = null!;

    /// <summary>Opponent whose possession is dropped on a goal or half transition.</summary>
    public BandyOpponent? Opponent { get; set; }

    /// <summary>HUD that reflects the score, clock and face-off banner.</summary>
    public MatchHud Hud { get; set; } = null!;

    private int _half = 1;
    private double _remainingInHalf;
    private double _halfBreakRemaining;
    private bool _matchOver;

    /// <inheritdoc />
    public override void _Ready()
    {
        Field.GoalScored += OnGoalScored;
        _remainingInHalf = HalfLengthMinutes * 60.0;
        UpdateHudClock();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (_matchOver)
        {
            return;
        }

        if (_halfBreakRemaining > 0.0)
        {
            _halfBreakRemaining -= delta;
            if (_halfBreakRemaining <= 0.0)
            {
                StartSecondHalf();
            }

            return;
        }

        _remainingInHalf -= delta;
        if (_remainingInHalf <= 0.0)
        {
            _remainingInHalf = 0.0;
            UpdateHudClock();
            EndCurrentHalf();
            return;
        }

        UpdateHudClock();
    }

    private void OnGoalScored(int side)
    {
        Hud.RegisterGoal(side);
        Hud.ShowBanner("GOAL!", GoalBannerSeconds);
        ResetBallToCentre();
    }

    private void StartSecondHalf()
    {
        _half = 2;
        _remainingInHalf = HalfLengthMinutes * 60.0;
        _halfBreakRemaining = 0.0;
        ResetBallToCentre();
        Hud.ShowBanner("Half 2", GoalBannerSeconds);
        UpdateHudClock();
    }

    private void EndCurrentHalf()
    {
        if (_half == 1)
        {
            _halfBreakRemaining = HalfTimeSeconds;
            Hud.ShowBanner("Half-time", HalfTimeSeconds);
            ResetBallToCentre();
        }
        else
        {
            _matchOver = true;
            Hud.ShowBanner("Full time", 999.0);
            ResetBallToCentre();
        }
    }

    private void ResetBallToCentre()
    {
        Player.DropPossession();
        Opponent?.DropPossession();

        Ball.IsLocked = false;
        Ball.LinearVelocity = Vector3.Zero;
        Ball.AngularVelocity = Vector3.Zero;
        Ball.GlobalPosition = CentreSpot;
    }

    private void UpdateHudClock()
    {
        Hud.SetClock($"H{_half}", _remainingInHalf);
    }
}
