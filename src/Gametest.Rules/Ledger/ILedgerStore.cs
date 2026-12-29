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

    /// <summary>Books a transfer once, as the overload above, and records the cell server and fencing number that sent it.</summary>
    Task<BookOutcome> BookAsync(Transfer transfer, int xCm, int zCm, BookedBy by, CancellationToken cancellationToken);

    /// <summary>Records a transfer refused before it reached the ledger's rules, such as one <see cref="BookOutcome.Fenced"/>; nothing is booked.</summary>
    Task RefuseAsync(Transfer transfer, BookOutcome outcome, BookedBy by, CancellationToken cancellationToken);

    /// <summary>The totals of the cells booked; things never change them.</summary>
    Task<LedgerSum> SumAsync(CancellationToken cancellationToken);

    /// <summary>The totals of one asset.</summary>
    Task<LedgerSum> SumAsync(string asset, CancellationToken cancellationToken);

    /// <summary>Every thing a player, a locker, a backpack, the silo, the vault or the ground holds now, and those thrown away, in asset order, as <see cref="LedgerBook.Things"/>.</summary>
    Task<IReadOnlyList<ThingHolding>> ThingsAsync(CancellationToken cancellationToken);

    /// <summary>What each player, actor and order holds of cells, of ore and of papers, and the ore in each thing, 0 left out, as <see cref="LedgerBook.Holdings"/>.</summary>
    Task<IReadOnlyList<LedgerHolding>> HoldingsAsync(CancellationToken cancellationToken);
}

/// <summary>The cell server that sent a booking and its fencing number; <see cref="None"/> for a booking from no cell server.</summary>
public readonly record struct BookedBy(int Server, long Fence)
{
    public static readonly BookedBy None = new(0, 0);
}

/// <summary>A service module that answers the ledger's subjects, which the service host serves beside <c>hello</c>.</summary>
public interface ILedgerModule
{
    /// <summary>The reply to a request on <c>service.economy.book</c>, <c>.sum</c> or <c>.things</c>, or null for no reply.</summary>
    Task<byte[]?> AnswerLedgerAsync(string subject, byte[] payload, CancellationToken cancellationToken);
}
