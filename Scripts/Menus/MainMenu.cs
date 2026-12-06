using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Menus;

/// <summary>
/// Title screen shown at boot. Play switches to the match scene; Quit exits.
/// </summary>
public partial class MainMenu : Control
{
    private const string MatchScenePath = "res://Scenes/Main.tscn";
    private const string SettingsScenePath = "res://Scenes/Settings.tscn";

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        GameSettings.Load();
        GameSettings.Apply();
        KeyBindings.Load();

        BuildLayout();
    }

    private void BuildLayout()
    {
        var background = new ColorRect { Color = new Color("#0b1b2b") };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);

        var box = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            CustomMinimumSize = new Vector2(280f, 0f),
        };
        box.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        AddChild(box);

        var title = new Label
        {
            Text = "Bandy The Game",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 56);
        box.AddChild(title);

        var spacer = new Control { CustomMinimumSize = new Vector2(0f, 24f) };
        box.AddChild(spacer);

        var play = new Button { Text = "Play", CustomMinimumSize = new Vector2(240f, 44f) };
        play.Pressed += OnPlay;
        box.AddChild(play);

        var settings = new Button { Text = "Settings", CustomMinimumSize = new Vector2(240f, 44f) };
        settings.Pressed += OnSettings;
        box.AddChild(settings);

        var quit = new Button { Text = "Quit", CustomMinimumSize = new Vector2(240f, 44f) };
        quit.Pressed += OnQuit;
        box.AddChild(quit);
    }

    private void OnPlay()
    {
        GetTree().ChangeSceneToFile(MatchScenePath);
    }

    private void OnSettings()
    {
        GetTree().ChangeSceneToFile(SettingsScenePath);
    }

    private void OnQuit()
    {
        GetTree().Quit();
    }
}
