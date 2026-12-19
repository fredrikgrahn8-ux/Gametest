namespace Gametest.Logic.Tests;

public class TraceFieldTests
{
    private static void Run(TraceField field, int turns, Weather weather = Weather.Clear)
    {
        for (var i = 0; i < turns; i++)
        {
            field.Advance(weather);
        }
    }

    [Theory]
    [InlineData(Weather.Clear, 1)]
    [InlineData(Weather.Fog, 1)]
    [InlineData(Weather.Rain, 5)]
    public void WearPerTurnForEachWeather(Weather weather, int expected) =>
        Assert.Equal(expected, TraceField.WearPerTurn(weather));

    [Fact]
    public void TheFiguresAreTheFirstOnes()
    {
        Assert.Equal(1000, TraceField.SquareCm);
        Assert.Equal(4, TraceField.CeilingPerSquare);
        Assert.Equal(9000, TraceField.LifeWear);
        Assert.Equal(3000, TraceField.ReadRangeCm);
        Assert.Equal(48, TraceField.MaxSent);
        Assert.Equal(5, TraceField.LayEveryTurns);
    }

    [Fact]
    public void AdvanceRunsTheClockByTheWeather()
    {
        var field = new TraceField();
        Assert.Equal(0, field.Wear);
        field.Advance(Weather.Clear);
        field.Advance(Weather.Rain);
        field.Advance(Weather.Fog);
        Assert.Equal(7, field.Wear);
    }

    [Fact]
    public void ALaidTraceIsFullyFreshAndKeepsItsFigures()
    {
        var field = new TraceField();
        Run(field, 7);
        field.Lay(120, -340, -9000, 200, 30);
        var near = field.Near(120, -340, 100, 10);
        var (trace, fresh) = Assert.Single(near);
        Assert.Equal(new Trace(120, -340, -9000, 200, 30, 7), trace);
        Assert.Equal(100, fresh);
        Assert.Equal(1, field.Count);
    }

    [Fact]
    public void ALastFreshTraceIsOnePercent()
    {
        var field = new TraceField();
        field.Lay(0, 0, 0, 1, 1);
        Run(field, TraceField.LifeWear - 1);
        var (_, fresh) = Assert.Single(field.Near(0, 0, 10, 10));
        Assert.Equal(1, fresh);
    }

    [Fact]
    public void ATraceAgedTheWholeLifeIsGoneAndDropped()
    {
        var field = new TraceField();
        field.Lay(0, 0, 0, 1, 1);
        Run(field, TraceField.LifeWear);
        Assert.Empty(field.Near(0, 0, 10, 10));
        Assert.Equal(0, field.Count);
    }

    [Fact]
    public void TenMinutesOfClearTurnsLeaveThirtyThreePercent()
    {
        var field = new TraceField();
        field.Lay(0, 0, 0, 1, 1);
        Run(field, 6000);
        Assert.Equal(33, Assert.Single(field.Near(0, 0, 10, 10)).FreshPercent);
    }

    [Fact]
    public void FogWearsAsClearDoes()
    {
        var field = new TraceField();
        field.Lay(0, 0, 0, 1, 1);
        Run(field, 6000, Weather.Fog);
        Assert.Equal(33, Assert.Single(field.Near(0, 0, 10, 10)).FreshPercent);
    }

    [Fact]
    public void InRainATraceIsGoneAfterEighteenHundredTurns()
    {
        var field = new TraceField();
        field.Lay(0, 0, 0, 1, 1);
        Run(field, 1799, Weather.Rain);
        Assert.Equal(1, Assert.Single(field.Near(0, 0, 10, 10)).FreshPercent);
        field.Advance(Weather.Rain);
        Assert.Empty(field.Near(0, 0, 10, 10));
    }

