using Gametest.Logic.Ledger;

namespace Gametest.Rules.BotCheck;

/// <summary>One row of <c>ledger_entries</c>: the transfer it belongs to, the account and the signed amount.</summary>
public sealed record LedgerEntryRow(string Key, string Account, long Amount);

/// <summary>
/// What the bot check reads off the ledger: the totals by account kind, the transfers whose entries are not exactly two
/// that sum to 0, and how many bookings were refused as duplicates and for other reasons.
/// </summary>
public sealed record LedgerCounts(LedgerSum Sum, int OneSided, int Duplicates, int Refused)
{
    /// <summary>
    /// Counts the ledger from its entries, the keys in <c>ledger_transfers</c> and the rejected rows. Exists is the sum of
    /// the entries on holder accounts, Sourced minus the sum on source accounts, Sunk the sum on sink accounts. A transfer
    /// key (from either table) is one-sided unless it has exactly two entries that sum to 0 on accounts that parse.
    /// </summary>
    public static LedgerCounts Count(IEnumerable<LedgerEntryRow> entries, IEnumerable<string> transferKeys, int duplicates, int refused)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(transferKeys);
        long exists = 0;
        long sourced = 0;
        long sunk = 0;
        var perKey = new Dictionary<string, (int Count, long Sum, bool Bad)>(StringComparer.Ordinal);
        foreach (var key in transferKeys)
        {
            perKey.TryAdd(key, (0, 0, false));
        }

        var transfers = perKey.Count;
        foreach (var entry in entries)
        {
            var known = LedgerAccount.TryParse(entry.Account, out var account);
            if (known)
            {
                switch (account.Kind)
                {
                    case AccountKind.Holder:
                        exists += entry.Amount;
                        break;
                    case AccountKind.Source:
                        sourced -= entry.Amount;
                        break;
                    default:
                        sunk += entry.Amount;
                        break;
                }
            }

            var (count, sum, bad) = perKey.GetValueOrDefault(entry.Key);
            perKey[entry.Key] = (count + 1, sum + entry.Amount, bad || !known);
        }

        var oneSided = perKey.Values.Count(v => v.Count != 2 || v.Sum != 0 || v.Bad);
        return new LedgerCounts(new LedgerSum(exists, sourced, sunk, transfers), oneSided, duplicates, refused);
    }
}
