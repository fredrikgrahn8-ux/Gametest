using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The outpost's rules in the cell: the zones, what each player holds of ore and cells, the buyer at the counter, and the
// foundry's order on the board. The
// zones are pure functions of the place, so every cell server says the same. What is held is the ledger's: the cell keeps
// copies, corrected by every answer to the things request, and changes a copy itself only when its own booking is answered.
public sealed partial class Cell
{
    // The deals on their way to the ledger, by key: who, what it was, and what changes hands when it is booked.
    private readonly Dictionary<string, Deal> deals = [];

    // The buyer as this cell knows the ledger, and the turn it last changed that itself; null before the first answer.
    private (long TreasuryWh, long StoreOre)? buyer;
    private uint? buyerAt;

    // The order as this cell knows the ledger, and the turn it last changed that itself; null before the ledger has told.
    private (long PayLeftWh, OrderNow Now)? order;
    private uint? orderAt;

    // The turn this cell saw the order's present taker first.
    private uint takerSince;

    // What the order's takers are to be told of others' deliveries, wherever they are; told once.
    private readonly List<(int PlayerId, Told Message)> takersToTell = [];

    /// <summary>
    /// How long after the order was taken no one else's ore is taken for it, in turns: 1 second, since the key that would
    /// have taken the order is the one that then gives ore to it. The AI's first figure of 24 December 2026.
    /// </summary>
    public const uint ReadTurns = ServerTurnsPerSecond;

    // The ore in the silo, as the ledger last said: what the board tells of it.
    private long oreInSilo;

    // Whether an answer with the holdings has been taken: from then on the ledger says what each holds.
    private bool holdingsTaken;

    /// <summary>
    /// Whether the world has the outpost (<see cref="Gametest.Logic.Outposts.Outpost"/>): every <see cref="Welcome"/> says
    /// so, every <see cref="You"/> tells the zone, no shot is fired in town, the buyer buys, and the foundry's order hangs on the board. The cell server sets it
    /// from the preset's <c>"outpost"</c>; false by default, so a cell that is not told has none of it, as before.
    /// </summary>
    public bool Outpost { get; init; }

    /// <summary>Whether the things request asks for what each holds of ore and cells too: with the outpost, or where ore is taken.</summary>
    public bool AsksHoldings => Outpost || TakesOre;

    /// <summary>The ore a member carries, as this cell knows the ledger; 0 for a player that is not a member.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The ore.</returns>
    public int OreOf(int playerId) => members.TryGetValue(playerId, out var member) ? member.Ore : 0;

    /// <summary>
    /// Whether town keeps a member from shooting: it stands in town, or the one it has marked does. False without
    /// <see cref="Outpost"/> and for a player that is not a member.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>True when no shot of it is fired now.</returns>
    public bool BarredFromShooting(int playerId)
    {
        if (!Outpost || !members.TryGetValue(playerId, out var member))
        {
            return false;
        }

        // In a fight nobody is looked up for a press: where everybody stands was put down when the turn was run.
        return InTown(member.State)
            || (fighters.TryGetValue(playerId, out var he)
                ? he.Marked is { } marked && stands.TryGetValue(marked, out var stood) && InTown(stood.At)
                : locks.TryGetValue(playerId, out var held) && IsSeenInTown(held.Target));
    }

    private bool IsSeenInTown(int playerId) => Seen().FirstOrDefault(o => o.PlayerId == playerId) is { } he && InTown(he.State);

