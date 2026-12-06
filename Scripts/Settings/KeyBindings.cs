using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Settings;

/// <summary>
/// Persists keyboard key bindings for the game's input actions and applies
/// them to Godot's <see cref="InputMap"/> at boot. Gamepad bindings are left
/// as declared in project.godot.
/// </summary>
public static class KeyBindings
{
    private const string Path = "user://keybindings.cfg";
    private const string Section = "keyboard";

    /// <summary>
    /// Loads saved bindings from disk and applies them. Missing or unsaved
    /// actions keep their project.godot defaults.
    /// </summary>
    public static void Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok)
        {
            return;
        }

        foreach (var action in InputActions.All)
        {
            var stored = cfg.GetValue(Section, action, -1L).AsInt64();
            if (stored < 0)
            {
                continue;
            }

            ApplyKeyboard(action, (Key)stored);
        }
    }

    /// <summary>
    /// Returns the first keyboard event bound to <paramref name="action"/>, or null.
    /// </summary>
    public static InputEventKey? GetKey(string action)
    {
        foreach (var e in InputMap.ActionGetEvents(action))
        {
            if (e is InputEventKey key)
            {
                return key;
            }
        }

        return null;
    }

    /// <summary>
    /// Rebinds <paramref name="action"/> to <paramref name="key"/> and persists
    /// the full keyboard map to disk.
    /// </summary>
    public static void Rebind(string action, Key key)
    {
        ApplyKeyboard(action, key);
        Save();
    }

    private static void ApplyKeyboard(string action, Key key)
    {
        var existing = GetKey(action);
        if (existing is not null)
        {
            InputMap.ActionEraseEvent(action, existing);
        }

        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }

    private static void Save()
    {
        var cfg = new ConfigFile();
        foreach (var action in InputActions.All)
        {
            var key = GetKey(action);
            if (key is not null)
            {
                cfg.SetValue(Section, action, (long)key.PhysicalKeycode);
            }
        }

        cfg.Save(Path);
    }
}
