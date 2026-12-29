using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How far a stock's edge is said to go on behind what it cuts.</summary>
public class StockCutTests
{
    [Theory]
    [InlineData(-0.03f, 0.03f)]
    [InlineData(-0.004f, 0.004f)]
    [InlineData(0.001f, 0)]
    public void ThroughAPlateItIsAsFarInAsItGoesOn(float z, float metres) =>
        Assert.Equal(metres, new StockCut(Plate(), [0, 0]).Of(new Vector3(0.013f, 0.007f, 0.05f), new Vector3(0.013f, 0.007f, z)).Metres, 4);

    [Fact]
    public void ItIsTheSameFromBothEnds()
    {
        var cut = new StockCut(Plate(), [0, 0]);
        var (a, b) = (new Vector3(0.013f, 0.007f, 0.05f), new Vector3(0.113f, 0.007f, -0.03f));

        Assert.Equal(cut.Of(a, b).Metres, cut.Of(b, a).Metres, 4);
        Assert.Equal(0.03f, cut.Of(a, b).Metres, 4);
    }

    [Fact]
    public void ThePlatesRimIsNoWayPastIt()
    {
        // What goes on behind the plate has cut it, though it is seen past the rim from the side: PlateDepth calls that free, and that is why this is asked too.
        var (from, to) = (new Vector3(0.48f, 0.007f, 0.05f), new Vector3(0.48f, 0.007f, -0.05f));

        Assert.Equal(0.05f, new StockCut(Plate(), [0, 0]).Of(from, to).Metres, 4);
        Assert.Equal(0, new PlateDepth(Plate(), [Vector3.UnitZ, Vector3.Normalize(Vector3.UnitX + Vector3.UnitZ)]).Of(to));
    }

    [Fact]
    public void WhatGoesPastTheRimCutsNothing() => Assert.Equal(0, new StockCut(Plate(), [0, 0]).Of(new Vector3(0.51f, 0.007f, 0.05f), new Vector3(0.51f, 0.007f, -0.05f)).Metres);

    [Fact]
    public void ThroughASleevesClothItIsInItThoughTheSleeveIsOpen()
    {
        // The sleeve lies along z, 100 mm wide, and is open at both ends.
        var cut = new StockCut(Sleeve(), new int[8]);

        Assert.Equal(0.02f, cut.Of(new Vector3(0.1f, 0.001f, 0), new Vector3(0.03f, 0.001f, 0)).Metres, 4);
    }

    [Fact]
    public void WhatGoesInAtASleevesOpenEndCutsNoCloth() => Assert.Equal(0, new StockCut(Sleeve(), new int[8]).Of(new Vector3(0.01f, 0.001f, 0.5f), new Vector3(0.01f, 0.001f, 0)).Metres);

    [Fact]
    public void WhatHasComeOutAtTheOtherSideIsStillBehindClothButNoLongerInAStock()
    {
        var (from, to) = (new Vector3(0.1f, 0.001f, 0), new Vector3(-0.1f, 0.001f, 0));

        Assert.Equal(0.15f, new StockCut(Sleeve(), new int[8]).Of(from, to).Metres, 3);
        Assert.InRange(new StockCut(Sleeve(), new int[8], goesOn: false).Of(from, to).Metres, 0.045f, 0.05f);
    }

    [Fact]
    public void RoundACornerItIsOutAgain()
    {
        // In at one side and out at the next, 10 mm behind the first; and no more than half of that from the nearer of the two.
        var (from, to) = (new Vector3(0.06f, 0.03f, 0), new Vector3(0.03f, 0.06f, 0));

        Assert.Equal(0.01f, new StockCut(Sleeve(), new int[8]).Of(from, to).Metres, 4);
        Assert.InRange(new StockCut(Sleeve(), new int[8], goesOn: false).Of(from, to).Metres, 0.003f, 0.0051f);
    }

    [Fact]
    public void AnotherPieceIsNoWayOutOfTheFirst()
    {
        // The second plate faces away, 10 mm behind the first. Apart, each has one of the edge's ends behind it; together they are one thick plate, and the edge is out at its back.
        Vector3[] both = [.. Plate(), .. Plate().Reverse().Select(p => p - (0.01f * Vector3.UnitZ))];
        var (from, to) = (new Vector3(0.013f, 0.007f, 0.05f), new Vector3(0.013f, 0.007f, -0.03f));

        Assert.Equal(0.06f, new StockCut(both, [0, 0, 1, 1], goesOn: false).Of(from, to).Metres, 4);
        Assert.InRange(new StockCut(both, [0, 0, 0, 0], goesOn: false).Of(from, to).Metres, 0.003f, 0.0051f);
    }

    [Fact]
    public void ItTellsWhichTriangleItCut()
    {
        var cut = new StockCut(Plate(), [0, 0]);

        Assert.Equal(0, cut.Of(new Vector3(0.2f, -0.2f, 0.05f), new Vector3(0.2f, -0.2f, -0.03f)).Triangle);
        Assert.Equal(1, cut.Of(new Vector3(-0.2f, 0.2f, 0.05f), new Vector3(-0.2f, 0.2f, -0.03f)).Triangle);
        Assert.Equal(-1, cut.Of(new Vector3(-0.2f, 0.2f, 0.05f), new Vector3(-0.2f, 0.2f, 0.03f)).Triangle);
    }

    [Fact]
    public void SeenClockwiseItIsTurnedAbout()
    {
        var (from, to) = (new Vector3(0.013f, 0.007f, 0.05f), new Vector3(0.013f, 0.007f, -0.03f));

        // From its back, the end in front of it is the one that is behind.
        Assert.Equal(0.05f, new StockCut(Plate(), [0, 0], turned: -1).Of(from, to).Metres, 4);
    }

    [Fact]
    public void ATriangleWithoutASideIsNotCut() => Assert.Equal(0, new StockCut([Vector3.Zero, Vector3.Zero, Vector3.UnitX], [0]).Of(new Vector3(0.5f, 0, 0.05f), new Vector3(0.5f, 0, -0.05f)).Metres);

    /// <summary>A square plate, a metre wide, that faces z.</summary>
    private static Vector3[] Plate()
    {
        var (a, b, c, d) = (new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0));
        return [a, b, c, a, c, d];
    }

    /// <summary>A square sleeve along z, 100 mm wide and 600 mm long, without ends; its four sides face out.</summary>
    private static Vector3[] Sleeve() => [.. Enumerable.Range(0, 4).SelectMany(Side)];

    private static IEnumerable<Vector3> Side(int quarter)
    {
        Vector3[] side = [new(0.05f, -0.05f, -0.3f), new(0.05f, 0.05f, -0.3f), new(0.05f, 0.05f, 0.3f), new(0.05f, -0.05f, -0.3f), new(0.05f, 0.05f, 0.3f), new(0.05f, -0.05f, 0.3f)];
        return side.Select(p => Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, quarter * MathF.PI / 2)));
    }
}
