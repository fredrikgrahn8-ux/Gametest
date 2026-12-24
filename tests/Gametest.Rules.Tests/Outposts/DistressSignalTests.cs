using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Rules.Tests.Outposts;

public class DistressSignalTests
{
    [Fact]
    public void OneWakesInTownWithinReachOfItsLocker()
    {
        for (var player = 1; player <= 10; player++)
        {
            var (x, z) = DistressSignal.WakesAt(player);
            Assert.Equal(Zone.Town, Outpost.ZoneAt(x, z));
            Assert.True(Outpost.InReach(OutpostPlace.Locker, x, z), $"player {player} wakes out of reach of its locker");
            Assert.NotEqual(DistressSignal.WakesAt(player + 1), (x, z));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => DistressSignal.WakesAt(0));
    }

    [Fact]
    public void ThePresetTurnsItOnAndNeedsTheOutpost()
    {
        const string places = "\"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ]";
        Assert.False(Preset.Parse("{ \"name\": \"a\", \"silo\": true, \"outpost\": true, " + places + " }").Distress);
        Assert.True(Preset.Parse("{ \"name\": \"a\", \"silo\": true, \"outpost\": true, \"distress\": true, " + places + " }").Distress);
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{ \"name\": \"a\", \"distress\": true, " + places + " }"));
    }

    // The preset it is played in: both at the silo, on the other cell server than the outpost, each with 500 ore.
    [Fact]
    public void ThePresetStartsTwoWithOreAtTheSiloWithinSightOfEachOther()
    {
        var preset = OutpostPresetTests.Load("outpost-distress");

        Assert.True(preset.Distress);
        Assert.Equal(500, preset.StartOre);
        Assert.Equal(1, preset.Partition.OwnerOf(Outpost.XCm, Outpost.ZCm));
        Assert.Equal(2, preset.Places.Count);
        Assert.All(preset.Places, p =>
        {
            Assert.True(Gametest.Logic.Ground.SmallWorld.Passable(p.XCm, p.ZCm) && !Silo.Solid.Contains(p.XCm, p.ZCm));
            Assert.Equal((2, Zone.FreeLand), (preset.Partition.OwnerOf(p.XCm, p.ZCm), Outpost.ZoneAt(p.XCm, p.ZCm)));
        });
        Assert.InRange(Cell.DistanceCm(preset.Places[0], preset.Places[1]), 200, 1_000);
        Assert.False(OutpostPresetTests.Load("expedition").Distress);
    }
}
