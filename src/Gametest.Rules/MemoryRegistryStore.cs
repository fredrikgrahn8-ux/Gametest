using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The registry's storage in memory: for tests, and for a cluster started without a database.</summary>
public sealed class MemoryRegistryStore : IRegistryStore
{
    private readonly Lock gate = new();
    private readonly List<(int Server, int Player, long Fence, long Version)> owned = [];
    private ServerFence[] servers = [];
    private long lastFence;

    /// <summary>The owned rows, for tests.</summary>
    public IReadOnlyList<(int Server, int Player, long Fence, long Version)> Owned
    {
        get
        {
            lock (gate)
            {
                return [.. owned];
            }
        }
    }

    public Task ResetAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            owned.Clear();
            servers = [];
        }

        return Task.CompletedTask;
    }

    public Task<long> NextFenceAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult(++lastFence);
        }
    }

    public Task SaveMapAsync(PartitionMap map, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(map);
        lock (gate)
        {
            servers = [.. map.Servers];
            owned.RemoveAll(o => servers.Any(s => s.Server == o.Server && s.Replaced));
        }

        return Task.CompletedTask;
    }

    public Task<bool> WriteOwnedAsync(int server, long fence, long version, IReadOnlyList<int> players, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(players);
        lock (gate)
        {
            var entry = servers.FirstOrDefault(s => s.Server == server);
            if (entry is null || !Fencing.AcceptsWrite(entry, fence))
            {
                return Task.FromResult(false);
            }

            owned.RemoveAll(o => o.Server == server);
            owned.AddRange(players.Select(p => (server, p, fence, version)));
            return Task.FromResult(true);
        }
    }
}
