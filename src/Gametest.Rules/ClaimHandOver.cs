using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The world module's answer to a cell server's report, once the registry has given its verdict: the claim it writes,
/// and the players in transit it tells the giver were taken.
/// </summary>
public static class ClaimHandOver
{
    /// <summary>
    /// For an accepted report, writes the server's claim (<see cref="ClaimsInTransit.ClaimOf"/>: its players and those
    /// in transit not yet taken) with the releases its players make of other servers' transits, under the map's
    /// version; the releases are completed only when the store takes the write, and a refused write is answered
    /// <see cref="Verdict.Replaced"/>. Any other verdict writes nothing. The reply carries the server's current number
    /// in <paramref name="map"/>, the map, the report's number and the players of its transit already taken.
    /// </summary>
    public static async Task<OwnedReply> AnswerAsync(
        OwnedReport report,
        Verdict verdict,
        PartitionMap map,
        ClaimsInTransit transit,
        IRegistryStore store,
        CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(transit);
        ArgumentNullException.ThrowIfNull(store);
        if (verdict == Verdict.Accepted)
        {
            // The giver keeps claiming its players in transit until their targets' own writes take them out of its claim.
            var claim = transit.ClaimOf(report.Server, report.Players, report.Transit);
            var releases = transit.ReleasesFor(report.Server, report.Players);
            if (await store.WriteOwnedAsync(report.Server, report.Fence, map.Version, claim, releases, cancellation).ConfigureAwait(false))
            {
                transit.Commit(releases);
            }
            else
            {
                verdict = Verdict.Replaced;
            }
        }

        var current = map.Servers.FirstOrDefault(s => s.Server == report.Server)?.Current ?? report.Fence;
        var taken = transit.TakenFrom(report.Server, report.Transit);
        return new OwnedReply(verdict, current, map, report.Number, [.. taken]);
    }
}
