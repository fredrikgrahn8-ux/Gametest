using Gametest.Logic.Ledger;

namespace Gametest.Rules.Ledger;

/// <summary>The ledger in memory, over <see cref="LedgerBook"/>: for tests and for a service host with no PostgreSQL.</summary>
public sealed class MemoryLedgerStore : ILedgerStore
{
    private readonly object gate = new();
    private readonly LedgerBook book = new();

    public Task<BookOutcome> BookAsync(Transfer transfer, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Book(transfer));
        }
    }

    public Task<LedgerSum> SumAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Sum());
        }
    }
}
