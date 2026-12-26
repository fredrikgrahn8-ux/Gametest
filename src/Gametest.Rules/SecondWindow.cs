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

/// <summary>
/// Whether the second window has joined, by what the first window shows of others. It is made at the first window's Welcome and
/// asked once a frame from then on. Nobody else is shown yet at the Welcome, so those shown within <see cref="ThereWithinMs"/>
/// are taken for players who were there before, such as a window started by hand. A player counts as the second window when its
/// number is above this window's own, at any time, for new numbers are given out in turn; or when it was not there. The latter
/// is for a world that is kept, where the second window has its number from the evening before, which may be the lower.
/// Two are taken for the wrong thing: a second window with a lower number that is in before that time is over is not seen to have
/// joined, and one with a lower number who was there but is first seen later, from far away, is taken for the second window.
/// </summary>
/// <param name="ownId">This window's own number.</param>
public sealed class SecondWindowJoin(int ownId)
{
    /// <summary>How long after the Welcome one who is shown is taken to have been there before: an other far away is told of only once a second.</summary>
    public const long ThereWithinMs = 2_000;

    private readonly HashSet<int> there = [];
    private long? sinceMs;

    /// <summary>Looks at who is shown now.</summary>
    /// <param name="othersShown">The others this window shows.</param>
    /// <param name="nowMs">This window's clock. The time is reckoned from the first look, so that a slow loading at the Welcome does not use it up.</param>
    /// <returns>Whether the second window is among them.</returns>
    public bool Look(IReadOnlyCollection<int> othersShown, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(othersShown);
        sinceMs ??= nowMs;
        if (nowMs - sinceMs < ThereWithinMs)
        {
            there.UnionWith(othersShown);
        }

        return othersShown.Any(id => id > ownId || !there.Contains(id));
    }
}
