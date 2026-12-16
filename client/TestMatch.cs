using System.Net;
using System.Runtime.InteropServices;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>Starting the second window of the test match and placing the two windows side by side.</summary>
public static partial class TestMatch
{
    private const int AsfwAny = unchecked((int)0xFFFFFFFF);

    /// <summary>The second window's own log file (two processes writing one log is asking for trouble).</summary>
    public static string SecondWindowLog => ProjectSettings.GlobalizePath("user://logs/test-match-slot-2.log");

    /// <summary>
    /// Starts a second process of the same executable and project (the arguments before <c>--</c> are carried
    /// over) as slot 2, aimed at <paramref name="address"/>, logging to <see cref="SecondWindowLog"/>. Returns its
    /// process id, or a value of zero or less if it could not be started.
    /// </summary>
    public static int StartSecondWindow(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var args = SecondWindow.Arguments(OS.GetCmdlineArgs(), SecondWindowLog, address.ToString());
        return OS.CreateProcess(OS.GetExecutablePath(), [.. args]);
    }

    /// <summary>Slot 1 takes the left half of the primary screen's usable area, slot 2 the right half.</summary>
    public static void PlaceWindow(int slot)
    {
        var screen = DisplayServer.GetPrimaryScreen();
        var usable = DisplayServer.ScreenGetUsableRect(screen);
        var half = usable.Size.X / 2;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(half, usable.Size.Y));
        DisplayServer.WindowSetPosition(new Vector2I(usable.Position.X + (slot == 1 ? 0 : half), usable.Position.Y));
    }

    /// <summary>Lets the other process come to the front (Windows only; elsewhere nothing happens).</summary>
    public static void AllowOtherToTakeFront()
    {
        if (OperatingSystem.IsWindows())
        {
            _ = AllowSetForegroundWindow(AsfwAny);
        }
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int AllowSetForegroundWindow(int processId);
}
