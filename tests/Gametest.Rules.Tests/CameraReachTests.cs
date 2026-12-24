using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class CameraReachTests
{
    [Fact]
    public void WithRoomForAllOfItItIsWhereItIsWanted()
    {
        var reach = new CameraReach();

        Assert.Equal(4.5, reach.Of(4.5, 4.5, 0.02), 9);
        Assert.Equal(12, reach.Of(12, 20, 0.02), 9);
        Assert.Equal(2, reach.Of(2, 4.5, 0.02), 9);
    }

    [Fact]
    public void ItComesInAtOnceHoweverNearThatIs()
    {
        var reach = new CameraReach();
        reach.Of(5, 5, 0.02);

        Assert.Equal(2.25, reach.Of(5, 2.25, 0.02), 9);
        Assert.Equal(0.1, reach.Of(5, 0.1, 0.02), 9);
    }

    [Fact]
    public void ItGoesOutAgainGentlyAndArrives()
    {
        var reach = new CameraReach();
        reach.Of(5, 2.25, 0.02);

        Assert.Equal(2.33, reach.Of(5, 5, 0.02), 9);
        Assert.Equal(3.33, reach.Of(5, 5, 0.25), 9);
        Assert.Equal(5, reach.Of(5, 5, 1), 9);
        // Then the wheel moves it as before.
        Assert.Equal(9, reach.Of(9, 9, 0.02), 9);
    }

    [Fact]
    public void WhatIsStillInTheWayStopsItOnItsWayOut()
    {
        var reach = new CameraReach();
        reach.Of(5, 0.75, 0.02);

        Assert.Equal(3.75, reach.Of(5, 3.75, 10), 9);
        Assert.Equal(3.75, reach.Of(5, 3.75, 0.02), 9);
    }
}
