namespace Gametest.Rules.Tests;

public class DayClockTests
{
    private const uint Day = 14_400_000;

    [Fact]
    public void ADayIsFourHoursAndTheLandmarksAreQuarters()
    {
        Assert.Equal(14_400_000u, DayClock.DayLengthMs);
        Assert.Equal(3_600_000u, DayClock.SunriseMs);
        Assert.Equal(7_200_000u, DayClock.NoonMs);
        Assert.Equal(10_800_000u, DayClock.SunsetMs);
        Assert.Equal(6_000_000u, DayClock.DefaultStartAtMs);
    }

    [Fact]
    public void TimeOfDayIsTheTimeSinceTheOriginInsideOneDay()
    {
        Assert.Equal(0u, DayClock.TimeOfDay(1_000, 1_000));
        Assert.Equal(5_000u, DayClock.TimeOfDay(6_000, 1_000));
        Assert.Equal(Day - 1, DayClock.TimeOfDay(1_000L + Day - 1, 1_000));
        Assert.Equal(0u, DayClock.TimeOfDay(1_000L + Day, 1_000));
        Assert.Equal(7u, DayClock.TimeOfDay(1_000L + (3L * Day) + 7, 1_000));
    }

    [Fact]
    public void TimeOfDayNeverGoesNegativeBeforeTheOrigin()
    {
        Assert.Equal(Day - 1, DayClock.TimeOfDay(999, 1_000));
        Assert.Equal(Day - 5_000, DayClock.TimeOfDay(-4_000, 1_000));
        Assert.Equal(0u, DayClock.TimeOfDay(1_000L - Day, 1_000));
    }

    [Theory]
    [InlineData("00:00", 0u)]
    [InlineData("06:00", 3_600_000u)]
    [InlineData("10:00", 6_000_000u)]
    [InlineData("12:00", 7_200_000u)]
    [InlineData("17:40", 10_600_000u)]
    [InlineData("18:00", 10_800_000u)]
    [InlineData("23:59", 14_390_000u)]
    [InlineData("00:01", 10_000u)]
    public void ParseMapsTheTwentyFourHourFaceOntoTheFourHourDay(string face, uint expected) =>
        Assert.Equal(expected, DayClock.Parse(face));

