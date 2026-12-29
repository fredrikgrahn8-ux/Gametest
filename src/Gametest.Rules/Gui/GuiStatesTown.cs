using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>The moments at the outpost and between it and the silo, for the tests and the bench.</summary>
public static partial class GuiStates
{
    private static OutpostNow Told => new(Buyer.HighestPriceWh, 200_000, 0, new(OrderNow.NoOne, 0, 0), Gametest.Logic.Work.Silo.Ore);

    private static LockerRow[] LockerRows =>
    [
        new(1, ThingKind.Tool, false), new(2, ThingKind.Torch, true), new(3, ThingKind.Pack, true), new(4, ThingKind.Suit, true),
    ];

    /// <summary>Each of them, in the evening's own order. Made when asked for: the parts of this class have no order among them.</summary>
    public static IReadOnlyList<GuiScene> InTown =>
    [
        new("the way to the board", InTownNow with { Goal = new(GoalIs.TakeOrder, GuiSide.Left, 34) }) { Still = 0 },
        new("the board, the order free", At(OutpostPlace.Board, OrderIs.Free)) { Still = 3 },
        new("the order is yours", At(OutpostPlace.Board, OrderIs.Yours) with { Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.OrderIsYours) } }) { Still = 3 },
        new("the board, the order another's", At(OutpostPlace.Board, OrderIs.Anothers, 2)) { Still = 3 },
        new("the board, another's order and ore for it", At(OutpostPlace.Board, OrderIs.Anothers, 2) with { Ore = 450 }) { Still = 3 },
        new("the locker", At(OutpostPlace.Locker, OrderIs.Yours)) { Still = 3 },
        new("the locker is open", Opened(OutpostPlace.Locker)) { Still = 10 },
        new("no shots in town", Combat with { Zone = (byte)Zone.Town, Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.NoShotsInTown) } }) { Still = 9 },
        new("on the way to the silo", new GuiState { Zone = (byte)Zone.FreeLand, Goal = new(GoalIs.Fetch, GuiSide.Ahead, 1_450), ComradeSays = new("Your comrade comes along", "4 m behind", false), Clock = "17:12" }) { Still = 0 },
        new("your comrade falls behind", new GuiState { Zone = (byte)Zone.FreeLand, ComradeSays = new("Your comrade comes along", "60 m behind", true) }) { Still = 0 },
        new("a buoy calls another out", new GuiState { Ore = 450, Zone = (byte)Zone.FreeLand, Word = new(WordKind.BuoyCalls) { Calls = new(LineBuoy, 2) } }) { Still = 2 },
        new("a line of buoys ahead", new GuiState { Zone = (byte)Zone.FreeLand, Word = new(WordKind.BuoysAhead), Goal = new(GoalIs.Fetch, GuiSide.Ahead, 700) }) { Still = 0 },
        new("no buoy notices you", new GuiState { Zone = (byte)Zone.FreeLand, Ore = 450, Unnoticed = new(LineBuoy, GuiSide.Right, 44), Goal = new(GoalIs.Deliver, GuiSide.Ahead, 620) }) { Still = 2 },
        new("home with ore, the order yours", At(OutpostPlace.Board, OrderIs.Yours) with { Ore = 450 }) { Still = 3 },
        new("the counter with ore", At(OutpostPlace.Counter, OrderIs.Filled) with { Ore = 250 }) { Still = 3 },
        new("another's order is delivered to", At(OutpostPlace.Board, OrderIs.Anothers, 2) with { Ore = 350, Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.DeliveredFor, 100, 8_000, 500, 2), Place = 2 } }) { Still = 3 },
        new("your order is delivered to", InTownNow with { Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.DeliveredForYou, 100, 8_000, 500, 2), Place = 2 } }) { Still = 3 },
        new("the counter, no cells left, the order open", Dry(OrderIs.Yours, new(7, 500, 500))) { Still = 3 },
        new("the counter, no cells left, the order filled", Dry(OrderIs.Filled, new(OrderNow.Filled, 600, 600))) { Still = 3 },
        new("a bag with ore", new GuiState { BagOpen = true, Ore = 450, Carried = [ToolInHand, TorchInHand with { Place = GearPlace.None }], ChosenSlot = 0 }) { Still = 10 },
        new("the bank", At(OutpostPlace.Bank, OrderIs.Filled)) { Still = 3 },
        new("the bank is open", Opened(OutpostPlace.Bank)) { Still = 10 },
        new("the evening so far", InTownNow with { CellsWh = 29_000, Evening = new(450, 35_000, 2, $"18:04: {SensorText.Name(LineBuoy)} heard you, 40 m to the south of it, with 450 ore.") }) { Still = 0 },
        new("Alt in town", InTownNow with { Ore = 100, CellsWh = 29_000, Suit = new(100, Gametest.Logic.BodyState.Healthy), Walks = true, OtherKeys = GuiMatch.OtherKeys }) { Still = 0 },
        new("X goes over to the walk, and a buoy calls", new GuiState { Zone = (byte)Zone.FreeLand, Word = new(WordKind.BuoyCalls) { Calls = new(LineBuoy, 2) }, Walks = true, PaceChanged = true, Goal = new(GoalIs.Fetch, GuiSide.Ahead, 700) }) { Still = 2 },
    ];

    private static byte LineBuoy => BuoyLine.WithWorld[^1].Id;

    private static GuiState InTownNow => new() { Zone = (byte)Zone.Town, Clock = "18:20" };

    private static GuiState At(OutpostPlace place, OrderIs order, byte taker = 0) => InTownNow with
    {
        CellsWh = 6_000,
        Town = new(place) { Now = Told, Order = order, TakerPlace = taker, Rows = place == OutpostPlace.Locker ? LockerRows : [] },
    };

    private static GuiState Dry(OrderIs order, OrderNow now)
    {
        var at = At(OutpostPlace.Counter, order) with { Ore = 250 };
        return at with { Town = at.Town! with { Now = Told with { TreasuryWh = 0, Order = now } } };
    }

    private static GuiState Opened(OutpostPlace place)
    {
        var at = At(place, OrderIs.Yours);
        return at with { BagOpen = true, Town = at.Town! with { Open = true } };
    }
}
