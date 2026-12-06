using System.Collections.Generic;
using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Menus;

/// <summary>
/// Keyboard rebinding screen. Each action gets a button showing its current
/// key; pressing a button then any key rebinds it and persists immediately.
/// </summary>
public partial class KeyBindingsMenu : Control
{
    private const string SettingsScenePath = "res://Scenes/Settings.tscn";

    private readonly Dictionary<string, Button> _buttons = new();
    private string? _rebindingAction;

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        BuildLayout();
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is null || _rebindingAction is null)
        {
            return;
        }

        if (@event is InputEventKey ke && ke.Pressed && !ke.Echo)
        {
            KeyBindings.Rebind(_rebindingAction, (Key)ke.PhysicalKeycode);
            RefreshButton(_rebindingAction);
            _rebindingAction = null;
            GetViewport().SetInputAsHandled();
        }
    }

    private void BuildLayout()
    {
        var background = new ColorRect { Color = new Color("#0b1b2b") };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);

        var box = new VBoxContainer { CustomMinimumSize = new Vector2(420f, 0f) };
        box.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        AddChild(box);

        var title = new Label
        {
            Text = "Keyboard bindings",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 36);
        box.AddChild(title);

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });

        foreach (var action in KeyBindings.Actions)
        {
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = action, CustomMinimumSize = new Vector2(180f, 0f) });

            var btn = new Button { CustomMinimumSize = new Vector2(220f, 28f) };
            var captured = action;
            btn.Pressed += () => StartRebind(captured);
            row.AddChild(btn);

            box.AddChild(row);
            _buttons[action] = btn;
            RefreshButton(action);
        }

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 16f) });

        var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(240f, 40f) };
        back.Pressed += OnBack;
        box.AddChild(back);
    }

    private void RefreshButton(string action)
    {
        var key = KeyBindings.GetKey(action);
        _buttons[action].Text = key is null ? "<unset>" : OS.GetKeycodeString(key.PhysicalKeycode);
    }

    private void StartRebind(string action)
    {
        _rebindingAction = action;
        _buttons[action].Text = "Press any key...";
    }

    private void OnBack()
    {
        GetTree().ChangeSceneToFile(SettingsScenePath);
    }
}
