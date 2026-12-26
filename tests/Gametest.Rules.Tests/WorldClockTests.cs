using Gametest.Logic;

namespace Gametest.Rules.Tests;

public class WorldClockTests
{
    private const long Now = 1_766_145_600_000;

    [Fact]
    public void AStartedClockIsAtThePresetsStartTimeNow()
    {
        var clock = WorldClock.Start(new PresetClock(DayClock.SunsetMs, false), Now);

        Assert.Equal(Now - DayClock.SunsetMs, clock.OriginUnixMs);
        Assert.Equal(DayClock.SunsetMs, clock.At(Now));
        Assert.False(clock.Fixed);
    }

    [Fact]
    public void ARunningClockCountsOnFromTheOriginAndWrapsAtMidnight()
    {
        var clock = WorldClock.Start(new PresetClock(DayClock.SunsetMs, false), Now);

        Assert.Equal(DayClock.SunsetMs + 1_500, clock.At(Now + 1_500));
        Assert.Equal(100u, clock.At(Now + DayClock.DayLengthMs - DayClock.SunsetMs + 100));
    }

    [Fact]
    public void APinnedClockSaysItsStartTimeAtEveryMoment()
    {
        var clock = WorldClock.Start(new PresetClock(DayClock.NoonMs, true), Now);

        Assert.True(clock.Fixed);
        Assert.Equal(DayClock.NoonMs, clock.At(Now));
        Assert.Equal(DayClock.NoonMs, clock.At(Now + 3_333_333));
        Assert.Equal(DayClock.NoonMs, clock.At(Now - 5));
    }

    [Fact]
    public void AStartedClockNeedsThePresetsClock()
    {
        Assert.Throws<ArgumentNullException>(() => WorldClock.Start(null!, Now));
    }

    private const long Origin = 1_000_000_000_000;
    private const long Hour = WorldClock.WeatherTurnMs;

    private static WorldClock Turning(Weather start) => new(Origin, 0, false, start, true);

    [Fact]
    public void TheDefaultWorldClockIsClearAndNotTurning()
    {
        var clock = new WorldClock(Origin, 0, false);

        Assert.Equal(Weather.Clear, clock.StartWeather);
        Assert.False(clock.WeatherTurns);
        Assert.Equal(Weather.Clear, clock.WeatherAt(Origin + (10 * Hour)));
    }

    [Fact]
    public void AStartedClockCarriesThePresetsWeather()
    {
        var clock = WorldClock.Start(new PresetClock(DayClock.NoonMs, true, Weather.Fog, true), Now);

        Assert.Equal(Weather.Fog, clock.StartWeather);
        Assert.True(clock.WeatherTurns);
    }

    [Fact]
    public void AWorldThatDoesNotTurnKeepsItsWeatherAfterTenHours()
    {
        var clock = new WorldClock(Origin, 0, false, Weather.Rain, false);

        Assert.Equal(Weather.Rain, clock.WeatherAt(Origin));
        Assert.Equal(Weather.Rain, clock.WeatherAt(Origin + (10 * Hour)));
        Assert.Equal(Weather.Rain, clock.WeatherAt(Origin - Hour));
    }

    [Fact]
    public void ATurningWorldIsAtItsStartWeatherUntilTheFirstHourIsFull()
    {
        var clock = Turning(Weather.Clear);

        Assert.Equal(Weather.Clear, clock.WeatherAt(Origin));
        Assert.Equal(Weather.Clear, clock.WeatherAt(Origin + Hour - 1));
        Assert.Equal(Weather.Fog, clock.WeatherAt(Origin + Hour));
    }

    [Fact]
    public void ATimeBeforeTheWorldStartedGivesTheStartWeather()
    {
        Assert.Equal(Weather.Rain, Turning(Weather.Rain).WeatherAt(Origin - 1));
        Assert.Equal(Weather.Rain, Turning(Weather.Rain).WeatherAt(Origin - (5 * Hour)));
    }

