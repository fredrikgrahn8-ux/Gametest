using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The outpost's rules in the cell: the zones, what each player holds of ore and cells, and the buyer at the counter. The
// zones are pure functions of the place, so every cell server says the same. What is held is the ledger's: the cell keeps
// copies, corrected by every answer to the things request, and changes a copy itself only when its own booking is answered.
public sealed partial class Cell
{
    // The deals on their way to the ledger, by key: who, what it was, and what changes hands when it is booked.
    private readonly Dictionary<string, Deal> deals = [];

    // The buyer as this cell knows the ledger, and the turn it last changed that itself; null before the first answer.
    private (long TreasuryWh, long StoreOre)? buyer;
    private uint? buyerAt;

    // Whether an answer with the holdings has been taken: from then on the ledger says what each holds.
    private bool holdingsTaken;

    /// <summary>
    /// Whether the world has the outpost (<see cref="Gametest.Logic.Outposts.Outpost"/>): every <see cref="Welcome"/> says
    /// so, every <see cref="You"/> tells the zone, no shot is fired in town, and the buyer buys. The cell server sets it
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

        return InTown(member.State)
            || (locks.TryGetValue(playerId, out var held)
                && Seen().FirstOrDefault(o => o.PlayerId == held.Target) is { } target
                && InTown(target.State));
    }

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

        if (HoldingsOnTheirWay(playerId) || deals.Values.Any(d => d.What == ToldWhat.Sold) || buyer is not { } now)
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

        var booking = OutpostBookings.Sell(playerId, ore, wh, by, turn);
        deals[booking.Key] = new Deal(playerId, ToldWhat.Sold, ore, wh);
        return (booking, null);
    }

    /// <summary>
    /// The ledger's answer to a deal: who is to be told what, when <paramref name="key"/> is a deal on its way, which then
    /// leaves flight; null otherwise, also for a deal already settled. Booked, or a Duplicate of a
    /// <paramref name="resent"/> key, changes this cell's copies on both sides; anything else changes nothing and is told
    /// as <see cref="ToldWhat.LedgerSaidNo"/>.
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
            return (deal.PlayerId, Tell(ToldWhat.LedgerSaidNo));
        }

        if (members.TryGetValue(deal.PlayerId, out var member))
        {
            member.Ore = Math.Max(0, member.Ore - deal.Ore);
            member.CellsWh += deal.Wh;
            member.HoldingsAt = turn;
        }

        if (buyer is { } was)
        {
            buyer = (Math.Max(0, was.TreasuryWh - deal.Wh), was.StoreOre + deal.Ore);
            buyerAt = turn;
        }

        return (deal.PlayerId, Tell(deal.What, deal.Ore, deal.Wh));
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
    /// before the ledger has told of the buyer, nor in a world without the outpost.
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

    private OutpostNow? OutpostOf() =>
        buyer is { } now ? new OutpostNow(Buyer.PriceWh(now.StoreOre), now.TreasuryWh, now.StoreOre) : null;

    // A member that may act at the outpost: one that is here and not downed, in a world that has it.
    private bool ActsAtOutpost(int playerId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Member? member)
    {
        member = null;
        return Outpost && members.TryGetValue(playerId, out member) && member.Condition.Body != BodyState.Downed;
    }

    // Whether what a player holds is about to change: a deal of its, or ore it lifted, on its way to the ledger.
    private bool HoldingsOnTheirWay(int playerId) =>
        deals.Values.Any(d => d.PlayerId == playerId)
        || oreTakes.Values.Any(t => t.PlayerId == playerId)
        || takesToBookAgain.Any(t => t.PlayerId == playerId);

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
            if (HoldingsOnTheirWay(playerId) || member.HoldingsAt >= askedTurn)
            {
                continue;
            }

            var account = LedgerAccount.Player(playerId);
            member.Ore = (int)Math.Min(Of(account, LedgerAssets.Ore), Ore.MostCarried);
            member.CellsWh = Of(account, LedgerAssets.Cells);
        }

        if (Outpost && deals.Values.All(d => d.What != ToldWhat.Sold) && !(buyerAt >= askedTurn))
        {
            var account = LedgerAccount.Actor(Buyer.Name);
            buyer = (Of(account, LedgerAssets.Cells), Of(account, LedgerAssets.Ore));
        }
    }

    private static Told Tell(ToldWhat what, int ore = 0, int wh = 0) => new((byte)what, ore, wh);

    private byte? ZoneOf(State at) => Outpost ? (byte)Gametest.Logic.Outposts.Outpost.ZoneAt(at.XCm, at.ZCm) : null;

    private bool InTown(State at) => ZoneOf(at) == (byte)Zone.Town;

    // A deal on its way: who made it, what is told when it is booked, the ore the player gives and the cells it gets.
    private sealed record Deal(int PlayerId, ToldWhat What, int Ore, int Wh);
}
