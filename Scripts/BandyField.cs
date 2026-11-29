using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

public partial class BandyField : Node3D
{
    [Export]
    public float Length { get; set; } = 110f;

    [Export]
    public float Width { get; set; } = 65f;

    public override void _Ready()
    {
        var size = new Vector3(Length, 0.2f, Width);

        var ice = new StaticBody3D { Name = "Ice", Position = new Vector3(0, -0.1f, 0) };

        ice.AddChild(
            new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color("#E8F4FA"),
                    Roughness = 0.2f,
                },
            }
        );

        ice.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });

        AddChild(ice);
    }
}