    /// <summary>
    /// A member asks to sell ore at the counter (<see cref="Buyer.Buys"/>). Returns the booking to send, on its way until
    /// <see cref="SettleDeal"/>, or what to tell instead, in this order: the counter is out of reach; a deal of this member
    /// or at the counter is on its way, or the ledger has not told of the buyer yet; no ore is carried; the buyer cannot pay
    /// for one. Nothing for a player that is not a member, one that is downed, and a world without the outpost.
    /// </summary>
    /// <param name="playerId">The seller.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Told? Told) TrySell(int playerId, BookedBy by, uint turn)
    {
        if (!ActsAtOutpost(playerId, out var member))
        {
            return default;
        }

        if (!Gametest.Logic.Outposts.Outpost.InReach(OutpostPlace.Counter, member.State.XCm, member.State.ZCm))
        {
            return (null, Tell(ToldWhat.OutOfReach));
        }

        if (HoldingsOnTheirWay(playerId) || AtCounter || buyer is not { } now)
        {
            return (null, Tell(ToldWhat.OneAtATime));
        }

        if (member.Ore < 1)
        {
            return (null, Tell(ToldWhat.NoOre));
        }

        var (ore, wh) = Buyer.Buys(member.Ore, now.TreasuryWh, now.StoreOre);
        if (ore < 1)
        {
            return (null, Tell(ToldWhat.BuyerIsOut));
        }

        var booking = OutpostBookings.Sell(playerId, ore, wh, now.StoreOre, by, turn);
        deals[booking.Key] = new Deal(playerId, ToldWhat.Sold, ore, wh);
        return (booking, null);
    }

    /// <summary>
    /// A member asks to take the order at the board. Returns the booking of its paper, on its way until
    /// <see cref="SettleDeal"/>, or what to tell instead, in this order: the board is out of reach; a deal of this member or
    /// at the board is on its way, or the ledger has not told of the order yet; the order is filled, this member's already,
    /// or another's. Ignored as <see cref="TrySell"/>.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Told? Told) TryTakeOrder(int playerId, BookedBy by, uint turn)
    {
        if (!ActsAtOutpost(playerId, out var member))
        {
            return default;
        }

        if (BoardRefuses(playerId, member) is { } refused)
        {
            return (null, Tell(refused));
        }

        if (order!.Value.Now.Taker != OrderNow.NoOne)
        {
            return (null, Tell(order.Value.Now.Taker == playerId ? ToldWhat.OrderIsYours : ToldWhat.OrderIsTaken));
        }

        var booking = OutpostBookings.TakeOrder(playerId, by, turn);
        deals[booking.Key] = new Deal(playerId, ToldWhat.OrderIsYours, 0, 0);
        return (booking, null);
    }

    /// <summary>
    /// A member asks to deliver ore on the order at the board (<see cref="FoundryOrder.Takes"/>). Returns the booking, on its
    /// way until <see cref="SettleDeal"/>, or what to tell instead: as <see cref="TryTakeOrder"/> up to the filled order;
    /// then no one has taken it; then no ore is carried. Anybody may deliver to an order that is taken, and its taker is
    /// paid, wherever it is; but only one who has read whose it is: another's order that <paramref name="taker"/> does not
    /// name, or that was taken less than <see cref="ReadTurns"/> ago, is told of instead.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="by">This cell server and its fencing number.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="taker">Whose order the player read that it is (<see cref="DeliverOre.Taker"/>); 0 for its own only.</param>
    /// <returns>The booking or the answer; neither when the press is ignored.</returns>
    public (BookRequest? Booking, Told? Told) TryDeliver(int playerId, BookedBy by, uint turn, int taker = 0)
    {
        if (!ActsAtOutpost(playerId, out var member))
        {
            return default;
        }

        if (BoardRefuses(playerId, member) is { } refused)
        {
            return (null, Tell(refused));
        }

        var now = order!.Value.Now;
        if (now.Taker == OrderNow.NoOne)
        {
            return (null, Tell(ToldWhat.TakeItFirst));
        }

        if (now.Taker != playerId && (taker != now.Taker || turn - takerSince < ReadTurns))
        {
            return (null, taker == 0 ? Tell(ToldWhat.OrderIsTaken) : Tell(ToldWhat.OrderIsNow) with { Player = now.Taker });
        }

        var (ore, wh) = FoundryOrder.Takes(member.Ore, now.Delivered);
        if (ore < 1)
        {
            return (null, Tell(ToldWhat.NoOre));
        }

        var booking = OutpostBookings.Deliver(playerId, ore, order.Value.PayLeftWh, by, turn, now.Taker);
        deals[booking.Key] = new Deal(playerId, ToldWhat.Delivered, ore, wh) { Paid = now.Taker };
        return (booking, null);
    }

