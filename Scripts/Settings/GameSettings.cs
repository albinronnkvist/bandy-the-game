using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Settings;

/// <summary>
/// Simple persisted game settings: master volume and fullscreen mode.
/// Stored at user://settings.cfg via <see cref="ConfigFile"/>.
/// </summary>
public static class GameSettings
{
    private const string Path = "user://settings.cfg";
    private const string Section = "general";

    /// <summary>
    /// Master bus linear volume, 0..1.
    /// </summary>
    public static float MasterVolume { get; private set; } = 0.8f;

    /// <summary>
    /// True when the window should be in fullscreen mode.
    /// </summary>
    public static bool Fullscreen { get; private set; }

    /// <summary>
    /// Loads settings from disk if the file exists. Idempotent.
    /// </summary>
    public static void Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok)
        {
            return;
        }

        MasterVolume = Mathf.Clamp((float)cfg.GetValue(Section, "master_volume", 0.8f), 0f, 1f);
        Fullscreen = (bool)cfg.GetValue(Section, "fullscreen", false);
    }

    /// <summary>
    /// Applies the current settings to the running audio and display.
    /// </summary>
    public static void Apply()
    {
        ApplyVolume(MasterVolume);
        ApplyFullscreen(Fullscreen);
    }

    /// <summary>
    /// Sets and persists the master volume.
    /// </summary>
    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp(value, 0f, 1f);
        ApplyVolume(MasterVolume);
        Save();
    }

    /// <summary>
    /// Sets and persists fullscreen mode.
    /// </summary>
    public static void SetFullscreen(bool value)
    {
        Fullscreen = value;
        ApplyFullscreen(Fullscreen);
        Save();
    }

    private static void ApplyVolume(float linear)
    {
        var db = linear <= 0.0001f ? -80f : Mathf.LinearToDb(linear);
        AudioServer.SetBusVolumeDb(0, db);
    }

    private static void ApplyFullscreen(bool fullscreen)
    {
        DisplayServer.WindowSetMode(
            fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed
        );
    }

    private static void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue(Section, "master_volume", MasterVolume);
        cfg.SetValue(Section, "fullscreen", Fullscreen);
        cfg.Save(Path);
    }
}
