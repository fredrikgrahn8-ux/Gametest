using System.Globalization;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words on screen for the outpost: plain values, worked out here so that every interface says the same.</summary>
public static class OutpostText
{
    /// <summary>The zone, always shown: "TOWN: no shots here" or "FREE LAND: no one comes"; empty in a world without zones.</summary>
    /// <param name="zone">The zone of the newest <see cref="You"/>, or null.</param>
    /// <returns>The line.</returns>
    public static string ZoneLine(byte? zone) => zone switch
    {
        (byte)Zone.Town => "TOWN: no shots here",
        (byte)Zone.FreeLand => "FREE LAND: no one comes",
        _ => "",
    };

    /// <summary>The zone's name in lower case, for a log: "town" or "free land"; empty for none.</summary>
    /// <param name="zone">The zone, or null.</param>
    /// <returns>The name.</returns>
    public static string ZoneName(byte? zone) => zone switch
    {
        (byte)Zone.Town => "town",
        (byte)Zone.FreeLand => "free land",
        _ => "",
    };

    /// <summary>The name on a place's box.</summary>
    /// <param name="place">The place.</param>
    /// <returns>"board", "counter", "locker" or "gate"; empty for none.</returns>
    public static string Name(OutpostPlace place) => place switch
    {
        OutpostPlace.Board => "board",
        OutpostPlace.Counter => "counter",
        OutpostPlace.Locker => "locker",
        OutpostPlace.Gate => "gate",
        OutpostPlace.Bank => "bank",
        _ => "",
    };

    /// <summary>What a press came to; empty for a word this client does not know.</summary>
    /// <param name="told">The server's answer.</param>
    /// <returns>The line.</returns>
    public static string Line(Told told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return (ToldWhat)told.What switch
        {
            ToldWhat.NoShotsInTown => "no shots in town",
            ToldWhat.OutOfReach => "too far away: come closer",
            ToldWhat.OneAtATime => "one deal at a time: wait a moment",
            ToldWhat.NoOre => "you carry no ore",
            ToldWhat.BuyerIsOut => "the buyer has no cells left: she does not buy",
            ToldWhat.Sold => Said($"sold {told.Ore} ore for {Cells(told.Wh)}"),
            ToldWhat.OrderIsYours => "the order is yours",
            ToldWhat.OrderIsTaken => "another has taken the order",
            ToldWhat.OrderIsFilled => "the order is filled",
            ToldWhat.TakeItFirst => "take the order first",
            ToldWhat.Delivered => Said($"delivered {told.Ore} ore for {Cells(told.Wh)}: {Short(told)}"),
            ToldWhat.DeliveredFor => Said($"delivered {told.Ore} ore to player {told.Player}'s order: {Cells(told.Wh)} to player {told.Player}, {Short(told)}"),
            ToldWhat.DeliveredForYou => Said($"player {told.Player} delivered {told.Ore} ore to your order: {Cells(told.Wh)} to you, {Short(told)}"),
            ToldWhat.OrderIsNow => Said($"the order is player {told.Player}'s now: nothing delivered, press again to deliver to it"),
            ToldWhat.OrderIsBack => "gone too long: the order hangs on the board again",
            ToldWhat.LedgerSaidNo => "nothing changed hands: try again",
            _ => "",
        };
    }

    private static string Short(Told told) => told.StillShort > 0 ? Said($"{told.StillShort} short") : "the order is filled";

    /// <summary>What a buoy's call says to those near it: "line buoy 7 calls: it notices player 2".</summary>
    /// <param name="call">The call.</param>
    /// <returns>The line.</returns>
    public static string Line(BuoyCalls call)
    {
        ArgumentNullException.ThrowIfNull(call);
        return Said($"{SensorText.Name(call.SensorId)} calls: it notices player {call.PlayerId}");
    }