    [Fact]
    public void AFifthTraceInASquareDropsTheOldest()
    {
        var field = new TraceField();
        for (var i = 0; i < 5; i++)
        {
            field.Lay(100 + i, 100, 0, (byte)i, 0);
            field.Advance(Weather.Clear);
        }

        Assert.Equal(4, field.Count);
        var heats = field.Near(100, 100, 500, 10).Select(n => (int)n.Trace.Heat).Order().ToArray();
        Assert.Equal([1, 2, 3, 4], heats);
    }

    [Fact]
    public void ANeighbouringSquareKeepsItsOwnCeiling()
    {
        var field = new TraceField();
        for (var i = 0; i < 4; i++)
        {
            field.Lay(100, 100, 0, 0, 0);
        }

        field.Lay(1100, 100, 0, 9, 0);
        Assert.Equal(5, field.Count);
        Assert.Equal(5, field.Near(500, 100, 2000, 10).Count);
    }

    [Fact]
    public void AFreshLayDropsFadedTracesBeforeCountingTheCeiling()
    {
        var field = new TraceField();
        for (var i = 0; i < 4; i++)
        {
            field.Lay(100, 100, 0, 1, 0);
        }

        Run(field, TraceField.LifeWear - 1);
        field.Lay(100, 100, 0, 2, 0);
        Run(field, 1);

        // The three old ones left have just faded and are dropped: the survivor and the newest remain.
        field.Lay(100, 100, 0, 3, 0);
        Assert.Equal(2, field.Count);
    }

    [Fact]
    public void ALaySoonAfterKeepsAllFourWhenTheOldestIsStillFresh()
    {
        var field = new TraceField();
        for (var i = 0; i < 3; i++)
        {
            field.Lay(100, 100, 0, (byte)i, 0);
        }

        field.Lay(100, 100, 0, 3, 0);
        Assert.Equal(4, field.Count);
    }

    [Fact]
    public void ASquareOfFadedTracesIsEmptiedWhenRead()
    {
        var field = new TraceField();
        field.Lay(100, 100, 0, 1, 0);
        field.Lay(5100, 100, 0, 1, 0);
        Run(field, TraceField.LifeWear);
        Assert.Equal(2, field.Count);
        Assert.Empty(field.Near(100, 100, 100, 10));
        Assert.Equal(1, field.Count);
    }

    [Fact]
    public void AReadDoesNotTouchSquaresOutOfRange()
    {
        var field = new TraceField();
        field.Lay(9100, 100, 0, 1, 0);
        Run(field, TraceField.LifeWear);
        Assert.Empty(field.Near(100, 100, 3000, 10));
        Assert.Equal(1, field.Count);
    }

    [Theory]
    [InlineData(3000, 0, true)]
    [InlineData(-3000, 0, true)]
    [InlineData(0, 3000, true)]
    [InlineData(0, -3000, true)]
    [InlineData(3001, 0, false)]
    [InlineData(0, -3001, false)]
    [InlineData(2500, 2500, false)]
    [InlineData(2121, 2121, true)]
    [InlineData(2122, 2122, false)]
    public void TheReadRangeIsInclusiveAndRound(int x, int z, bool expected)
    {
        var field = new TraceField();
        field.Lay(x, z, 0, 1, 0);
        Assert.Equal(expected ? 1 : 0, field.Near(0, 0, 3000, 10).Count);
    }

    [Fact]
    public void TheRangeIsMeasuredFromTheReaderNotFromTheOrigin()
    {
        var field = new TraceField();
        field.Lay(-110000 + 3000, 500, 0, 1, 0);
        Assert.Single(field.Near(-110000, 500, 3000, 10));
        Assert.Empty(field.Near(-110000, 500, 2999, 10));
    }

    [Fact]
    public void RangeSquaredDoesNotOverflow()
    {
        var field = new TraceField();
        field.Lay(100000, 100000, 0, 1, 0);
        Assert.Single(field.Near(0, 0, 150000, 10));
        Assert.Empty(field.Near(0, 0, 100000, 10));
    }

