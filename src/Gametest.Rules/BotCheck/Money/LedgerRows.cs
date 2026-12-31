using Gametest.Logic.Ledger;
using Gametest.Logic.Things;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>The ledger's tables, read at one moment.</summary>
/// <param name="Entries"><c>ledger_entries</c>.</param>
/// <param name="Transfers"><c>ledger_transfers</c> and <c>ledger_legs</c>.</param>
/// <param name="Balances"><c>ledger_balances</c>, as they are stored.</param>
/// <param name="Reasons">The reason of each booking, by its key.</param>
/// <param name="BookedAt">When each was booked, by its key.</param>
public sealed record LedgerRows(
    IReadOnlyList<LedgerEntryRow> Entries,
    IReadOnlyList<LedgerTransferRow> Transfers,
    IReadOnlyList<LedgerBalanceRow> Balances,
    IReadOnlyDictionary<string, string> Reasons,
    IReadOnlyDictionary<string, DateTimeOffset> BookedAt)
{
    /// <summary>
    /// A copy of the rows where one cell is gone from a stored balance, to show what the page says of that: the first player's
    /// that has one, or else the first other holder's.
    /// </summary>
    /// <returns>The copy; null when no one has a cell.</returns>
    public LedgerRows? WithACellTaken()
    {
        var from = Balances
            .Where(b => b.Asset == LedgerAssets.Cells && b.Balance >= CellThings.WhPerCell && LedgerAccount.TryParse(b.Account, out var account) && account.IsHolder)
            .OrderBy(b => !b.Account.StartsWith("player:", StringComparison.Ordinal)).ThenBy(b => b.Account, StringComparer.Ordinal)
            .FirstOrDefault();
        return from is null ? null : this with
        {
            Balances = [.. Balances.Select(b => ReferenceEquals(b, from) ? b with { Balance = b.Balance - CellThings.WhPerCell } : b)],
        };
    }
}
