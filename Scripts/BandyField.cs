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

        CreateFieldMarkings();
    }

    private void CreateFieldMarkings()
    {
        // Sidelines
        CreateLine(0, -Width / 2, Length, 0.1f);
        CreateLine(0, Width / 2, Length, 0.1f);

        // Goal lines
        CreateLine(-Length / 2, 0, 0.1f, Width);
        CreateLine(Length / 2, 0, 0.1f, Width);

        // Centre line
        CreateLine(0, 0, 0.1f, Width);
    }

    private void CreateLine(float x, float z, float length, float width)
    {
        AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(x, 0.005f, z),
                Mesh = new BoxMesh { Size = new Vector3(length, 0.01f, width) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = Colors.Red,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            }
        );
    }
}