    [Fact]
    public void MoreThanFortyEightNearGiveTheFreshest()
    {
        var field = new TraceField();
        for (var i = 0; i < 60; i++)
        {
            field.Lay((i % 6) * 1000, (i / 6) * 1000, 0, (byte)i, 0);
            field.Advance(Weather.Clear);
        }

        var near = field.Near(2500, 4500, TraceField.ReadRangeCm * 3, TraceField.MaxSent);
        Assert.Equal(48, near.Count);
        Assert.Equal(Enumerable.Range(12, 48).Reverse().Select(i => (byte)i), near.Select(n => n.Trace.Heat));
    }

    [Fact]
    public void FreshestFirstAcrossSquares()
    {
        var field = new TraceField();
        field.Lay(5000, 0, 0, 1, 0);
        field.Advance(Weather.Clear);
        field.Lay(0, 0, 0, 2, 0);
        field.Advance(Weather.Clear);
        field.Lay(2500, 0, 0, 3, 0);
        Assert.Equal([3, 2, 1], field.Near(0, 0, 6000, 10).Select(n => (int)n.Trace.Heat));
    }

    [Fact]
    public void SameFreshnessNearestFirst()
    {
        var field = new TraceField();
        field.Lay(2000, 0, 0, 1, 0);
        field.Lay(500, 0, 0, 2, 0);
        field.Lay(0, 1000, 0, 3, 0);
        Assert.Equal([2, 3, 1], field.Near(0, 0, 3000, 10).Select(n => (int)n.Trace.Heat));
    }

    [Fact]
    public void SameFreshnessAndDistanceLowerXThenLowerZ()
    {
        var field = new TraceField();
        field.Lay(100, 0, 0, 1, 0);
        field.Lay(-100, 0, 0, 2, 0);
        field.Lay(0, 100, 0, 3, 0);
        field.Lay(0, -100, 0, 4, 0);
        Assert.Equal([2, 4, 3, 1], field.Near(0, 0, 3000, 10).Select(n => (int)n.Trace.Heat));
    }

    [Fact]
    public void MaxLimitsAndZeroGivesNone()
    {
        var field = new TraceField();
        field.Lay(0, 0, 0, 1, 0);
        field.Lay(10, 0, 0, 2, 0);
        Assert.Single(field.Near(0, 0, 100, 1));
        Assert.Empty(field.Near(0, 0, 100, 0));
    }

    [Fact]
    public void SquareEdgesAreSeparateSquares()
    {
        var field = new TraceField();
        for (var i = 0; i < 4; i++)
        {
            field.Lay(999, 0, 0, 1, 0);
        }

        field.Lay(1000, 0, 0, 2, 0);
        Assert.Equal(5, field.Count);
    }

    [Fact]
    public void NegativeCoordinatesFloorSoMinusOneAndZeroDiffer()
    {
        var field = new TraceField();
        for (var i = 0; i < 4; i++)
        {
            field.Lay(-1, 0, 0, 1, 0);
        }

        field.Lay(0, 0, 0, 2, 0);
        Assert.Equal(5, field.Count);
        for (var i = 0; i < 4; i++)
        {
            field.Lay(0, -1, 0, 1, 0);
        }

        field.Lay(0, 0, 0, 3, 0);
        Assert.Equal(10, field.Count);
    }

    [Fact]
    public void MinusOneThousandAndMinusOneShareASquare()
    {
        var field = new TraceField();
        for (var i = 0; i < 4; i++)
        {
            field.Lay(-1000, -1000, 0, 1, 0);
        }

        field.Lay(-1, -1, 0, 2, 0);
        Assert.Equal(4, field.Count);
        field.Lay(-1001, -1000, 0, 3, 0);
        Assert.Equal(5, field.Count);
    }

    [Fact]
    public void ARangeAcrossNegativeSquaresFindsEverything()
    {
        var field = new TraceField();
        field.Lay(-2500, -2500, 0, 1, 0);
        field.Lay(-1, -1, 0, 2, 0);
        Assert.Equal(2, field.Near(-1500, -1500, 2200, 10).Count);
    }
}
