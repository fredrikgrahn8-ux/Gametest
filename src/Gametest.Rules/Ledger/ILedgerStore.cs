using Gametest.Logic.Ledger;

namespace Gametest.Rules.Ledger;

/// <summary>Where the ledger is kept. A booking applies <see cref="Transfer.Check"/>, then the key, then the holder's balance.</summary>
public interface ILedgerStore
{
    /// <summary>Books a transfer once.</summary>
    Task<BookOutcome> BookAsync(Transfer transfer, CancellationToken cancellationToken);

    /// <summary>The totals of everything booked.</summary>
    Task<LedgerSum> SumAsync(CancellationToken cancellationToken);
}

/// <summary>A service module that answers the ledger's subjects, which the service host serves beside <c>hello</c>.</summary>
public interface ILedgerModule
{
    /// <summary>The reply to a request on <c>service.economy.book</c> or <c>service.economy.sum</c>, or null for no reply.</summary>
    Task<byte[]?> AnswerLedgerAsync(string subject, byte[] payload, CancellationToken cancellationToken);
}
