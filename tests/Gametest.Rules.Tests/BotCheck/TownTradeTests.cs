using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.BotCheck;

// The bots that trade in the outpost, and their preset.
public class TownTradeTests
{
    private const int Bots = 12;

    private static readonly DateTimeOffset T = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    private static List<(double At, IMessage Ask)> AsksOf(TownTrade town)
    {
        var asks = new List<(double, IMessage)>();
        for (var tenth = 0; tenth <= 600; tenth++)
        {
            if (town.Ask(TimeSpan.FromSeconds(tenth / 10.0)) is { } ask)
            {
                asks.Add((tenth / 10.0, ask));
            }
        }

        return asks;
    }

    [Fact]
    public void AtTheCounterItAsksToSellOnceASecondForTenSeconds()
    {
        var asks = AsksOf(new TownTrade(OutpostPlace.Counter));

        Assert.Equal(10, asks.Count);
        Assert.All(asks, a => Assert.IsType<SellOre>(a.Ask));
        Assert.Equal([4, 5, 6, 7, 8, 9, 10, 11, 12, 13], asks.Select(a => (int)Math.Round(a.At)));
    }

    [Fact]
    public void AtTheBankItHandsACellInAndTakesAPackOutOnceEach()
    {
        var asks = AsksOf(new TownTrade(OutpostPlace.Bank));

        Assert.Equal([new AtBank((byte)BankAsk.Deposit), new AtBank((byte)BankAsk.Pack)], asks.Select(a => a.Ask));
        Assert.Equal([4, 13], asks.Select(a => (int)Math.Round(a.At)));
    }

    // The ledger trial runs beside: a bot welcomed at any turn of its round has a whole pack to take out when it asks, and the
    // cell server, whose word from the ledger may be an asking and a second old, knows it.
    [Fact]
    public void WheneverItIsWelcomedThereIsAWholePackToTakeOut()
    {
        int[] bots = [.. Enumerable.Range(1, 6)];
        const uint turns = 1000 / TurnClock.TurnMilliseconds;
        var (deposit, pack) = ((uint)TownTrade.From.TotalSeconds * turns, (uint)TownTrade.PackAt.TotalSeconds * turns);
        var known = pack - Cell.ThingsAskEveryTurns - turns;
        for (var start = 600u; start < 1_200; start++)
        {
            var book = new LedgerBook();
            foreach (var turn in Enumerable.Range(0, (int)pack + 1).Select(t => start + (uint)t))
            {
                foreach (var booking in TrialBookings.At(turn, 1, 10, bots))
                {
                    book.Book(OutpostWorld.ToTransfer(booking));
                }

                foreach (var bot in turn == start + deposit ? bots : [])
                {
                    book.Book(new Transfer($"handed-in-{bot}", ThingBookings.WorldCharged, LedgerAccount.Player(bot), 1_000, "a pack"));
                }

                Assert.True(turn < start + known || bots.All(b => book.BalanceOf(LedgerAccount.Player(b)) >= 1_000), $"welcomed at {start}, at {turn}");
            }
        }
    }

    [Theory]
    [InlineData(OutpostPlace.None)]
    [InlineData(OutpostPlace.Board)]
    [InlineData(OutpostPlace.Locker)]
    [InlineData(OutpostPlace.Gate)]
    public void ElsewhereItAsksNothing(OutpostPlace place)
    {
        var town = new TownTrade(place);

        Assert.False(town.Trades);
        Assert.Empty(AsksOf(town));
    }

    [Fact]
    public void ABotWelcomedAtTheCounterStandsThereAndSellsBeforeItWalks()
    {
        var counter = Outpost.Of(OutpostPlace.Counter);
        var start = new State(counter.XCm + 100, counter.ZCm, 0);
        var tally = Welcomed(start, index: 1);

        Assert.IsType<SellOre>(Assert.Single(tally.Actions(T + TimeSpan.FromSeconds(4), 0)));
        Assert.Equal((start.XCm, start.ZCm), Place(tally, 13.9));
        Assert.NotEqual((start.XCm, start.ZCm), Place(tally, 16));
    }

    [Fact]
    public void ABotWelcomedElsewhereSellsNothingAndWalksAtOnce()
    {
        var tally = Welcomed(new State(500, 0, 0), index: 1);

        Assert.Empty(tally.Actions(T + TimeSpan.FromSeconds(4), 0));
        Assert.NotEqual((500, 0), Place(tally, 4));
    }

