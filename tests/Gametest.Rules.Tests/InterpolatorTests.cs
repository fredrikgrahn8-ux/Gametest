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

    // One who wakes in the outpost, seen by somebody who sees both places, stands there and has not slid over the land.
    [Fact]
    public void AJumpIsANewPlaceAndNotAWalk()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, 0));
        interpolator.Add(100, new State(10, 0, 0));
        interpolator.Add(200, new State(6_000, 0, 0));

        for (var now = 200; now < 1_000; now += 16)
        {
            Assert.Equal(6_000, interpolator.Sample(now)!.Value.XCm);
        }

        interpolator.Add(300, new State(6_100, 0, 0));
        Assert.InRange(interpolator.Sample(1_000)!.Value.XCm, 6_000, 6_100);
    }

    // The same for a place nearer than that, when somebody says so.
    [Fact]
    public void AStartAnewShowsNothingOfTheWayBetween()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, 0));
        interpolator.Add(100, new State(0, 0, 0));
        Assert.Equal(0, interpolator.Sample(190)!.Value.XCm);

        interpolator.StartAnew();
        interpolator.Add(200, new State(3_000, 0, 9_000));
        for (var now = 200; now < 1_000; now += 16)
        {
            Assert.Equal(new State(3_000, 0, 9_000), interpolator.Sample(now));
        }

        // From there on a way is a way.
        interpolator.Add(1_000, new State(3_000, 0, 9_000));
        interpolator.Add(1_100, new State(3_080, 0, 9_000));
        Assert.InRange(Enumerable.Range(1_100, 250).Select(now => interpolator.Sample(now)!.Value.XCm).First(x => x > 3_000), 3_001, 3_010);
    }

    // Who runs and is sent seldom has come some way between two states, and is still walked there.
    [Fact]
    public void ALongWayOfARunnerIsStillAWay()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, 0));
        interpolator.Add(1_000, new State(0, 4_000, 0));
        Assert.InRange(interpolator.Sample(1_100)!.Value.ZCm, 1, 3_999);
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
        // States 10 ms apart want a 60 ms delay on top of a minimum of zero.
        var interpolator = new Interpolator(0);
        for (var t = 0; t <= 100; t += 10)
        {
            interpolator.Add(t, new State(t, 0, 0));
        }

        Assert.Equal(20, interpolator.Sample(80)!.Value.XCm);
        Assert.Equal(60, interpolator.DelayMs, 3);
    }

    // A straight walk of 1 cm per ms, so the shown x is the shown time. Returns the shown x at every frame.
    private static List<double> Walk(Interpolator interpolator, Func<long, long> gapAfter, long endMs, long startMs = 0)
    {
        var shown = new List<double>();
        var nextSend = startMs;
        for (var now = startMs; now <= endMs; now += 16)
        {
            while (nextSend <= now)
            {
                interpolator.Add(nextSend, new State((int)nextSend, 0, 0));
                nextSend += gapAfter(nextSend);
            }

            shown.Add(interpolator.Sample(now)!.Value.XCm);
        }

        return shown;
    }

    [Fact]
    public void ANearOtherStaysAHundredAndFiftyBehind()
    {
        var interpolator = new Interpolator();
        Walk(interpolator, _ => 100, 5000);
        Assert.Equal(150, interpolator.DelayMs, 1);
    }

    [Fact]
    public void ATwoHundredMillisecondOtherIsShownTwoHundredFiftyBehind()
    {
        var interpolator = new Interpolator();
        Walk(interpolator, _ => 200, 5000);
        Assert.Equal(250, interpolator.DelayMs, 1);
    }

    [Fact]
    public void AnOtherSentOnceASecondIsShownAboutASecondBehind()
    {
        var interpolator = new Interpolator();
        Walk(interpolator, _ => 1000, 8000);
        Assert.Equal(1050, interpolator.DelayMs, 1);
    }

    [Fact]
    public void AFarOtherMovesEveryFrameBetweenSamples()
    {
        var interpolator = new Interpolator();
        var shown = Walk(interpolator, _ => 1000, 8000);
        Assert.NotEqual(shown[^1], shown[^7]);
        Assert.NotEqual(shown[^2], shown[^3]);
        Assert.NotEqual(
            interpolator.Sample(8100)!.Value.XCm,
            interpolator.Sample(8200)!.Value.XCm);
    }

    [Fact]
    public void TheShownTimeNeverGoesBackWhenAnOtherMovesAway()
    {
        var interpolator = new Interpolator();
        var shown = Walk(interpolator, at => at < 3000 ? 100 : 1000, 12_000);
        for (var k = 1; k < shown.Count; k++)
        {
            Assert.True(shown[k] >= shown[k - 1], $"went back at frame {k}");
        }

        Assert.Equal(1050, interpolator.DelayMs, 1);
    }

    [Fact]
    public void TheDelayShrinksWhenAnOtherComesClose()
    {
        var interpolator = new Interpolator();
        var shown = Walk(interpolator, at => at < 5000 ? 1000 : 100, 5000);
        Assert.Equal(1050, interpolator.DelayMs, 1);
        var more = Walk(interpolator, _ => 100, 6200, 5016);
        Assert.Equal(150, interpolator.DelayMs, 1);
        Assert.True(more[0] >= shown[^1]);
    }

    [Fact]
    public void OneLostSampleDoesNotDoubleTheDelay()
    {
        var interpolator = new Interpolator();
        interpolator.Add(0, new State(0, 0, 0));
        interpolator.Add(1000, new State(1, 0, 0));
        interpolator.Add(2000, new State(2, 0, 0));
        interpolator.Add(4000, new State(3, 0, 0));
        interpolator.Add(5000, new State(4, 0, 0));
        Assert.Equal(1050, interpolator.TargetDelayMs, 3);
    }

    [Fact]
    public void TargetDelayMsAllocatesNothing()
    {
        var interpolator = new Interpolator();
        for (var t = 0; t <= 5000; t += 1000)
        {
            interpolator.Add(t, new State(t, 0, 0));
        }

        for (var k = 0; k < 100; k++)
        {
            interpolator.Sample(6000 + k);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var k = 0; k < 1000; k++)
        {
            _ = interpolator.TargetDelayMs;
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
