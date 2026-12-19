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

    /// <summary>
    /// Position the player returns to on reset (goal, half transition).
    /// Defaults to the spawn position when left unset.
    /// </summary>
    public Vector3 StartPosition { get; set; }

    /// <summary>Capsule radius in metres. Override to change body width.</summary>
    protected virtual float BodyRadius => 0.3f;

    /// <summary>Capsule height in metres.</summary>
    protected virtual float BodyHeight => 1.8f;

    /// <inheritdoc />
    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;

        if (StartPosition == Vector3.Zero)
        {
            StartPosition = Position;
        }

        AddToGroup(PlayerGroups.AllPlayers);

        CreateModel();
        CreateCollision();
    }

    /// <summary>Teleports the player back to <see cref="StartPosition"/> and clears velocity.</summary>
    public virtual void ResetToStart()
    {
        GlobalPosition = StartPosition;
        Velocity = Vector3.Zero;
    }

    private void CreateModel()
    {
        var model = new Node3D { Name = "Model" };
        AddChild(model);

        BuildHumanoid(model);
        BuildEquipment(model);
    }

    /// <summary>
    /// Adds role-specific equipment to <paramref name="model"/>. Default is
    /// nothing; outfielders add a stick, goalies add gloves and leg pads.
    /// </summary>
    protected virtual void BuildEquipment(Node3D model) { }

    private void BuildHumanoid(Node3D model)
    {
        var jersey = new StandardMaterial3D { AlbedoColor = TeamColor, Roughness = 0.55f };
        var pants = new StandardMaterial3D { AlbedoColor = new Color("#1a1a2e"), Roughness = 0.6f };
        var skin = new StandardMaterial3D { AlbedoColor = new Color("#e8c5a0"), Roughness = 0.5f };
        var skate = new StandardMaterial3D
        {
            AlbedoColor = Colors.Black,
            Roughness = 0.4f,
            Metallic = 0.3f,
        };
        var helmet = new StandardMaterial3D { AlbedoColor = Colors.Black, Roughness = 0.35f };

        // Legs and skates side-by-side across X; skate blade extends along Z (direction of travel).
        foreach (var xOff in new[] { -0.12f, 0.12f })
        {
            model.AddChild(
                new MeshInstance3D
                {
                    Position = new Vector3(xOff, 0.04f, 0f),
                    Mesh = new BoxMesh { Size = new Vector3(0.1f, 0.08f, 0.28f) },
                    MaterialOverride = skate,
                }
            );

            model.AddChild(
                new MeshInstance3D
                {
                    Position = new Vector3(xOff, 0.53f, 0f),
                    Mesh = new CapsuleMesh { Radius = 0.1f, Height = 0.9f },
                    MaterialOverride = pants,
                }
            );
        }

        model.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0f, 1.22f, 0f),
                Mesh = new CapsuleMesh { Radius = 0.22f, Height = 0.6f },
                MaterialOverride = jersey,
            }
        );

        foreach (var xOff in new[] { -0.28f, 0.28f })
        {
            model.AddChild(
                new MeshInstance3D
                {
                    Position = new Vector3(xOff, 1.22f, 0f),
                    Mesh = new CapsuleMesh { Radius = 0.07f, Height = 0.55f },
                    MaterialOverride = jersey,
                }
            );
        }

        model.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0f, 1.65f, 0f),
                Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f },
                MaterialOverride = skin,
            }
        );

        model.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0f, 1.72f, 0f),
                Scale = new Vector3(1f, 0.6f, 1f),
                Mesh = new SphereMesh { Radius = 0.14f, Height = 0.28f },
                MaterialOverride = helmet,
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
