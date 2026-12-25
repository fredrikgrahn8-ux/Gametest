using System.Globalization;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What is on the screen about the outpost: the card of the place in reach, its open list, and what to do next.</summary>
public static partial class GuiNow
{
    // The number keys that a list can have.
    private const int NumberKeys = 8;

    // Null where the server has told nothing yet: then there is nothing to say.
    private static Draft? OfTown(GuiState state, TownHere town) => town switch
    {
        { At: OutpostPlace.Board, Now.Order: { } order } => OfBoard(town, order, state.Ore),
        { At: OutpostPlace.Counter, Now: { } now } => OfCounter(town, now, state.Ore),
        { At: OutpostPlace.Locker, Rows.Count: > 0 } => InTown(GuiWords.OpenLocker, [Along(town)], GuiWords.LockerWhy),
        { At: OutpostPlace.Bank } => InTown(GuiWords.OpenBank, [GuiWords.OnAccount(state.CellsWh)], GuiWords.BankWhy),
        _ => null,
    };

    private static Draft OfBoard(TownHere town, OrderNow order, int ore)
    {
        var missing = FoundryOrder.WantsOre - order.Delivered;
        var (takes, wh) = FoundryOrder.Takes(ore, order.Delivered);
        return town.Order switch
        {
            OrderIs.Free => OfFreeOrder(missing, town.Now!.SiloOre),
            OrderIs.Yours when takes > 0 => InTown(GuiWords.Deliver(takes), [GuiWords.For(wh), GuiWords.Wanted(missing)], GuiWords.DeliverWhy),
            OrderIs.Anothers when takes > 0 => InTown(GuiWords.Deliver(takes), [GuiWords.ToTheOrderOf(town.TakerPlace), GuiWords.CellsToThem(wh)], GuiWords.DeliverForWhy(town.TakerPlace)),
            OrderIs.Yours => StillSays(
                Card(string.Empty, GuiWords.YourOrder, [GuiWords.Wanted(missing)], GuiWords.YourOrderWhy(town.Now!.SiloOre)), GuiWords.Wanted(missing), GuiWords.SiloIs(town.Now.SiloOre)),
            OrderIs.Filled => StillSays(Card(string.Empty, GuiWords.OrderFilled, [], GuiWords.SellInstead), GuiWords.SellThere),
            _ => StillSays(
                Card(string.Empty, GuiWords.AnotherHasOrder(town.TakerPlace), [GuiWords.Wanted(missing)], GuiWords.AnyoneDelivers), GuiWords.Wanted(missing), GuiWords.FromAnyone),
        };
    }

    private static Draft OfFreeOrder(int missing, long siloOre)
    {
        var card = InTown(GuiWords.TakeOrder, [GuiWords.Wanted(missing), GuiWords.For((long)missing * FoundryOrder.PriceWh)], GuiWords.OrderWhy(siloOre));
        return siloOre > 0 ? card : StillSays(card, GuiWords.WantedFor(missing, (long)missing * FoundryOrder.PriceWh), GuiWords.SiloIs(siloOre));
    }

    // What one who has read the words is still told: the state and the way are never learned, only how things work.
    private static Draft StillSays(Draft card, params string[] facts) => new(card.Item with { Facts = facts }, card.Item);

    private static Draft OfCounter(TownHere town, OutpostNow now, int ore)
    {
        var (buys, wh) = Buyer.Buys(ore, now.TreasuryWh, now.StoreOre);
        return now.TreasuryWh < now.PriceWh ? OfDryBuyer(town.Order, now.Order, ore)
            : buys < 1 ? Card(string.Empty, GuiWords.TheBuyer, [GuiWords.PriceForOne(now.PriceWh)], GuiWords.BuyerWhy)
            : InTown(GuiWords.Sell(buys), [GuiWords.For(wh), GuiWords.PriceEach(now.PriceWh)], GuiWords.SellWhy);
    }

    // She has nothing to pay with. The order takes the ore from anybody until it is filled, and after that no one does.
    private static Draft OfDryBuyer(OrderIs order, OrderNow? told, int ore) => (order, told) switch
    {
        _ when ore < 1 => Card(string.Empty, GuiWords.BuyerIsOut, [], null),
        (OrderIs.Filled, _) => Card(string.Empty, GuiWords.BuyerIsOut, [GuiWords.YouKeep(ore)], GuiWords.NobodyTakesMore),
        (_, { } open) => Card(string.Empty, GuiWords.BuyerIsOut, [GuiWords.BoardTakesIt], GuiWords.OrderStillWants(FoundryOrder.WantsOre - open.Delivered)),
        _ => Card(string.Empty, GuiWords.BuyerIsOut, [], null),
    };