    // Why the board takes no press of a member now, whatever it asks; null when it may be asked. Then the order is known.
    private ToldWhat? BoardRefuses(int playerId, Member member)
    {
        if (!Gametest.Logic.Outposts.Outpost.InReach(OutpostPlace.Board, member.State.XCm, member.State.ZCm))
        {
            return ToldWhat.OutOfReach;
        }

        if (HoldingsOnTheirWay(playerId) || AtBoard || order is not { } known)
        {
            return ToldWhat.OneAtATime;
        }

        return known.Now.Taker == OrderNow.Filled ? ToldWhat.OrderIsFilled : null;
    }

    // Whether a deal at the counter, or at the board, is on its way to the ledger: one at a time.
    private bool AtCounter => deals.Values.Any(d => d.What == ToldWhat.Sold);

    private bool AtBoard => deals.Values.Any(d => d.What != ToldWhat.Sold);

    /// <summary>
    /// The ledger's answer to a deal: who is to be told what, when <paramref name="key"/> is a deal on its way, which then
    /// leaves flight; null otherwise, also for a deal already settled. Booked, or a Duplicate of a
    /// <paramref name="resent"/> key, changes this cell's copies on both sides; anything else changes nothing and is told
    /// as <see cref="ToldWhat.LedgerSaidNo"/>, but an order's paper that was gone as <see cref="ToldWhat.OrderIsTaken"/>.
    /// </summary>
    /// <param name="key">The booking's key.</param>
    /// <param name="outcome">The ledger's answer.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="resent">Whether the booking was sent more than once.</param>
    /// <returns>The player and its answer.</returns>
    public (int PlayerId, Told Message)? SettleDeal(string key, BookOutcome outcome, uint turn, bool resent = false)
    {
        if (key is null || !deals.Remove(key, out var deal))
        {
            return null;
        }

        if (outcome != BookOutcome.Booked && !(outcome == BookOutcome.Duplicate && resent))
        {
            return (deal.PlayerId, Tell(deal.What == ToldWhat.OrderIsYours ? ToldWhat.OrderIsTaken : ToldWhat.LedgerSaidNo));
        }

        if (members.TryGetValue(deal.PlayerId, out var member))
        {
            member.Ore = Math.Max(0, member.Ore - deal.Ore);
            member.HoldingsAt = turn;
        }

        if (members.TryGetValue(deal.Paid, out var paid))
        {
            paid.CellsWh += deal.Wh;
            paid.HoldingsAt = turn;
        }

        if (deal.What == ToldWhat.Sold)
        {
            SettleSale(deal, turn);
            return (deal.PlayerId, Tell(deal.What, deal.Ore, deal.Wh));
        }

        var stillShort = SettleOrder(deal, turn);
        if (deal.Paid == deal.PlayerId)
        {
            return (deal.PlayerId, Tell(deal.What, deal.Ore, deal.Wh, stillShort));
        }

        takersToTell.Add((deal.Paid, Tell(ToldWhat.DeliveredForYou, deal.Ore, deal.Wh, stillShort) with { Player = deal.PlayerId }));
        return (deal.PlayerId, Tell(ToldWhat.DeliveredFor, deal.Ore, deal.Wh, stillShort) with { Player = deal.Paid });
    }

    /// <summary>What the order's takers are to be told of what others delivered to their orders, on whichever cell server they are; each once.</summary>
    /// <returns>Each taker and what it is told.</returns>
    public IReadOnlyList<(int PlayerId, Told Message)> TakersToTell()
    {
        var told = takersToTell.ToArray();
        takersToTell.Clear();
        return told;
    }

    // The buyer's side of a sale.
    private void SettleSale(Deal deal, uint turn)
    {
        if (buyer is { } was)
        {
            buyer = (Math.Max(0, was.TreasuryWh - deal.Wh), was.StoreOre + deal.Ore);
            buyerAt = turn;
        }
    }

