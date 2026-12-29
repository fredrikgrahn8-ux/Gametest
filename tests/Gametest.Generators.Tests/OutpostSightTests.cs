using System.Numerics;
using Gametest.Logic.Outposts;
using Xunit;

namespace Gametest.Generators.Tests;

/// <summary>What is in the way between a player at the outpost and the camera.</summary>
public class OutpostSightTests
{
    private static readonly OutpostSight Town = OutpostSight.Of(OutpostForm.Build(OutpostSlope.Height, OutpostForm.Levels - 1));

    [Fact]
    public void AWallStopsTheWayWhereItStands()
    {
        var sight = OutpostSight.Of([Plate(-5, 5, 3, 0, 3)]);

        Assert.Equal(0.5f, sight.Free(new Vector3(0, 1.5f, 0), new Vector3(0, 1.5f, 6)), 3);
        Assert.Equal(1f, sight.Free(new Vector3(0, 1.5f, 0), new Vector3(0, 1.5f, 2)), 3);
        Assert.Equal(1f, sight.Free(new Vector3(0, 1.5f, 0), new Vector3(0, 1.5f, -6)), 3);
        Assert.Equal(1f, sight.Free(new Vector3(0, 1.5f, 0), new Vector3(0, 6f, 6)), 3);
    }

    [Fact]
    public void WhoStandsCloseToAWallDoesNotSeeThroughIt() => Assert.InRange(OutpostSight.Of([Plate(-5, 5, 0.1f, 0, 3)]).Free(new Vector3(0, 1.5f, 0), new Vector3(0, 2, 5)), 0, 0.05f);

    [Fact]
    public void WhatIsThinIsInTheWayToo() => Assert.Equal(0.5f, OutpostSight.Of([Plate(-0.12f, 0.12f, 3, 0, 3)]).Free(new Vector3(0, 1.5f, 0), new Vector3(0, 1.5f, 6)), 3);

    [Fact]
    public void AHouseIsSolidAllThroughAndSoIsALowWall()
    {
        var floor = (float)OutpostSlope.Height(-15, -20);

        Assert.True(Town.IsIn(new Vector3(-22, floor + 1.5f, -20)));
        Assert.False(Town.IsIn(new Vector3(-15, floor + 1.5f, -20)));
        Assert.True(Town.IsIn(new Vector3(-32.5f, (float)OutpostSlope.Height(-32.5, 0) + 0.7f, 0)));
        Assert.False(Town.IsIn(new Vector3(-32.5f, (float)OutpostSlope.Height(-32.5, 0) + 1.8f, 0)));
    }

    [Fact]
    public void WhatStopsABodyIsInTheWayFromAboveToo()
    {
        foreach (var solid in OutpostPlan.Solids.Where(s => s.Of != "mast" && (s.Of == "wall" || Math.Max(s.On.WideCm, s.On.DeepCm) > 60)))
        {
            foreach (var (east, north) in new[] { (0.1, 0.2), (0.5, 0.52), (0.9, 0.7) })
            {
                var (x, z) = ((solid.On.WestCm + (east * solid.On.WideCm)) / 100, (solid.On.SouthCm + (north * solid.On.DeepCm)) / 100);
                var top = new Vector3((float)x, (float)OutpostSlope.Height(x, z) + (solid.HighCm / 100f), (float)z);

                // Not a hand's breadth into it.
                Assert.True(Town.Free(top + Vector3.UnitY, top - (0.05f * Vector3.UnitY)) < 1, $"{solid.Of} at {x:0.00},{z:0.00}");
            }
        }
    }

    [Fact]
    public void AtTheEdgeOfAWallTheWallIsStillInTheWay() => Assert.Equal(0.5f, OutpostSight.Of([Plate(-5, 0.1f, 3, 0, 3)]).Free(new Vector3(0, 1.5f, 0), new Vector3(0, 1.5f, 6)), 3);

