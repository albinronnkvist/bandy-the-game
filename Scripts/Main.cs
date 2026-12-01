using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        var hud = new MatchHud();
        AddChild(hud);

        AddChild(new PauseMenu { Name = "PauseMenu" });

        var field = new BandyField();
        AddChild(field);

        var ball = new BandyBall { Name = "Ball", Position = new Vector3(0f, 0.1f, 0f) };
        AddChild(ball);

        var player = new BandyPlayer
        {
            Name = "Player",
            Position = new Vector3(-3f, 0f, 0f),
            Ball = ball,
        };

        AddChild(player);

        AddChild(
            new BandyTeam
            {
                Name = "TeamWest",
                Side = -1,
                AttackGoalX = 55f,
                Ball = ball,
            }
        );

        AddChild(
            new BandyTeam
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
            new BandyGoalie
            {
                Name = "GoalieWest",
                Side = -1,
                Ball = ball,
                Position = new Vector3(-goalieX, 0f, 0f),
            }
        );

        AddChild(
            new BandyGoalie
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
                Player = player,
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

        var light = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-60, -30, 0),
            LightEnergy = 1.5f,
            ShadowEnabled = true,
        };

        AddChild(light);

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
