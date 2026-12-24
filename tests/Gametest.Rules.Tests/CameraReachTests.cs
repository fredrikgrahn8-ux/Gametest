using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class CameraReachTests
{
    [Fact]
    public void WithNothingInTheWayItIsWhereItIsWanted()
    {
        var reach = new CameraReach();

        Assert.Equal(4.5, reach.Of(4.5, 1, 0.02), 9);
        Assert.Equal(12, reach.Of(12, 1, 0.02), 9);
        Assert.Equal(2, reach.Of(2, 1, 0.02), 9);
    }

    [Fact]
    public void ItComesInAtOnceAndKeepsOffTheWall()
    {
        var reach = new CameraReach();
        reach.Of(5, 1, 0.02);

        Assert.Equal(2.25, reach.Of(5, 0.5, 0.02), 9);
        Assert.Equal(CameraReach.NearestMetres, reach.Of(5, 0.05, 0.02), 9);
    }

    [Fact]
    public void ItGoesOutAgainGentlyAndArrives()
    {
        var reach = new CameraReach();
        reach.Of(5, 0.5, 0.02);

        Assert.Equal(2.33, reach.Of(5, 1, 0.02), 9);
        Assert.Equal(3.33, reach.Of(5, 1, 0.25), 9);
        Assert.Equal(5, reach.Of(5, 1, 1), 9);
        // Then the wheel moves it as before.
        Assert.Equal(9, reach.Of(9, 1, 0.02), 9);
    }

    [Fact]
    public void WhatIsStillInTheWayStopsItOnItsWayOut()
    {
        var reach = new CameraReach();
        reach.Of(5, 0.2, 0.02);

        Assert.Equal(3.75, reach.Of(5, 0.8, 10), 9);
        Assert.Equal(3.75, reach.Of(5, 0.8, 0.02), 9);
    }
}
