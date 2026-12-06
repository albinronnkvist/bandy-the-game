namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// Positional role on a team. Determines how strongly a skater is pulled
/// from their home anchor toward the ball.
/// </summary>
public enum PlayerRole
{
    /// <summary>Defender who holds position near their own goal.</summary>
    Back,

    /// <summary>Midfielder who follows the ball most aggressively.</summary>
    Mid,

    /// <summary>Forward who stays upfield for attacks.</summary>
    Forward,
}
