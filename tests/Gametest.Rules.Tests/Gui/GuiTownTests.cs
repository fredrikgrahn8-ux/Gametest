using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The outpost on the quiet screen, from what the client was told to what is shown and what E does.
public class GuiTownTests
{
    private const int Me = 7;
    private const int Another = 9;

    private static readonly GuiLimits Limits = GuiLimitsFile.Read();
    private static readonly OutpostNow Told = new(Buyer.HighestPriceWh, 200_000, 0, new(OrderNow.NoOne, 0, 0), Silo.Ore);
    private static readonly OrderNow Filled = new(OrderNow.Filled, FoundryOrder.WantsOre, FoundryOrder.WantsOre);
    private static readonly ThingCarried Tool = new(1, GearThings.TestTool, GearPlace.None);
    private static readonly LockerRow[] Packed = [new(1, ThingKind.Tool, true), new(2, ThingKind.Torch, true)];

    [Fact]
    public void TheBoardOffersTheOrderAndETakesIt()
    {
        var card = Card(At(OutpostPlace.Board));
        Assert.Equal(("E", "Take the order", GuiDo.Town), (card.Key, card.Title, card.Does));
        Assert.Equal([$"{FoundryOrder.WantsOre} ore wanted", "for " + OutpostText.Cells((long)FoundryOrder.WantsOre * FoundryOrder.PriceWh)], card.Facts);
        Assert.True(card.Now);
        Assert.Contains("m to the", card.Why, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOrderThatIsAnothersSaysWhoseAndTakesOreFromAnyone()
    {
        var sees = At(OutpostPlace.Board) with { Outpost = Told with { Order = new(Another, 100, 100) }, Others = [new(Another, 2, 0, 0)] };
        var card = Card(sees);
        Assert.Equal((string.Empty, "Player 2 has the order"), (card.Key, card.Title));
        Assert.Equal([$"{FoundryOrder.WantsOre - 100} ore wanted"], card.Facts);
        Assert.Equal("Anyone can deliver ore to it here.", card.Why);
        Assert.Equal("Another has the order", Card(sees with { Others = [] }).Title);

        // With ore on the back E delivers it, and it is said to whom and who is paid.
        var gives = Card(sees with { Ore = 250 });
        Assert.Equal(("E", "Deliver 100 ore", GuiDo.Town), (gives.Key, gives.Title, gives.Does));
        Assert.Equal(["to Player 2's order", "8.0 cells to them"], gives.Facts);
        Assert.Equal("Player 2 took the order, and is paid. The counter pays you.", gives.Why);
        Assert.Equal("to another's order", Card(sees with { Ore = 250, Others = [] }).Facts[0]);
    }

    [Fact]
    public void OneWhoHasTheOrderDeliversAsMuchAsTheScaleTakes()
    {
        var mine = At(OutpostPlace.Board) with { Outpost = Told with { Order = new(Me, 0, 0) } };
        Assert.Equal((string.Empty, "Your order"), (Card(mine).Key, Card(mine).Title));
        var card = Card(mine with { Ore = 450 });
        Assert.Equal(("E", "Deliver 100 ore"), (card.Key, card.Title));
        Assert.Equal(["for 8.0 cells", $"{FoundryOrder.WantsOre} ore wanted"], card.Facts);
    }

    [Fact]
    public void TheCounterSaysWhatTheBuyerGivesBeforeItIsSold()
    {
        var card = Card(At(OutpostPlace.Counter) with { Ore = 250 });
        Assert.Equal(("E", "Sell 100 ore"), (card.Key, card.Title));
        var (_, wh) = Buyer.Buys(250, Told.TreasuryWh, Told.StoreOre);
        Assert.Equal(["for " + OutpostText.Cells(wh), "60 Wh each"], card.Facts);
        Assert.Equal((string.Empty, "The buyer"), (Card(At(OutpostPlace.Counter)).Key, Card(At(OutpostPlace.Counter)).Title));
    }

    // She buys nothing with nothing. The order takes the ore from anybody until it is filled; after that it is kept, and that
    // is said, so that nobody goes from place to place with it.
    [Fact]
    public void ABuyerWithoutCellsSaysWhatToDoWithTheOreThatIsLeft()
    {
        var dry = At(OutpostPlace.Counter) with { Ore = 250, Outpost = Told with { TreasuryWh = 0, Order = new(Another, 100, 100) } };
        var open = Card(dry);
        Assert.Equal((string.Empty, "The buyer has no cells left"), (open.Key, open.Title));
        Assert.Equal(["the board takes your ore"], open.Facts);
        Assert.Equal($"The order there still wants {FoundryOrder.WantsOre - 100} ore, from anyone.", open.Why);
        var filled = Card(dry with { Outpost = dry.Outpost! with { Order = Filled } });
        Assert.Equal(["you keep your 250 ore"], filled.Facts);
        Assert.Equal("The order is filled too: nobody here takes more ore.", filled.Why);
        Assert.Empty(Card(dry with { Ore = 0 }).Facts);
        Assert.Equal("Deliver your ore at the board", GuiWords.GoalTitle(GuiMatch.StateOf(dry).Goal!.What));
        Assert.Null(GuiMatch.StateOf(dry with { Outpost = dry.Outpost! with { Order = Filled } }).Goal);
    }

    // The place has the key before a thing on the ground beside it, as the server's own order of things is.
    [Fact]
    public void ThePlaceInReachHasTheKeyBeforeAThingOnTheGround()
    {
        var sees = At(OutpostPlace.Counter) with { Ore = 100 };
        sees = sees with { Things = [new ThingSeen(5, sees.XCm, sees.ZCm, CrateRecipeWire.Of(CellThings.Pack))] };
        Assert.Equal(GuiDo.Town, GuiNow.EDoes(Shown(sees)));
    }

    [Fact]
    public void TheOpenLockerHasANumberForEachThingAndNoOtherKeyButTheOneThatClosesIt()
    {
        var closed = At(OutpostPlace.Locker) with { LockerRows = Packed };
        Assert.Equal(("Open your locker", GuiDo.Town), (Card(closed).Title, Card(closed).Does));
        var open = Shown(closed with { RowsOpen = true, Carried = [Tool] });
        Assert.All(open.Where(i => i.Kind != GuiKind.Dots), i => Assert.Equal(GuiKind.Bag, i.Kind));
        Assert.Equal(["E", "1", "2"], open.Where(i => i.Kind == GuiKind.Bag).Select(i => i.Key));
        Assert.Equal(GuiDo.Town, GuiNow.EDoes(open));
        Assert.Equal("0 of 2 go with you", open[0].Facts[0]);

        // Open is for the place in reach: a step away nothing is open.
        Assert.DoesNotContain(Shown(closed with { RowsOpen = true, XCm = 0, ZCm = 0 }), i => i.Kind == GuiKind.Bag);
    }

    [Fact]
    public void TheOpenBankHasThreeNumbersAsTheServerCountsThem()
    {
        var rows = Shown(At(OutpostPlace.Bank) with { RowsOpen = true, CellsWh = 6_000 }).Where(i => i.Kind == GuiKind.Bag).ToList();
        Assert.Equal(["6.0 cells on your account"], rows[0].Facts);
        Assert.Equal(["1", "2", "3"], rows.Skip(1).Select(r => r.Key));
        Assert.Equal([(byte)BankAsk.Deposit, (byte)BankAsk.Cassette, (byte)BankAsk.Pack], rows.Skip(1).Select((_, i) => OutpostText.BankPress(i + 1)!.Ask));
        Assert.Equal(["Hand in a full cell", "Take out a cassette", "Take out a cell pack"], rows.Skip(1).Select(r => r.Title));
        Assert.Equal(GuiWords.Weight(CellThings.Cassette), rows[2].Facts[1]);
    }

    // What one does next, all the way round; at the place itself its card says it.
    [Fact]
    public void TheEveningIsLedFromTheBoardToTheSiloAndBack()
    {
        var town = new ClientSees { WorldAtMs = null, E = EHeld.No, PlayerId = Me, HasOutpost = true, HasSilo = true, XCm = Outpost.XCm, ZCm = Outpost.ZCm, Outpost = Told };
        Assert.Equal("An order waits at the board", Goal(town));
        var mine = town with { Outpost = Told with { Order = new(Me, 0, 0) }, LockerRows = Packed };
        Assert.Equal("Pack at your locker", Goal(mine));
        var packed = mine with { Carried = [Tool] };
        Assert.Equal("Fetch the ore at the silo", Goal(packed));

        // At the silo its own steps are there instead.
        Assert.Null(GuiMatch.StateOf(packed with { XCm = Silo.XCm, ZCm = Silo.ZCm }).Goal);
        Assert.Equal("Deliver your ore at the board", Goal(packed with { Ore = 450, XCm = 0 }));
        Assert.Equal("Sell your ore at the counter", Goal(packed with { Ore = 50, Outpost = Told with { Order = Filled } }));
        Assert.Null(Goal(packed with { Ore = 50, Outpost = Told with { Order = Filled, TreasuryWh = Told.PriceWh - 1 } }));

        // Nobody is sent to a silo that the ledger last said was empty, nor anywhere before the server has told.
        Assert.Null(Goal(packed with { Outpost = mine.Outpost! with { SiloOre = 0 } }));
        Assert.Null(Goal(town with { Outpost = Told with { SiloOre = 0 } }));
        Assert.Null(Goal(town with { Outpost = null }));
        Assert.Null(Goal(town with { HasOutpost = false }));
    }

    // A review, 24 December 2026: the way to the silo went out for good during the walk, since it was counted as learned each
    // time that the bag, another window or a card had taken its place.
    [Fact]
    public void TheWayIsSaidForAsLongAsItIsTheGoalHoweverOftenItHasGone()
    {
        var state = GuiMatch.StateOf(new ClientSees { WorldAtMs = null, E = EHeld.No, PlayerId = Me, HasOutpost = true, XCm = Outpost.XCm, ZCm = Outpost.ZCm, Outpost = Told });
        state = state with { Goal = new(GoalIs.Fetch, GuiSide.Ahead, 1_200) };
        var (showings, learned, now) = (Showings.None, Learned.Nothing, 0L);
        for (var i = 0; i < 5; i++)
        {
            foreach (var bagOpen in new[] { false, true })
            {
                (showings, learned) = showings.Next(GuiNow.Of(state with { BagOpen = bagOpen }, learned, false), now += 5_000, learned);
            }
        }

        // Nor does what an earlier evening has counted take it away.
        foreach (var known in new[] { learned, GuiNow.LearnedOf(state), Learned.Read("9 Fetch the ore at the silo\n") })
        {
            var goal = Assert.Single(GuiNow.Of(state, known, false), i => i.Kind == GuiKind.Steps);
            Assert.Equal(("Fetch the ore at the silo", "ahead of you, 1200 m", string.Empty), (goal.Title, goal.Facts[0], goal.Learns));
        }

        Assert.Equal(0, learned.Times("Fetch the ore at the silo"));
    }

    [Fact]
    public void ABuoyOfTheLineIsNoticedAsTheTwoOfTheWorldAre()
    {
        var buoy = BuoyLine.WithWorld[^1];
        var sees = new ClientSees { WorldAtMs = null, E = EHeld.No, XCm = buoy.XCm - 2_000, ZCm = buoy.ZCm, LooksDegrees = 0, Buoys = [new SensorNotice(buoy.Id, (byte)Channels.Sound)] };
        var notice = Assert.Single(Shown(sees), i => i.Kind == GuiKind.Notice);
        Assert.Equal(GuiSide.Right, notice.Side);
    }

    [Fact]
    public void LooseOreWeighsInTheBagAndTakesItsRoom()
    {
        var bag = Shown(new() { WorldAtMs = null, E = EHeld.No, BagOpen = true, Ore = 450, Carried = [Tool], ChosenSlot = 1 });
        Assert.Equal(["450 ore"], bag.Where(i => i.Facts.Contains(GuiWords.OreWeight(450))).Select(i => i.Title));
        var light = Shown(new() { WorldAtMs = null, E = EHeld.No, BagOpen = true, Carried = [Tool] });
        Assert.NotEqual(light[0].Facts[0], bag[0].Facts[0]);
    }

    [Fact]
    public void OnceAllIsSoldTheEveningIsSummedUpBetweenThePlaces()
    {
        var after = new ClientSees { WorldAtMs = null, E = EHeld.No, HasOutpost = true, XCm = Outpost.XCm, ZCm = Outpost.ZCm + 1_500, Zone = (byte)Zone.Town, Evening = new(450, 35_000, 2, "18:04: a buoy heard you.") };
        Assert.Equal(OutpostPlace.None, Outpost.Nearest(after.XCm, after.ZCm));
        var card = Card(after);
        Assert.Equal((string.Empty, "The evening so far"), (card.Key, card.Title));
        Assert.Equal(["450 ore for 35.0 cells", "noticed twice"], card.Facts);
        Assert.DoesNotContain(Shown(after with { Ore = 50 }), i => i.Title == "The evening so far");
        // Who has ore that nobody has cells for has done what there was to do.
        Assert.Contains(Shown(after with { Ore = 50, Outpost = Told with { TreasuryWh = 0, Order = Filled } }), i => i.Title == "The evening so far");
        Assert.DoesNotContain(Shown(after with { Zone = (byte)Zone.FreeLand }), i => i.Title == "The evening so far");
    }

    [Fact]
    public void WhatTheOutpostTellsIsSaidForFiveSecondsAndABuoysCallOnlyOfAnother()
    {
        var says = new GameSays();
        says.Take(new Told((byte)ToldWhat.Sold, 100, 6_000), Me, Places, 0);
        Assert.Equal("Sold 100 ore", Said(says.Now(4_999)));
        Assert.Null(says.Now(5_000));
        says.Take(new BuoyCalls(1, Me), Me, Places, 6_000);
        Assert.Null(says.Now(6_000));
        says.Take(new BuoyCalls(1, Another), Me, Places, 6_000);
        Assert.Equal("The valley buoy calls", Said(says.Now(6_000)));
    }

    // The old screen (F3) never had lines for the outpost: beside it the quiet screen says only that.
    [Fact]
    public void BesideTheOldScreenOnlyTheOutpostAndTheComradeAreSaid()
    {
        var whole = GuiMatch.StateOf(At(OutpostPlace.Board) with
        {
            Carried = [Tool],
            Suit = new(50, BodyState.Healthy),
            TargetId = Another,
            Others = [new(Another, 2, 0, 0)],
            ComradeSays = GuiWords.AskAlong,
            Word = new(WordKind.Hit, 26),
        });
        var beside = GuiNow.Of(GuiMatch.WithoutOldLines(whole), Learned.Nothing, false);
        Assert.Equal([(GuiKind.Card, "E", "Take the order"), (GuiKind.Self, "T", "Ask your comrade to come along")], beside.Select(i => (i.Kind, i.Key, i.Title)));
        var told = whole with { Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.OrderIsYours) } };
        Assert.Contains(GuiNow.Of(GuiMatch.WithoutOldLines(told), Learned.Nothing, false), i => i.Kind == GuiKind.Word);
        Assert.Empty(GuiNow.Of(GuiMatch.WithoutOldLines(new() { BagOpen = true, Carried = [new(GearThings.TestTool, GearPlace.Tool)], KeysElsewhere = false }), Learned.Nothing, false));
    }