    /// <summary>
    /// Some cells in words: "6.0 cells", "5.5 cells", "3.47 cells". One cell is 1000 Wh; two decimals, rounded half up, and
    /// the second left out when it is 0.
    /// </summary>
    /// <param name="wh">The watt-hours, 0 or more.</param>
    /// <returns>The words.</returns>
    public static string Cells(long wh)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(wh);
        var hundredths = (wh + 5) / 10;
        var second = hundredths % 10;
        return Said($"{hundredths / 100}.{hundredths / 10 % 10}{(second == 0 ? "" : second.ToString(CultureInfo.InvariantCulture))} cells");
    }

    /// <summary>What the player has of ore and cells: "ore 450, 18.0 kg", "6.0 cells", or both with a comma; empty for neither.</summary>
    /// <param name="ore">The ore carried, 0 or more.</param>
    /// <param name="cellsWh">The cells in Wh, 0 or more.</param>
    /// <returns>The line.</returns>
    public static string PurseLine(int ore, long cellsWh)
    {
        var tenths = (Ore.WeightG(ore) + 50) / 100;
        var carried = ore > 0 ? Said($"ore {ore}, {tenths / 10}.{tenths % 10} kg") : "";
        var owned = cellsWh > 0 ? Cells(cellsWh) : "";
        return carried.Length > 0 && owned.Length > 0 ? $"{carried}, {owned}" : carried + owned;
    }

    /// <summary>
    /// What stands at a place a hand reaches, for the player: a title, what there is to know, and last what E does now. Empty
    /// for no place, and until the server has told of the outpost.
    /// </summary>
    /// <param name="place">The place (<see cref="Gametest.Logic.Outposts.Outpost.Nearest"/>).</param>
    /// <param name="now">The newest of the outpost, or null.</param>
    /// <param name="playerId">The player.</param>
    /// <param name="ore">The ore the player carries.</param>
    /// <returns>The lines, top to bottom.</returns>
    public static IReadOnlyList<string> Card(OutpostPlace place, OutpostNow? now, int playerId, int ore) =>
        place switch
        {
            _ when now is null => [],
            OutpostPlace.Board when now.Order is { } order => Board(order, now.SiloOre, playerId, ore),
            OutpostPlace.Counter => Counter(now, ore),
            _ => [],
        };

    /// <summary>
    /// The rows of the player's locker: what lies in it and what the player carries, by id, so that a thing keeps its number
    /// when it goes in or out.
    /// </summary>
    /// <param name="locker">The newest of the locker, or null.</param>
    /// <param name="carried">What the player carries.</param>
    /// <returns>Each thing, and whether it lies in the locker; none until the server has told.</returns>
    public static IReadOnlyList<LockerRow> LockerRows(LockerNow? locker, IReadOnlyList<ThingSeen> carried)
    {
        ArgumentNullException.ThrowIfNull(carried);
        return locker is null
            ? []
            : [.. locker.Things.Select(t => new LockerRow(t.Id, KindOf(t), true))
                .Concat(carried.Where(c => locker.Things.All(t => t.Id != c.Id)).Select(c => new LockerRow(c.Id, KindOf(c), false)))
                .OrderBy(r => r.ThingId)];
    }

    /// <summary>What stands at the locker: closed, what E does; open, each row with its key.</summary>
    /// <param name="rows">The rows (<see cref="LockerRows"/>).</param>
    /// <param name="open">Whether the player has opened it.</param>
    /// <returns>The lines, top to bottom.</returns>
    public static IReadOnlyList<string> LockerCard(IReadOnlyList<LockerRow> rows, bool open)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (!open)
        {
            return ["YOUR LOCKER", "what you leave in it stays yours", "E: open"];
        }

        var along = rows.Count(r => !r.InLocker);
        return
        [
            Said($"YOUR LOCKER: {along} of {Locker.MostAlong} go with you"),
            .. rows.Select((r, i) => Said($"{i + 1}: {CrateLook.Name(r.Kind)}, {(r.InLocker ? "in the locker" : "with you")}{Use(r.Kind)}")),
            "E: close",
        ];
    }

    /// <summary>What the number key of a row asks for: out when it lies in the locker, else in.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="key">The number pressed, counted from 1.</param>
    /// <returns>The message, or null for a number without a row.</returns>
    public static MoveLocker? LockerPress(IReadOnlyList<LockerRow> rows, int key)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return key >= 1 && key <= rows.Count ? new MoveLocker(rows[key - 1].ThingId, rows[key - 1].InLocker) : null;
    }

    /// <summary>What stands at the bank's desk: closed, what is on the account and what E does; open, what each number does.</summary>
    /// <param name="cellsWh">The cells on the account in Wh.</param>
    /// <param name="open">Whether the player has opened it.</param>
    /// <returns>The lines, top to bottom.</returns>
    public static IReadOnlyList<string> BankCard(long cellsWh, bool open) =>
        open
            ?
            [
                Said($"THE BANK: on your account {Cells(cellsWh)}"),
                "1: hand in a sealed cell",
                "2: take out a cassette, 10 cells, 11 kg",
                "3: take out a pack, 1 cell, 1 kg",
                "E: close",
            ]
            :
            [
                Said($"THE BANK: on your account {Cells(cellsWh)}"),
                "a full cell handed in: its charge is on your account, and weighs nothing; its casing lies in the vault",
                "it comes out again only as whole cells, sealed anew",
                "E: open",
            ];

    /// <summary>What a number key asks of the bank.</summary>
    /// <param name="key">The number pressed.</param>
    /// <returns>The message, or null for a number that asks nothing.</returns>
    public static AtBank? BankPress(int key) => key is >= (int)BankAsk.Deposit and <= (int)BankAsk.Pack ? new AtBank((byte)key) : null;

    // What each thing is good for on the way, so that two of them is a choice made knowing; true of the silo's own table.
    private static string Use(ThingKind kind) => kind switch
    {
        ThingKind.Tool => " (stops the lock's countdown)",
        ThingKind.Torch => " (cools and braces the cut)",
        ThingKind.Pack => " (lights the lamp)",
        ThingKind.Suit => " (worn on the chest)",
        _ => "",
    };

    private static ThingKind KindOf(ThingSeen thing) => CellThings.KindOf(thing.Recipe.ToRecipe());

    /// <summary>
    /// The way of an order that is taken, for one outside town, whoever took it: "player 1's order: its ore lies in the
    /// harvester's silo, 600 m to the north-east", and with ore on the back "...: bring the ore to the board, 650 m to the
    /// south-west". The metres are to the nearest 50. Empty for an order that is unknown, untaken or filled, in town, and
    /// within 25 m of the silo with no ore, where the work's own words stand.
    /// </summary>
    /// <param name="order">The order as it was last read, or null.</param>
    /// <param name="playerId">The player.</param>
    /// <param name="ore">The ore the player carries.</param>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">North position in centimetres.</param>
    /// <returns>The line.</returns>
    public static string WayLine(OrderNow? order, int playerId, int ore, int xCm, int zCm)
    {
        if (order is not { Taker: > OrderNow.NoOne } || Gametest.Logic.Outposts.Outpost.ZoneAt(xCm, zCm) == Zone.Town)
        {
            return "";
        }

        var board = Gametest.Logic.Outposts.Outpost.Of(OutpostPlace.Board);
        var (east, south) = ore > 0
            ? (board.XCm - xCm, board.ZCm - zCm)
            : (Gametest.Logic.Work.Silo.XCm - xCm, Gametest.Logic.Work.Silo.ZCm - zCm);
        var metres = ((Cell.DistanceCm(new State(0, 0, 0), new State(east, south, 0)) / 100) + 25) / 50 * 50;
        if (metres < 50 && ore == 0)
        {
            return "";
        }

        var whose = order.Taker == playerId ? "your order" : Said($"player {order.Taker}'s order");
        var what = ore > 0 ? "bring the ore to the board" : "its ore lies in the harvester's silo";
        return Said($"{whose}: {what}, {metres} m to the {Gametest.Logic.Helmet.Compass(east, south)}");
    }

    /// <summary>What a press of E asks the server for at a place; at the board, once the order is taken, to deliver to the one whose it is.</summary>
    /// <param name="place">The place in reach.</param>
    /// <param name="now">The newest of the outpost, or null.</param>
    /// <param name="playerId">The player.</param>
    /// <returns>The message, or null where a press is not the outpost's.</returns>
    public static IMessage? Press(OutpostPlace place, OutpostNow? now, int playerId) => place switch
    {
        OutpostPlace.Board => now?.Order?.Taker is { } taker and > OrderNow.NoOne ? new DeliverOre(taker) : new TakeOrder(),
        OutpostPlace.Counter => new SellOre(),
        _ => null,
    };

    /// <summary>The log line of a deal that was booked.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="told">What the player is told.</param>
    /// <returns>The line.</returns>
    public static string LogLine(int playerId, Told told) => Said($"outpost: player {playerId} {Line(told)}");

    private static IReadOnlyList<string> Board(OrderNow order, long siloOre, int playerId, int ore)
    {
        var missing = FoundryOrder.WantsOre - order.Delivered;
        return
        [
            Said($"ORDER: the foundry wants {FoundryOrder.WantsOre} ore, {FoundryOrder.PriceWh} Wh for each, {Cells(FoundryOrder.PayWh)} in all"),
            order.Taker == OrderNow.Filled
                ? Said($"because its furnace takes {FoundryOrder.WantsOre} to be lit: it has them now, and burns")
                : Said($"because its furnace takes {FoundryOrder.WantsOre} to be lit, and its store holds {order.StoreOre}:"),
            WhyAndWhere(siloOre),
            order.Taker switch
            {
                OrderNow.Filled => "the order is filled",
                OrderNow.NoOne => order.Delivered > 0 ? Said($"no one has it: {order.Delivered} delivered, {missing} short") : "no one has taken it",
                var taker when taker == playerId => Said($"it is yours: {order.Delivered} delivered, {missing} short"),
                var taker => Said($"player {taker} has taken it: {order.Delivered} delivered, {missing} short"),
            },
            order.Taker switch
            {
                OrderNow.Filled => "",
                OrderNow.NoOne => "E: take the order",
                _ when ore < 1 => "you carry no ore",
                var taker => Deliver(ore, order.Delivered, taker == playerId ? null : taker),
            },
        ];
    }

    // Why the store is empty, and where the ore is: how much of it the ledger has in the silo now, and the way there.
    private static string WhyAndWhere(long siloOre)
    {
        var silo = siloOre switch
        {
            >= Gametest.Logic.Work.Silo.Ore => "the harvester in the valley fell silent with its silo full",
            > 0 => Said($"the harvester in the valley fell silent, and its silo still holds {siloOre}"),
            _ => "the harvester in the valley fell silent, and its silo has been emptied",
        };
        return $"{silo}, {WayToTheSilo}";
    }

    private static string WayToTheSilo { get; } = WorkedOutWay();

    private static string WorkedOutWay()
    {
        var board = Gametest.Logic.Outposts.Outpost.Of(OutpostPlace.Board);
        var (east, south) = (Gametest.Logic.Work.Silo.XCm - board.XCm, Gametest.Logic.Work.Silo.ZCm - board.ZCm);
        var metres = Cell.DistanceCm(new State(0, 0, 0), new State(east, south, 0)) / 100;
        return Said($"{(metres + 5) / 10 * 10} m to the {Gametest.Logic.Helmet.Compass(east, south)}, past the buoy");
    }

    private static string Deliver(int ore, int delivered, int? others)
    {
        var (takes, wh) = FoundryOrder.Takes(ore, delivered);
        return others is { } taker
            ? Said($"E: deliver {takes} ore: this goes to player {taker}'s order, and {Cells(wh)} to player {taker}")
            : Said($"E: deliver {takes} ore for {Cells(wh)}");
    }

    private static IReadOnlyList<string> Counter(OutpostNow now, int ore)
    {
        var (buys, wh) = Buyer.Buys(ore, now.TreasuryWh, now.StoreOre);
        return
        [
            Said($"THE BUYER gives {now.PriceWh} Wh for one ore"),
            now.StoreOre < 1
                ? Said($"because her store is empty; she gives {Buyer.LessPerHundredWh} less for each {Ore.MostPerWeighing} she gets")
                : Said($"because she has {now.StoreOre} ore lying already: {Buyer.LessPerHundredWh} less for each full {Ore.MostPerWeighing}"),
            Said($"her cells: {Cells(now.TreasuryWh)}"),
            ore switch
            {
                _ when now.TreasuryWh < now.PriceWh => "her cells are gone: she does not buy",
                < 1 => "you carry no ore",
                _ => Said($"E: sell {buys} ore for {Cells(wh)}"),
            },
        ];
    }

    private static string Said(FormattableString words) => words.ToString(CultureInfo.InvariantCulture);
}

/// <summary>One row of a locker: a thing, its kind, and whether it lies in the locker or goes with the player.</summary>
public readonly record struct LockerRow(int ThingId, ThingKind Kind, bool InLocker);
