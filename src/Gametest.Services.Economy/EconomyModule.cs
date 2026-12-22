using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Services;

namespace Gametest.Services.Economy;

/// <summary>
/// The economy service of concept 16.2: answers hello, books transfers into the ledger on <see cref="Subjects.EconomyBook"/>
/// answers the ledger's totals of cells on <see cref="Subjects.EconomySum"/> and who holds each thing on
/// <see cref="Subjects.EconomyThings"/>. The ledger itself is in the store.
/// </summary>
public sealed class EconomyModule(ILedgerStore ledger) : ServiceModule("economy", "Every transfer of cells and goods, booked with source and sink"), ILedgerModule
{
    public async Task<byte[]?> AnswerLedgerAsync(string subject, byte[] payload, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (subject == Subjects.EconomyBook)
        {
            if (Codec.TryDecodeInternal<BookRequest>(payload) is not { } request)
            {
                return null;
            }

            var outcome = await ledger.BookAsync(
                new Transfer(request.Key, request.From, request.To, request.Amount, request.Reason, request.Asset), request.XCm, request.ZCm, cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new BookReply(request.Key, (byte)outcome));
        }

        if (subject == Subjects.EconomySum && Codec.TryDecodeInternal<LedgerSumRequest>(payload) is not null)
        {
            var sum = await ledger.SumAsync(cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new LedgerSumReply(sum.Exists, sum.Sourced, sum.Sunk, sum.Transfers));
        }

        if (subject == Subjects.EconomyThings && Codec.TryDecodeInternal<ThingsRequest>(payload) is not null)
        {
            var things = await ledger.ThingsAsync(cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new ThingsReply([.. things.Select(t => new ThingOwner(t.Asset, t.Owner, t.XCm, t.ZCm, t.ChargeWh))]));
        }

        return null;
    }
}
