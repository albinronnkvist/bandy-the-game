using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Physics ball modelled roughly on FIB specifications.
/// </summary>
/// <remarks>
/// FIB Bandy Playing Rules, section 1.5: circumference 196–205 mm,
/// mass 55–65 g, cerise colour. Using midrange values.
/// </remarks>
public partial class BandyBall : RigidBody3D
{
    /// <summary>
    /// Ball radius in metres.
    /// </summary>
    public const float BallRadius = 0.032f;

    /// <summary>
    /// Ball mass in kilograms.
    /// </summary>
    public const float BallMass = 0.062f;

    /// <summary>
    /// Sliding friction between the ball and surfaces.
    /// Low so the ball glides on the ice.
    /// </summary>
    private const float Friction = 0.1f;

    /// <summary>
    /// Restitution factor between zero and one.
    /// </summary>
    private const float Bounce = 0.25f;

    /// <summary>
    /// True while another body owns the ball (e.g. the goalie is holding it).
    /// Other actors should not attempt to pick it up while locked.
    /// </summary>
    public bool IsLocked { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Mass = BallMass;
        ContinuousCd = true;

        PhysicsMaterialOverride = new PhysicsMaterial { Friction = Friction, Bounce = Bounce };

        AddChild(
            new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = BallRadius, Height = BallRadius * 2f },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color("#E91E63"),
                    Roughness = 0.4f,
                },
            }
        );

        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = BallRadius } });
    }
}
