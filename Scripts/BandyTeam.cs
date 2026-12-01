using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Spawns a team of outfield skaters at a 4-3-3 formation on the team's
/// own half of the field. Starting positions and attack goal are configured
/// by <see cref="Side"/> and <see cref="AttackGoalX"/>.
/// </summary>
public partial class BandyTeam : Node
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
    /// Skaters per team (outfielders, excluding the goalie).
    /// </summary>
    [Export]
    public int Size { get; set; } = 10;

    /// <summary>
    /// Ball reference forwarded to every spawned skater.
    /// </summary>
    public BandyBall? Ball { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        var positions = BuildFormation();
        var spawnCount = Mathf.Min(Size, positions.Length);

        for (var i = 0; i < spawnCount; i++)
        {
            var skater = new BandyOpponent
            {
                Name = $"Skater{i}",
                Position = positions[i],
                Ball = Ball,
                AttackGoalX = AttackGoalX,
            };

            AddChild(skater);
        }
    }

    private Vector3[] BuildFormation()
    {
        var s = Side;

        return new Vector3[]
        {
            // Defenders near own goal line
            new(s * 35f, 0f, -15f),
            new(s * 35f, 0f, -5f),
            new(s * 35f, 0f, 5f),
            new(s * 35f, 0f, 15f),
            // Midfielders
            new(s * 20f, 0f, -12f),
            new(s * 20f, 0f, 0f),
            new(s * 20f, 0f, 12f),
            // Forwards
            new(s * 7f, 0f, -10f),
            new(s * 7f, 0f, 0f),
            new(s * 7f, 0f, 10f),
        };
    }
}
