using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The ownership registry's storage: the map, the fencing sequence, and the players each server owns.</summary>
public interface IRegistryStore
{
    /// <summary>Empties the map, the owned players and the ownership history; the fencing sequence is kept.</summary>
    Task ResetAsync(CancellationToken cancellationToken);

    /// <summary>The next fencing number; one sequence for all servers, so any two can be compared.</summary>
    Task<long> NextFenceAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the stored cells and servers with the map's, and deletes the owned rows of every server the map marks
    /// replaced. A server the map newly marks replaced gets an empty claim in the ownership history.
    /// </summary>
    Task SaveMapAsync(PartitionMap map, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the server's owned rows with the players, but only when the stored entry for the server has
    /// <paramref name="fence"/> as its current number and is not replaced; otherwise nothing is written and the
    /// answer is false. A write that is taken is also appended to the ownership history. Writes no release.
    /// </summary>
    Task<bool> WriteOwnedAsync(int server, long fence, long version, IReadOnlyList<int> players, CancellationToken cancellationToken) =>
        WriteOwnedAsync(server, fence, version, players, [], cancellationToken);

    /// <summary>
    /// Replaces the server's owned rows with the players, but only when the stored entry for the server has
    /// <paramref name="fence"/> as its current number and is not replaced; otherwise nothing is written, no release
    /// either, and the answer is false. In the same write, before the server's own rows: for each release whose server
    /// is not replaced, its players are deleted from that server's owned rows, and one history row is appended for it
    /// with its remaining players in order, its current number as both fence and current fence, not replaced.
    /// </summary>
    Task<bool> WriteOwnedAsync(
        int server,
        long fence,
        long version,
        IReadOnlyList<int> players,
        IReadOnlyList<ClaimRelease> releases,
        CancellationToken cancellationToken);

    /// <summary>The ownership history: every write taken and every replacement, in <c>Seq</c> order.</summary>
    Task<IReadOnlyList<HistoryRow>> HistoryAsync(CancellationToken cancellationToken);
}
