using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class DistressSignalTests
{
    private const int BorderXCm = -150_000;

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
        Assert.False(new Cell { Distress = true }.HasDistress);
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

    // Two walk, one over the border between the servers, one sells and takes things out: every message and every booking is
    // the same with the signal on as without it, but for its own.
    [Fact]
    public void AnEveningWhereNobodyFallsIsTheSameWithTheSignalAsWithout()
    {
        var (without, asked) = Evening(false);
        var (with, askedWith) = Evening(true);

        Assert.DoesNotContain(without, m => m.IsDistress);
        Assert.Contains(with, m => m.IsDistress);
        Assert.Equal(without.Select(m => m.Line), with.Where(m => !m.IsDistress).Select(m => m.Line));
        Assert.Equal(asked, askedWith.Where(k => k != "stock-" + Backpacks.IdOf(1, 1) && k != "stock-" + Backpacks.IdOf(2, 1)));
        Assert.True(asked.Count >= 3 && without.Count > 500, $"{asked.Count} bookings and {without.Count} messages is no evening");
    }

    // Without the line the downed stay down, whatever they press and however long it takes.
    [Fact]
    public void WithoutTheLineTheDownedStayDown()
    {
        var world = new DistressWorld(false);
        world.Join(1, DistressWorld.AtSilo, 500, [2], Gametest.Logic.BodyState.Downed);
        Assert.False(world.Cell(1).CallForHelp(1));
        Assert.Equal(default, world.Empty(1, Backpacks.IdOf(1, 1)));

        world.Run(2_000);

        Assert.False(world.IsAwake(1));
        Assert.Equal(DistressWorld.AtSilo, world.Place(1));
        Assert.Empty(world.Falls);
        Assert.DoesNotContain(world.Told, t => IsDistress(t.Message));
        Assert.Equal(0u, world.Cell(1).LastSeenOf(1)!.CalledAt);
        Assert.Equal(500, world.Cell(1).BackpackOf(1)!.Ore);
    }

    private static bool IsDistress(IMessage message) => message is DistressNow or BackpackNear or Emptied;

    private static (List<(bool IsDistress, string Line)> Told, List<string> Asked) Evening(bool distress)
    {
        var world = new DistressWorld(distress);
        world.Join(1, new(BorderXCm - 600, 40_000, 9_000), 300, [2, 3]);
        world.Join(2, OutpostWorld.AtCounter, 200);
        for (var i = 0; i < 60; i++)
        {
            world.Walk(1, new(BorderXCm - 600 + (i * 25), 40_000, 9_000));
            world.Run(2);
            if (i == 10)
            {
                world.Sell(2);
            }

            if (i is 50 or 55)
            {
                Assert.Equal(2, world.ServerOf(1));
                world.PutDown(1, Locker.StockOf(1)[i == 50 ? 1 : 2].Id);
            }
        }

        world.Fall(2);
        world.Run(100);
        world.Holds();
        return ([.. world.Told.Select(t => (IsDistress(t.Message), $"{t.Turn} {t.Player} {t.Message.GetType().Name} {Convert.ToHexString(Codec.Encode(t.Message))}"))], [.. world.Asked.Select(a => a.Request.Key)]);
    }
}
