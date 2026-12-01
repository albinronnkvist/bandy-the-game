using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        AddChild(new BandyField());

        var player = new BandyPlayer { Name = "Player" };
        AddChild(player);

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
