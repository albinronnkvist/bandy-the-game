using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Represents a controllable bandy player with momentum-based skating.
/// </summary>
public partial class BandyPlayer : CharacterBody3D
{
    /// <summary>
    /// Maximum skating speed in metres per second.
    /// </summary>
    [Export]
    public float MaxSpeed { get; set; } = 10f;

    /// <summary>
    /// Skating acceleration in metres per second squared.
    /// </summary>
    [Export]
    public float Acceleration { get; set; } = 4f;

    /// <summary>
    /// Deceleration when no movement input is provided.
    /// </summary>
    [Export]
    public float Deceleration { get; set; } = 2f;

    /// <inheritdoc />
    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;

        CreateModel();
        CreateCollision();
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        var input = Input.GetVector("move_left", "move_right", "move_forward", "move_backward");

        var direction = new Vector3(input.X, 0, input.Y);
        var targetVelocity = direction * MaxSpeed;
        var rate = input.LengthSquared() > 0 ? Acceleration : Deceleration;

        Velocity = Velocity.MoveToward(targetVelocity, rate * (float)delta);

        MoveAndSlide();
    }

    /// <summary>
    /// Creates a temporary player model.
    /// </summary>
    private void CreateModel()
    {
        AddChild(
            new MeshInstance3D
            {
                Position = Vector3.Up * 0.9f,
                Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.8f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Blue },
            }
        );
    }

    /// <summary>
    /// Creates the player's physical collision shape.
    /// </summary>
    private void CreateCollision()
    {
        AddChild(
            new CollisionShape3D
            {
                Position = Vector3.Up * 0.9f,
                Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.8f },
            }
        );
    }
}
