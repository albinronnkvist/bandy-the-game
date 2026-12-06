using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Arena;

/// <summary>
/// Broadcast-style follow camera. Keeps a fixed world-space offset behind and
/// above a target node, smoothly tracking the target's position and look-at.
/// </summary>
/// <remarks>
/// The offset is in world space (not relative to the target's facing),
/// so the camera stays on one side of the rink like a TV broadcast rig
/// rather than spinning with the player.
/// </remarks>
public partial class BroadcastCamera : Camera3D
{
    /// <summary>
    /// Node whose position the camera follows.
    /// </summary>
    public Node3D? Target { get; set; }

    /// <summary>
    /// World-space offset from the target.
    /// Default seats the camera behind the +Z sideline and elevated.
    /// </summary>
    [Export]
    public Vector3 Offset { get; set; } = new Vector3(0f, 12f, 18f);

    /// <summary>
    /// Exponential smoothing rate for position and look-at.
    /// Higher values track more rigidly.
    /// </summary>
    [Export]
    public float Smoothing { get; set; } = 4f;

    private Vector3 _smoothedLookAt;

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Target is null)
        {
            return;
        }

        GlobalPosition = Target.GlobalPosition + Offset;
        _smoothedLookAt = Target.GlobalPosition;
        LookAt(_smoothedLookAt);
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        if (Target is null)
        {
            return;
        }

        var blend = 1f - Mathf.Exp(-Smoothing * (float)delta);
        var targetPosition = Target.GlobalPosition + Offset;

        GlobalPosition = GlobalPosition.Lerp(targetPosition, blend);
        _smoothedLookAt = _smoothedLookAt.Lerp(Target.GlobalPosition, blend);

        LookAt(_smoothedLookAt);
    }
}
