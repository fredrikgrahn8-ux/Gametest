using System.Globalization;

namespace Gametest.Rules;

/// <summary>A line on the first window's HUD about the second window; a problem is shown in red.</summary>
public sealed record WatchLine(string Text, bool IsProblem);

/// <summary>The second window of the test match: what it is started with, and what the first window says of it.</summary>
public static class SecondWindow
{
    /// <summary>How long the first window waits for the other player before it says so.</summary>
    public const long JoinLimitMs = 20_000;

    /// <summary>
    /// The arguments for the second process. Godot keeps its own arguments to itself (OS.GetCmdlineArgs() is empty
    /// after <c>--path</c> and the like), so nothing is carried over from the first window: the project folder is
    /// given when <paramref name="projectPath"/> is set (a run of the editor's binary; an export carries its project
    /// inside), then the first window's renderer as it ended up (so the second need not try the ones that failed;
    /// left out if empty or the headless <c>dummy</c>), a log file of its own, <c>--</c>, slot 2 and the address.
    /// </summary>
    public static IReadOnlyList<string> Arguments(
        string? projectPath, string renderingMethod, string renderingDriver, string logFile, string address)
    {
        var args = new List<string>();
        if (projectPath is not null)
        {
            args.AddRange(["--path", projectPath]);
        }

        if (!string.IsNullOrEmpty(renderingMethod) && !string.IsNullOrEmpty(renderingDriver) && renderingDriver != "dummy")
        {
            args.AddRange(["--rendering-method", renderingMethod, "--rendering-driver", renderingDriver]);
        }

        args.AddRange(["--log-file", logFile, "--", "--test-match-slot=2", $"--address={address}"]);
        return args;
    }

    /// <summary>
    /// What the first window shows about the second process <paramref name="pid"/>: nothing once the other player
    /// is there; its exit code and log if it has ended; its log if it has not joined within
    /// <see cref="JoinLimitMs"/>; else that it is starting. An <paramref name="exitCode"/> of -1 is unknown.
    /// </summary>
    public static WatchLine? Watch(int pid, string logFile, bool joined, bool running, int exitCode, long elapsedMs)
    {
        if (joined)
        {
            return null;
        }

        if (!running)
        {
            var code = exitCode == -1 ? "unknown" : exitCode.ToString(CultureInfo.InvariantCulture);
            return new WatchLine($"The second window closed before it joined (exit code {code}). Its log: {logFile}", true);
        }

        return elapsedMs >= JoinLimitMs
            ? new WatchLine($"The second window has not joined after {JoinLimitMs / 1_000} seconds. Its log: {logFile}", true)
            : new WatchLine($"Second window starting (process {pid.ToString(CultureInfo.InvariantCulture)})…", false);
    }
}
