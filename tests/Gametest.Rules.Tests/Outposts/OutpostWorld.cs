using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// A ledger and the cell servers' cells round it, with the wire between them in the test's hand: a booking can be sent, sent
// again, lost, or have its answer lost.
internal sealed class OutpostWorld
{
    public static readonly State AtCounter = At(OutpostPlace.Counter);

    public OutpostWorld()
    {
        Book.Book(ToTransfer(ThingBookings.FillSilo()));
        foreach (var booking in OutpostBookings.AtStart())
        {
            Assert.Equal(BookOutcome.Booked, Book.Book(ToTransfer(booking)));
        }
    }

    public LedgerBook Book { get; } = new();

    public static BookedBy By(int server = 1) => new(server, server * 10);

    public static State At(OutpostPlace place) => new(Outpost.Of(place).XCm + 100, Outpost.Of(place).ZCm, 0);

    public static Transfer ToTransfer(BookRequest b) =>
        new(b.Key, b.From, b.To, b.Amount, b.Reason, b.Asset) { And = [.. b.And.Select(l => new TransferLeg(l.From, l.To, l.Amount, l.Asset))], Expects = [.. b.Expects.Select(x => new ExpectedBalance(x.Account, x.Asset, x.Balance))] };

    // A cell with the outpost, that has heard of the ledger once.
    public Cell Cell(uint turn = 100)
    {
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true };
        cell.Tick(turn);
        Tell(cell, turn);
        return cell;
    }

    // A player with ore in the ledger, joined at the counter, whose cell has heard of it.
    public void Join(Cell cell, int player, int ore, State? at = null)
    {
        if (ore > 0)
        {
            Assert.Equal(BookOutcome.Booked, Book.Book(ToTransfer(OutpostBookings.StartOre(player, ore))));
        }

        cell.Join(player, at ?? AtCounter, "abc");
        Tell(cell, cell.Turn);
    }

    // The ledger's answer to a question asked in a turn.
    public IReadOnlyList<(int PlayerId, BackpackNow Message)> Tell(Cell cell, uint asked) => cell.TakeThings(Answer(), asked);

    public ThingsReply Answer() => new(
        [.. Book.Things().Select(t => new ThingOwner(t.Asset, t.Owner, t.XCm, t.ZCm, t.ChargeWh, t.Placed))],
        [.. Book.Holdings().Select(h => new HoldingNow(h.Account, h.Asset, h.Amount))]);

    // One press at the counter, booked and answered.
    public Told Sell(Cell cell, int player, uint turn)
    {
        var (booking, told) = cell.TrySell(player, By(), turn);
        return booking is null ? told! : cell.SettleDeal(booking.Key, Book.Book(ToTransfer(booking)), turn)!.Value.Message;
    }

    public long Ore(string account) => Book.BalanceOf(account, LedgerAssets.Ore);

    // Nothing is made or lost: all the ore the silo held is somewhere, but for what was thrown away, and that is counted too; and for
    // just what the way of working lost, where the test says that it lost any.
    public void Holds(int lost = 0)
    {
        Assert.True(Book.Sum().Holds);
        Assert.True(Book.Sum(LedgerAssets.Ore).Holds);
        Assert.Equal(Silo.Ore - lost, Book.Sum(LedgerAssets.Ore).Exists + Ore(BoxBookings.ThrownAway));
        Assert.Equal(lost, Ore(ThingBookings.Lost));
    }
}
