namespace AlbinRonnkvist.BandyTheGame.Scripts.Players;

/// <summary>
/// Scene-tree group names used to look up players by team.
/// </summary>
public static class PlayerGroups
{
    /// <summary>Group every west-team outfield player joins on _Ready.</summary>
    public const string TeamWest = "team_west";

    /// <summary>Group every east-team outfield player joins on _Ready.</summary>
    public const string TeamEast = "team_east";

    /// <summary>Group every player (outfield and goalie) joins on _Ready.</summary>
    public const string AllPlayers = "all_players";

    /// <summary>Returns the group name for <paramref name="teamSide"/>: -1 west, +1 east.</summary>
    public static string For(int teamSide) => teamSide < 0 ? TeamWest : TeamEast;
}
