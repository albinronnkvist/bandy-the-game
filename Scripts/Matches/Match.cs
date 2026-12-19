using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Matches;

/// <summary>
/// Owns the running match scene: field, ball, players, teams, goalies,
/// flow, HUD, audio, lighting and camera. One <see cref="Match"/> instance
/// corresponds to one bandy match.
/// </summary>
public partial class Match : Node3D
{
    /// <inheritdoc />
    public override void _Ready()
    {
        var hud = new MatchHud();
        AddChild(hud);

        var field = new Field();
        AddChild(field);

        var ball = new Ball { Name = "Ball", Position = new Vector3(0f, 0.1f, 0f) };
        AddChild(ball);

        var player = new HumanPlayer
        {
            Name = "HumanPlayer",
            Position = new Vector3(-3f, 0f, 0f),
            Ball = ball,
            TeamSide = -1,
            AttackGoalX = 55f,
        };
        AddChild(player);

        AddChild(
            new Team
            {
                Name = "TeamWest",
                Side = -1,
                AttackGoalX = 55f,
                Ball = ball,
            }
        );

        AddChild(
            new Team
            {
                Name = "TeamEast",
                Side = +1,
                AttackGoalX = -55f,
                Ball = ball,
            }
        );

        const float creaseOffsetFromGoalLine = 0.5f;
        var goalieX = field.Length / 2f - creaseOffsetFromGoalLine;

        AddChild(
            new Goalie
            {
                Name = "GoalieWest",
                Side = -1,
                Ball = ball,
                Position = new Vector3(-goalieX, 0f, 0f),
            }
        );

        AddChild(
            new Goalie
            {
                Name = "GoalieEast",
                Side = +1,
                Ball = ball,
                Position = new Vector3(goalieX, 0f, 0f),
            }
        );

        AddChild(
            new MatchFlow
            {
                Field = field,
                Ball = ball,
                HumanPlayer = player,
                Hud = hud,
            }
        );

        AddChild(
            new MatchAudio
            {
                Name = "MatchAudio",
                Field = field,
                Ball = ball,
            }
        );

        AddChild(
            new WorldEnvironment
            {
                Environment = new Godot.Environment
                {
                    BackgroundMode = Godot.Environment.BGMode.Sky,
                    Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() },
                    AmbientLightSource = Godot.Environment.AmbientSource.Sky,
                    AmbientLightEnergy = 0.5f,
                    FogEnabled = true,
                    FogDensity = 0.003f,
                    FogLightColor = new Color("#c9d9e8"),
                },
            }
        );

        AddChild(
            new DirectionalLight3D
            {
                RotationDegrees = new Vector3(-55, -35, 0),
                LightEnergy = 1.2f,
                ShadowEnabled = true,
            }
        );

        AddChild(
            new BroadcastCamera
            {
                Target = player,
                Fov = 60f,
                Current = true,
            }
        );
    }
}
