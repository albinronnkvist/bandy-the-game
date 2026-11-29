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

        CreateGoal(-Length / 2);
        CreateGoal(Length / 2);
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

        CreateSpot(Vector3.Zero);
        CreateSpot(new Vector3(-Length / 2 + 12f, 0, 0));
        CreateSpot(new Vector3(Length / 2 - 12f, 0, 0));

        CreateArc(new Vector3(-Length / 2, 0, -Width / 2), 1f, 0f, 90f);
        CreateArc(new Vector3(-Length / 2, 0, Width / 2), 1f, -90f, 90f);
        CreateArc(new Vector3(Length / 2, 0, -Width / 2), 1f, 90f, 90f);
        CreateArc(new Vector3(Length / 2, 0, Width / 2), 1f, 180f, 90f);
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

    private void CreateSpot(Vector3 position)
    {
        AddChild(
            new MeshInstance3D
            {
                Position = position + new Vector3(0, 0.01f, 0),
                Mesh = new CylinderMesh
                {
                    TopRadius = 0.15f,
                    BottomRadius = 0.15f,
                    Height = 0.01f,
                },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = Colors.Red,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            }
        );
    }

    private void CreateGoal(float x)
    {
        const float goalWidth = 3.5f;
        const float goalHeight = 2.1f;
        const float thickness = 0.075f;

        var postSize = new Vector3(thickness, goalHeight + thickness, thickness);

        var postOffset = (goalWidth + thickness) / 2;
        var postHeight = (goalHeight + thickness) / 2;

        CreateGoalPart(new Vector3(x, postHeight, -postOffset), postSize);
        CreateGoalPart(new Vector3(x, postHeight, postOffset), postSize);

        CreateGoalPart(
            new Vector3(x, goalHeight + thickness / 2, 0),
            new Vector3(thickness, thickness, goalWidth + thickness * 2)
        );
    }

    private void CreateGoalPart(Vector3 position, Vector3 size)
    {
        var body = new StaticBody3D { Position = position };

        body.AddChild(
            new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Red },
            }
        );

        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });

        AddChild(body);
    }
}