    // The order's side of a deal at the board: its taker, or what was delivered. Returns what is short after a delivery.
    private int SettleOrder(Deal deal, uint turn)
    {
        if (order is not { } was)
        {
            return 0;
        }

        orderAt = turn;
        if (deal.What is ToldWhat.OrderIsYours or ToldWhat.OrderIsBack)
        {
            SetOrder((was.PayLeftWh, was.Now with { Taker = deal.What == ToldWhat.OrderIsYours ? deal.PlayerId : OrderNow.NoOne }), turn);
            return 0;
        }

        var now = OrderOf(Math.Max(0, was.PayLeftWh - deal.Wh), was.Now.Taker, was.Now.StoreOre + deal.Ore);
        SetOrder(now, turn);
        return FoundryOrder.WantsOre - now.Now.Delivered;
    }

    private void SetOrder((long PayLeftWh, OrderNow Now)? now, uint turn)
    {
        if (now?.Now.Taker != order?.Now.Taker)
        {
            takerSince = turn;
        }

        order = now;
    }

    // The order from what is set aside for it, who has its paper and what lies in the foundry's store. With nothing left to
    // pay it is filled.
    private static (long PayLeftWh, OrderNow Now) OrderOf(long payLeftWh, int taker, long storeOre)
    {
        var left = Math.Min(payLeftWh, FoundryOrder.PayWh);
        return (left, new OrderNow(left < FoundryOrder.PriceWh ? OrderNow.Filled : taker, FoundryOrder.Delivered(left), storeOre));
    }

    /// <summary>
    /// The backpacks to send for ore or cells that changed since a member was last told of them (<see cref="BackpackNow.Ore"/>,
    /// <see cref="BackpackNow.CellsWh"/>), whatever changed them; each change once.
    /// </summary>
    /// <returns>Each such member's backpack.</returns>
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> HoldingsToTell()
    {
        List<(int PlayerId, BackpackNow Message)> told = [];
        foreach (var (playerId, member) in members)
        {
            if (member.HoldingsTold != (member.Ore, member.CellsWh))
            {
                member.HoldingsTold = (member.Ore, member.CellsWh);
                told.Add((playerId, BackpackOf(playerId)!));
            }
        }

        return told;
    }

    /// <summary>
    /// The outpost as it is to be told: to each member in town, when it came into town or something of it changed. Nothing
    /// before the ledger has told of the buyer (the order comes with it, or later), nor in a world without the outpost.
    /// </summary>
    /// <returns>Each such member's message.</returns>
    public IReadOnlyList<(int PlayerId, OutpostNow Message)> OutpostToTell()
    {
        List<(int PlayerId, OutpostNow Message)> told = [];
        foreach (var (playerId, member) in members)
        {
            var now = InTown(member.State) ? OutpostOf() : null;
            if (now is not null && now != member.OutpostTold)
            {
                told.Add((playerId, now));
            }

            member.OutpostTold = now;
        }

        return told;
    }

    /// <summary>
    /// The order to each member that came into the world outside town, such as one whose window was closed on the way: whose
    /// it is, as it could be read off the board, once the ledger has told of it, and only then. One in town reads the board
    /// itself (<see cref="OutpostToTell"/>), and what is taken while a player is out is not told out there.
    /// </summary>
    /// <returns>Each such member and the order.</returns>
    public IReadOnlyList<(int PlayerId, OrderNow Message)> OrderToTell()
    {
        List<(int PlayerId, OrderNow Message)> told = [];
        if (order is not { } known)
        {
            return told;
        }

        foreach (var (playerId, member) in members.Where(m => m.Value.OrderToTell))
        {
            member.OrderToTell = false;
            if (!InTown(member.State))
            {
                told.Add((playerId, known.Now));
            }
        }

        return told;
    }

    private OutpostNow? OutpostOf() =>
        buyer is { } now ? new OutpostNow(Buyer.PriceWh(now.StoreOre), now.TreasuryWh, now.StoreOre, order?.Now, oreInSilo) : null;

    // A member that may act at the outpost: one that is here and not downed, in a world that has it.
    private bool ActsAtOutpost(int playerId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Member? member)
    {
        member = null;
        Stays(playerId);
        return Outpost && members.TryGetValue(playerId, out member) && member.Condition.Body != BodyState.Downed;
    }