    [Fact]
    public void EveryAnswerHasItsWords()
    {
        foreach (var what in Enum.GetValues<ToldWhat>().Where(w => w != ToldWhat.None))
        {
            Assert.False(string.IsNullOrEmpty(Said(new(WordKind.Deal) { Told = new((byte)what, 1, 1_000) })), $"{what}");
        }
    }

    // The owner's numbers: three things, two facts, and so many words, for one who is new, once known and with Alt.
    [Fact]
    public void NothingAtTheOutpostSaysMoreThanTheOwnersNumbers()
    {
        foreach (var scene in GuiStates.InTown)
        {
            foreach (var (learned, more, most) in new[]
            {
                (Learned.Nothing, false, Limits.CardWordsFirstTimesAtMost),
                (GuiNow.LearnedOf(scene.State), false, Limits.CardWordsKnownAtMost),
                (GuiNow.LearnedOf(scene.State), true, Limits.CardWordsFirstTimesAtMost),
            })
            {
                var items = GuiNow.Of(scene.State, learned, more);
                Assert.True(more || GuiNow.Things(items) <= Limits.ThingsAtMost, scene.Name);
                Assert.All(items.Where(i => i.Kind != GuiKind.Dots), i => Assert.True(i.Words <= most && i.Facts.Count <= 2, $"{scene.Name}: {i.Words} words of {most}: {i.Title}"));
            }
        }
    }

    private static byte Places(int playerId) => playerId == Another ? (byte)2 : (byte)0;

    private static ClientSees At(OutpostPlace place)
    {
        var spot = Outpost.Of(place);
        return new() { WorldAtMs = null, E = EHeld.No, PlayerId = Me, HasOutpost = true, XCm = spot.XCm, ZCm = spot.ZCm, Outpost = Told, Zone = (byte)Zone.Town };
    }

    private static IReadOnlyList<GuiItem> Shown(ClientSees sees) => GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, false);

    private static GuiItem Card(ClientSees sees) => Shown(sees).Single(i => i.Kind == GuiKind.Card);

    private static string? Goal(ClientSees sees) => Shown(sees).SingleOrDefault(i => i.Kind == GuiKind.Steps)?.Title;

    private static string? Said(Word? word) => Assert.Single(GuiNow.Of(new() { Word = word }, Learned.Nothing, false)).Title;
}
