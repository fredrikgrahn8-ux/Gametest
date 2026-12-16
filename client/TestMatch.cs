using System.Net;
using System.Runtime.InteropServices;
using Godot;

namespace Gametest.Client;

/// <summary>Starting the second window of the test match and placing the two windows side by side.</summary>
public static partial class TestMatch
{
    private const int AsfwAny = unchecked((int)0xFFFFFFFF);

    /// <summary>
    /// Starts a second process of the same executable and project (the arguments before <c>--</c> are carried
    /// over) as slot 2, aimed at <paramref name="address"/>. Returns false if it could not be started.
    /// </summary>
    public static bool StartSecondWindow(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var args = new List<string>();
        foreach (var arg in OS.GetCmdlineArgs())
        {
            if (arg == "--")
            {
                break;
            }

            args.Add(arg);
        }

        args.Add("--");
        args.Add("--test-match-slot=2");
        args.Add($"--address={address}");
        return OS.CreateProcess(OS.GetExecutablePath(), [.. args]) > 0;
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
