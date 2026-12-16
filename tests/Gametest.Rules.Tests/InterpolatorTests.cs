using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class InterpolatorTests
{
    [Fact]
    public void NothingBeforeTheFirstState() =>
        Assert.Null(new Interpolator().Sample(1000));

    [Fact]
    public void HalfwayIsHalfway()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, 0));
        interpolator.Add(100, new State(100, 0, 0));
        Assert.Equal(50, interpolator.Sample(200)!.Value.XCm);
    }

    [Fact]
    public void PastTheNewestHoldsTheNewest()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, 0));
        interpolator.Add(100, new State(100, 20, 500));
        Assert.Equal(new State(100, 20, 500), interpolator.Sample(10_000));
    }

    [Fact]
    public void BeforeTheOldestHoldsTheOldest()
    {
        var interpolator = new Interpolator();
        interpolator.Add(1000, new State(7, 8, 9));
        Assert.Equal(new State(7, 8, 9), interpolator.Sample(1000));
    }

    [Fact]
    public void HeadingTakesTheShortWay()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, 17900));
        interpolator.Add(100, new State(0, 0, -17900));
        Assert.Equal(18000, interpolator.Sample(200)!.Value.HeadingCentiDegrees);
    }

    [Fact]
    public void HeadingTakesTheShortWayTheOtherDirectionToo()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, -17900));
        interpolator.Add(100, new State(0, 0, 17900));
        Assert.Equal(18000, interpolator.Sample(200)!.Value.HeadingCentiDegrees);
    }

    [Fact]
    public void ADelayOfZeroSamplesNow()
    {
        var interpolator = new Interpolator(0);
        interpolator.Add(0, new State(0, 0, 0));
        interpolator.Add(100, new State(100, 0, 0));
        Assert.Equal(25, interpolator.Sample(25)!.Value.XCm);
    }
}
