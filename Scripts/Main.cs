using Godot;

namespace AlbinRonnkvist.BandyTheGame.Scripts;

/// <summary>
/// Scene root. Boots the running match and the pause overlay.
/// </summary>
public partial class Main : Node3D
{
    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(new Match { Name = "Match" });
        AddChild(new PauseMenu { Name = "PauseMenu" });
    }
}
