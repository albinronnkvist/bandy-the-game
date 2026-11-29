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

        CreateArc(Vector3.Zero, 5f, 0f, 360f);

        CreateArc(new Vector3(-Length / 2, 0, 0), 17f, -90f, 180f);
        CreateArc(new Vector3(Length / 2, 0, 0), 17f, 90f, 180f);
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

    private void CreateArc(Vector3 center, float radius, float startAngle, float sweepAngle)
    {
        const int segments = 128;
        const float lineWidth = 0.1f;

        var material = new StandardMaterial3D
        {
            AlbedoColor = Colors.Red,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };

        for (var i = 0; i < segments; i++)
        {
            var angle = Mathf.DegToRad(startAngle + sweepAngle * (i + 0.5f) / segments);

            var position =
                center + new Vector3(Mathf.Cos(angle) * radius, 0.005f, Mathf.Sin(angle) * radius);

            var segmentLength = radius * Mathf.DegToRad(sweepAngle) / segments;

            AddChild(
                new MeshInstance3D
                {
                    Position = position,
                    Rotation = new Vector3(0, -angle, 0),
                    Mesh = new BoxMesh
                    {
                        Size = new Vector3(lineWidth, 0.01f, segmentLength + 0.01f),
                    },
                    MaterialOverride = material,
                }
            );
        }
    }
}
