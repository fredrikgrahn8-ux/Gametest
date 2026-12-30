using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// The bot under a trade: what its window tells it, and how it walks and presses by it.
public class TradeBotTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly State AtBoard = OutpostWorld.At(OutpostPlace.Board);
    private static readonly State AtSilo = new(Silo.XCm - 250, Silo.ZCm, 9_000);

    [Theory]
    [InlineData(Pace.Walk)]
    [InlineData(Pace.Run)]
    public void ItWalksToTheSiloAndBackAndIsNeverPutBack(Pace pace)
    {
        var trade = new ThereAndBack(pace);
        var world = new TradeWorld(trade);

        world.RunUntil(() => trade.Ended is not null, TimeSpan.FromMinutes(8));

        Assert.True(trade.Ended!.CameHome);
        Assert.Equal(0, world.Window(1).PutBacks);
        Assert.Equal([1, 2, 1], world.Servers(1));
    }

    [Fact]
    public void ALoadedBotWalksAtTheLoadsPace()
    {
        var world = new TradeWorld(new ThereAndBack(Pace.Walk));
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.StartOre(1, 500))));
        world.RunUntil(() => world.Window(1).Bag?.Ore == 500, TimeSpan.FromSeconds(10));
        world.Run(TimeSpan.FromSeconds(30));
        var before = world.Sent(1).Count;

        world.Run(TimeSpan.FromSeconds(20));

        var states = world.Sent(1).Skip(before - 1).OfType<PlayerState>().Select(s => s.State).ToList();
        var metres = states.Zip(states.Skip(1), Apart).Sum() / 100;
        var pace = CarriedLoad.SpeedCmPerSecond(FootSpeeds.WalkCmPerSecond, Ore.WeightG(500)) / 100.0;
        Assert.InRange(metres / 20, 0.98 * pace, 1.0 * pace);
        Assert.Equal(0, world.Window(1).PutBacks);
    }

    [Fact]
    public void ALateTickDoesNotMakeAJump()
    {
        var bot = Welcomed(new Stub(Going(AtSilo, Pace.Run)), out _);
        bot.Step(T);
        var before = StateOf(bot.Step(T + TimeSpan.FromSeconds(1)));

        var after = StateOf(bot.Step(T + TimeSpan.FromSeconds(3)));

        Assert.InRange(Apart(before.State, after.State), 1, 0.3 * FootSpeeds.RunCmPerSecond);
        Assert.Equal(30u, after.Turn - before.Turn);
    }

    [Fact]
    public void OnThatGoesNowhereForElevenSecondsIsStuck()
    {
        var trade = new Stub(Going(AtSilo, Pace.Run));
        var bot = Welcomed(trade, out var window);
        for (var ms = 0; ms <= 10_900; ms += 100)
        {
            window.Take(new PutBack(100, AtBoard), T + TimeSpan.FromMilliseconds(ms));
            bot.Step(T + TimeSpan.FromMilliseconds(ms));
            Assert.False(trade.Feet!.Stuck);
        }

        window.Take(new PutBack(100, AtBoard), T + TimeSpan.FromMilliseconds(11_100));
        bot.Step(T + TimeSpan.FromMilliseconds(11_100));

        Assert.True(trade.Feet!.Stuck);
        Assert.Equal(AtBoard, trade.Feet.At);
        Assert.Equal(111, window.PutBacks);
    }

    [Fact]
    public void OneThatStandsWhereItWasGoingIsNotStuck()
    {
        var trade = new Stub(Going(AtBoard, Pace.Walk));
        var bot = Welcomed(trade, out _);
        for (var second = 0; second <= 30; second++)
        {
            bot.Step(T + TimeSpan.FromSeconds(second));
        }

        Assert.Equal(new Feet(AtBoard, There: true, Stuck: false), trade.Feet);
    }

    [Fact]
    public void ItStartsFromWhereverItWasLastSeen()
    {
        var trade = new Stub(Going(AtBoard, Pace.Run));
        var world = new TradeWorld(AtSilo, trade);

        world.RunUntil(() => trade.Feet?.There == true, TimeSpan.FromMinutes(4));

        Assert.Equal(AtSilo, world.Window(1).Welcome!.Place);
        Assert.Equal(AtBoard, world.Sent(1).OfType<PlayerState>().Last().State);
        Assert.Equal(0, world.Window(1).PutBacks);
        Assert.Equal([2, 1], world.Servers(1));
    }

    [Fact]
    public void PutBackItGoesOnFromWhereTheServerHasIt()
    {
        var bot = Welcomed(new Stub(Going(AtSilo, Pace.Walk)), out var window);
        bot.Step(T);
        bot.Step(T + TimeSpan.FromSeconds(1));
        var back = AtBoard with { XCm = AtBoard.XCm - 40 };

        window.Take(new PutBack(100, back), T + TimeSpan.FromSeconds(1));
        var next = StateOf(bot.Step(T + TimeSpan.FromMilliseconds(1_200)));

        Assert.Equal(back, window.At);
        Assert.InRange(Apart(back, next.State), 90, 101);
    }

    [Fact]
    public void AStateSaysHowItGoesAndWhatItDoesAndComesAfterThePresses()
    {
        var bot = Welcomed(new Stub(new Deed(null, Pace.Stroll, true, true, WorkWay.Fast, [new TakeOrder(), new SellOre()])), out _);

        var sent = bot.Step(T);

        Assert.Equal([new TakeOrder(), new SellOre()], sent.SkipLast(1));
        var state = StateOf(sent);
        Assert.Equal((true, true, (byte)WorkWay.Fast, true), (state.Lamp, state.Working, state.Way, state.Strolls));
    }

    [Fact]
    public void EachTimeItSetsToWorkAndEachTimeItIsAskedToIsANewPress()
    {
        var trade = new Stub(Working(false));
        var bot = Welcomed(trade, out var window);
        List<byte> presses = [PressNow()];
        trade.Deed = Working(true);
        presses.AddRange([PressNow(), PressNow()]);
        window.Take(Asks(), T);
        presses.AddRange([PressNow(), PressNow()]);
        window.Take(Asks(), T);
        presses.Add(PressNow());
        window.Take(new JobNow(0, 0, true, (byte)JobPause.None), T);
        presses.Add(PressNow());
        trade.Deed = Working(false);
        presses.Add(PressNow());
        trade.Deed = Working(true);
        presses.Add(PressNow());

        Assert.Equal([0, 1, 1, 2, 2, 3, 3, 3, 4], presses);

        byte PressNow() => StateOf(bot.Step(T)).Press;
        static JobNow Asks() => new(0, 0, false, (byte)JobPause.PressAgain);
        static Deed Working(bool works) => new(null, Pace.Still, false, works, WorkWay.Safe, []);
    }

    [Fact]
    public void WithoutAWelcomeItSendsNothing() => Assert.Empty(new TradeBot(new BotWindow(), new Stub(Going(AtBoard, Pace.Walk))).Step(T));

    [Fact]
    public void AWindowKnowsOnlyWhatItWasTold()
    {
        var window = new BotWindow();

        Assert.Null(window.Welcome);
        Assert.Null(window.Bag);
        Assert.Null(window.Locker);
        Assert.Null(window.Outpost);
        Assert.Null(window.Order);
        Assert.Null(window.Job);
        Assert.Null(window.At);
        Assert.Empty(window.Told);
        Assert.Equal((0, 0, false), (window.PutBacks, window.Heard, window.Down));
    }

    [Fact]
    public void AWindowKeepsTheNewestOfEachAndEveryAnswer()
    {
        var window = new BotWindow();
        var order = new OrderNow(1, 0, 0);
        var bag = new BackpackNow([], 0, Ore: 7);
        window.Take(new OutpostNow(10, 20, 30, order), T);
        window.Take(new OutpostNow(11, 21, 31), T);
        window.Take(bag, T);
        window.Take(new LockerNow([]), T);
        window.Take(new Told((byte)ToldWhat.OrderIsYours), T);
        window.Take(new Told((byte)ToldWhat.Sold), T + TimeSpan.FromSeconds(1));

        Assert.Equal((11, order, bag), (window.Outpost!.PriceWh, window.Order, window.Bag));
        Assert.NotNull(window.Locker);
        Assert.Equal([((byte)ToldWhat.OrderIsYours, T), ((byte)ToldWhat.Sold, T + TimeSpan.FromSeconds(1))], window.Told.Select(t => (t.What.What, t.At)));

        window.Take(order with { Taker = OrderNow.Filled }, T);
        Assert.Equal(OrderNow.Filled, window.Order!.Taker);
    }

    [Fact]
    public void AWindowKnowsTheNewestAnswerToAPressAndWhetherItRefusedIt()
    {
        var window = new BotWindow();
        window.Take(new BackpackNow([], 0), T);
        Assert.Null(window.Answer);
        Heard(new BackpackNow([], (byte)ThingRefusal.Busy), "Busy", refuses: true);

        // It comes for many reasons: only a thing that came, went or moved is an answer.
        window.Take(new BackpackNow([], 0, Ore: 7, CellsWh: 9), T + TimeSpan.FromSeconds(9));
        Assert.Equal(new Answer("Busy", true, T), window.Answer);
        var tool = new ThingSeen(3, 0, 0, CrateRecipeWire.Of(Locker.StockOf(1)[0].Recipe));
        Heard(new BackpackNow([tool], 0), "BackpackNow", refuses: false);
        Heard(new BackpackNow([tool], (byte)ThingRefusal.Busy), "Busy", refuses: true);
        Heard(new BackpackNow([tool], 0, MovingThingId: 3), "BackpackNow", refuses: false);
        Heard(new BackpackNow([tool], (byte)ThingRefusal.PlaceTaken), "PlaceTaken", refuses: true);
        Heard(new BackpackNow([tool], 0, Places: [2]), "BackpackNow", refuses: false);
        Heard(new Told((byte)ToldWhat.LedgerSaidNo), "LedgerSaidNo", refuses: true);

        // Nor is any of it an answer to a deal, nor what another did for it.
        window.Take(new BackpackNow([], 0), T + TimeSpan.FromSeconds(9));
        window.Take(new Told((byte)ToldWhat.DeliveredForYou), T + TimeSpan.FromSeconds(9));
        window.Take(new Told((byte)ToldWhat.OrderIsBack), T + TimeSpan.FromSeconds(9));
        Assert.Equal(new Answer("LedgerSaidNo", true, T), window.Answer);

        foreach (var done in new[] { ToldWhat.OrderIsYours, ToldWhat.Delivered, ToldWhat.DeliveredFor, ToldWhat.Sold })
        {
            Heard(new Told((byte)done), done.ToString(), refuses: false);
        }

        Heard(new AbilityUsed(1, 1), "AbilityUsed", refuses: false);

        void Heard(IMessage message, string what, bool refuses)
        {
            window.Take(message, T);
            Assert.Equal(new Answer(what, refuses, T), window.Answer);
        }
    }

    [Fact]
    public void ItIsHeardOnceEachTimeASensorBeginsToNoticeIt()
    {
        var window = new BotWindow();
        Sees(1, (1, 0), (2, 0));
        Sees(2, (1, 2), (2, 0));
        Sees(3, (1, 6), (2, 1));
        Assert.Equal(2, window.Heard);

        // One that comes late, of a turn before, is no news.
        Sees(2, (1, 0), (2, 0));
        Sees(4, (1, 2), (2, 1));
        Assert.Equal(2, window.Heard);

        Sees(5, (1, 0), (2, 0));
        Sees(6, (1, 2), (2, 0));
        Assert.Equal(3, window.Heard);

        void Sees(uint turn, params (byte Id, byte Channels)[] by) =>
            window.Take(new Positions(turn, [], new You(100, 0, 0, [.. by.Select(b => new SensorNotice(b.Id, b.Channels))])), T);
    }

    [Fact]
    public void ItIsDownWhileItsOwnConditionSaysSo()
    {
        var window = new BotWindow();
        window.Take(new Positions(1, [], new You(0, (byte)BodyState.Downed, 0)), T);
        window.Take(new Positions(1, []), T);
        Assert.True(window.Down);

        window.Take(new Positions(2, [], new You(100, (byte)BodyState.Healthy, 0)), T);
        Assert.False(window.Down);
    }

    // The test's own server, that the trades are tried on.
    [Fact]
    public void ALateLedgerAnswersLateAndBooksOnce()
    {
        var trade = new Stub(Going(AtBoard, Pace.Walk));
        var world = new TradeWorld(trade);
        world.RunUntil(() => trade.Feet?.There == true, TimeSpan.FromMinutes(1));
        world.LateLedger(TimeSpan.FromSeconds(5));
        world.Run(TimeSpan.FromSeconds(10));
        trade.Deed = trade.Deed with { Presses = [new TakeOrder()] };
        world.Run(TimeSpan.FromMilliseconds(100));
        trade.Deed = trade.Deed with { Presses = [] };
        var pressed = world.Now;

        world.RunUntil(() => world.Window(1).Order?.Taker == 1, TimeSpan.FromSeconds(20));
        world.Run(TimeSpan.FromSeconds(10));

        var told = Assert.Single(world.Window(1).Told);
        Assert.Equal(new Told((byte)ToldWhat.OrderIsYours), told.What);
        Assert.InRange((told.At - pressed).TotalSeconds, 5, 5.3);
        Assert.Single(world.Sent(1).OfType<TakeOrder>());
    }

    [Fact]
    public void WhatASilentPlayerSendsDoesNotArrive()
    {
        var trade = new Stub(Going(AtBoard, Pace.Walk));
        var world = new TradeWorld(trade);
        world.RunUntil(() => trade.Feet?.There == true, TimeSpan.FromMinutes(1));
        world.Silent(1);
        trade.Deed = trade.Deed with { Presses = [new TakeOrder()] };

        world.Run(TimeSpan.FromSeconds(5));

        Assert.NotEmpty(world.Sent(1).OfType<TakeOrder>());
        Assert.Empty(world.Window(1).Told);
    }

    [Fact]
    public void ASilentPlayerIsDroppedAfterFiveSecondsAndTheOtherIsToldThatItLeft()
    {
        var (quiet, other) = (new Stub(Going(AtBoard, Pace.Walk)), new Stub(Going(AtBoard, Pace.Walk)));
        var world = new TradeWorld(quiet, other);
        world.Run(TimeSpan.FromSeconds(5));
        world.Silent(1);

        world.Run(TimeSpan.FromSeconds(4.8));
        Assert.Null(quiet.Ended);

        world.Run(TimeSpan.FromSeconds(0.4));
        Assert.Equal(new Ending(EndReason.Lost, Leg.Town, "the connection was lost"), quiet.Ended);
        Assert.Null(other.Ended);
        Assert.False(world.IsIn(1));
        Assert.True(world.IsIn(2));
    }

    // On free land the body outlives its window: the other meets it for half a minute.
    [Fact]
    public void TheBodyOfOneThatIsDroppedOutsideTownStandsForHalfAMinute()
    {
        var (quiet, other) = (new Stub(Going(AtSilo, Pace.Walk)), new Stub(Going(AtSilo, Pace.Walk)));
        var world = new TradeWorld(AtSilo, quiet, other);
        world.Silent(1);

        world.RunUntil(() => quiet.Ended is not null, TimeSpan.FromSeconds(6));
        world.Run(TimeSpan.FromSeconds(29.5));
        Assert.True(world.IsIn(1));

        world.Run(TimeSpan.FromSeconds(1));
        Assert.False(world.IsIn(1));
        Assert.True(world.IsIn(2));
    }

    [Fact]
    public void OneNotLetInForThirtySecondsEndsAndSaysSo()
    {
        var trade = new Stub(Going(AtBoard, Pace.Walk));
        var window = new BotWindow();
        var bot = new TradeBot(window, trade);
        bot.Step(T);
        bot.Step(T + TimeSpan.FromSeconds(29.9));
        Assert.Null(trade.Ended);

        bot.Step(T + TimeSpan.FromSeconds(30));

        Assert.Equal(new Ending(EndReason.NotLetIn, Leg.Town, "no welcome in 30 s"), trade.Ended);
        Assert.Null(trade.Feet);

        // A welcome that comes too late does not stand it in the world.
        window.Take(new Welcome(1, 100, AtBoard, "abc"), T + TimeSpan.FromSeconds(31));
        Assert.Empty(bot.Step(T + TimeSpan.FromSeconds(31)));
        Assert.True(bot.IsGone);
    }

    // A new try is a new evening, and no evening is tried again in silence.
    [Fact]
    public void OnceLostItSendsNothingMoreAlsoWhenItIsWelcomedAgain()
    {
        var trade = new Stub(Going(AtSilo, Pace.Run));
        var bot = Welcomed(trade, out var window);
        Assert.NotEmpty(bot.Step(T));

        bot.Lose();
        window.Take(new Welcome(2, 200, AtBoard, "abc"), T + TimeSpan.FromSeconds(6));

        Assert.Empty(bot.Step(T + TimeSpan.FromSeconds(7)));
        Assert.Equal(EndReason.Lost, trade.Ended!.Reason);
    }

    [Fact]
    public void ToAGoalInsideTheSiloThereIsNoWayAndItIsStuckAfterElevenSeconds()
    {
        var inside = new State(Silo.XCm, Silo.ZCm, 0);
        Assert.Null(FootWay.Between(AtBoard, inside));
        var trade = new Stub(Going(inside, Pace.Run));
        var bot = Welcomed(trade, out _);
        for (var ms = 0; ms <= 10_900; ms += 100)
        {
            bot.Step(T + TimeSpan.FromMilliseconds(ms));
            Assert.False(trade.Feet!.Stuck);
        }

        bot.Step(T + TimeSpan.FromMilliseconds(11_000));

        Assert.Equal(new Feet(AtBoard, There: false, Stuck: true), trade.Feet);
    }

    private static Deed Going(State goal, Pace pace) => new(goal, pace, false, false, WorkWay.Safe, []);

    private static TradeBot Welcomed(ITrade trade, out BotWindow window)
    {
        window = new BotWindow();
        window.Take(new Welcome(1, 100, AtBoard, "abc"), T);
        return new TradeBot(window, trade);
    }

    private static PlayerState StateOf(IReadOnlyList<IMessage> sent) => Assert.IsType<PlayerState>(sent[^1]);

    private static double Apart(State one, State other) => Math.Sqrt(Math.Pow(one.XCm - other.XCm, 2) + Math.Pow(one.ZCm - other.ZCm, 2));

    // Does as the test says, and shows what it was told of its feet.
    private sealed class Stub(Deed deed) : ITrade
    {
        public Deed Deed { get; set; } = deed;

        public Feet? Feet { get; private set; }

        public string Name => "stub";

        public Leg Leg => Leg.Town;

        public Ending? Ended { get; private set; }

        public void Finish(EndReason reason, string detail) => Ended = new Ending(reason, Leg, detail);

        public Deed Decide(BotWindow window, Feet feet, DateTimeOffset now)
        {
            Feet = feet;
            return Deed;
        }
    }

    // Walks to the board, to the silo, and to the board again.
    private sealed class ThereAndBack(Pace pace) : ITrade
    {
        public string Name => "there and back";

        public Leg Leg { get; private set; } = Leg.Town;

        public Ending? Ended { get; private set; }

        public void Finish(EndReason reason, string detail) => Ended = new Ending(reason, Leg, detail);

        public Deed Decide(BotWindow window, Feet feet, DateTimeOffset now)
        {
            if (feet.There && Leg == Leg.Home)
            {
                Finish(EndReason.Paid, "home again");
            }
            else if (feet.There)
            {
                Leg = Leg == Leg.Town ? Leg.Out : Leg.Home;
            }

            return Going(Leg == Leg.Out ? AtSilo : AtBoard, pace);
        }
    }
}
