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
}
