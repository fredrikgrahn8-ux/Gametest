using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Services;

namespace Gametest.Services.Economy;

/// <summary>
/// The economy service of concept 16.2: answers hello, books transfers into the ledger on <see cref="Subjects.EconomyBook"/>
/// and answers the ledger's totals on <see cref="Subjects.EconomySum"/>. The ledger itself is in the store.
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

            var outcome = await ledger.BookAsync(new Transfer(request.Key, request.From, request.To, request.Amount, request.Reason), cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new BookReply(request.Key, (byte)outcome));
        }

        if (subject == Subjects.EconomySum && Codec.TryDecodeInternal<LedgerSumRequest>(payload) is not null)
        {
            var sum = await ledger.SumAsync(cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new LedgerSumReply(sum.Exists, sum.Sourced, sum.Sunk, sum.Transfers));
        }

        return null;
    }
}
