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
    /// Starts a second process of the same executable as slot 2, aimed at <paramref name="address"/>, with the
    /// project, the renderer this window ended up with, its own log and the ports they reach each other on (see <see cref="SecondWindow.Arguments"/>).
    /// Returns its process id, or a value of zero or less if it could not be started.
    /// </summary>
    public static int StartSecondWindow(IPAddress address, int handoffPort)
    {
        ArgumentNullException.ThrowIfNull(address);
        var project = OS.HasFeature("template") ? null : ProjectSettings.GlobalizePath("res://");
        var method = RenderingServer.GetCurrentRenderingMethod();
        var driver = RenderingServer.GetCurrentRenderingDriverName();
        GD.Print($"test match: this window renders with method {method}, driver {driver}");
        var log = SecondWindowLog;
        if (Godot.FileAccess.FileExists(log) && DirAccess.RemoveAbsolute(log) != Error.Ok)
        {
            GD.Print($"test match: could not remove the earlier log {log}; it may hold an older run");
        }

        var cheat = ClientOptions.Parse(OS.GetCmdlineUserArgs()).CheatSecond;
        var args = SecondWindow.Arguments(project, method, driver, log, address.ToString(), cheat, handoffPort);
        if (OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(LandLooks.Option, StringComparison.Ordinal)) is { } look)
        {
            args = [.. args, look];
        }

        GD.Print($"test match: starting {OS.GetExecutablePath()} [{string.Join(", ", args)}]");
        return OS.CreateProcess(OS.GetExecutablePath(), [.. args]);
    }

    /// <summary>
    /// Slot 1 takes the left half of the primary screen's usable area, slot 2 the right half, borders included.
    /// The window is then kept wholly on the screen it ended up on, and slot 2 asks once to come to the front.
    /// </summary>
    public static void PlaceWindow(int slot)
    {
        var usable = DisplayServer.ScreenGetUsableRect(DisplayServer.GetPrimaryScreen());
        var half = usable.Size.X / 2;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        SetOuter(new ScreenBox(usable.Position.X + (slot == 1 ? 0 : half), usable.Position.Y, half, usable.Size.Y));
        KeepOnScreen();
        if (slot == 2)
        {
            DisplayServer.WindowMoveToForeground();
        }
    }

    /// <summary>Places the window so that it, with its borders, covers <paramref name="outer"/>.</summary>
    private static void SetOuter(ScreenBox outer)
    {
        var borders = DisplayServer.WindowGetSizeWithDecorations() - DisplayServer.WindowGetSize();
        var inset = DisplayServer.WindowGetPosition() - DisplayServer.WindowGetPositionWithDecorations();
        DisplayServer.WindowSetSize(new Vector2I(outer.Width - borders.X, outer.Height - borders.Y));
        DisplayServer.WindowSetPosition(new Vector2I(outer.X + inset.X, outer.Y + inset.Y));
    }

    private static void KeepOnScreen()
    {
        var area = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        var position = DisplayServer.WindowGetPositionWithDecorations();
        var size = DisplayServer.WindowGetSizeWithDecorations();
        var now = new ScreenBox(position.X, position.Y, size.X, size.Y);
        var fit = WindowFit.Into(now, new ScreenBox(area.Position.X, area.Position.Y, area.Size.X, area.Size.Y));
        if (fit != now)
        {
            GD.Print($"test match: window moved onto its screen, from {now} to {fit}");
            SetOuter(fit);
        }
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
