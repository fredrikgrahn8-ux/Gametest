namespace Gametest.Logic.Ledger;

/// <summary>
/// An in-memory double-entry book: every booked transfer is two entries, and a key books once. Each asset is booked
/// apart: cells, and each thing, whose holders never hold more than one and whose place is kept while it lies on the
/// ground.
/// </summary>
public sealed class LedgerBook
{
    private readonly HashSet<string> _keys = [];
    private readonly Dictionary<(string Account, string Asset), long> _balances = [];
    private readonly List<(string Key, string Account, long Amount)> _entries = [];
    private readonly Dictionary<string, (long Sourced, long Sunk, long Transfers)> _totals = [];
    private readonly Dictionary<string, (int XCm, int ZCm)> _places = [];

    /// <summary>Every entry, in booking order.</summary>
    public IReadOnlyList<(string Key, string Account, long Amount)> Entries => _entries;

    /// <summary>
    /// Books a transfer: checks it, then its key, then that a thing from a source is not made a second time (a
    /// <see cref="BookOutcome.Duplicate"/>), then the giving holder's balance, then that a holder of a thing would not hold two. A thing booked to the ground lies at the place given; one taken off the ground loses its place.
    /// </summary>
    /// <param name="t">The transfer.</param>
    /// <param name="xCm">Where on the ground a thing booked to the ground lies; ignored otherwise.</param>
    /// <param name="zCm">Where on the ground a thing booked to the ground lies; ignored otherwise.</param>
    /// <returns>The outcome; only <see cref="BookOutcome.Booked"/> changes the book.</returns>
    public BookOutcome Book(Transfer t, int xCm = 0, int zCm = 0)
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
        if (from.Kind == AccountKind.Source && LedgerAssets.IsThing(t.Asset) && _totals.GetValueOrDefault(t.Asset).Sourced >= 1)
        {
            // A thing is made once: a second making, under any key and to any account, is the same making again.
            return BookOutcome.Duplicate;
        }

        if (from.IsHolder && BalanceOf(t.From, t.Asset) < t.Amount)
        {
            return BookOutcome.Lacking;
        }

        if (to.IsHolder && LedgerAssets.IsThing(t.Asset) && BalanceOf(t.To, t.Asset) >= 1)
        {
            return BookOutcome.Invalid;
        }

        _keys.Add(t.Key);
        _entries.Add((t.Key, t.From, -t.Amount));
        _entries.Add((t.Key, t.To, t.Amount));
        _balances[(t.From, t.Asset)] = BalanceOf(t.From, t.Asset) - t.Amount;
        _balances[(t.To, t.Asset)] = BalanceOf(t.To, t.Asset) + t.Amount;
        var (sourced, sunk, transfers) = _totals.GetValueOrDefault(t.Asset);
        _totals[t.Asset] = (
            sourced + (from.Kind == AccountKind.Source ? t.Amount : 0),
            sunk + (to.Kind == AccountKind.Sink ? t.Amount : 0),
            transfers + 1);
        if (from.Kind == AccountKind.Ground)
        {
            _places.Remove(t.Asset);
        }

        if (to.Kind == AccountKind.Ground)
        {
            _places[t.Asset] = (xCm, zCm);
        }

        return BookOutcome.Booked;
    }

    /// <summary>The cells balance of an account; 0 when it has never been touched.</summary>
    /// <param name="account">The account text.</param>
    /// <returns>The balance (negative for a source, positive for a sink).</returns>
    public long BalanceOf(string account) => BalanceOf(account, LedgerAssets.Cells);

    /// <summary>The balance of an account in one asset; 0 when it has never been touched.</summary>
    /// <param name="account">The account text.</param>
    /// <param name="asset">The asset.</param>
    /// <returns>The balance (negative for a source, positive for a sink).</returns>
    public long BalanceOf(string account, string asset) => _balances.GetValueOrDefault((account, asset));

    /// <summary>The totals of cells; things never change them.</summary>
    /// <returns>The sum.</returns>
    public LedgerSum Sum() => Sum(LedgerAssets.Cells);

    /// <summary>The totals of one asset: what its holders hold, what came from sources, what went to sinks, and its transfers.</summary>
    /// <param name="asset">The asset.</param>
    /// <returns>The sum; all 0 for an asset never booked.</returns>
    public LedgerSum Sum(string asset)
    {
        long exists = 0;
        foreach (var ((account, held), balance) in _balances)
        {
            if (held == asset && LedgerAccount.TryParse(account, out var parsed) && parsed.IsHolder)
            {
                exists += balance;
            }
        }

        var (sourced, sunk, transfers) = _totals.GetValueOrDefault(asset);
        return new LedgerSum(exists, sourced, sunk, transfers);
    }

    /// <summary>Every thing a player or the ground holds now, in asset order, with its place when it lies on the ground.</summary>
    /// <returns>The holdings.</returns>
    public IReadOnlyList<ThingHolding> Things()
    {
        List<ThingHolding> things = [];
        foreach (var ((account, asset), balance) in _balances)
        {
            if (balance == 1 && LedgerAssets.IsThing(asset) && LedgerAccount.TryParse(account, out var parsed) && parsed.IsHolder)
            {
                var (x, z) = parsed.Kind == AccountKind.Ground ? _places.GetValueOrDefault(asset) : default;
                things.Add(new ThingHolding(asset, account, x, z, BalanceOf($"thing:{asset["crate-".Length..]}")));
            }
        }

        return [.. things.OrderBy(t => t.Asset, StringComparer.Ordinal)];
    }
}
