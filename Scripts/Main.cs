using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        AddChild(new BandyField());
        AddChild(new BandyPlayer { Name = "Player" });

        var light = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-60, -30, 0),
            LightEnergy = 1.5f,
            ShadowEnabled = true,
        };

        AddChild(light);

        var camera = new Camera3D
        {
            Position = new Vector3(0, 65, 65),
            Fov = 75,
            Current = true,
        };

        AddChild(camera);
        camera.LookAt(Vector3.Zero);
    }
}
