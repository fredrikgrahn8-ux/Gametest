using System.Runtime.InteropServices;
using Godot;

namespace Gametest.Client;

/// <summary>Ends a run that nobody watches, so that it always ends.</summary>
internal static partial class EngineExit
{
    private const int GraceSeconds = 5;

    /// <summary>
    /// Quits with the code. Under Wayland the engine's own shutdown sometimes never ends (godotengine/godot#123059: it
    /// waits for its Wayland thread, which waits for an event), so on Linux a watchdog ends the process with the same
    /// code after a few seconds. What the run writes must be written before this is called.
    /// </summary>
    /// <param name="tree">The running tree.</param>
    /// <param name="code">The exit code.</param>
    /// <param name="who">What the watchdog's line begins with, such as <c>sheet</c>.</param>
    public static void Quit(SceneTree tree, int code, string who)
    {
        tree.Quit(code);
        if (OperatingSystem.IsLinux())
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(GraceSeconds));
                // Not through the engine, which no longer prints by now.
                await Console.Error.WriteLineAsync($"{who}: the engine did not shut down within {GraceSeconds} seconds; ending the process with {code}");
                ExitNow(code);
            });
        }
    }

    [LibraryImport("libc", EntryPoint = "_exit")]
    private static partial void ExitNow(int code);
}
