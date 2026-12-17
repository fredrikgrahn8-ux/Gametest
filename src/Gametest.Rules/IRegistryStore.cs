using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The ownership registry's storage: the map, the fencing sequence, and the players each server owns.</summary>
public interface IRegistryStore
{
    /// <summary>Empties the map and the owned players; the fencing sequence is kept.</summary>
    Task ResetAsync(CancellationToken cancellationToken);

    /// <summary>The next fencing number; one sequence for all servers, so any two can be compared.</summary>
    Task<long> NextFenceAsync(CancellationToken cancellationToken);

    /// <summary>Replaces the stored cells and servers with the map's, and deletes the owned rows of every server the map marks replaced.</summary>
    Task SaveMapAsync(PartitionMap map, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the server's owned rows with the players, but only when the stored entry for the server has
    /// <paramref name="fence"/> as its current number and is not replaced; otherwise nothing is written and the
    /// answer is false.
    /// </summary>
    Task<bool> WriteOwnedAsync(int server, long fence, long version, IReadOnlyList<int> players, CancellationToken cancellationToken);
}
