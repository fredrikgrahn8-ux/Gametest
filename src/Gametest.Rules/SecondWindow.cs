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
    /// left out if empty or the headless <c>dummy</c>), a log file of its own, <c>--</c>, slot 2 and the address, and, for <c>play -Cheat</c>, <c>--cheat-speed</c>,
    /// and the pair of ports the two windows reach each other on when it is not the first (<see cref="HandoffPorts"/>).
    /// </summary>
    public static IReadOnlyList<string> Arguments(
        string? projectPath, string renderingMethod, string renderingDriver, string logFile, string address, bool cheatSpeed = false,
        int handoffPort = HandoffPorts.First)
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
        if (cheatSpeed)
        {
            args.Add(ClientOptions.CheatSpeedFlag);
        }

        if (handoffPort != HandoffPorts.First)
        {
            args.Add($"{ClientOptions.HandoffPortPrefix}{handoffPort.ToString(CultureInfo.InvariantCulture)}");
        }

        return args;
    }

    /// <summary>
    /// The highest player id this window knows of when its Welcome arrives: its own and the others shown then.
    /// Ids are a gateway counter, never reused, so the second window joining later gets a higher one.
    /// </summary>
    public static int HighestAtWelcome(int ownId, IEnumerable<int> othersPresent)
    {
        ArgumentNullException.ThrowIfNull(othersPresent);
        return othersPresent.Aggregate(ownId, Math.Max);
    }

    /// <summary>
    /// True if a player has appeared with a higher id than any seen at this window's Welcome
    /// (<paramref name="highestAtWelcome"/>, null before the Welcome). Players already there, such as a window
    /// started by hand, are not taken for the second window.
    /// </summary>
    public static bool HasJoined(int? highestAtWelcome, IEnumerable<int> othersPresent)
    {
        ArgumentNullException.ThrowIfNull(othersPresent);
        return highestAtWelcome is { } highest && othersPresent.Any(id => id > highest);
    }

    /// <summary>
    /// What the first window shows about the second process <paramref name="pid"/>: its exit code and log once it
    /// has ended (also after it joined); nothing while it runs after joining; its log if it has not joined within
    /// <see cref="JoinLimitMs"/>; else that it is starting. An <paramref name="exitCode"/> of -1 is unknown.
    /// </summary>
    public static WatchLine? Watch(int pid, string logFile, bool joined, bool running, int exitCode, long elapsedMs)
    {
        if (!running)
        {
            var code = exitCode == -1 ? "unknown" : exitCode.ToString(CultureInfo.InvariantCulture);
            var when = joined ? "closed" : "closed before it joined";
            return new WatchLine($"The second window {when} (exit code {code}). Its log: {logFile}", true);
        }

        if (joined)
        {
            return null;
        }

        return elapsedMs >= JoinLimitMs
            ? new WatchLine($"The second window has not joined after {JoinLimitMs / 1_000} seconds. Its log: {logFile}", true)
            : new WatchLine($"Second window starting (process {pid.ToString(CultureInfo.InvariantCulture)})…", false);
    }
}
