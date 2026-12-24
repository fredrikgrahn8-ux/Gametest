using System.Numerics;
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
    public void OneSeesPastAPost() => Assert.Equal(1f, OutpostSight.Of([Plate(-0.12f, 0.12f, 3, 0, 3)]).Free(new Vector3(0, 1.5f, 0), new Vector3(0, 1.5f, 6)), 3);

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
    public void InTheOpenYardNothingIsInTheWay()
    {
        var head = new Vector3(4, (float)OutpostSlope.Height(4, 2) + 1.5f, 2);

        Assert.Equal(1f, Town.Free(head, head + new Vector3(0, 3, 6)), 3);
    }

    // A wall that stands across the way south.
    private static Mesh Plate(float west, float east, float z, float low, float high) =>
        new([west, low, z, east, low, z, east, high, z, west, high, z], [0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1], [0, 1, 2, 0, 2, 3]);
}
