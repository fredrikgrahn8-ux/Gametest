using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// The words for the outpost, in the quiet screen's way: a title, at most two facts under it, and a sentence or two for one
/// who is new. The AI's draft of 24 December 2026; what they say is what <see cref="OutpostText"/> says at more length.
/// </summary>
public static partial class GuiWords
{
    /// <summary>What E does at a board where no one has the order.</summary>
    public const string TakeOrder = "Take the order";

    /// <summary>The player's order, with no ore to deliver.</summary>
    public const string YourOrder = "Your order";

    /// <summary>The order is filled.</summary>
    public const string OrderFilled = "The order is filled";

    /// <summary>The counter, with nothing to sell.</summary>
    public const string TheBuyer = "The buyer";

    /// <summary>She cannot pay.</summary>
    public const string BuyerIsOut = "The buyer has no cells left";

    /// <summary>What E does at the locker.</summary>
    public const string OpenLocker = "Open your locker";

    /// <summary>The heading of the open locker.</summary>
    public const string YourLocker = "Your locker";

    /// <summary>What E does at the bank.</summary>
    public const string OpenBank = "Open the bank";

    /// <summary>The heading of the open bank.</summary>
    public const string TheBank = "The bank";

    /// <summary>What the locker is.</summary>
    public const string LockerWhy = "Choose what to bring. What you leave stays yours.";

    /// <summary>What the bank is.</summary>
    public const string BankWhy = "Hand in a full cell: its charge is on your account, and weighs nothing.";

    /// <summary>What the numbers do in the open locker and the open bank.</summary>
    public const string RowsWhy = "Press a number. [E] closes it.";

    /// <summary>Where a thing in the locker's list is.</summary>
    public const string WithYou = "with you";

    /// <summary>The same.</summary>
    public const string InLocker = "in the locker";

    /// <summary>What the key T does, said when one begins to play beside another window.</summary>
    public static ComradeSays AskAlong { get; } = new("Ask your comrade to come along", string.Empty, true) { Key = "T" };

    /// <summary>The way to the silo as one stands at the board.</summary>
    private static readonly string ToTheSilo = WorkedOutWay();

    /// <summary>"400 ore wanted".</summary>
    public static string Wanted(int ore) => Text($"{ore} ore wanted");

    /// <summary>"for 32.0 cells".</summary>
    public static string For(long wh) => "for " + OutpostText.Cells(wh);

    /// <summary>"6.0 cells on your account".</summary>
    public static string OnAccount(long wh) => OutpostText.Cells(wh) + " on your account";

    /// <summary>Where the ore is, by what the ledger has in the silo.</summary>
    public static string OrderWhy(long siloOre) => "The foundry's store is empty. " + (siloOre > 0
        ? Text($"A silo {ToTheSilo} holds {siloOre} ore.")
        : $"The silo {ToTheSilo} has been emptied.");

    /// <summary>What to do for one's own order.</summary>
    public static string YourOrderWhy(long siloOre) => siloOre > 0
        ? $"Open the silo {ToTheSilo}, and carry the ore here."
        : $"The silo {ToTheSilo} has been emptied.";

    /// <summary>"Deliver 100 ore".</summary>
    public static string Deliver(int ore) => Text($"Deliver {ore} ore");

    /// <summary>What a delivery gives.</summary>
    public static string DeliverWhy { get; } = Text($"At most {Ore.MostPerWeighing} at a time. The cells go to your account at the bank.");

    /// <summary>"Player 2 has the order".</summary>
    public static string AnotherHasOrder(byte place) => place == 0 ? "Another has the order" : Text($"Player {place} has the order");

    /// <summary>What is left for one who has not the order, or when it is filled.</summary>
    public const string SellInstead = "Your ore can be sold at the counter.";

    /// <summary>"Sell 100 ore".</summary>
    public static string Sell(int ore) => Text($"Sell {ore} ore");

    /// <summary>"60 Wh each".</summary>
    public static string PriceEach(int wh) => Text($"{wh} Wh each");

    /// <summary>"60 Wh for one ore".</summary>
    public static string PriceForOne(int wh) => Text($"{wh} Wh for one ore");

    /// <summary>What moves her price.</summary>
    public static string SellWhy { get; } =
        Text($"At most {Ore.MostPerWeighing} at a time. The more ore she has, the less she gives, down to {Buyer.LowestPriceWh} Wh.");

    /// <summary>The counter without ore.</summary>
    public const string BuyerWhy = "She buys ore for cells. Come back when you carry some.";

    /// <summary>"1 of 2 go with you".</summary>
    public static string GoAlong(int along) => Text($"{along} of {Locker.MostAlong} go with you");

