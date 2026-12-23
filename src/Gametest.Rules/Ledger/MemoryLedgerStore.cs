using Gametest.Logic.Ledger;

namespace Gametest.Rules.Ledger;

/// <summary>The ledger in memory, over <see cref="LedgerBook"/>: for tests and for a service host with no PostgreSQL.</summary>
public sealed class MemoryLedgerStore : ILedgerStore
{
    private readonly object gate = new();
    private readonly LedgerBook book = new();

    public Task<BookOutcome> BookAsync(Transfer transfer, CancellationToken cancellationToken) =>
        BookAsync(transfer, 0, 0, cancellationToken);

    public Task<BookOutcome> BookAsync(Transfer transfer, int xCm, int zCm, CancellationToken cancellationToken) =>
        BookAsync(transfer, xCm, zCm, BookedBy.None, cancellationToken);

    // The memory ledger keeps no sender and no refusals.
    public Task<BookOutcome> BookAsync(Transfer transfer, int xCm, int zCm, BookedBy by, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Book(transfer, xCm, zCm));
        }
    }

    public Task RefuseAsync(Transfer transfer, BookOutcome outcome, BookedBy by, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task<LedgerSum> SumAsync(CancellationToken cancellationToken) =>
        SumAsync(LedgerAssets.Cells, cancellationToken);

    public Task<LedgerSum> SumAsync(string asset, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Sum(asset));
        }
    }

    public Task<IReadOnlyList<ThingHolding>> ThingsAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Things());
        }
    }

    public Task<IReadOnlyList<LedgerHolding>> HoldingsAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(book.Holdings());
        }
    }
}