    [Fact]
    public void ABotAtTheBankPicksUpItsCellWhateverItsNumber()
    {
        var bank = Outpost.Of(OutpostPlace.Bank);
        var tally = Welcomed(new State(bank.XCm, bank.ZCm, 0), index: 1);

        Assert.Equal([new PickUp(0)], tally.Actions(T + TimeSpan.FromSeconds(3), 0));
        Assert.Equal([new AtBank((byte)BankAsk.Deposit)], tally.Actions(T + TimeSpan.FromSeconds(4), 0));
    }

    [Fact]
    public void ThePresetPutsFiveAtTheCounterSixAtTheBankAndOneWithALampByItself()
    {
        var preset = OutpostPresetTests.Load("bots-town");

        Assert.True(preset.Outpost);
        Assert.True(preset.StartOre > 0);
        Assert.Equal(Bots, preset.Places.Count);
        Assert.All(preset.Places, p => Assert.Equal(1, preset.Partition.OwnerOf(p.XCm, p.ZCm)));
        Assert.Equal(5, preset.Places.Count(p => Outpost.Nearest(p.XCm, p.ZCm) == OutpostPlace.Counter));
        Assert.Equal(6, preset.Places.Count(p => Outpost.Nearest(p.XCm, p.ZCm) == OutpostPlace.Bank));

        // Whichever bot is given this place lights the pack that lies there, and no other reaches it.
        var lamp = Assert.Single(preset.Places, p => Outpost.Nearest(p.XCm, p.ZCm) == OutpostPlace.None);
        var pack = preset.Crates.MinBy(c => Squared(lamp, c.XCm, c.ZCm))!;
        Assert.Equal(CellThings.Pack, pack.Recipe);
        Assert.Equal(0, Squared(lamp, pack.XCm, pack.ZCm));
        Assert.All(preset.Places.Where(p => p != lamp), p => Assert.True(Squared(p, pack.XCm, pack.ZCm) > Cell.PickUpReachCm * Cell.PickUpReachCm));
    }

    [Fact]
    public void EveryPlaceAtTheBankHasASealedCellOfItsOwnThatIsNotALamp()
    {
        var preset = OutpostPresetTests.Load("bots-town");

        var nearest = preset.Places.Where(p => Outpost.Nearest(p.XCm, p.ZCm) == OutpostPlace.Bank).Select(p => (At: p, Cell: preset.Crates.MinBy(c => Squared(p, c.XCm, c.ZCm))!)).ToList();

        Assert.Equal(6, nearest.Select(n => n.Cell.Id).Distinct().Count());
        Assert.All(nearest, n => Assert.Equal(CellThings.Pack, n.Cell.Recipe));
        Assert.All(nearest, n => Assert.InRange(
            Squared(n.At, n.Cell.XCm, n.Cell.ZCm), (CrateSchedule.CellAtPlaceCm + 1) * (CrateSchedule.CellAtPlaceCm + 1), Cell.PickUpReachCm * Cell.PickUpReachCm));
    }

    [Fact]
    public void TheWalkOutOfTownCrossesTheBorderOverGroundThatIsFree()
    {
        var preset = OutpostPresetTests.Load("bots-town");
        for (var bot = 0; bot < Bots; bot++)
        {
            var servers = new HashSet<int>();
            for (var tenth = 0; tenth < 400; tenth++)
            {
                var at = BotWalk.At(BotWalk.PatternOf(bot, Bots, Walk.Town), bot, preset.PlaceFor(bot), TimeSpan.FromSeconds(tenth / 10.0));
                Assert.True(Ground.SmallWorld.Passable(at.XCm, at.ZCm));
                servers.Add(preset.Partition.OwnerOf(at.XCm, at.ZCm));
            }

            Assert.Equal(2, servers.Count);
        }
    }

    private static int Squared(State from, int xCm, int zCm) => ((from.XCm - xCm) * (from.XCm - xCm)) + ((from.ZCm - zCm) * (from.ZCm - zCm));

    private static (int XCm, int ZCm) Place(BotTally tally, double seconds)
    {
        var state = tally.Next(T + TimeSpan.FromSeconds(seconds))!.State;
        return (state.XCm, state.ZCm);
    }

    private static BotTally Welcomed(State place, int index)
    {
        var tally = new BotTally(index, WalkPattern.Cross, T, crates: true);
        tally.Take(new Welcome(7, 100, place, "commit"), T);
        return tally;
    }
}
