using Gametest.Logic.Ledger;

namespace Gametest.Rules.BotCheck;

/// <summary>One row of <c>ledger_entries</c>: the transfer it belongs to, the account and the signed amount.</summary>
public sealed record LedgerEntryRow(string Key, string Account, long Amount);

/// <summary>One row of <c>ledger_transfers</c>.</summary>
public sealed record LedgerTransferRow(string Key, string From, string To, long Amount);

/// <summary>One row of <c>ledger_balances</c>.</summary>
public sealed record LedgerBalanceRow(string Account, long Balance);

/// <summary>
/// What the bot check reads off the ledger: the totals (Exists from the stored balances, Sourced and Sunk from the
/// entries, so the identity compares two independent sources), the transfers whose entries are not exactly two that sum
/// to 0, the accounts and transfers whose stored figures differ from their entries, and the refused bookings.
/// </summary>
public sealed record LedgerCounts(LedgerSum Sum, int OneSided, int BalancesDiffer, int OutOfBounds, long Duplicates, long Refused)
{
    /// <summary>
    /// Counts the ledger. Exists is the sum of the holder balances in <c>ledger_balances</c>; Sourced is minus the sum of
    /// the entries on source accounts, Sunk the sum on sink accounts. A transfer key is one-sided unless it has exactly two
    /// entries that sum to 0 on accounts that parse. Balances differ counts each account whose stored balance is not the
    /// sum of its entries (a missing side is 0) and each transfer whose amount is not the credit on its to-account or whose
    /// debit on its from-account is not minus the amount. Out of bounds counts the holders below 0, the sources above 0 and the
    /// sinks below 0, none of which a correct ledger has.
    /// </summary>
    public static LedgerCounts Count(
        IReadOnlyCollection<LedgerEntryRow> entries,
        IReadOnlyCollection<LedgerTransferRow> transfers,
        IReadOnlyCollection<LedgerBalanceRow> balances,
        long duplicates,
        long refused)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(transfers);
        ArgumentNullException.ThrowIfNull(balances);
        long sourced = 0;
        long sunk = 0;
        var perKey = new Dictionary<string, (int Count, long Sum, bool Bad)>(StringComparer.Ordinal);
        var perAccount = new Dictionary<string, long>(StringComparer.Ordinal);
        var perKeyAccount = new Dictionary<(string, string), long>();
        foreach (var transfer in transfers)
        {
            perKey.TryAdd(transfer.Key, (0, 0, false));
        }

        foreach (var entry in entries)
        {
            var known = LedgerAccount.TryParse(entry.Account, out var account);
            if (known)
            {
                if (account.Kind == AccountKind.Source)
                {
                    sourced -= entry.Amount;
                }
                else if (account.Kind == AccountKind.Sink)
                {
                    sunk += entry.Amount;
                }
            }

            var (count, sum, bad) = perKey.GetValueOrDefault(entry.Key);
            perKey[entry.Key] = (count + 1, sum + entry.Amount, bad || !known);
            perAccount[entry.Account] = perAccount.GetValueOrDefault(entry.Account) + entry.Amount;
            perKeyAccount[(entry.Key, entry.Account)] = perKeyAccount.GetValueOrDefault((entry.Key, entry.Account)) + entry.Amount;
        }

        long exists = 0;
        var outOfBounds = 0;
        var stored = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var balance in balances)
        {
            stored[balance.Account] = stored.GetValueOrDefault(balance.Account) + balance.Balance;
            if (!LedgerAccount.TryParse(balance.Account, out var account))
            {
                continue;
            }

            if (account.Kind == AccountKind.Holder)
            {
                exists += balance.Balance;
                if (balance.Balance < 0)
                {
                    outOfBounds++;
                }
            }
            else if ((account.Kind == AccountKind.Source && balance.Balance > 0) || (account.Kind == AccountKind.Sink && balance.Balance < 0))
            {
                outOfBounds++;
            }
        }

        var differ = perAccount.Keys.Union(stored.Keys, StringComparer.Ordinal)
            .Count(a => perAccount.GetValueOrDefault(a) != stored.GetValueOrDefault(a));
        differ += transfers.Count(t =>
            perKeyAccount.GetValueOrDefault((t.Key, t.To)) != t.Amount || perKeyAccount.GetValueOrDefault((t.Key, t.From)) != -t.Amount);

        var oneSided = perKey.Values.Count(v => v.Count != 2 || v.Sum != 0 || v.Bad);
        var booked = transfers.Select(t => t.Key).Distinct(StringComparer.Ordinal).Count();
        return new LedgerCounts(new LedgerSum(exists, sourced, sunk, booked), oneSided, differ, outOfBounds, duplicates, refused);
    }
}
