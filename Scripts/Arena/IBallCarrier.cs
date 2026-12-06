using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Arena;

/// <summary>
/// Anything that can hold and dribble the ball.
/// </summary>
public interface IBallCarrier
{
    /// <summary>
    /// Global position of the carrier used by the ball for carry-point maths.
    /// </summary>
    Vector3 GlobalPosition { get; }

    /// <summary>
    /// Which team the carrier belongs to: -1 west, +1 east.
    /// </summary>
    int TeamSide { get; }

    /// <summary>
    /// Releases possession and resets internal possession state.
    /// Called by <see cref="Ball.TryClaim"/> when another carrier takes over.
    /// </summary>
    void DropPossession();
}