    [Theory]
    [InlineData(-15, -20, -10, -20)]
    [InlineData(-4.7f, 15, -4.7f, 9)]
    public void AtTheLockersAndTheCounterTheRoofIsInTheWayOfACameraThatLooksDown(float x, float z, float backX, float backZ)
    {
        var head = new Vector3(x, (float)OutpostSlope.Height(x, z) + 1.5f, z);
        var back = Vector3.Normalize(new Vector3(backX - x, 0, backZ - z));

        Assert.True(Town.Free(head, head + (back * 4) + (Vector3.UnitY * 5)) < 0.6f);
    }

    // The usual camera as a match begins with it, two metres up for four back, from the nearest to the farthest that the wheel takes it.
    [Theory]
    [InlineData(2)]
    [InlineData(4.5f)]
    [InlineData(8)]
    [InlineData(12)]
    public void WhoTradesUnderTheRoofIsSeenByTheUsualCameraFromOutside(float metres)
    {
        var feet = new Vector3(-4.7f, (float)OutpostSlope.Height(-4.7f, 15), 15);
        var behind = feet + (metres * Vector3.Normalize(new Vector3(0, 2, -4)));

        Assert.Equal(1f, Town.Free(feet + (1.5f * Vector3.UnitY), behind), 3);
    }

    [Fact]
    public void TheSiloIsInTheWayOfACameraOnItsOtherSide()
    {
        var silo = OutpostSight.Of(SiloForm.Build(SiloState.Closed).Select(p => p.Mesh));

        foreach (var away in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
        {
            var head = (away * 2.2f) + (Vector3.UnitY * 1.5f);
            Assert.True(silo.Free(head, head - (away * 4) + (Vector3.UnitY * 2)) < 0.6f);
            Assert.Equal(1f, silo.Free(head, head + (away * 4) + (Vector3.UnitY * 2)), 3);
        }
    }

    [Fact]
    public void APlainBoxIsInTheWayFromEverySideAndSolidAllThrough()
    {
        var sight = OutpostSight.Of([(new Vector3(10, -1, 20), new Vector3(18, 3, 24)), (new Vector3(30, 0, 20), new Vector3(31, 1, 21))]);
        var middle = new Vector3(14, 1, 22);

        Assert.Equal(0.5f, sight.Free(middle - (8 * Vector3.UnitX), middle), 3);
        Assert.Equal(0.5f, sight.Free(middle + (8 * Vector3.UnitX), middle), 3);
        Assert.Equal(0.5f, sight.Free(middle - (4 * Vector3.UnitZ), middle), 3);
        Assert.Equal(0.5f, sight.Free(middle + (4 * Vector3.UnitZ), middle), 3);
        Assert.Equal(0.5f, sight.Free(middle + (4 * Vector3.UnitY), middle), 3);
        Assert.True(sight.IsIn(middle));
        Assert.True(sight.IsIn(new Vector3(30.5f, 0.5f, 20.5f)));

        // Over it, beside it and between the two there is nothing.
        Assert.Equal(1f, sight.Free(new Vector3(5, 3.1f, 22), new Vector3(25, 3.1f, 22)), 3);
        Assert.Equal(1f, sight.Free(new Vector3(24, 0.5f, 10), new Vector3(24, 0.5f, 30)), 3);
        Assert.False(sight.IsIn(new Vector3(24, 0.5f, 20.5f)));
    }

    [Fact]
    public void InTheOpenYardNothingIsInTheWay()
    {
        var head = new Vector3(4, (float)OutpostSlope.Height(4, 2) + 1.5f, 2);

        Assert.Equal(1f, Town.Free(head, head + new Vector3(0, 3, 6)), 3);
    }

    // A wall that stands across the way south.
    private static Mesh Plate(float west, float east, float z, float low, float high) =>
        new([west, low, z, east, low, z, east, high, z, west, high, z], [0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1], [0, 1, 2, 0, 2, 3]);
}