    private static Draft InTown(string title, IReadOnlyList<string> facts, string why) => Card(DoKey, title, facts, why, GuiDo.Town);

    // The open locker or bank in the bag's place: the heading has the key that closes it, and each row its number.
    private static IEnumerable<Draft> OfRows(GuiState state, TownHere town)
    {
        var isBank = town.At == OutpostPlace.Bank;
        yield return new(new(
            GuiKind.Bag, GuiPlace.Bag, DoKey, isBank ? GuiWords.TheBank : GuiWords.YourLocker, [isBank ? GuiWords.OnAccount(state.CellsWh) : Along(town)], GuiWords.RowsWhy, null)
        {
            Does = GuiDo.Town,
        });
        var rows = isBank
            ? GuiWords.BankRows
            : [.. town.Rows.Select(r => (GuiWords.Thing(r.Kind), Said(r.InLocker ? GuiWords.InLocker : GuiWords.WithYou, GuiWords.GoodFor(r.Kind))))];
        foreach (var ((title, facts), i) in rows.Select((r, i) => (r, i)))
        {
            yield return new(new(GuiKind.Bag, GuiPlace.Bag, i < NumberKeys ? (i + 1).ToString(CultureInfo.InvariantCulture) : string.Empty, title, facts, null, null));
        }
    }

    private static string Along(TownHere town) => GuiWords.GoAlong(town.Rows.Count(r => !r.InLocker));

    // Between the places in town, once all the ore is gone, or nobody is left who takes it: what it came to.
    private static Draft? OfEvening(GuiState state) => state is { Evening: { } sum, Zone: (byte)Zone.Town } and ({ Ore: 0 } or { NobodyBuys: true })
        ? Card(
            string.Empty,
            GuiWords.EveningSoFar,
            AtMost(
                sum.Ore > 0 ? $"{GuiWords.LooseOre(sum.Ore)} {GuiWords.For(sum.Wh)}" : null,
                sum.GivenOre > 0 ? GuiWords.ForAnother(sum.GivenOre) : null,
                GuiWords.NoticedTimes(sum.Noticed)),
            sum.LastNoticed)
        : null;

    // For as long as it is the goal, however often it has been shown: a way is nothing that one learns. The way to one's own
    // backpack comes first, and stands beside a card too: one falls where there is something to do.
    private static IEnumerable<GuiItem> OfGoal(GuiState state, Screen screen)
    {
        if (state is not { BagOpen: false, KeysElsewhere: false } || screen.Shown.Any(i => i.Kind == GuiKind.Countdown))
        {
            yield break;
        }

        if (state.OwnBackpack is { } own)
        {
            yield return Way(GuiWords.YourBackpack, own.Side, own.Metres);
        }

        if (state.Goal is { } goal && screen.Shown.All(i => i.Kind != GuiKind.Card))
        {
            yield return Way(GuiWords.GoalTitle(goal.What), goal.Side, goal.Metres);
        }
    }

    private static GuiItem Way(string to, GuiSide side, int metres) =>
        new(GuiKind.Steps, GuiPlace.Left, string.Empty, to, [GuiWords.WhereAndHowFar(side, metres)], null, null);

    // The hour, the zone, and what is owned: with Alt.
    private static IEnumerable<Draft> OfOutside(GuiState state)
    {
        if (state.Clock is { } clock)
        {
            yield return OfSelf(string.Empty, clock, GuiWords.ZoneIs(state.Zone) is var (title, fact) ? [title, fact] : [], null, null);
        }

        if (state.Ore > 0 || state.CellsWh > 0)
        {
            yield return OfSelf(string.Empty, GuiWords.OnAccount(state.CellsWh), state.Ore > 0 ? [GuiWords.LooseOre(state.Ore), GuiWords.OreWeight(state.Ore)] : [], null, null);
        }
    }

    // The comrade who comes along, while it is news: it is asked, it stops, or it falls behind.
    private static IEnumerable<Draft> OfComrade(GuiState state, bool more)
    {
        if (state.ComradeSays is { } says && (more || says.IsNews))
        {
            yield return OfSelf(says.Key, says.Title, says.Fact.Length > 0 ? [says.Fact] : [], null, null);
        }
    }
}