    // Whether what a player holds is about to change: a deal of its, or ore it lifted, fetched, put back or throws away, on its way to the ledger.
    private bool HoldingsOnTheirWay(int playerId) =>
        deals.Values.Any(d => d.PlayerId == playerId)
        || falls.Values.Any(f => f.PlayerId == playerId)
        || emptyings.Values.Any(e => e.PlayerId == playerId)
        || fetches.Values.Any(f => f.PlayerId == playerId)
        || pending.Values.Any(p => p.AtBank && p.Actor == playerId)
        || oreTakes.Values.Any(t => t.PlayerId == playerId)
        || takesToBookAgain.Any(t => t.PlayerId == playerId);

    // The same, or a thing that it moves or is to have.
    private bool IsBooking(int playerId) =>
        HoldingsOnTheirWay(playerId) || pending.Values.Any(p => p.Actor == playerId || p.Receiver == playerId);

    // Ore a save says a player lifted here, until the ledger has said what each holds.
    private void TakeUpLiftedOre(int playerId, Member member)
    {
        if (!holdingsTaken && member.Ore == 0)
        {
            member.Ore = OreCarried(playerId);
        }
    }

    // The ledger's answer to what each holds, asked in a turn: every copy is set by it, but not one with a change on its
    // way, nor one changed here in or after that turn. An account not listed holds nothing.
    private void TakeHoldings(HoldingNow[]? holdings, uint askedTurn)
    {
        if (holdings is null)
        {
            return;
        }

        holdingsTaken = true;
        var held = holdings.ToDictionary(h => (h.Account, h.Asset), h => h.Amount);
        long Of(string account, string asset) => held.GetValueOrDefault((account, asset));
        foreach (var (playerId, member) in members)
        {
            if (HoldingsAreOwn(playerId, member, askedTurn))
            {
                continue;
            }

            var account = LedgerAccount.Player(playerId);
            member.Ore = (int)Math.Min(Of(account, LedgerAssets.Ore), Ore.MostCarried);
            member.CellsWh = Of(account, LedgerAssets.Cells);
        }

        oreInSilo = Of(LedgerAccount.Thing(Gametest.Logic.Work.Silo.ThingId), LedgerAssets.Ore);
        SettleSiloOre(askedTurn);
        if (Outpost && !AtCounter && !(buyerAt >= askedTurn))
        {
            var account = LedgerAccount.Actor(Buyer.Name);
            buyer = (Of(account, LedgerAssets.Cells), Of(account, LedgerAssets.Ore));
        }

        if (Outpost && !AtBoard && !(orderAt >= askedTurn))
        {
            var foundry = Of(LedgerAccount.Actor(FoundryOrder.Foundry), LedgerAssets.Ore);
            var pay = Of(LedgerAccount.Order(FoundryOrder.Id), LedgerAssets.Cells);

            // Neither pay nor paper and an empty store: the order is not hung up yet.
            var paper = holdings.FirstOrDefault(h => h.Asset == LedgerAssets.Paper(FoundryOrder.Id));
            SetOrder(paper is null && (pay > 0 || foundry == 0) ? null : OrderOf(pay, TakerOf(paper), foundry), Turn);
        }
    }

    // Who has the order by its paper's holder: the player, or no one while the board has it (or nobody, once it is filled).
    private static int TakerOf(HoldingNow? paper) =>
        paper is not null && LedgerAccount.TryParse(paper.Account, out var holder) && holder.Kind == AccountKind.Holder
            ? int.Parse(holder.Name, System.Globalization.CultureInfo.InvariantCulture)
            : OrderNow.NoOne;

    private static Told Tell(ToldWhat what, int ore = 0, int wh = 0, int missing = 0) => new((byte)what, ore, wh, missing);

    private byte? ZoneOf(State at) => Outpost ? (byte)Gametest.Logic.Outposts.Outpost.ZoneAt(at.XCm, at.ZCm) : null;

    private bool InTown(State at) => ZoneOf(at) == (byte)Zone.Town;

    // A deal on its way: who made it, what is told when it is booked, the ore the player gives and the cells it is paid with,
    // which go to the player itself but for a delivery to another's order.
    private sealed record Deal(int PlayerId, ToldWhat What, int Ore, int Wh)
    {
        public int Paid { get; init; } = PlayerId;
    }
}
