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

    [Fact]
    public void PastWhatIsBetweenItComesInInATenthOfASecondHoweverNearThatIs()
    {
        var reach = new CameraReach();
        reach.Of(4.1, 5, Everywhere, 0.005);

        Assert.Equal(3.9, reach.Of(4.1, 0.1, Everywhere, 0.005), 9);
        for (var i = 0; i < 18; i++)
        {
            reach.Of(4.1, 0.1, Everywhere, 0.005);
        }

        Assert.Equal(0.1, reach.Of(4.1, 0.1, Everywhere, 0.005), 9);
    }

    [Fact]
    public void WithFewPicturesItGoesNoFartherInOne()
    {
        var reach = new CameraReach();
        reach.Of(5, 5, Everywhere, 0.04);

        Assert.Equal(4.7, reach.Of(5, 2, Everywhere, 0.04), 9);
    }

    [Fact]
    public void WhereItWouldStandInSomethingItComesInAtOnce()
    {
        var reach = new CameraReach();
        reach.Of(5, 5, Everywhere, 0.02);

        Assert.Equal(4.7, reach.Of(5, 2, m => m > 4.5, 0.02), 9);
        Assert.Equal(2, reach.Of(5, 2, m => m > 4.5, 0.02), 9);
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
