using Gametest.Logic.Ledger;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Services;

namespace Gametest.Services.Economy;

/// <summary>
/// The economy service of concept 16.2: answers hello, books transfers into the ledger on <see cref="Subjects.EconomyBook"/>
/// answers the ledger's totals of cells on <see cref="Subjects.EconomySum"/> and who holds each thing on
/// <see cref="Subjects.EconomyThings"/>. The ledger itself is in the store. A booking from a cell server whose fencing
/// number is old is answered <see cref="BookOutcome.Fenced"/>, recorded as refused and not booked.
/// </summary>
public sealed class EconomyModule(ILedgerStore ledger, TextWriter? log = null) : ServiceModule("economy", "Every transfer of cells and goods, booked with source and sink"), ILedgerModule, IFenceKeeper
{
    private readonly FenceGuard guard = new("ledger", log);

    public FenceBook Fences => guard.Fences;

    public string FenceName => guard.Name;

    public async Task<byte[]?> AnswerLedgerAsync(string subject, byte[] payload, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (subject == Subjects.EconomyBook)
        {
            if (Codec.TryDecodeInternal<BookRequest>(payload) is not { } request)
            {
                return null;
            }

            var transfer = new Transfer(request.Key, request.From, request.To, request.Amount, request.Reason, request.Asset)
            {
                And = [.. request.And.Select(l => new TransferLeg(l.From, l.To, l.Amount, l.Asset))],
                Expects = [.. request.Expects.Select(x => new ExpectedBalance(x.Account, x.Asset, x.Balance))],
            };
            var by = new BookedBy(request.Server, request.Fence);
            BookOutcome outcome;
            if (guard.Admits(request.Server, request.Fence, "a booking"))
            {
                outcome = await ledger.BookAsync(transfer, request.XCm, request.ZCm, by, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                outcome = BookOutcome.Fenced;
                await ledger.RefuseAsync(transfer, outcome, by, cancellationToken).ConfigureAwait(false);
            }

            return Codec.EncodeInternal(new BookReply(request.Key, (byte)outcome));
        }

        if (subject == Subjects.EconomySum && Codec.TryDecodeInternal<LedgerSumRequest>(payload) is not null)
        {
            var sum = await ledger.SumAsync(cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new LedgerSumReply(sum.Exists, sum.Sourced, sum.Sunk, sum.Transfers));
        }

        if (subject == Subjects.EconomyThings && Codec.TryDecodeInternal<ThingsRequest>(payload) is { } asked)
        {
            var things = await ledger.ThingsAsync(cancellationToken).ConfigureAwait(false);
            HoldingNow[]? holdings = asked.Holdings
                ? [.. (await ledger.HoldingsAsync(cancellationToken).ConfigureAwait(false)).Select(h => new HoldingNow(h.Account, h.Asset, h.Amount))]
                : null;
            return Codec.EncodeInternal(new ThingsReply([.. things.Select(t => new ThingOwner(t.Asset, t.Owner, t.XCm, t.ZCm, t.ChargeWh, t.Placed))], holdings));
        }

        return null;
    }
}
