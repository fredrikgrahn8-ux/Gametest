using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>Players to take out of <paramref name="Server"/>'s claim, because their targets have claimed them.</summary>
public sealed record ClaimRelease(int Server, IReadOnlyList<int> Players);

/// <summary>
/// The world module's record of the players each cell server has in transit: handed over, and not yet claimed by the
/// target. The giver keeps claiming such a player until its target's own write claims it; that write releases the
/// player from the giver's claim, and the pair is then completed, so a late report of the giver does not claim it again.
/// Single-threaded.
/// </summary>
public sealed class ClaimsInTransit
{
    // Per giver: its open transits, player to target, as its latest report listed them.
    private readonly Dictionary<int, Dictionary<int, int>> _open = [];

    // Per giver: the players in transit that their targets have claimed.
    private readonly Dictionary<int, HashSet<int>> _completed = [];

    /// <summary>
    /// Records the server's open transits, forgets its completed ones no longer listed, and returns the claim to write:
    /// <paramref name="players"/>, then every transit player not completed for this server, in order.
    /// </summary>
    public IReadOnlyList<int> ClaimOf(int server, IReadOnlyList<int> players, IReadOnlyList<InTransit> transit)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(transit);
        var open = new Dictionary<int, int>();
        foreach (var t in transit)
        {
            open[t.PlayerId] = t.Target;
        }

        _open[server] = open;
        var completed = _completed.GetValueOrDefault(server);
        completed?.RemoveWhere(p => !open.ContainsKey(p));
        List<int> claim = [.. players];
        claim.AddRange(transit.Select(t => t.PlayerId).Where(p => completed?.Contains(p) != true && !claim.Contains(p)).Distinct());
        return claim;
    }

    /// <summary>
    /// For each of <paramref name="players"/> with an open, not completed transit to <paramref name="taker"/> from
    /// another server: one release per giver, givers and players in order. Changes nothing.
    /// </summary>
    public IReadOnlyList<ClaimRelease> ReleasesFor(int taker, IReadOnlyList<int> players)
    {
        ArgumentNullException.ThrowIfNull(players);
        var taken = players.ToHashSet();
        List<ClaimRelease> releases = [];
        foreach (var (giver, open) in _open.Where(p => p.Key != taker).OrderBy(p => p.Key))
        {
            var completed = _completed.GetValueOrDefault(giver);
            List<int> released = [.. open
                .Where(t => t.Value == taker && taken.Contains(t.Key) && completed?.Contains(t.Key) != true)
                .Select(t => t.Key)
                .Order()];
            if (released.Count > 0)
            {
                releases.Add(new ClaimRelease(giver, released));
            }
        }

        return releases;
    }

    /// <summary>Marks each (giver, player) of the releases completed.</summary>
    public void Commit(IReadOnlyList<ClaimRelease> releases)
    {
        ArgumentNullException.ThrowIfNull(releases);
        foreach (var release in releases)
        {
            if (!_completed.TryGetValue(release.Server, out var completed))
            {
                _completed[release.Server] = completed = [];
            }

            completed.UnionWith(release.Players);
        }
    }

    /// <summary>The players of <paramref name="transit"/> already completed for <paramref name="giver"/>, in order.</summary>
    public IReadOnlyList<int> TakenFrom(int giver, IReadOnlyList<InTransit> transit)
    {
        ArgumentNullException.ThrowIfNull(transit);
        var completed = _completed.GetValueOrDefault(giver);
        return completed is null ? [] : [.. transit.Select(t => t.PlayerId).Where(completed.Contains)];
    }

    /// <summary>A replaced server: its transits and completions are dropped.</summary>
    public void Forget(int server)
    {
        _open.Remove(server);
        _completed.Remove(server);
    }
}
