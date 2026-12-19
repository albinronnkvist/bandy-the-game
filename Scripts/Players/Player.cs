using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// Minimal shared base for all skaters (outfielders and goalies). Owns the
/// capsule mesh and collision, floating motion mode and the shared ball
/// reference. Subclasses extend with role-specific behaviour.
/// </summary>
public abstract partial class Player : CharacterBody3D
{
    /// <summary>Capsule albedo colour.</summary>
    [Export]
    public Color TeamColor { get; set; } = Colors.White;

    /// <summary>Ball the skater interacts with. Set by the scene before use.</summary>
    public Ball? Ball { get; set; }

    /// <summary>Capsule radius in metres. Override to change body width.</summary>
    protected virtual float BodyRadius => 0.3f;

    /// <summary>Capsule height in metres.</summary>
    protected virtual float BodyHeight => 1.8f;

    /// <inheritdoc />
    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;

        CreateModel();
        CreateCollision();
    }

    private void CreateModel()
    {
        AddChild(
            new MeshInstance3D
            {
                Position = Vector3.Up * (BodyHeight / 2f),
                Mesh = new CapsuleMesh { Radius = BodyRadius, Height = BodyHeight },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = TeamColor,
                    Roughness = 0.55f,
                },
            }
        );

        var helmetRadius = BodyRadius * 0.85f;
        AddChild(
            new MeshInstance3D
            {
                Position = Vector3.Up * (BodyHeight - helmetRadius * 0.4f),
                Mesh = new SphereMesh { Radius = helmetRadius, Height = helmetRadius * 2f },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = Colors.Black,
                    Roughness = 0.35f,
                },
            }
        );
    }

    private void CreateCollision()
    {
        AddChild(
            new CollisionShape3D
            {
                Position = Vector3.Up * (BodyHeight / 2f),
                Shape = new CapsuleShape3D { Radius = BodyRadius, Height = BodyHeight },
            }
        );
    }
}
