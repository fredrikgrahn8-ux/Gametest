namespace Gametest.Logic.Ledger;

/// <summary>An in-memory double-entry book: every booked transfer is two entries, and a key books once.</summary>
public sealed class LedgerBook
{
    private readonly HashSet<string> _keys = [];
    private readonly Dictionary<string, long> _balances = [];
    private readonly List<(string Key, string Account, long Amount)> _entries = [];
    private long _sourced;
    private long _sunk;

    /// <summary>Every entry, in booking order.</summary>
    public IReadOnlyList<(string Key, string Account, long Amount)> Entries => _entries;

    /// <summary>Books a transfer: checks it, then its key, then the holder's balance.</summary>
    /// <param name="t">The transfer.</param>
    /// <returns>The outcome; only <see cref="BookOutcome.Booked"/> changes the book.</returns>
    public BookOutcome Book(Transfer t)
    {
        var check = Transfer.Check(t);
        if (check != BookOutcome.Booked)
        {
            return check;
        }

        if (_keys.Contains(t.Key))
        {
            return BookOutcome.Duplicate;
        }

        _ = LedgerAccount.TryParse(t.From, out var from);
        _ = LedgerAccount.TryParse(t.To, out var to);
        if (from.Kind == AccountKind.Holder && BalanceOf(t.From) < t.Amount)
        {
            return BookOutcome.Lacking;
        }

        _keys.Add(t.Key);
        _entries.Add((t.Key, t.From, -t.Amount));
        _entries.Add((t.Key, t.To, t.Amount));
        _balances[t.From] = BalanceOf(t.From) - t.Amount;
        _balances[t.To] = BalanceOf(t.To) + t.Amount;
        if (from.Kind == AccountKind.Source)
        {
            _sourced += t.Amount;
        }

        if (to.Kind == AccountKind.Sink)
        {
            _sunk += t.Amount;
        }

        return BookOutcome.Booked;
    }

    /// <summary>The balance of an account; 0 when it has never been touched.</summary>
    /// <param name="account">The account text.</param>
    /// <returns>The balance (negative for a source, positive for a sink).</returns>
    public long BalanceOf(string account) => _balances.GetValueOrDefault(account);

    /// <summary>The totals.</summary>
    /// <returns>The sum.</returns>
    public LedgerSum Sum()
    {
        long exists = 0;
        foreach (var (account, balance) in _balances)
        {
            if (account.StartsWith("player:", StringComparison.Ordinal))
            {
                exists += balance;
            }
        }

        return new LedgerSum(exists, _sourced, _sunk, _keys.Count);
    }
}
