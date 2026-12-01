using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// A simple goalkeeper that slides laterally inside the crease to track the
/// ball's Z position. Lateral motion is capped at <see cref="MaxLateralSpeed"/>
/// and clamped to stay between the goal posts.
/// </summary>
public partial class BandyGoalie : CharacterBody3D
{
    /// <summary>
    /// Goalie body radius in metres (slightly wider than an outfield skater).
    /// </summary>
    public const float BodyRadius = 0.35f;

    /// <summary>
    /// Goalie body height in metres.
    /// </summary>
    public const float BodyHeight = 1.8f;

    /// <summary>
    /// Half the width of the goal mouth, minus a body radius so the goalie
    /// stays inside the posts.
    /// </summary>
    private const float LateralLimit = 1.75f - BodyRadius;

    /// <summary>
    /// Maximum lateral tracking speed in metres per second.
    /// </summary>
    [Export]
    public float MaxLateralSpeed { get; set; } = 6f;

    /// <summary>
    /// -1 for the west goal, +1 for the east goal.
    /// </summary>
    public int Side { get; set; }

    /// <summary>
    /// The ball the goalie tracks.
    /// </summary>
    public BandyBall? Ball { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
        Rotation = new Vector3(0f, Side > 0 ? Mathf.Pi / 2f : -Mathf.Pi / 2f, 0f);

        CreateModel();
        CreateCollision();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Ball is null)
        {
            return;
        }

        var targetZ = Mathf.Clamp(Ball.GlobalPosition.Z, -LateralLimit, LateralLimit);
        var error = targetZ - GlobalPosition.Z;
        var desiredVz = Mathf.Clamp(error / (float)delta, -MaxLateralSpeed, MaxLateralSpeed);

        Velocity = new Vector3(0f, 0f, desiredVz);
        MoveAndSlide();
    }

    private void CreateModel()
    {
        AddChild(
            new MeshInstance3D
            {
                Position = Vector3.Up * (BodyHeight / 2f),
                Mesh = new CapsuleMesh { Radius = BodyRadius, Height = BodyHeight },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Yellow },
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
