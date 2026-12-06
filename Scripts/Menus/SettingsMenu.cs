using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Menus;

/// <summary>
/// Settings screen: master volume slider and fullscreen toggle.
/// Changes are applied and persisted immediately via <see cref="GameSettings"/>.
/// </summary>
public partial class SettingsMenu : Control
{
    private const string MainMenuPath = "res://Scenes/MainMenu.tscn";
    private const string KeyBindingsPath = "res://Scenes/KeyBindings.tscn";

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        BuildLayout();
    }

    private void BuildLayout()
    {
        var background = new ColorRect { Color = new Color("#0b1b2b") };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);

        var box = new VBoxContainer { CustomMinimumSize = new Vector2(360f, 0f) };
        box.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        AddChild(box);

        var title = new Label
        {
            Text = "Settings",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 48);
        box.AddChild(title);

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 20f) });

        box.AddChild(new Label { Text = "Master volume" });
        var volume = new HSlider
        {
            MinValue = 0,
            MaxValue = 1,
            Step = 0.01,
            Value = GameSettings.MasterVolume,
            CustomMinimumSize = new Vector2(240f, 24f),
        };
        volume.ValueChanged += OnVolumeChanged;
        box.AddChild(volume);

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });

        var fullscreen = new CheckButton
        {
            Text = "Fullscreen",
            ButtonPressed = GameSettings.Fullscreen,
        };
        fullscreen.Toggled += OnFullscreenToggled;
        box.AddChild(fullscreen);

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 24f) });

        var bindings = new Button
        {
            Text = "Key bindings",
            CustomMinimumSize = new Vector2(240f, 40f),
        };
        bindings.Pressed += OnKeyBindings;
        box.AddChild(bindings);

        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(240f, 40f) };
        back.Pressed += OnBack;
        box.AddChild(back);
    }

    private void OnKeyBindings()
    {
        GetTree().ChangeSceneToFile(KeyBindingsPath);
    }

    private void OnVolumeChanged(double value)
    {
        GameSettings.SetMasterVolume((float)value);
    }

    private void OnFullscreenToggled(bool pressed)
    {
        GameSettings.SetFullscreen(pressed);
    }

    private void OnBack()
    {
        GetTree().ChangeSceneToFile(MainMenuPath);
    }
}
