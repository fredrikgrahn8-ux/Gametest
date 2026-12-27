namespace Gametest.Logic.Ledger;

/// <summary>
/// An in-memory double-entry book: every leg of a booked transfer is two entries, and a key books once, all its legs or none. Each asset is booked
/// apart: cells, and each thing, whose holders never hold more than one and whose place is kept while it lies on the
/// ground.
/// </summary>
public sealed class LedgerBook
{
    private readonly HashSet<string> _keys = [];
    private readonly Dictionary<(string Account, string Asset), long> _balances = [];
    private readonly List<(string Key, string Account, long Amount)> _entries = [];
    private readonly Dictionary<string, (long Sourced, long Sunk, long Transfers)> _totals = [];
    private readonly Dictionary<string, (int XCm, int ZCm, long Placed)> _places = [];
    private long _placed;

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

        if (t.From.StartsWith("source:", StringComparison.Ordinal) && LedgerAssets.IsSingle(t.Asset) && _totals.GetValueOrDefault(t.Asset).Sourced >= 1)
        {
            // A thing is made once: a second making, under any key and to any account, is the same making again.
            return BookOutcome.Duplicate;
        }

        var legs = t.Legs;
        var balances = t.Touches.ToDictionary(a => a, a => BalanceOf(a.Account, a.Asset));
        var outcome = t.WorkOut(balances);
        if (outcome != BookOutcome.Booked)
        {
            return outcome;
        }

        _keys.Add(t.Key);
        foreach (var (at, balance) in balances)
        {
            _balances[at] = balance;
        }

        foreach (var leg in legs)
        {
            Enter(t.Key, leg, xCm, zCm);
        }

        return BookOutcome.Booked;
    }

    // The two entries of a leg, its asset's totals and its place.
    private void Enter(string key, TransferLeg leg, int xCm, int zCm)
    {
        _ = LedgerAccount.TryParse(leg.From, out var from);
        _ = LedgerAccount.TryParse(leg.To, out var to);
        _entries.Add((key, leg.From, -leg.Amount));
        _entries.Add((key, leg.To, leg.Amount));
        var (sourced, sunk, transfers) = _totals.GetValueOrDefault(leg.Asset);
        _totals[leg.Asset] = (
            sourced + (from.Kind == AccountKind.Source ? leg.Amount : 0),
            sunk + (to.Kind == AccountKind.Sink ? leg.Amount : 0),
            transfers + 1);
        if (from.Kind == AccountKind.Ground)
        {
            _places.Remove(leg.Asset);
        }

        if (to.Kind == AccountKind.Ground)
        {
            _places[leg.Asset] = (xCm, zCm, ++_placed);
        }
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

    /// <summary>
    /// Every thing a player, a locker, a backpack, the silo, the vault or the ground holds now, in asset order, with its place when it lies on the
    /// ground; and those thrown away, held by <see cref="LedgerAccount.ThrownAway"/>, so that a cell server that comes back with an older save
    /// hears that they are gone. What went to any other sink is left out.
    /// </summary>
    /// <returns>The holdings.</returns>
    public IReadOnlyList<ThingHolding> Things()
    {
        List<ThingHolding> things = [];
        foreach (var ((account, asset), balance) in _balances)
        {
            if (balance == 1 && LedgerAssets.IsThing(asset) && LedgerAccount.TryParse(account, out var parsed) && (parsed.IsHolder || account == LedgerAccount.ThrownAway))
            {
                var (x, z, placed) = parsed.Kind == AccountKind.Ground ? _places.GetValueOrDefault(asset) : default;
                things.Add(new ThingHolding(asset, account, x, z, BalanceOf($"thing:{asset["crate-".Length..]}"), LedgerAssets.BackpackOwner(asset) == 0 ? 0 : placed));
            }
        }

        return [.. things.OrderBy(t => t.Asset, StringComparer.Ordinal)];
    }

    /// <summary>What each player, actor and order holds of cells, of ore and of papers, and the ore in each silo, 0 left out, in ordinal order of account and asset.</summary>
    /// <returns>The holdings.</returns>
    public IReadOnlyList<LedgerHolding> Holdings() =>
    [
        .. _balances
            .Where(b => b.Value != 0 && !LedgerAssets.IsThing(b.Key.Asset)
                && LedgerAccount.TryParse(b.Key.Account, out var account) && Tells(account.Kind, b.Key.Asset))
            .Select(b => new LedgerHolding(b.Key.Account, b.Key.Asset, b.Value))
            .OrderBy(h => h.Account, StringComparer.Ordinal).ThenBy(h => h.Asset, StringComparer.Ordinal),
    ];

    private static bool Tells(AccountKind kind, string asset) =>
        kind is AccountKind.Holder or AccountKind.Actor or AccountKind.Order || (kind == AccountKind.Thing && asset == LedgerAssets.Ore);
}
