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

/// <summary>
/// Stops a stick that is still held from retaking the controls right after <c>release_mouse</c>: after a
/// <see cref="Release"/>, an axis takes only once it has been seen inside the dead zone since then.
/// </summary>
public sealed class StickGuard
{
    private readonly HashSet<(int Device, int Axis)> rested = [];
    private bool guarding;

    /// <summary>The controls were just let go: every axis must come back inside the dead zone before it takes again.</summary>
    public void Release()
    {
        guarding = true;
        rested.Clear();
    }

    /// <summary>Whether this reading of an axis gives the window the controls.</summary>
    public bool Takes(int device, int axis, double axisValue, double deadZone)
    {
        if (!guarding)
        {
            return Gamepad.AxisTakes(axisValue, deadZone);
        }

        if (!Gamepad.AxisTakes(axisValue, deadZone))
        {
            rested.Add((device, axis));
            return false;
        }

        if (!rested.Contains((device, axis)))
        {
            return false;
        }

        guarding = false;
        return true;
    }
}
