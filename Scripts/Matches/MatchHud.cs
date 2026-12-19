using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Matches;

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

    private Label _label = null!;
    private Label _banner = null!;
    private double _bannerTimer;
    private string _halfLabel = "H1";
    private double _clockSeconds;

    /// <inheritdoc />
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        var bar = new PanelContainer();
        bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        bar.OffsetBottom = 60f;
        AddChild(bar);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        bar.AddChild(row);

        _label = new Label { Text = BuildText() };
        _label.AddThemeFontSizeOverride(ThemeProperties.FontSize, 28);
        row.AddChild(_label);

        _banner = new Label
        {
            Text = string.Empty,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _banner.AnchorLeft = 0f;
        _banner.AnchorRight = 1f;
        _banner.AnchorTop = 0.35f;
        _banner.AnchorBottom = 0.45f;
        _banner.AddThemeFontSizeOverride(ThemeProperties.FontSize, 72);
        AddChild(_banner);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (_bannerTimer > 0.0)
        {
            _bannerTimer -= delta;
            if (_bannerTimer <= 0.0)
            {
                _banner.Text = string.Empty;
            }
        }
    }

    /// <summary>
    /// Shows a large centred banner for <paramref name="seconds"/> seconds.
    /// </summary>
    public void ShowBanner(string text, double seconds)
    {
        _banner.Text = text;
        _bannerTimer = seconds;
    }

    /// <summary>
    /// Sets the centred banner text without an auto-clear timer. The caller
    /// is responsible for calling <see cref="ClearMessage"/> or another
    /// banner method to replace it.
    /// </summary>
    public void SetMessage(string text)
    {
        _banner.Text = text;
        _bannerTimer = 0.0;
    }

    /// <summary>Clears the centred banner.</summary>
    public void ClearMessage()
    {
        _banner.Text = string.Empty;
        _bannerTimer = 0.0;
    }

    /// <summary>
    /// Sets the half label (e.g. "H1") and remaining-time clock.
    /// Driven externally so the HUD doesn't own game time.
    /// </summary>
    public void SetClock(string halfLabel, double secondsRemaining)
    {
        _halfLabel = halfLabel;
        _clockSeconds = Mathf.Max(0.0, secondsRemaining);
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
        var minutes = (int)(_clockSeconds / 60.0);
        var seconds = (int)(_clockSeconds % 60.0);
        return $"{_halfLabel}  {minutes:00}:{seconds:00}   West {ScoreWest} - {ScoreEast} East";
    }
}
