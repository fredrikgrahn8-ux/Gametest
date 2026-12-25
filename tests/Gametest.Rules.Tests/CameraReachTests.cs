using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class CameraReachTests
{
    private static readonly Func<double, bool> Everywhere = _ => true;

    [Fact]
    public void WithRoomForAllOfItItIsWhereItIsWanted()
    {
        var reach = new CameraReach();

        Assert.Equal(4.5, reach.Of(4.5, 4.5, Everywhere, 0.02), 9);
        Assert.Equal(12, reach.Of(12, 20, Everywhere, 0.02), 9);
        Assert.Equal(2, reach.Of(2, 4.5, Everywhere, 0.02), 9);
    }

    [Theory]
    [InlineData(25, 4.5)]
    [InlineData(60, 4.5)]
    [InlineData(144, 4.5)]
    [InlineData(25, 12)]
    [InlineData(60, 12)]
    [InlineData(144, 12)]
    public void PastWhatIsBetweenItComesInWithinATenthOfASecondInEvenSteps(int pictures, double metres)
    {
        var reach = new CameraReach();
        var last = reach.Of(metres, metres, Everywhere, 1.0 / pictures);
        var most = Math.Max(0.3, (metres - 0.2) * 10 / pictures) + 1e-9;
        var shown = 0;
        while (reach.Of(metres, 0.2, Everywhere, 1.0 / pictures) is var now && now > 0.2)
        {
            Assert.InRange(last - now, 1e-3, most);
            (last, shown) = (now, shown + 1);
        }

        Assert.InRange(last - 0.2, 0, most);
        Assert.InRange(shown / (double)pictures, 0.05, 0.1);
    }

    [Fact]
    public void AShortWayInItGoesAtOnceAndEveryNewThingHasItsOwnTenthOfASecond()
    {
        var reach = new CameraReach();
        reach.Of(5, 5, Everywhere, 0.04);

        Assert.Equal(4.8, reach.Of(5, 4.8, Everywhere, 0.04), 9);
        Assert.Equal(3.68, reach.Of(5, 2, Everywhere, 0.04), 9);
        Assert.Equal(2.56, reach.Of(5, 2, Everywhere, 0.04), 9);
        Assert.Equal(2, reach.Of(5, 2, Everywhere, 0.04), 9);
        Assert.Equal(1.4, reach.Of(5, 1, Everywhere, 0.06), 9);
    }

    [Fact]
    public void WhereItWouldStandInSomethingItComesInAtOnce()
    {
        var reach = new CameraReach();
        reach.Of(5, 5, Everywhere, 0.02);

        Assert.Equal(4.4, reach.Of(5, 2, m => m > 4, 0.02), 9);
        Assert.Equal(2, reach.Of(5, 2, m => m > 4, 0.02), 9);
    }

    [Fact]
    public void ItGoesOutAgainGentlyAndArrives()
    {
        var reach = new CameraReach();
        reach.Of(5, 2.25, Everywhere, 0.02);

        Assert.Equal(2.33, reach.Of(5, 5, Everywhere, 0.02), 9);
        Assert.Equal(3.33, reach.Of(5, 5, Everywhere, 0.25), 9);
        Assert.Equal(5, reach.Of(5, 5, Everywhere, 1), 9);
        // Then the wheel moves it as before.
        Assert.Equal(9, reach.Of(9, 9, Everywhere, 0.02), 9);
        Assert.Equal(3, reach.Of(3, 9, Everywhere, 0.02), 9);
    }

    [Fact]
    public void WhatIsStillInTheWayStopsItOnItsWayOut()
    {
        var reach = new CameraReach();
        reach.Of(5, 0.75, Everywhere, 0.02);

        Assert.Equal(3.75, reach.Of(5, 3.75, Everywhere, 10), 9);
        Assert.Equal(3.75, reach.Of(5, 3.75, Everywhere, 0.02), 9);
    }

    [Fact]
    public void OnItsWayOutItStandsInNothingThatItPasses()
    {
        var reach = new CameraReach();
        reach.Of(5, 1, Everywhere, 0.02);

        Assert.Equal(1.53, reach.Of(5, 5, m => m is < 1.05 or > 1.5, 0.02), 9);
    }
}
