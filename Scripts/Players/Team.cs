using System.Collections.Generic;
using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// Spawns a team of outfield skaters at a 4-3-3 formation on the team's
/// own half of the field. Starting positions and attack goal are configured
/// by <see cref="Side"/> and <see cref="AttackGoalX"/>.
/// </summary>
public partial class Team : Node
{
    /// <summary>
    /// Home side of the field: -1 for west, +1 for east.
    /// </summary>
    [Export]
    public int Side { get; set; } = -1;

    /// <summary>
    /// X coordinate of the goal this team attacks (in metres).
    /// </summary>
    [Export]
    public float AttackGoalX { get; set; } = 55f;

    /// <summary>
    /// Outfield players per team (excluding the goalie).
    /// </summary>
    [Export]
    public int Size { get; set; } = 10;

    /// <summary>
    /// How strongly the formation follows the ball's X position.
    /// </summary>
    [Export]
    public float BallInfluence { get; set; } = 0.3f;

    /// <summary>
    /// Maximum longitudinal shift applied to the formation, in metres.
    /// </summary>
    [Export]
    public float MaxFormationShift { get; set; } = 15f;

    /// <summary>
    /// Jersey colour applied to every spawned outfield skater.
    /// </summary>
    [Export]
    public Color TeamColor { get; set; } = Colors.Red;

    /// <summary>
    /// Ball reference forwarded to every spawned skater.
    /// </summary>
    public Ball? Ball { get; set; }

    private readonly List<(AiPlayer Player, Vector3 BaseHome)> _slots = new();

    /// <inheritdoc />
    public override void _Ready()
    {
        var formation = BuildFormation();
        var spawnCount = Mathf.Min(Size, formation.Length);

        for (var i = 0; i < spawnCount; i++)
        {
            var (position, role) = formation[i];
            var skater = new AiPlayer
            {
                Name = $"{role}{i}",
                Position = position,
                Ball = Ball,
                AttackGoalX = AttackGoalX,
                Role = role,
                HomePosition = position,
                TeamSide = Side,
                TeamColor = TeamColor,
            };

            AddChild(skater);
            _slots.Add((skater, position));
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (Ball is null)
        {
            return;
        }

        var shift = Mathf.Clamp(
            Ball.GlobalPosition.X * BallInfluence,
            -MaxFormationShift,
            MaxFormationShift
        );
        var offset = new Vector3(shift, 0f, 0f);

        foreach (var (skater, baseHome) in _slots)
        {
            skater.HomePosition = baseHome + offset;
        }
    }

    /// <summary>
    /// Puts the team's central midfielder on the <paramref name="centre"/> spot
    /// and hands them <paramref name="ball"/>. Called at kickoff.
    /// </summary>
    public void TakeKickoff(Vector3 centre, Ball ball)
    {
        System.ArgumentNullException.ThrowIfNull(ball);

        AiPlayer? mid = null;
        var bestZ = float.MaxValue;
        foreach (var (skater, baseHome) in _slots)
        {
            if (skater.Role != PlayerRole.Mid)
            {
                continue;
            }

            var zAbs = Mathf.Abs(baseHome.Z);
            if (zAbs < bestZ)
            {
                bestZ = zAbs;
                mid = skater;
            }
        }

        if (mid is null)
        {
            return;
        }

        mid.GlobalPosition = centre + new Vector3(Mathf.Sign(Side) * 0.5f, 0f, 0f);
        mid.Velocity = Vector3.Zero;
        ball.TryClaim(mid);
    }

    private (Vector3 Position, PlayerRole Role)[] BuildFormation()
    {
        var s = Side;

        return new (Vector3, PlayerRole)[]
        {
            // Defenders near own goal line
            (new Vector3(s * 35f, 0f, -15f), PlayerRole.Back),
            (new Vector3(s * 35f, 0f, -5f), PlayerRole.Back),
            (new Vector3(s * 35f, 0f, 5f), PlayerRole.Back),
            (new Vector3(s * 35f, 0f, 15f), PlayerRole.Back),
            // Midfielders
            (new Vector3(s * 20f, 0f, -12f), PlayerRole.Mid),
            (new Vector3(s * 20f, 0f, 0f), PlayerRole.Mid),
            (new Vector3(s * 20f, 0f, 12f), PlayerRole.Mid),
            // Forwards
            (new Vector3(s * 7f, 0f, -10f), PlayerRole.Forward),
            (new Vector3(s * 7f, 0f, 0f), PlayerRole.Forward),
            (new Vector3(s * 7f, 0f, 10f), PlayerRole.Forward),
        };
    }
}
