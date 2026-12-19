using MessagePack;

namespace Gametest.Rules;

/// <summary>
/// The world's clock as the world module keeps it and gives it to every cell server in its registration reply: the
/// origin, picked once when the world module starts, and the preset's start time of day and whether it is pinned. A
/// cell server that registers again, or one that replaces another, gets the same clock, so the day goes on.
/// </summary>
[MessagePackObject]
public readonly record struct WorldClock(
    [property: Key(0)] long OriginUnixMs,
    [property: Key(1)] uint StartAtMs,
    [property: Key(2)] bool Fixed)
{
    /// <summary>The clock of a world module starting at <paramref name="nowUnixMs"/>: it is the preset's start time now.</summary>
    public static WorldClock Start(PresetClock clock, long nowUnixMs)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return new WorldClock(nowUnixMs - clock.StartAtMs, clock.StartAtMs, clock.Fixed);
    }

    /// <summary>The time of day at <paramref name="nowUnixMs"/>: always the start time when pinned.</summary>
    public uint At(long nowUnixMs) => Fixed ? StartAtMs : DayClock.TimeOfDay(nowUnixMs, OriginUnixMs);
}
