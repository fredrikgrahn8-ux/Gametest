namespace Gametest.Logic.Work;

/// <summary>The three ways to work a step: safe, quiet or fast.</summary>
public enum WorkWay : byte
{
    /// <summary>In between in time and in noise.</summary>
    Safe = 0,

    /// <summary>Slow and little heard.</summary>
    Quiet = 1,

    /// <summary>Quick and loud.</summary>
    Fast = 2,
}

/// <summary>What is known about the ways: their order for the panel, the next one and their names.</summary>
public static class WorkWays
{
    /// <summary>The ways in the order they are shown: fast, quiet, safe.</summary>
    public static IReadOnlyList<WorkWay> Shown { get; } = [WorkWay.Fast, WorkWay.Quiet, WorkWay.Safe];

    /// <summary>The way after this one: safe, quiet, fast, safe.</summary>
    /// <param name="way">The way.</param>
    /// <returns>The next way.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public static WorkWay Next(WorkWay way) => way switch
    {
        WorkWay.Safe => WorkWay.Quiet,
        WorkWay.Quiet => WorkWay.Fast,
        WorkWay.Fast => WorkWay.Safe,
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "not a way"),
    };

    /// <summary>The way's name.</summary>
    /// <param name="way">The way.</param>
    /// <returns>"fast", "quiet" or "safe".</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public static string Name(WorkWay way) => way switch
    {
        WorkWay.Fast => "fast",
        WorkWay.Quiet => "quiet",
        WorkWay.Safe => "safe",
        _ => throw new ArgumentOutOfRangeException(nameof(way), way, "not a way"),
    };

    /// <summary>Whether a byte is a way.</summary>
    /// <param name="value">The byte.</param>
    /// <returns>True for 0 to 2.</returns>
    public static bool IsWay(byte value) => value <= (byte)WorkWay.Fast;
}