    [Fact]
    public void ATurningWorldFollowsAFixedSequenceForAFixedOrigin()
    {
        Weather[] fromClear = [Weather.Fog, Weather.Fog, Weather.Clear, Weather.Clear, Weather.Fog, Weather.Fog];
        Weather[] fromFog = [Weather.Rain, Weather.Rain, Weather.Fog, Weather.Fog, Weather.Rain, Weather.Rain];

        for (var turn = 1; turn <= 6; turn++)
        {
            Assert.Equal(fromClear[turn - 1], Turning(Weather.Clear).WeatherAt(Origin + (turn * Hour) + 123));
            Assert.Equal(fromFog[turn - 1], Turning(Weather.Fog).WeatherAt(Origin + (turn * Hour) + 123));
        }
    }

    [Fact]
    public void TheTurnsAreCountedFromTheWorldsStartNotFromTheOrigin()
    {
        // Origin is the start minus the start time of day, so the world started StartAtMs after the origin.
        var clock = new WorldClock(Origin, 600_000, false, Weather.Clear, true);
        var started = Origin + 600_000;

        Assert.Equal(Weather.Clear, clock.WeatherAt(started + Hour - 1));
        Assert.Equal(Weather.Fog, clock.WeatherAt(started + Hour));
    }

    [Fact]
    public void TheWeatherMayChangeOnceAtATimeOfDay()
    {
        var clock = WorldClock.Start(new PresetClock(DayClock.Parse("16:40"), false, Weather.Rain, false, Weather.Clear, DayClock.Parse("17:10")), Now);

        // Half an hour on the face is five minutes.
        Assert.Equal(Weather.Rain, clock.WeatherAt(Now));
        Assert.Equal(Weather.Rain, clock.WeatherAt(Now + 299_999));
        Assert.Equal(Weather.Clear, clock.WeatherAt(Now + 300_000));
        Assert.Equal(Weather.Clear, clock.WeatherAt(Now + DayClock.DayLengthMs + 1));
        Assert.Equal(Weather.Rain, clock.WeatherAt(Now - 1));
        Assert.Equal(DayClock.Parse("17:10"), clock.At(Now + 300_000));
    }

    [Fact]
    public void AChangeAfterMidnightIsWaitedForRoundTheDay()
    {
        var clock = WorldClock.Start(new PresetClock(DayClock.Parse("23:00"), false, Weather.Fog, false, Weather.Rain, DayClock.Parse("01:00")), Now);

        Assert.Equal(Weather.Fog, clock.WeatherAt(Now + 1_199_999));
        Assert.Equal(Weather.Rain, clock.WeatherAt(Now + 1_200_000));
    }

    private static readonly WorldClock Evening = WorldClock.Start(
        new PresetClock(DayClock.Parse("17:10"), false, Weather.Rain, false, Weather.Clear, DayClock.Parse("17:25"), Waits: true), Now);

    [Fact]
    public void AClockThatWaitsStandsAtItsStartUntilItIsLetGo()
    {
        Assert.Equal(("17:10", Weather.Rain), (DayClock.Face(Evening.At(Now + Hour)), Evening.WeatherAt(Now + Hour)));

        var gone = Evening.LetGo(Now + Hour);

        Assert.False(gone.Waits);
        Assert.Equal(("17:10", Weather.Rain), (DayClock.Face(gone.At(Now + Hour)), gone.WeatherAt(Now + Hour)));
        Assert.Equal(("17:24", Weather.Rain), (DayClock.Face(gone.At(Now + Hour + 149_000)), gone.WeatherAt(Now + Hour + 149_000)));
        Assert.Equal(("17:25", Weather.Clear), (DayClock.Face(gone.At(Now + Hour + 150_000)), gone.WeatherAt(Now + Hour + 150_000)));
    }

    [Fact]
    public void AClockThatGoesIsNotLetGoAgain()
    {
        var gone = Evening.LetGo(Now + Hour);

        Assert.Equal(gone, gone.LetGo(Now + (2 * Hour)));
    }

    [Fact]
    public void AClockIsValidOnlyWithTimesOfDayAndKnownWeather()
    {
        Assert.True(Evening.IsValid);
        Assert.False((Evening with { StartAtMs = DayClock.DayLengthMs }).IsValid);
        Assert.False((Evening with { ThenAtMs = DayClock.DayLengthMs }).IsValid);
        Assert.False((Evening with { StartWeather = (Weather)9 }).IsValid);
        Assert.False((Evening with { ThenWeather = (Weather)9 }).IsValid);
    }
}
