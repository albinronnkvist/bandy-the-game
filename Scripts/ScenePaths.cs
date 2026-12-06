namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Resource paths for the scenes shipped with the project. Keeps the magic
/// strings out of individual screens so a rename only touches this file.
/// </summary>
public static class ScenePaths
{
    /// <summary>Scene that runs the actual match.</summary>
    public const string Main = "res://Scenes/Main.tscn";

    /// <summary>Title screen that boots at startup.</summary>
    public const string MainMenu = "res://Scenes/MainMenu.tscn";

    /// <summary>Audio and display settings screen.</summary>
    public const string Settings = "res://Scenes/Settings.tscn";

    /// <summary>Keyboard rebinding screen.</summary>
    public const string KeyBindings = "res://Scenes/KeyBindings.tscn";
}