    [Theory]
    [InlineData("")]
    [InlineData("10")]
    [InlineData("10:0")]
    [InlineData("1:00")]
    [InlineData("10:000")]
    [InlineData("24:00")]
    [InlineData("10:60")]
    [InlineData("ab:cd")]
    [InlineData("10-00")]
    [InlineData("-1:00")]
    [InlineData("+1:00")]
    [InlineData(" 1:00")]
    public void ParseRefusesAnythingButHhMm(string face)
    {
        var refusal = Assert.Throws<InvalidDataException>(() => DayClock.Parse(face));
        Assert.Contains($"\"{face}\"", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ParseRefusesNull() => Assert.Throws<InvalidDataException>(() => DayClock.Parse(null!));

    [Fact]
    public void ABlankClockHasNoTime()
    {
        var clock = new DayClock();
        Assert.False(clock.HasTime);
        Assert.Equal(0u, clock.Now(123));
    }

    [Fact]
    public void TheFirstSampleIsTakenAtOnceAndLocalTimeAdvancesIt()
    {
        var clock = new DayClock();
        clock.Sample(1_000_000, fixedDay: false, localMs: 500);
        Assert.True(clock.HasTime);
        Assert.Equal(1_000_000u, clock.Now(500));
        Assert.Equal(1_002_500u, clock.Now(3_000));
    }

    [Fact]
    public void ItWrapsAtMidnightWithoutAJumpBack()
    {
        var clock = new DayClock();
        clock.Sample(Day - 100, fixedDay: false, localMs: 0);
        Assert.Equal(Day - 100, clock.Now(0));
        // The next sample, 200 ms later, says 100: that is 200 ms on, not a four hour step back.
        clock.Sample(100, fixedDay: false, localMs: 200);
        Assert.Equal(100u, clock.Now(200));
        Assert.Equal(1_100u, clock.Now(1_200));
    }

    [Fact]
    public void LocalTimeAloneWrapsAtMidnight()
    {
        var clock = new DayClock();
        clock.Sample(Day - 100, fixedDay: false, localMs: 0);
        Assert.Equal(900u, clock.Now(1_000));
    }

    [Fact]
    public void ASmallCorrectionIsSlewedAtMostTenPercentFaster()
    {
        var clock = new DayClock();
        clock.Sample(1_000_000, fixedDay: false, localMs: 0);

        // The second server is 300 ms ahead.
        clock.Sample(1_001_300, fixedDay: false, localMs: 1_000);
        Assert.Equal(1_001_000u, clock.Now(1_000));

        // One second later: 1 000 ms of time plus at most 100 ms of the 300 ms.
        Assert.Equal(1_002_100u, clock.Now(2_000));
        Assert.Equal(1_003_200u, clock.Now(3_000));
        // Three seconds in, the 300 ms is used up, and it runs at the normal pace again.
        Assert.Equal(1_004_300u, clock.Now(4_000));
        Assert.Equal(1_005_300u, clock.Now(5_000));
    }

    [Fact]
    public void ASmallCorrectionBackwardsIsSlewedAtMostTenPercentSlower()
    {
        var clock = new DayClock();
        clock.Sample(1_000_000, fixedDay: false, localMs: 0);
        clock.Sample(1_000_700, fixedDay: false, localMs: 1_000);
        Assert.Equal(1_001_000u, clock.Now(1_000));

        // The clock is 300 ms ahead of the server, and gives it back at 100 ms a second.
        Assert.Equal(1_001_900u, clock.Now(2_000));
        Assert.Equal(1_002_800u, clock.Now(3_000));
        Assert.Equal(1_003_700u, clock.Now(4_000));
        Assert.Equal(1_004_700u, clock.Now(5_000));
    }

    [Fact]
    public void TheSlewIsSpreadOverManySmallSteps()
    {
        var clock = new DayClock();
        clock.Sample(1_000_000, fixedDay: false, localMs: 0);
        clock.Sample(1_000_300, fixedDay: false, localMs: 0);
        uint last = clock.Now(0);
        for (long t = 16; t <= 3_200; t += 16)
        {
            var now = clock.Now(t);
            Assert.InRange(now - last, 16u, 18u);
            last = now;
        }

        Assert.Equal(1_003_500u, clock.Now(3_200));
    }

    [Fact]
    public void ANewSampleReplacesTheCorrectionStillPending()
    {
        var clock = new DayClock();
        clock.Sample(1_000_000, fixedDay: false, localMs: 0);
        clock.Sample(1_000_900, fixedDay: false, localMs: 0);
        Assert.Equal(1_000_550u, clock.Now(500));
        // The server now agrees with the clock exactly: nothing is left to slew.
        clock.Sample(1_001_100, fixedDay: false, localMs: 1_000);
        Assert.Equal(1_001_100u, clock.Now(1_000));
        Assert.Equal(1_002_100u, clock.Now(2_000));
    }

    [Fact]
    public void ACorrectionJustUnderTwoSecondsIsSlewedAndTwoSecondsIsTakenAtOnce()
    {
        var slewed = new DayClock();
        slewed.Sample(1_000_000, fixedDay: false, localMs: 0);
        slewed.Sample(1_001_999, fixedDay: false, localMs: 0);
        Assert.Equal(1_000_000u, slewed.Now(0));

        var jumped = new DayClock();
        jumped.Sample(1_000_000, fixedDay: false, localMs: 0);
        jumped.Sample(1_002_000, fixedDay: false, localMs: 0);
        Assert.Equal(1_002_000u, jumped.Now(0));

        var back = new DayClock();
        back.Sample(1_000_000, fixedDay: false, localMs: 0);
        back.Sample(998_000, fixedDay: false, localMs: 0);
        Assert.Equal(998_000u, back.Now(0));

        var backSlewed = new DayClock();
        backSlewed.Sample(1_000_000, fixedDay: false, localMs: 0);
        backSlewed.Sample(998_001, fixedDay: false, localMs: 0);
        Assert.Equal(1_000_000u, backSlewed.Now(0));
    }

    [Fact]
    public void ACorrectionAcrossMidnightIsMeasuredTheShortWayAndSlewed()
    {
        var clock = new DayClock();
        clock.Sample(Day - 500, fixedDay: false, localMs: 0);
        // 700 ms ahead across midnight: slewed, not taken at once and not four hours the other way.
        clock.Sample(200, fixedDay: false, localMs: 0);
        Assert.Equal(Day - 500, clock.Now(0));
        // 1 000 ms of time plus 100 ms of the 700 ms: -500 + 1 100 = 600.
        Assert.Equal(600u, clock.Now(1_000));
        Assert.Equal(1_700u, clock.Now(2_000));
        // Seven seconds of slewing are done; the clock is on the server's time (200 + 7 000).
        Assert.Equal(7_200u, clock.Now(7_000));
        Assert.Equal(7_700u, clock.Now(7_500));
    }

    [Fact]
    public void AnOldServerTimeAcrossMidnightBackwardsIsSlewedSlower()
    {
        var clock = new DayClock();
        clock.Sample(200, fixedDay: false, localMs: 0);
        clock.Sample(Day - 300, fixedDay: false, localMs: 0);
        Assert.Equal(200u, clock.Now(0));
        Assert.Equal(1_100u, clock.Now(1_000));
    }

    [Fact]
    public void ABigJumpWrapsToo()
    {
        var clock = new DayClock();
        clock.Sample(Day - 1_000, fixedDay: false, localMs: 0);
        clock.Sample(Day / 2, fixedDay: false, localMs: 0);
        Assert.Equal(Day / 2, clock.Now(0));
    }

    [Fact]
    public void APinnedClockNeverAdvancesLocally()
    {
        var clock = new DayClock();
        clock.Sample(10_800_000, fixedDay: true, localMs: 0);
        Assert.Equal(10_800_000u, clock.Now(0));
        Assert.Equal(10_800_000u, clock.Now(60_000));
        Assert.Equal(10_800_000u, clock.Now(14_400_000));
    }

    [Fact]
    public void APinnedClockTakesEachSampleAtOnceEvenASmallStep()
    {
        var clock = new DayClock();
        clock.Sample(10_800_000, fixedDay: true, localMs: 0);
        clock.Sample(10_800_300, fixedDay: true, localMs: 10);
        Assert.Equal(10_800_300u, clock.Now(10));
        Assert.Equal(10_800_300u, clock.Now(5_000));
    }

    [Fact]
    public void ARunningClockPinnedAtOnceTakesTheTimeAndAPinnedOneThatRunsAgainKeepsGoing()
    {
        var clock = new DayClock();
        clock.Sample(1_000, fixedDay: false, localMs: 0);
        Assert.Equal(2_000u, clock.Now(1_000));
        clock.Sample(500_000, fixedDay: true, localMs: 1_000);
        Assert.Equal(500_000u, clock.Now(9_000));
        clock.Sample(500_000, fixedDay: false, localMs: 9_000);
        Assert.Equal(501_000u, clock.Now(10_000));
    }

    [Fact]
    public void LocalTimeGoingBackwardsDoesNotMoveTheClock()
    {
        var clock = new DayClock();
        clock.Sample(1_000_000, fixedDay: false, localMs: 5_000);
        Assert.Equal(1_001_000u, clock.Now(6_000));
        Assert.Equal(1_001_000u, clock.Now(4_000));
        Assert.Equal(1_002_000u, clock.Now(7_000));
    }

    [Fact]
    public void ASampleAtAnEarlierLocalTimeStillCorrectsFromTheClocksOwnTime()
    {
        var clock = new DayClock();
        clock.Sample(1_000_000, fixedDay: false, localMs: 5_000);
        clock.Sample(1_000_000, fixedDay: false, localMs: 4_000);
        Assert.Equal(1_000_000u, clock.Now(5_000));
    }

    [Fact]
    public void ASampleAtDayLengthOrMoreIsReducedIntoTheDay()
    {
        var clock = new DayClock();
        clock.Sample(Day + 5, fixedDay: false, localMs: 0);
        Assert.Equal(5u, clock.Now(0));
    }

    [Theory]
    [InlineData("05:59", true)]
    [InlineData("06:00", false)]
    [InlineData("17:59", false)]
    [InlineData("18:00", true)]
    [InlineData("00:00", true)]
    [InlineData("12:00", false)]
    public void NightIsBeforeSunriseAndFromSunset(string face, bool night) =>
        Assert.Equal(night, DayClock.IsNight(DayClock.Parse(face)));

    [Fact]
    public void TheMillisecondAroundSunriseAndSunsetFlipsNight()
    {
        Assert.True(DayClock.IsNight(DayClock.SunriseMs - 1));
        Assert.False(DayClock.IsNight(DayClock.SunriseMs));
        Assert.False(DayClock.IsNight(DayClock.SunsetMs - 1));
        Assert.True(DayClock.IsNight(DayClock.SunsetMs));
    }
}
