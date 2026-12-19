using Gametest.Logic.Ledger;

namespace Gametest.Rules.Ledger;

/// <summary>
/// Where the ledger is kept. A booking applies <see cref="Transfer.Check"/>, then the key, then the giving holder's
/// balance, then that a holder of a thing would not hold two, as <see cref="LedgerBook.Book"/> does.
/// </summary>
public interface ILedgerStore
{
    /// <summary>Books a transfer once.</summary>
    Task<BookOutcome> BookAsync(Transfer transfer, CancellationToken cancellationToken);

    /// <summary>Books a transfer once; a thing booked to the ground lies at the place given, in the same booking.</summary>
    Task<BookOutcome> BookAsync(Transfer transfer, int xCm, int zCm, CancellationToken cancellationToken);

    /// <summary>The totals of the cells booked; things never change them.</summary>
    Task<LedgerSum> SumAsync(CancellationToken cancellationToken);

    /// <summary>The totals of one asset.</summary>
    Task<LedgerSum> SumAsync(string asset, CancellationToken cancellationToken);

    /// <summary>Every thing a player or the ground holds now, in asset order.</summary>
    Task<IReadOnlyList<ThingHolding>> ThingsAsync(CancellationToken cancellationToken);
}

/// <summary>A service module that answers the ledger's subjects, which the service host serves beside <c>hello</c>.</summary>
public interface ILedgerModule
{
    /// <summary>The reply to a request on <c>service.economy.book</c>, <c>.sum</c> or <c>.things</c>, or null for no reply.</summary>
    Task<byte[]?> AnswerLedgerAsync(string subject, byte[] payload, CancellationToken cancellationToken);
}