    /// <summary>What a thing in the locker is good for on the way, or null.</summary>
    public static string? GoodFor(ThingKind kind) => kind switch
    {
        ThingKind.Tool => "stops the lock's countdown",
        ThingKind.Torch => "frees a jammed cut",
        ThingKind.Pack => "lights the lamp",
        ThingKind.Suit => "takes hits",
        _ => null,
    };

    /// <summary>What each number does at the bank, in the order of <see cref="BankAsk"/>.</summary>
    public static IReadOnlyList<(string Title, IReadOnlyList<string> Facts)> BankRows { get; } =
    [
        ("Hand in a full cell", []),
        ("Take out a cassette", ["10 cells", Weight(CellThings.Cassette)]),
        ("Take out a cell pack", ["1 cell", Weight(CellThings.Pack)]),
    ];

    /// <summary>"450 ore", as a line of the bag.</summary>
    public static string LooseOre(int ore) => Text($"{ore} ore");

    /// <summary>"18.0 kg".</summary>
    public static string OreWeight(int ore) =>
        Text($"{Ore.WeightG(ore) / GramsPerKilogram}.{Ore.WeightG(ore) % GramsPerKilogram / GramsPerTenthKilogram} kg");

    /// <summary>The evening so far.</summary>
    public const string EveningSoFar = "The evening so far";

    /// <summary>"no buoy noticed you" or "noticed 2 times".</summary>
    public static string NoticedTimes(int times) => times switch
    {
        0 => "no buoy noticed you",
        1 => "noticed once",
        2 => "noticed twice",
        _ => Text($"noticed {times} times"),
    };

    /// <summary>What there is to do next.</summary>
    public static string GoalTitle(GoalIs goal) => goal switch
    {
        GoalIs.TakeOrder => "An order waits at the board",
        GoalIs.Pack => "Pack at your locker",
        GoalIs.Fetch => "Fetch the ore at the silo",
        GoalIs.Deliver => "Deliver your ore at the board",
        _ => "Sell your ore at the counter",
    };

    /// <summary>The zone in two or three words, for Alt; null for a world without.</summary>
    public static (string Title, string Fact)? ZoneIs(byte? zone) => zone switch
    {
        (byte)Zone.Town => ("In town", "no shots here"),
        (byte)Zone.FreeLand => ("Free land", "no one comes to help"),
        _ => null,
    };

    /// <summary>What came of a press at the outpost, or null when it has no words.</summary>
    private static (string Title, IReadOnlyList<string> Facts, string? Why)? Deal(Told? told) => (ToldWhat?)told?.What switch
    {
        ToldWhat.NoShotsInTown => ("No shots in town", [], null),
        ToldWhat.OutOfReach => ("Too far away", ["step closer"], null),
        ToldWhat.OneAtATime => ("One deal at a time", ["wait a moment"], null),
        ToldWhat.NoOre => ("You carry no ore", [], null),
        ToldWhat.BuyerIsOut => (BuyerIsOut, [], null),
        ToldWhat.Sold => (Text($"Sold {told!.Ore} ore"), [For(told.Wh)], null),
        ToldWhat.OrderIsYours => ("The order is yours", [], $"Pack at your locker. The silo is {ToTheSilo}."),
        ToldWhat.OrderIsTaken => ("Another has taken the order", [], SellInstead),
        ToldWhat.OrderIsFilled => (OrderFilled, [], SellInstead),
        ToldWhat.TakeItFirst => ("Take the order first", [], null),
        ToldWhat.Delivered => (Text($"Delivered {told!.Ore} ore"), [For(told.Wh), told.StillShort > 0 ? Text($"{told.StillShort} still wanted") : "the order is filled"], null),
        ToldWhat.OrderIsBack => ("The order is on the board again", ["you were away too long"], null),
        ToldWhat.LedgerSaidNo => ("Nothing changed hands", ["try again"], null),
        _ => null,
    };

    /// <summary>A buoy's call to all who are near it.</summary>
    private static (string Title, IReadOnlyList<string> Facts, string? Why)? Calls(BuoyCalls? call) => call is null ? null
        : (Capital(SensorText.Name(call.SensorId)) + " calls", ["it notices another"], "All who are near it hear that.");

    private static string WorkedOutWay()
    {
        var board = Outpost.Of(OutpostPlace.Board);
        var (east, south) = (Silo.XCm - board.XCm, Silo.ZCm - board.ZCm);
        var metres = Cell.DistanceCm(new State(0, 0, 0), new State(east, south, 0)) / CentimetresPerMetre;
        return Text($"{(metres + 5) / 10 * 10} m to the {Gametest.Logic.Helmet.Compass(east, south)}");
    }
}
