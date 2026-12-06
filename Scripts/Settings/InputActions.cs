namespace AlbinRonnkvist.BandyTheGame.Scripts.Settings;

/// <summary>
/// Canonical input action names that the game binds to. Kept as compile-time
/// constants so a typo at a call site is a compile error, and so the
/// rebinding UI iterates the same list the gameplay code reads.
/// </summary>
public static class InputActions
{
    /// <summary>Move forward (north on the input vector).</summary>
    public const string MoveForward = "move_forward";

    /// <summary>Move backward (south on the input vector).</summary>
    public const string MoveBackward = "move_backward";

    /// <summary>Move left (west on the input vector).</summary>
    public const string MoveLeft = "move_left";

    /// <summary>Move right (east on the input vector).</summary>
    public const string MoveRight = "move_right";

    /// <summary>Sprint multiplier while held.</summary>
    public const string MoveSprint = "move_sprint";

    /// <summary>Hard brake while held.</summary>
    public const string MoveBrake = "move_brake";

    /// <summary>Charge/release a pass.</summary>
    public const string ActionPass = "action_pass";

    /// <summary>Charge/release a shot.</summary>
    public const string ActionShoot = "action_shoot";

    /// <summary>Toggle the pause menu.</summary>
    public const string ActionPause = "action_pause";

    /// <summary>All user-rebindable actions, in display order for the UI.</summary>
    public static readonly string[] All =
    {
        MoveForward,
        MoveBackward,
        MoveLeft,
        MoveRight,
        MoveSprint,
        MoveBrake,
        ActionPass,
        ActionShoot,
        ActionPause,
    };
}
