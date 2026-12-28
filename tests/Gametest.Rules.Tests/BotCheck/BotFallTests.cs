using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.BotCheck;

// The two bots that try the distress signal, and their preset.
public class BotFallTests
{
    private static readonly State East = new(-172_150, 45_000, 9_000);
    private static readonly State West = new(-172_000, 45_000, -9_000);

    [Fact]
    public void OneShootsTheOtherDownWhichCallsAndWakesAndTheBackpackIsEmptied()
    {
        var world = new DistressWorld();
        world.Join(1, West, 60);
        world.Join(2, East, 60);
        var bots = new Dictionary<int, BotFall> { [1] = new(West), [2] = new(East) };
        var heard = world.Told.Count;
        for (var tenth = 0; tenth < 600; tenth++)
        {
            world.Run(1);
            foreach (var (_, player, message) in world.Told.Skip(heard).ToList())
            {
                bots[player].Take(message);
            }

            heard = world.Told.Count;
            foreach (var (player, bot) in bots)
            {
                Do(world, player, bot.Ask(TimeSpan.FromSeconds(tenth / 10.0)));
            }

            // Down before the bot check kills its cell server (34 to 38 s), and not up again before that.
            Assert.False(tenth is > 300 and < 440 && world.IsAwake(1), $"awake at {tenth}");
        }

        Assert.True(bots[1].Woke);
        Assert.False(bots[2].Woke);
        Assert.Equal((1, 1), (world.Falls.Count(), world.Booked("empty-").Count()));
        Assert.Equal((0, 120), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2))));
        world.Holds();
    }

    [Fact]
    public void ThePresetHasTheTownsBotsAndTwoPairsBesideEachOtherOnTheOtherServer()
    {
        var town = OutpostPresetTests.Load("bots-town");
        var preset = OutpostPresetTests.Load("bots-distress");

        Assert.True(preset.Distress);
        Assert.False(town.Distress);
        Assert.Equal(town.Places, preset.Places.Take(town.Places.Count));
        Assert.Equal(town.Crates, preset.Crates);
        Assert.All(town.Places, p => Assert.False(new BotFall(p).Stands));
        var pairs = preset.Places.Skip(town.Places.Count).Chunk(2).ToList();
        Assert.Equal(2, pairs.Count);
        foreach (var pair in pairs)
        {
            Assert.All(pair, p => Assert.True(new BotFall(p).Stands && Ground.SmallWorld.Passable(p.XCm, p.ZCm) && preset.Partition.OwnerOf(p.XCm, p.ZCm) == 2));
            Assert.InRange(Cell.DistanceCm(pair[0], pair[1]), 1, Cell.PickUpReachCm);
        }
    }

    // The places go to whoever joins first, and those who come at the same time join in any order.
    [Fact]
    public void WhoeverJoinsFirstTheOneThatCheatsIsInNeitherPair()
    {
        const int count = 16;
        const int cheats = count - 1;
        var preset = OutpostPresetTests.Load("bots-distress");
        Assert.Equal(count, preset.Places.Count);

        for (var first = 0; first < count; first++)
        {
            var joined = BotWalk.Coming(count, 1, Walk.Town).SelectMany(group => group.OrderBy(i => (i - first + count) % count)).ToList();

            Assert.Equal(Enumerable.Range(0, count), joined.Order());
            Assert.False(new BotFall(preset.PlaceFor(joined.IndexOf(cheats))).Stands, $"it cheats in a pair when bot {first} is first");
        }
    }

    [Theory]
    [InlineData(Walk.Border, 1)]
    [InlineData(Walk.Corner, 1)]
    [InlineData(Walk.Crowd, 0)]
    [InlineData(Walk.Town, 0)]
    public void InTheOtherWalksAndWhereNobodyCheatsAllComeAtOnce(Walk walk, int cheaters) =>
        Assert.Equal(Enumerable.Range(0, 30), Assert.Single(BotWalk.Coming(30, cheaters, walk)));

    // Who wakes in the outpost is no bot that the server puts back for its steps, and it stays there.
    [Fact]
    public void AWakingIsNoPutBackForAStep()
    {
        var t = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var tally = new BotTally(0, WalkPattern.Town, t, crates: true);
        tally.Take(new Welcome(1, 1, West, "abc"), t);
        Assert.NotNull(tally.Next(t + TimeSpan.FromSeconds(1)));
        var (x, z) = DistressSignal.WakesAt(1);

        tally.Take(new PutBack(5, new State(x, z, 0)), t + TimeSpan.FromSeconds(40));

        Assert.Equal(0, tally.PutBacks);
        Assert.Equal((x, z), (tally.Next(t + TimeSpan.FromSeconds(55))!.State.XCm, tally.Next(t + TimeSpan.FromSeconds(56))!.State.ZCm));
        tally.Take(new PutBack(5, new State(x, z, 0)), t + TimeSpan.FromSeconds(41));
        Assert.Equal(0, tally.PutBacks);
        tally.Take(new PutBack(6, new State(x + 20, z, 0)), t + TimeSpan.FromSeconds(57));
        Assert.Equal(1, tally.PutBacks);
    }

    [Fact]
    public void ABackpackAtHomeIsNotAstray()
    {
        var bot = new BotRecord(7, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, 0) { Carried = [], CarriedRecorded = true };
        Dictionary<string, IReadOnlyList<string>> Owners(int id) => new() { [LedgerAssets.Crate(id)] = ["player:7"] };

        Assert.Equal(0, ThingCounts.Astray([bot], Owners(Backpacks.IdOf(7, 1))));
        Assert.Equal(1, ThingCounts.Astray([bot], Owners(3)));
    }

    private static void Do(DistressWorld world, int player, IMessage? asked)
    {
        switch (asked)
        {
            case Mark:
                world.Cell(player).Mark(player, world.Cell(player).Turn);
                break;
            case Fire:
                world.Cell(player).Fire(player);
                break;
            case CallForHelp:
                Assert.True(world.Cell(player).CallForHelp(player));
                break;
            case EmptyBackpack empty:
                world.Empty(player, empty.Backpack);
                break;
            default:
                Assert.Null(asked);
                break;
        }
    }
}
