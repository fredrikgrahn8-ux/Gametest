using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How deep a stock is said to be in what somebody has on.</summary>
public class StockDepthTests
{
    [Theory]
    [InlineData(-0.03f, 0.03f)]
    [InlineData(-0.001f, 0.001f)]
    [InlineData(0.001f, 0)]
    [InlineData(-0.2f, 0)]
    public void UnderAPlateItIsAsDeepAsTheWayStraightOut(float z, float metres) =>
        Assert.Equal(metres, new StockDepth(Plate(0, 1), Vector3.UnitZ).Of(new Vector3(0.013f, 0.007f, z)), 4);

    [Fact]
    public void WithClothOverClothItIsOutsideOnlyWhenItIsOutsideBoth() =>
        Assert.Equal(0.05f, new StockDepth([.. Plate(0, 1), .. Plate(0.03f, 1)], Vector3.UnitZ).Of(new Vector3(0.013f, 0.007f, -0.02f)), 4);

    [Fact]
    public void NearAnEdgeTheShortestWayIsPastIt()
    {
        // The plate ends at x = 0.5: from under its edge a way that leans outward meets nothing.
        var depth = new StockDepth(Plate(0, 1), Vector3.UnitZ);

        Assert.Equal(0, depth.Of(new Vector3(0.49f, 0.007f, -0.03f)));
        Assert.True(depth.Of(new Vector3(0.40f, 0.007f, -0.03f)) > 0);
    }

    [Fact]
    public void WhatIsTurnedInwardIsNoWayOut() => Assert.Equal(0, new StockDepth(Plate(0, 1), Vector3.UnitZ, -1).Of(new Vector3(0.013f, 0.007f, -0.03f)));

    /// <summary>A square plate that faces z, at this height.</summary>
    private static Vector3[] Plate(float z, float wide)
    {
        var (a, b, c, d) = (new Vector3(-wide / 2, -wide / 2, z), new Vector3(wide / 2, -wide / 2, z), new Vector3(wide / 2, wide / 2, z), new Vector3(-wide / 2, wide / 2, z));
        return [a, b, c, a, c, d];
    }
}
