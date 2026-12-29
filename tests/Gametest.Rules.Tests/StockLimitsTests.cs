using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How deep a stock may be in what is worn, and how a face that has swallowed it is found.</summary>
public class StockLimitsTests
{
    // The corners of a box's twelve triangles, counter-clockwise from outside.
    private static readonly int[] Sides = [4, 5, 7, 4, 7, 6, 1, 0, 2, 1, 2, 3, 5, 1, 3, 5, 3, 7, 0, 4, 6, 0, 6, 2, 6, 7, 3, 6, 3, 2, 0, 1, 5, 0, 5, 4];

    [Fact]
    public void AStockThroughASleeveIsTooDeepWhateverTheCoatGives()
    {
        // Player 2 as a woman in the light suit, with the hold before 28 December 2026: 51 mm through her sleeve, and 65.7 through the coat's.
        Assert.True(0.051f > StockLimits.MostOf(StockPart.Forearm, 0.0657f));
        Assert.Equal(0.01f, StockLimits.MostOf(StockPart.Forearm, 0.0657f));
        Assert.Equal(0.01f, StockLimits.MostOf(StockPart.Forearm, 0));
    }

    [Theory]
    [InlineData(StockPart.Plate)]
    [InlineData(StockPart.PlatesCut)]
    [InlineData(StockPart.ForearmsPlate)]
    [InlineData(StockPart.HeadsPlate)]
    public void WhatIsStiffGivesFiveMillimetresWhateverTheCoatGives(StockPart part)
    {
        Assert.True(StockLimits.IsStiff(part));
        Assert.Equal(0.005f, StockLimits.MostOf(part, 0.08f));
    }

    [Theory]
    [InlineData(StockPart.Soft, 0.0243f, 0.0243f)]
    [InlineData(StockPart.Soft, 0.002f, 0.01f)]
    [InlineData(StockPart.Cheek, 0.0125f, 0.0125f)]
    [InlineData(StockPart.Cheek, 0, 0.01f)]
    [InlineData(StockPart.CheekOver, 0.08f, 0.01f)]
    public void WhereClothIsPressedTheCoatIsTheMeasureButNotBeyondTheStock(StockPart part, float coat, float most)
    {
        Assert.False(StockLimits.IsStiff(part));
        Assert.Equal(most, StockLimits.MostOf(part, coat));
    }

    [Fact]
    public void EveryPartHasALimit() => Assert.All(Enum.GetValues<StockPart>(), part => Assert.InRange(StockLimits.MostOf(part, 0), 0.001f, 0.01f));

    [Fact]
    public void TheFarSideIsWhatLooksThatWayAndHasNothingBeyondIt()
    {
        // A cheek piece 30 mm wide over a tube 10 mm wide, both along x: of the piece its right side, and of the tube too, for nothing is beside it there.
        Vector3[] stock = [.. Box(new(0, 0, -0.015f), new(0.2f, 0.02f, 0.015f)), .. Box(new(0, -0.04f, -0.005f), new(0.2f, -0.02f, 0.005f)), .. Box(new(0, -0.04f, -0.012f), new(0.2f, -0.02f, -0.008f))];
        Vector3[] points = [new(0.1f, 0.01f, 0.015f), new(0.1f, 0.01f, -0.015f), new(0.1f, 0.02f, 0.004f), new(0.1f, -0.03f, 0.005f), new(0.1f, -0.03f, -0.008f)];

        Assert.Equal([points[0], points[3]], StockLimits.FarSide(points, stock, Vector3.UnitZ));
    }

    [Theory]
    [InlineData(-0.010f, false)]
    [InlineData(0.010f, false)]
    [InlineData(0.018f, false)]
    [InlineData(0.026f, true)]
    public void AFaceThatHasSwallowedTheStockComesOutBeyondIt(float cheek, bool isTooMuch)
    {
        // The face is to the left of a cheek piece 30 mm wide, and its right side is at z: the depth in the stock says no more than 10 mm of the last, for the piece is 20 mm high.
        Vector3[] stock = [.. Box(new(0, 0, -0.015f), new(0.2f, 0.02f, 0.015f))];
        var face = Box(new(0.05f, -0.1f, -0.15f), new(0.15f, 0.1f, cheek));
        var far = StockLimits.FarSide([new(0.1f, 0.01f, 0.015f), new(0.1f, 0.01f, -0.015f)], stock, Vector3.UnitZ);

        Assert.Equal(isTooMuch, far.Max(new PlateDepth(face, [Vector3.UnitZ]).Of) > StockLimits.MostOf(StockPart.CheekOver, 0));
        Assert.InRange(Enumerable.Range(0, face.Length).Max(i => new StockCut(stock, new int[12], goesOn: false).Of(face[i], face[i % 3 == 2 ? i - 2 : i + 1]).Metres), 0, 0.01f);
    }

    private static Vector3[] Box(Vector3 least, Vector3 most)
    {
        Vector3 At(int i) => new((i & 1) == 0 ? least.X : most.X, (i & 2) == 0 ? least.Y : most.Y, (i & 4) == 0 ? least.Z : most.Z);
        return [.. Sides.Select(At)];
    }
}
