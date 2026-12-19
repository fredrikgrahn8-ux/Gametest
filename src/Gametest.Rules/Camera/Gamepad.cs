namespace Gametest.Rules.Camera;

/// <summary>
/// The gamepad's part in the match: which of its events give a window the controls, and how far the right stick turns
/// or tilts in a frame.
/// </summary>
public static class Gamepad
{
    /// <summary>The dead zone of every action in the client's input map (<c>client/project.godot</c>).</summary>
    public const double DeadZone = 0.2;

    /// <summary>Whether a gamepad button gives the window the controls, as a mouse click does: when pressed, not when let go.</summary>
    public static bool ButtonTakes(bool pressed) => pressed;

    /// <summary>
    /// Whether a gamepad axis gives the window the controls: only beyond <paramref name="deadZone"/>, so a stick resting
    /// near the middle takes nothing.
    /// </summary>
    public static bool AxisTakes(double axisValue, double deadZone) => Math.Abs(axisValue) > deadZone;

    /// <summary>
    /// The degrees the right stick turns or tilts in <paramref name="seconds"/>: its strength (-1 to 1, the dead zone
    /// already taken off) times <paramref name="degreesPerSecond"/>.
    /// </summary>
    public static double StickDegrees(double strength, double degreesPerSecond, double seconds) =>
        strength * degreesPerSecond * seconds;
}
