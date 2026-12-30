using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Logic.Tests.Outposts;

public class OutpostTests
{
    [Theory]
    [InlineData(-185_000, 33_000, Zone.Town)]
    [InlineData(-179_000, 33_000, Zone.Town)]
    [InlineData(-178_999, 33_000, Zone.FreeLand)]
    [InlineData(-185_000, 27_000, Zone.Town)]
    [InlineData(-185_000, 26_999, Zone.FreeLand)]
    [InlineData(-180_757, 37_243, Zone.FreeLand)]
    [InlineData(-110_000, -300, Zone.FreeLand)]
    [InlineData(int.MaxValue, int.MinValue, Zone.FreeLand)]
    [InlineData(int.MinValue, int.MaxValue, Zone.FreeLand)]
    public void ThePlaceAloneSaysTheZone(int xCm, int zCm, Zone zone) => Assert.Equal(zone, Outpost.ZoneAt(xCm, zCm));

    [Fact]
    public void EveryPlaceStandsInTownOnGroundABodyCanStandOn()
    {
        foreach (var spot in Outpost.Spots)
        {
            Assert.Equal(Zone.Town, Outpost.ZoneAt(spot.XCm, spot.ZCm));
            Assert.True(Ground.SmallWorld.Passable(spot.XCm, spot.ZCm));
        }
    }

    [Fact]
    public void NoTwoPlacesReachEachOther()
    {
        foreach (var a in Outpost.Spots)
        {
            foreach (var b in Outpost.Spots.Where(b => b.Place != a.Place))
            {
                var apart = Math.Sqrt(Math.Pow(a.XCm - b.XCm, 2) + Math.Pow(a.ZCm - b.ZCm, 2));
                Assert.True(apart > 2 * Outpost.ReachCm, $"{a.Place} and {b.Place} are {apart:0} cm apart");
            }
        }
    }

    // No server is told that a list is open there, and none has to be: no shot is fired in town. A place whose reach goes outside
    // it needs a question of its own in Cell.HandsAreBusy.
    [Fact]
    public void WhereOnePressesOneIsWellInTown()
    {
        foreach (var spot in Outpost.Spots.Where(s => s.Place != OutpostPlace.Gate))
        {
            var away = Math.Sqrt(Math.Pow(spot.XCm - Outpost.XCm, 2) + Math.Pow(spot.ZCm - Outpost.ZCm, 2));
            Assert.True(away + Outpost.ReachCm <= Outpost.RadiusCm, $"{spot.Place} is reached from {away + Outpost.ReachCm:0} cm from the middle, and the town ends at {Outpost.RadiusCm}");
        }
    }

    [Theory]
    [InlineData(0, OutpostPlace.Board)]
    [InlineData(300, OutpostPlace.Board)]
    [InlineData(301, OutpostPlace.None)]
    public void ThreeMetresReachThePlace(int eastCm, OutpostPlace nearest)
    {
        var board = Outpost.Of(OutpostPlace.Board);

        Assert.Equal(nearest, Outpost.Nearest(board.XCm + eastCm, board.ZCm));
        Assert.Equal(nearest == OutpostPlace.Board, Outpost.InReach(OutpostPlace.Board, board.XCm + eastCm, board.ZCm));
    }

    [Fact]
    public void TheGateIsNothingToActOn()
    {
        var gate = Outpost.Of(OutpostPlace.Gate);

        Assert.Equal(OutpostPlace.None, Outpost.Nearest(gate.XCm, gate.ZCm));
    }

    [Fact]
    public void TheWayFromTheSiloIsOpenAndPassesTheBuoyWithinItsNightHearing()
    {
        var gate = Outpost.Of(OutpostPlace.Gate);
        var nearest = double.MaxValue;
        for (var i = 0; i <= 1000; i++)
        {
            var x = Silo.XCm + ((gate.XCm - Silo.XCm) * i / 1000);
            var z = Silo.ZCm + ((gate.ZCm - Silo.ZCm) * i / 1000);
            Assert.True(Ground.SmallWorld.Passable(x, z));
            nearest = Math.Min(nearest, Math.Sqrt(Math.Pow(x - Buoy.Test.XCm, 2) + Math.Pow(z - Buoy.Test.ZCm, 2)));
        }

        Assert.InRange(nearest, 3_700, 5_400);
    }
}
