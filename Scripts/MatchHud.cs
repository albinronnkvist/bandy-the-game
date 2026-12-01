using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Minimal in-game HUD: running match clock and West/East scores in a top banner.
/// </summary>
public partial class MatchHud : CanvasLayer
{
    /// <summary>
    /// Goals the west team has scored (ball entered the east net).
    /// </summary>
    public int ScoreWest { get; private set; }

    /// <summary>
    /// Goals the east team has scored (ball entered the west net).
    /// </summary>
    public int ScoreEast { get; private set; }

    /// <summary>
    /// Elapsed match time in seconds since the HUD entered the tree.
    /// </summary>
    public double ElapsedSeconds { get; private set; }

    private Label _label = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        var bar = new PanelContainer();
        bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        bar.OffsetBottom = 60f;
        AddChild(bar);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        bar.AddChild(row);

        _label = new Label { Text = BuildText() };
        _label.AddThemeFontSizeOverride("font_size", 28);
        row.AddChild(_label);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        ElapsedSeconds += delta;
        Refresh();
    }

    /// <summary>
    /// Credits a goal to the team that scored based on which net was entered.
    /// Side of -1 is the west net (east team scores); +1 is the east net.
    /// </summary>
    public void RegisterGoal(int side)
    {
        if (side < 0)
        {
            ScoreEast++;
        }
        else
        {
            ScoreWest++;
        }

        Refresh();
    }

    private void Refresh()
    {
        _label.Text = BuildText();
    }

    private string BuildText()
    {
        var minutes = (int)(ElapsedSeconds / 60.0);
        var seconds = (int)(ElapsedSeconds % 60.0);
        return $"{minutes:00}:{seconds:00}   West {ScoreWest} - {ScoreEast} East";
    }
}
