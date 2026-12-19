using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Matches;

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

    /// <summary>
    /// Duration of the kickoff countdown in seconds.
    /// </summary>
    [Export]
    public double KickoffCountdownSeconds { get; set; } = 3.0;

    /// <summary>
    /// How far outside the field rectangle the ball must be before an
    /// out-of-bounds is called, in metres.
    /// </summary>
    [Export]
    public float OutOfBoundsTolerance { get; set; } = 0.5f;

    /// <summary>
    /// How far inside the boundary the ball is placed on an OOB reset.
    /// </summary>
    [Export]
    public float OutOfBoundsInset { get; set; } = 1.0f;

    /// <summary>
    /// Seconds the out-of-bounds banner is shown.
    /// </summary>
    [Export]
    public double OutOfBoundsBannerSeconds { get; set; } = 1.5;

    /// <summary>Field whose goal signal drives the flow.</summary>
    public Field Field { get; set; } = null!;

    /// <summary>Ball that gets reset to the centre spot on a goal or half transition.</summary>
    public Ball Ball { get; set; } = null!;

    /// <summary>HumanPlayer whose possession is dropped on a goal or half transition.</summary>
    public HumanPlayer HumanPlayer { get; set; } = null!;

    /// <summary>West team; used for position reset and kickoff handoff.</summary>
    public Team TeamWest { get; set; } = null!;

    /// <summary>East team; used for position reset and kickoff handoff.</summary>
    public Team TeamEast { get; set; } = null!;

    /// <summary>HUD that reflects the score, clock and face-off banner.</summary>
    public MatchHud Hud { get; set; } = null!;

    private enum GoalPhase
    {
        None,
        GoalCelebration,
        Kickoff,
    }

    private int _half = 1;
    private double _remainingInHalf;
    private double _halfBreakRemaining;
    private bool _matchOver;

    private GoalPhase _goalPhase;
    private double _goalPhaseTimer;
    private int _kickoffSide;
    private int _lastCountdownShown;

    /// <inheritdoc />
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        Field.GoalScored += OnGoalScored;
        Ball.FoulCommitted += OnFoul;

        _remainingInHalf = HalfLengthMinutes * 60.0;
        UpdateHudClock();
    }

    private void OnFoul(object? sender, System.EventArgs e)
    {
        Hud.ShowBanner("Foul", 1.0);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (_matchOver)
        {
            return;
        }

        if (_goalPhase != GoalPhase.None)
        {
            TickGoalPhase(delta);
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
        CheckOutOfBounds();
    }

    private void TickGoalPhase(double delta)
    {
        _goalPhaseTimer -= delta;

        if (_goalPhase == GoalPhase.Kickoff)
        {
            var remaining = Mathf.Max(1, Mathf.CeilToInt((float)_goalPhaseTimer));
            if (remaining != _lastCountdownShown)
            {
                _lastCountdownShown = remaining;
                Hud.SetMessage(
                    remaining.ToString(System.Globalization.CultureInfo.InvariantCulture)
                );
            }
        }

        if (_goalPhaseTimer <= 0.0)
        {
            AdvanceGoalPhase();
        }
    }

    private void AdvanceGoalPhase()
    {
        switch (_goalPhase)
        {
            case GoalPhase.GoalCelebration:
                EnterKickoff();
                break;
            case GoalPhase.Kickoff:
                EndKickoff();
                break;
        }
    }

    private void EnterKickoff()
    {
        ResetAllPlayersToStart();

        var kickoffTeam = _kickoffSide < 0 ? TeamWest : TeamEast;
        kickoffTeam.TakeKickoff(CentreSpot, Ball);
        Ball.IsLocked = true;

        _goalPhase = GoalPhase.Kickoff;
        _goalPhaseTimer = KickoffCountdownSeconds;
        _lastCountdownShown = -1;
    }

    private void EndKickoff()
    {
        Ball.IsLocked = false;
        _goalPhase = GoalPhase.None;
        Hud.ClearMessage();
        GetTree().Paused = false;
    }

    private void ResetAllPlayersToStart()
    {
        foreach (var node in GetTree().GetNodesInGroup(Players.PlayerGroups.AllPlayers))
        {
            if (node is Players.Player p)
            {
                p.ResetToStart();
            }
        }
    }

    /// <summary>
    /// Resets the ball to the closest legal spot inside the touchlines when it
    /// leaves the playing area, excluding the goal mouth so a scored goal is
    /// not misread as OOB.
    /// </summary>
    private void CheckOutOfBounds()
    {
        var pos = Ball.GlobalPosition;
        var halfLength = Field.Length / 2f;
        var halfWidth = Field.Width / 2f;
        var goalMouthHalf = Field.GoalWidth / 2f;

        var outX = Mathf.Abs(pos.X) > halfLength + OutOfBoundsTolerance;
        var outZ = Mathf.Abs(pos.Z) > halfWidth + OutOfBoundsTolerance;

        if (!outX && !outZ)
        {
            return;
        }

        // Crossing the end line within the goal mouth is a goal, handled elsewhere.
        if (outX && !outZ && Mathf.Abs(pos.Z) <= goalMouthHalf)
        {
            return;
        }

        var insetX = Mathf.Clamp(
            pos.X,
            -halfLength + OutOfBoundsInset,
            halfLength - OutOfBoundsInset
        );
        var insetZ = Mathf.Clamp(
            pos.Z,
            -halfWidth + OutOfBoundsInset,
            halfWidth - OutOfBoundsInset
        );

        var strokeInSide = -Ball.LastTouchedBy;
        var banner = strokeInSide switch
        {
            -1 => "Stroke-in: West",
            +1 => "Stroke-in: East",
            _ => "Out of bounds",
        };

        Hud.ShowBanner(banner, OutOfBoundsBannerSeconds);

        Ball.Carrier?.DropPossession();
        HumanPlayer.DropPossession();

        Ball.IsLocked = false;
        Ball.LinearVelocity = Vector3.Zero;
        Ball.AngularVelocity = Vector3.Zero;
        Ball.GlobalPosition = new Vector3(insetX, 0.1f, insetZ);
        Ball.LastTouchedBy = 0;
    }

    private void OnGoalScored(int side)
    {
        Hud.RegisterGoal(side);
        Hud.ShowBanner("GOAL!", GoalBannerSeconds);

        ResetBallToCentre();
        Ball.IsLocked = true;

        _goalPhase = GoalPhase.GoalCelebration;
        _goalPhaseTimer = GoalBannerSeconds;
        _kickoffSide = side;

        GetTree().Paused = true;
    }

    private void StartSecondHalf()
    {
        _half = 2;
        _remainingInHalf = HalfLengthMinutes * 60.0;
        _halfBreakRemaining = 0.0;

        ResetBallToCentre();
        GetTree().Paused = false;

        Hud.ShowBanner("Half 2", GoalBannerSeconds);
        UpdateHudClock();
    }

    private void EndCurrentHalf()
    {
        if (_half == 1)
        {
            _halfBreakRemaining = HalfTimeSeconds;
            ResetBallToCentre();
            Hud.ShowBanner("Half-time", HalfTimeSeconds);
            GetTree().Paused = true;
        }
        else
        {
            _matchOver = true;
            ResetBallToCentre();
            Hud.ShowBanner("Full time", 999.0);
            GetTree().Paused = true;
        }
    }

    private void ResetBallToCentre()
    {
        Ball.Carrier?.DropPossession();
        HumanPlayer.DropPossession();

        Ball.IsLocked = false;
        Ball.LinearVelocity = Vector3.Zero;
        Ball.AngularVelocity = Vector3.Zero;
        Ball.GlobalPosition = CentreSpot;
        Ball.LastTouchedBy = 0;
    }

    private void UpdateHudClock()
    {
        Hud.SetClock($"H{_half}", _remainingInHalf);
    }
}
