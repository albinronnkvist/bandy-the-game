using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Menus;

/// <summary>
/// In-game pause menu overlay. Toggled by <c>action_pause</c> (Esc / Start).
/// Only drives the tree's pause state if it wasn't already paused by
/// something else, so auto-pauses from match flow (half-time, full time)
/// are not disrupted.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    private Control _overlay = null!;
    private bool _isOpen;
    private bool _pausedByUs;

    /// <inheritdoc />
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        BuildOverlay();
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is null)
        {
            return;
        }

        if (@event.IsActionPressed(InputActions.ActionPause))
        {
            Toggle();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Toggle()
    {
        if (_isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void Open()
    {
        _isOpen = true;
        _overlay.Visible = true;

        if (!GetTree().Paused)
        {
            GetTree().Paused = true;
            _pausedByUs = true;
        }
    }

    private void Close()
    {
        _isOpen = false;
        _overlay.Visible = false;

        if (_pausedByUs)
        {
            GetTree().Paused = false;
            _pausedByUs = false;
        }
    }

    private void OnQuit()
    {
        GetTree().Quit();
    }

    private void BuildOverlay()
    {
        var overlay = new ColorRect { Color = new Color(0f, 0f, 0f, 0.6f), Visible = false };
        overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(overlay);
        _overlay = overlay;

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(280f, 200f) };
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        overlay.AddChild(panel);

        var box = new VBoxContainer { CustomMinimumSize = new Vector2(240f, 0f) };
        panel.AddChild(box);

        var title = new Label { Text = "Paused", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride(ThemeProperties.FontSize, 36);
        box.AddChild(title);

        var resume = new Button { Text = "Resume" };
        resume.Pressed += Close;
        box.AddChild(resume);

        var quit = new Button { Text = "Quit" };
        quit.Pressed += OnQuit;
        box.AddChild(quit);
    }
}
