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
        new("the locker", At(OutpostPlace.Locker, OrderIs.Yours)) { Still = 3 },
        new("the locker is open", Opened(OutpostPlace.Locker)) { Still = 10 },
        new("no shots in town", Combat with { Zone = (byte)Zone.Town, Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.NoShotsInTown) } }) { Still = 9 },
        new("on the way to the silo", new GuiState { Zone = (byte)Zone.FreeLand, Goal = new(GoalIs.Fetch, GuiSide.Ahead, 1_450), ComradeSays = new("Your comrade comes along", "4 m behind", false), Clock = "17:12" }) { Still = 0 },
        new("your comrade falls behind", new GuiState { Zone = (byte)Zone.FreeLand, ComradeSays = new("Your comrade comes along", "60 m behind", true) }) { Still = 0 },
        new("a buoy calls another out", new GuiState { Ore = 450, Zone = (byte)Zone.FreeLand, Word = new(WordKind.BuoyCalls) { Calls = new(LineBuoy, 2) } }) { Still = 2 },
        new("home with ore, the order yours", At(OutpostPlace.Board, OrderIs.Yours) with { Ore = 450 }) { Still = 3 },
        new("the counter with ore", At(OutpostPlace.Counter, OrderIs.Filled) with { Ore = 250 }) { Still = 3 },
        new("a bag with ore", new GuiState { BagOpen = true, Ore = 450, Carried = [ToolInHand, TorchInHand with { Place = GearPlace.None, Chosen = true }] }) { Still = 10 },
        new("the bank", At(OutpostPlace.Bank, OrderIs.Filled)) { Still = 3 },
        new("the bank is open", Opened(OutpostPlace.Bank)) { Still = 10 },
        new("the evening so far", InTownNow with { CellsWh = 29_000, Evening = new(450, 35_000, 2, $"18:04: {SensorText.Name(LineBuoy)} heard you, 40 m to the south of it, with 450 ore.") }) { Still = 0 },
        new("Alt in town", InTownNow with { Ore = 100, CellsWh = 29_000, Suit = new(100, Gametest.Logic.BodyState.Healthy), OtherKeys = GuiMatch.OtherKeys }) { Still = 0 },
    ];

    private static byte LineBuoy => BuoyLine.WithWorld[^1].Id;

    private static GuiState InTownNow => new() { Zone = (byte)Zone.Town, Clock = "18:20" };

    private static GuiState At(OutpostPlace place, OrderIs order, byte taker = 0) => InTownNow with
    {
        CellsWh = 6_000,
        Town = new(place) { Now = Told, Order = order, TakerPlace = taker, Rows = place == OutpostPlace.Locker ? LockerRows : [] },
    };

    private static GuiState Opened(OutpostPlace place)
    {
        var at = At(place, OrderIs.Yours);
        return at with { BagOpen = true, Town = at.Town! with { Open = true } };
    }
}
