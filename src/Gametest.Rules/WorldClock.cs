using Gametest.Logic;
using MessagePack;

namespace Gametest.Rules;

/// <summary>
/// The world's clock as the world module keeps it and gives it to every cell server in its registration reply: the
/// origin, picked once when the world module starts, and the preset's start time of day and whether it is pinned. A
/// cell server that registers again, or one that replaces another, gets the same clock, so the day goes on. The
/// weather is kept the same way: the preset's start weather, and whether it turns, once an hour; every cell server
/// works the same weather out from the origin, with no message between servers. A clock from before the weather is
/// clear and does not turn. A preset may instead say one change: at <paramref name="ThenAtMs"/>, a time of day, the start
/// weather gives way to <paramref name="ThenWeather"/>, once and for good; null for none. While it <paramref name="Waits"/> it
/// stands at its start, time and weather, until the world module lets it go (<see cref="LetGo"/>).
/// </summary>
[MessagePackObject]
public readonly record struct WorldClock(
    [property: Key(0)] long OriginUnixMs,
    [property: Key(1)] uint StartAtMs,
    [property: Key(2)] bool Fixed,
    [property: Key(3)] Weather StartWeather = Weather.Clear,
    [property: Key(4)] bool WeatherTurns = false,
    [property: Key(5)] Weather ThenWeather = Weather.Clear,
    [property: Key(6)] uint? ThenAtMs = null,
    [property: Key(7)] bool Waits = false)
{
    /// <summary>The length of a weather turn, in milliseconds: an hour. The AI's first figure.</summary>
    public const long WeatherTurnMs = 3_600_000;

    private const int WeatherCount = 3;
    /// <summary>The clock of a world module starting at <paramref name="nowUnixMs"/>: it is the preset's start time now.</summary>
    public static WorldClock Start(PresetClock clock, long nowUnixMs)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return new WorldClock(nowUnixMs - clock.StartAtMs, clock.StartAtMs, clock.Fixed, clock.StartWeather, clock.WeatherTurns, clock.ThenWeather, clock.ThenAtMs, clock.Waits);
    }

    /// <summary>Whether its values make sense, whoever sent it.</summary>
    [IgnoreMember]
    public bool IsValid => StartAtMs < DayClock.DayLengthMs && Enum.IsDefined(StartWeather) && Enum.IsDefined(ThenWeather) && (ThenAtMs ?? 0) < DayClock.DayLengthMs;

    /// <summary>The clock that waited, going from its start time at <paramref name="nowUnixMs"/>; one that goes already is unchanged.</summary>
    /// <param name="nowUnixMs">Now, by the world module's clock.</param>
    /// <returns>The clock.</returns>
    public WorldClock LetGo(long nowUnixMs) => Waits ? this with { OriginUnixMs = nowUnixMs - StartAtMs, Waits = false } : this;

    /// <summary>The time of day at <paramref name="nowUnixMs"/>: always the start time when pinned, and while it waits.</summary>
    public uint At(long nowUnixMs) => Fixed || Waits ? StartAtMs : DayClock.TimeOfDay(nowUnixMs, OriginUnixMs);

    /// <summary>
    /// The weather at <paramref name="nowUnixMs"/>: the start weather when it does not turn, while it waits, and before the
    /// world started. With one change (<see cref="ThenAtMs"/>) it is the other weather from the first time the day comes to that
    /// time after the start. Otherwise turn n, the whole hours since the world started, is the start weather moved on by a fixed
    /// mix of the origin and n.
    /// </summary>
    public Weather WeatherAt(long nowUnixMs)
    {
        if (Waits)
        {
            return StartWeather;
        }

        if (ThenAtMs is { } then)
        {
            // From the start's time of day to the change's, forward round the day.
            var wait = (then + (long)DayClock.DayLengthMs - StartAtMs) % DayClock.DayLengthMs;
            return nowUnixMs - (OriginUnixMs + StartAtMs) >= wait ? ThenWeather : StartWeather;
        }

        if (!WeatherTurns)
        {
            return StartWeather;
        }

        var turn = (nowUnixMs - (OriginUnixMs + StartAtMs)) / WeatherTurnMs;
        if (turn < 1 || nowUnixMs < OriginUnixMs + StartAtMs)
        {
            return StartWeather;
        }

        return (Weather)(((int)StartWeather + (int)(Mix(OriginUnixMs, (ulong)turn) % WeatherCount)) % WeatherCount);
    }

    // The SplitMix64 finaliser over the origin xor the turn times the golden-ratio constant: a fixed mixer, the same
    // on every cell server.
    private static ulong Mix(long originUnixMs, ulong turn)
    {
        unchecked
        {
            var z = (ulong)originUnixMs ^ (turn * 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
