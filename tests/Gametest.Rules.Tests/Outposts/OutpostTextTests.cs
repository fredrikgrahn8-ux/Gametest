using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class OutpostTextTests
{
    [Theory]
    [InlineData(0, "0.0 cells")]
    [InlineData(6_000, "6.0 cells")]
    [InlineData(11_500, "11.5 cells")]
    [InlineData(3_465, "3.47 cells")]
    [InlineData(35, "0.04 cells")]
    [InlineData(4, "0.0 cells")]
    [InlineData(20_050, "20.05 cells")]
    public void CellsAreToldInCellsAndNotInWattHours(long wh, string words) => Assert.Equal(words, OutpostText.Cells(wh));

    [Theory]
    [InlineData(0, 0, "")]
    [InlineData(450, 0, "ore 450, 18.0 kg")]
    [InlineData(77, 0, "ore 77, 3.1 kg")]
    [InlineData(0, 6_000, "6.0 cells")]
    [InlineData(350, 6_000, "ore 350, 14.0 kg, 6.0 cells")]
    public void WhatOneHasIsOneLine(int ore, long wh, string words) => Assert.Equal(words, OutpostText.PurseLine(ore, wh));

    [Fact]
    public void TheCounterTellsThePriceItsReasonHerCellsAndWhatEDoes()
    {
        Assert.Equal(
            ["THE BUYER gives 60 Wh for one ore", "because her store is empty; she gives 5 less for each 100 she gets", "her cells: 20.0 cells", "E: sell 100 ore for 6.0 cells"],
            OutpostText.Card(OutpostPlace.Counter, new OutpostNow(60, 20_000, 0), 1, 450));
        Assert.Equal(
            ["THE BUYER gives 45 Wh for one ore", "because she has 300 ore lying already: 5 less for each full 100", "her cells: 3.5 cells", "E: sell 77 ore for 3.47 cells"],
            OutpostText.Card(OutpostPlace.Counter, new OutpostNow(45, 3_500, 300), 1, 450));
    }

    [Theory]
    [InlineData(35, 450, "her cells are gone: she does not buy")]
    [InlineData(3_500, 0, "you carry no ore")]
    public void TheCounterSaysWhyNothingCanBeSold(long treasury, int ore, string last) =>
        Assert.Equal(last, OutpostText.Card(OutpostPlace.Counter, new OutpostNow(45, treasury, 300), 1, ore)[^1]);

    [Fact]
    public void NowhereThereIsNoCard()
    {
        Assert.Empty(OutpostText.Card(OutpostPlace.None, new OutpostNow(60, 20_000, 0), 1, 1));
        Assert.Empty(OutpostText.Card(OutpostPlace.Counter, null, 1, 1));
        Assert.Null(OutpostText.Press(OutpostPlace.None, null, 1));
        Assert.Equal(new SellOre(), OutpostText.Press(OutpostPlace.Counter, null, 1));
    }

    [Fact]
    public void EveryAnswerHasWords()
    {
        foreach (var what in Enum.GetValues<ToldWhat>().Where(w => w != ToldWhat.None))
        {
            Assert.NotEqual("", OutpostText.Line(new Told((byte)what)));
        }

        Assert.Equal("sold 100 ore for 5.5 cells", OutpostText.Line(new Told((byte)ToldWhat.Sold, 100, 5_500)));
        Assert.Equal("outpost: player 3 sold 100 ore for 5.5 cells", OutpostText.LogLine(3, new Told((byte)ToldWhat.Sold, 100, 5_500)));
    }

    [Fact]
    public void TheMessagesGoAndComeBack()
    {
        Assert.Equal(new SellOre(), Codec.Decode(Codec.Encode(new SellOre())));
        Assert.Equal(new OutpostNow(45, 3_500, 300), Codec.Decode(Codec.Encode(new OutpostNow(45, 3_500, 300))));
        Assert.Equal(new Told(6, 100, 5_500), Codec.Decode(Codec.Encode(new Told(6, 100, 5_500))));
        var backpack = (BackpackNow)Codec.Decode(Codec.Encode(new BackpackNow([], 0, Ore: 450, CellsWh: 6_000)));
        Assert.Equal((450, 6_000L), (backpack.Ore, backpack.CellsWh));
    }

    private static IReadOnlyList<string> Board(OrderNow order, int ore, long siloOre = 1_000) =>
        OutpostText.Card(OutpostPlace.Board, new OutpostNow(60, 20_000, 0, order, siloOre), 1, ore);

    [Fact]
    public void TheBoardTellsWhatIsWantedWhyAndWhere() =>
        Assert.Equal(
            [
                "ORDER: the foundry wants 600 ore, 80 Wh for each, 48.0 cells in all",
                "because its furnace takes 600 to be lit, and its store holds 0:",
                "the harvester in the valley fell silent with its silo full, 790 m to the north-east, past the buoy",
                "no one has taken it",
                "E: take the order",
            ],
            Board(new OrderNow(OrderNow.NoOne, 0, 0), 0));

    [Theory]
    [InlineData(1, 0, 450, "it is yours: 0 delivered, 600 short", "E: deliver 100 ore for 8.0 cells")]
    [InlineData(1, 550, 450, "it is yours: 550 delivered, 50 short", "E: deliver 50 ore for 4.0 cells")]
    [InlineData(1, 100, 0, "it is yours: 100 delivered, 500 short", "you carry no ore")]
    [InlineData(2, 100, 450, "player 2 has taken it: 100 delivered, 500 short", "E: deliver 100 ore: this goes to player 2's order, and 8.0 cells to player 2")]
    [InlineData(2, 100, 0, "player 2 has taken it: 100 delivered, 500 short", "you carry no ore")]
    [InlineData(-1, 600, 50, "the order is filled", "")]
    [InlineData(0, 100, 50, "no one has it: 100 delivered, 500 short", "E: take the order")]
    public void TheBoardTellsHowTheOrderStandsAndWhatEDoes(int taker, int delivered, int ore, string stands, string press)
    {
        var card = Board(new OrderNow(taker, delivered, delivered), ore);

        Assert.Equal((stands, press), (card[3], card[4]));
    }

    [Fact]
    public void TheBecauseIsTrueOfTheStoreAsItFills()
    {
        Assert.Equal("because its furnace takes 600 to be lit, and its store holds 100:", Board(new OrderNow(1, 100, 100), 1)[1]);
        Assert.Equal("because its furnace takes 600 to be lit: it has them now, and burns", Board(new OrderNow(-1, 600, 600), 1)[1]);
    }

    [Fact]
    public void EAtTheBoardTakesTheOrderAndThenDelivers()
    {
        static OutpostNow Now(int taker) => new(60, 20_000, 0, new OrderNow(taker, 0, 0));

        Assert.Equal(new TakeOrder(), OutpostText.Press(OutpostPlace.Board, Now(OrderNow.NoOne), 1));
        Assert.Equal(new DeliverOre(1), OutpostText.Press(OutpostPlace.Board, Now(1), 1));
        Assert.Equal(new DeliverOre(2), OutpostText.Press(OutpostPlace.Board, Now(2), 1));
        Assert.Equal(new TakeOrder(), OutpostText.Press(OutpostPlace.Board, Now(OrderNow.Filled), 1));
        Assert.Equal(new TakeOrder(), OutpostText.Press(OutpostPlace.Board, null, 1));
        Assert.Empty(OutpostText.Card(OutpostPlace.Board, new OutpostNow(60, 20_000, 0), 1, 1));
    }

    [Theory]
    [InlineData(1, 0, -160_000, "your order: its ore lies in the harvester's silo, 600 m to the north-east")]
    [InlineData(2, 0, -160_000, "player 2's order: its ore lies in the harvester's silo, 600 m to the north-east")]
    [InlineData(2, 500, -120_000, "player 2's order: bring the ore to the board, 600 m to the west")]
    [InlineData(2, 500, -180_000, "")]
    [InlineData(OrderNow.NoOne, 0, -160_000, "")]
    [InlineData(OrderNow.Filled, 0, -160_000, "")]
    public void OutsideTownTheOrderSaysWhoseItIsAndWhereItLeads(int taker, int ore, int xCm, string line) =>
        Assert.Equal(line, OutpostText.WayLine(new OrderNow(taker, 0, 0), 1, ore, xCm, 33_000));

    [Fact]
    public void AtTheSiloAndUnreadTheOrderSaysNoWay()
    {
        Assert.Equal("", OutpostText.WayLine(null, 1, 0, -160_000, 33_000));
        Assert.Equal("", OutpostText.WayLine(new OrderNow(1, 0, 0), 1, 0, Gametest.Logic.Work.Silo.XCm + 2_000, Gametest.Logic.Work.Silo.ZCm));
        Assert.NotEqual("", OutpostText.WayLine(new OrderNow(1, 0, 0), 1, 0, Gametest.Logic.Work.Silo.XCm + 3_000, Gametest.Logic.Work.Silo.ZCm));
    }

    [Fact]
    public void AHalfDeliveryIsTold()
    {
        Assert.Equal("delivered 100 ore for 8.0 cells: 300 short", OutpostText.Line(new Told((byte)ToldWhat.Delivered, 100, 8_000, 300)));
        Assert.Equal("delivered 100 ore for 8.0 cells: the order is filled", OutpostText.Line(new Told((byte)ToldWhat.Delivered, 100, 8_000)));
        Assert.Equal("delivered 100 ore to player 2's order: 8.0 cells to player 2, 300 short", OutpostText.Line(new Told((byte)ToldWhat.DeliveredFor, 100, 8_000, 300, 2)));
        Assert.Equal("player 3 delivered 50 ore to your order: 4.0 cells to you, the order is filled", OutpostText.Line(new Told((byte)ToldWhat.DeliveredForYou, 50, 4_000, 0, 3)));
        Assert.Equal("the order is player 2's now: nothing delivered, press again to deliver to it", OutpostText.Line(new Told((byte)ToldWhat.OrderIsNow, Player: 2)));
    }

    [Fact]
    public void TheOrdersMessagesGoAndComeBack()
    {
        Assert.Equal(new TakeOrder(), Codec.Decode(Codec.Encode(new TakeOrder())));
        Assert.Equal(new DeliverOre(7), Codec.Decode(Codec.Encode(new DeliverOre(7))));
        Assert.Equal(new Told(14, 100, 8_000, 300, 7), Codec.Decode(Codec.Encode(new Told(14, 100, 8_000, 300, 7))));
        Assert.Equal(new OrderNow(2, 100, 100), Codec.Decode(Codec.Encode(new OrderNow(2, 100, 100))));
        var now = new OutpostNow(45, 3_500, 300, new OrderNow(2, 100, 100), 900);
        Assert.Equal(now, Codec.Decode(Codec.Encode(now)));
    }

    private static ThingSeen Thing(int id, CrateRecipe recipe) => new(id, 0, 0, CrateRecipeWire.Of(recipe));

    [Fact]
    public void TheLockersRowsKeepTheirNumbersWhenAThingGoesOut()
    {
        var before = OutpostText.LockerRows(new LockerNow([Thing(11, GearThings.TestTool), Thing(12, GearThings.CuttingTorch), Thing(13, CellThings.Pack)]), []);
        var after = OutpostText.LockerRows(new LockerNow([Thing(11, GearThings.TestTool), Thing(13, CellThings.Pack)]), [Thing(12, GearThings.CuttingTorch)]);

        Assert.Equal(before.Select(r => r.ThingId), after.Select(r => r.ThingId));
        Assert.Equal(
            [
                "YOUR LOCKER: 1 of 2 go with you",
                "1: breaching tool, in the locker (stops the lock's countdown)",
                "2: cutting torch, with you (cools and braces the cut)",
                "3: cell pack, in the locker (lights the lamp)",
                "E: close",
            ],
            OutpostText.LockerCard(after, open: true));
        Assert.Equal(["YOUR LOCKER", "what you leave in it stays yours", "E: open"], OutpostText.LockerCard(after, open: false));
        Assert.Equal(new MoveLocker(11, true), OutpostText.LockerPress(after, 1));
        Assert.Equal(new MoveLocker(12, false), OutpostText.LockerPress(after, 2));
        Assert.Null(OutpostText.LockerPress(after, 0));
        Assert.Null(OutpostText.LockerPress(after, 4));
        Assert.Empty(OutpostText.LockerRows(null, []));
    }

    [Fact]
    public void ForAMomentAThingToldInBothPlacesHasOneRow() =>
        Assert.Single(OutpostText.LockerRows(new LockerNow([Thing(11, GearThings.TestTool)]), [Thing(11, GearThings.TestTool)]));

    [Fact]
    public void TheLockersMessagesGoAndComeBack()
    {
        Assert.Equal(new MoveLocker(11, true), Codec.Decode(Codec.Encode(new MoveLocker(11, true))));
        var now = (LockerNow)Codec.Decode(Codec.Encode(new LockerNow([Thing(11, GearThings.TestTool)])));
        Assert.Equal(Thing(11, GearThings.TestTool), Assert.Single(now.Things));
        Assert.Equal("two things go with you: put one back first", BackpackText.Refusal((byte)ThingRefusal.EnoughAlong));
    }

    [Theory]
    [InlineData(1_000, "the harvester in the valley fell silent with its silo full, 790 m to the north-east, past the buoy")]
    [InlineData(100, "the harvester in the valley fell silent, and its silo still holds 100, 790 m to the north-east, past the buoy")]
    [InlineData(0, "the harvester in the valley fell silent, and its silo has been emptied, 790 m to the north-east, past the buoy")]
    public void TheBoardTellsWhatTheSiloReallyHolds(long siloOre, string line) =>
        Assert.Equal(line, Board(new OrderNow(OrderNow.NoOne, 0, 0), 0, siloOre)[2]);

    [Fact]
    public void WhatTheBoardTellsOfTheSiloIsTheLedgers()
    {
        var world = new OutpostWorld();
        var cell = world.Cell();
        world.Join(cell, 1, 0, OutpostWorld.At(OutpostPlace.Board));
        Assert.Equal(1_000, Assert.Single(cell.OutpostToTell()).Message.SiloOre);

        world.Join(cell, 2, 900);

        Assert.All(cell.OutpostToTell(), t => Assert.Equal(100, t.Message.SiloOre));
    }
}
