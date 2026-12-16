namespace Gametest.Rules.Tests;

public class FrameRateTests
{
    [Fact]
    public void NothingBeforeTheFirstFrame()
    {
        var rate = new FrameRate();
        Assert.Equal(0, rate.AverageFps);
        Assert.Equal(0, rate.WorstFrameMs);
        Assert.Equal(0, rate.Frames);
    }

    [Fact]
    public void SixtyFramesOfOneSixtiethAreSixtyFps()
    {
        var rate = new FrameRate();
        for (var i = 0; i < 60; i++)
        {
            rate.Add(1.0 / 60.0);
        }

        Assert.Equal(60.0, rate.AverageFps, 0.001);
    }

    [Fact]
    public void TheWorstFrameIsTheLongest()
    {
        var rate = new FrameRate();
        rate.Add(0.010);
        rate.Add(0.050);
        rate.Add(0.010);
        Assert.Equal(50.0, rate.WorstFrameMs, 0.001);
    }

    [Fact]
    public void OldFramesLeaveTheWindow()
    {
        var rate = new FrameRate(1.0);
        for (var i = 0; i < 100; i++)
        {
            rate.Add(0.02);
        }

        for (var i = 0; i < 10; i++)
        {
            rate.Add(0.1);
        }

        Assert.Equal(10.0, rate.AverageFps, 0.001);
        Assert.Equal(100.0, rate.WorstFrameMs, 0.001);
        Assert.Equal(10, rate.Frames);
    }

    [Fact]
    public void BadFrameTimesAreIgnored()
    {
        var rate = new FrameRate();
        rate.Add(0);
        rate.Add(-1);
        rate.Add(double.NaN);
        rate.Add(double.PositiveInfinity);
        Assert.Equal(0, rate.Frames);
        Assert.Equal(0, rate.AverageFps);
        Assert.Equal(0, rate.WorstFrameMs);
    }

    [Fact]
    public void AHitchShowsAsTheWorstFrame()
    {
        var rate = new FrameRate(5.0);
        for (var i = 0; i < 59; i++)
        {
            rate.Add(1.0 / 60.0);
        }

        rate.Add(2.0);
        Assert.Equal(2000.0, rate.WorstFrameMs, 0.001);
        Assert.True(double.IsFinite(rate.AverageFps));
        Assert.True(rate.AverageFps > 0);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void ABadWindowIsRefused(double seconds) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new FrameRate(seconds));
}
