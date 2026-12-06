using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Arena;

/// <summary>
/// Physics ball modelled roughly on FIB specifications.
/// </summary>
/// <remarks>
/// FIB Bandy Playing Rules, section 1.5: circumference 196–205 mm,
/// mass 55–65 g, cerise colour. Using midrange values.
/// </remarks>
public partial class Ball : RigidBody3D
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

    /// <summary>
    /// The current carrier, or null when the ball is loose.
    /// </summary>
    public IBallCarrier? Carrier { get; private set; }

    /// <summary>
    /// Team side that most recently touched the ball: -1 west, +1 east, 0 untouched.
    /// Used by out-of-bounds handling to award the restart to the opposing team.
    /// </summary>
    public int LastTouchedBy { get; set; }

    /// <summary>
    /// Fires when a non-carrier contacts the carrier from behind (a foul).
    /// </summary>
    public event System.EventHandler? FoulCommitted;

    /// <summary>
    /// Reports a foul so listeners (HUD, match flow) can react.
    /// </summary>
    public void ReportFoul()
    {
        FoulCommitted?.Invoke(this, System.EventArgs.Empty);
    }

    /// <summary>
    /// Attempts to transfer possession to <paramref name="carrier"/>, dropping
    /// the previous carrier on success. Returns false when the ball is locked
    /// by something that overrides normal possession (e.g. goalie hold).
    /// </summary>
    public bool TryClaim(IBallCarrier carrier)
    {
        System.ArgumentNullException.ThrowIfNull(carrier);

        if (IsLocked)
        {
            return false;
        }

        if (Carrier == carrier)
        {
            return true;
        }

        var previous = Carrier;
        Carrier = carrier;
        LastTouchedBy = carrier.TeamSide;
        previous?.DropPossession();

        LinearVelocity = Vector3.Zero;
        AngularVelocity = Vector3.Zero;
        return true;
    }

    /// <summary>
    /// Clears the carrier if it matches <paramref name="carrier"/>. Safe to
    /// call when another carrier has already taken over.
    /// </summary>
    public void ReleaseFrom(IBallCarrier carrier)
    {
        if (Carrier == carrier)
        {
            Carrier = null;
        }
    }

    /// <summary>
    /// Drives the ball toward <paramref name="carryPoint"/> using a spring
    /// biased by the carrier's own velocity so the ball trails naturally.
    /// </summary>
    public void DribbleTo(Vector3 carryPoint, Vector3 carrierVelocity, float springStrength)
    {
        LinearVelocity = carrierVelocity + (carryPoint - GlobalPosition) * springStrength;
        AngularVelocity = Vector3.Zero;
    }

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
