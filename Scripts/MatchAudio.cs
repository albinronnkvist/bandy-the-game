using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Placeholder match audio. Wires AudioStreamPlayers to game events so the
/// pipeline exists today; actual streams are null and events are logged
/// instead, pending audio assets under res://Assets/audio/.
/// </summary>
public partial class MatchAudio : Node
{
    /// <summary>Field whose goal signal drives the goal horn.</summary>
    public BandyField Field { get; set; } = null!;

    /// <summary>Ball whose foul event drives the whistle.</summary>
    public BandyBall Ball { get; set; } = null!;

    private AudioStreamPlayer _crowd = null!;
    private AudioStreamPlayer _goalHorn = null!;
    private AudioStreamPlayer _whistle = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        _crowd = BuildPlayer("Crowd", autoplay: true);
        _goalHorn = BuildPlayer("GoalHorn");
        _whistle = BuildPlayer("Whistle");

        Field.GoalScored += OnGoalScored;
        Ball.FoulCommitted += OnFoul;
    }

    private AudioStreamPlayer BuildPlayer(string name, bool autoplay = false)
    {
        var player = new AudioStreamPlayer
        {
            Name = name,
            // Stream: drop a looping crowd AudioStreamOggVorbis here, etc.
            Stream = null,
            Autoplay = autoplay,
        };
        AddChild(player);
        return player;
    }

    private void OnGoalScored(int side)
    {
        GD.Print($"SFX: goal horn (side {side})");
        _goalHorn.Play();
    }

    private void OnFoul(object? sender, System.EventArgs e)
    {
        GD.Print("SFX: foul whistle");
        _whistle.Play();
    }
}
