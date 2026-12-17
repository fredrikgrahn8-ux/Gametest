namespace Gametest.Rules;

/// <summary>One clock for every cell server, so a player's turns keep counting up when it changes server.</summary>
public static class TurnClock
{
    public const int TurnMilliseconds = 100;

    private static readonly DateTimeOffset Epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Whole 100 ms periods since 1 January 2026 00:00 UTC.</summary>
    public static uint TurnAt(DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(now, Epoch);
        return checked((uint)((now - Epoch).Ticks / (TimeSpan.TicksPerMillisecond * TurnMilliseconds)));
    }
}
