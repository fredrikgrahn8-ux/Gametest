using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How deep a stock is said to be in what is stiff on somebody.</summary>
public class PlateDepthTests
{
    private static readonly Vector3 Aslant = Vector3.Normalize(new Vector3(0, 1, 1));

    [Theory]
    [InlineData(-0.03f, 0.03f)]
    [InlineData(-0.005f, 0.005f)]
    [InlineData(0.001f, 0)]
    public void BehindAPlateItIsAsDeepAsItIsFarFromItsOuterSide(float z, float metres) =>
        Assert.Equal(metres, new PlateDepth(Plate(), [Vector3.UnitZ, Aslant]).Of(new Vector3(0.013f, 0.007f, z)), 4);

    [Fact]
    public void WhatIsSeenFromOneSideIsNotBehindIt()
    {
        // The plate ends at y = 0.5: from in front the point is hidden, and from above it is not.
        var point = new Vector3(0.013f, 0.49f, -0.03f);

        Assert.True(new PlateDepth(Plate(), [Vector3.UnitZ]).Of(point) > 0);
        Assert.Equal(0, new PlateDepth(Plate(), [Vector3.UnitZ, Aslant]).Of(point));
    }

    [Fact]
    public void NearAnEdgeItIsNoDeeperThanItIsFarFromTheEdge() =>
        Assert.Equal(0.05f, new PlateDepth(Plate(), [Vector3.UnitZ]).Of(new Vector3(0.46f, 0.007f, -0.05f)), 4);

    [Fact]
    public void ThePlatesInnerSideHidesNothing() => Assert.Equal(0, new PlateDepth(Plate(), [Vector3.UnitZ], turned: -1).Of(new Vector3(0.013f, 0.007f, -0.03f)));

    [Fact]
    public void InAPlateThatStandsFreeTheWayOutMayBeAtItsBack()
    {
        // As thick as the ways to its two sides are 30 and 10 mm.
        Vector3[] thick = [.. Plate(), .. Plate().Reverse().Select(p => p - (0.04f * Vector3.UnitZ))];
        var point = new Vector3(0.013f, 0.007f, -0.03f);

        Assert.Equal(0.03f, new PlateDepth(thick, [Vector3.UnitZ]).Of(point), 4);
        Assert.Equal(0.01f, new PlateDepth(thick, [Vector3.UnitZ], free: true).Of(point), 4);
    }

    /// <summary>A square plate, a metre wide, that faces z.</summary>
    private static Vector3[] Plate()
    {
        var (a, b, c, d) = (new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0));
        return [a, b, c, a, c, d];
    }
}
