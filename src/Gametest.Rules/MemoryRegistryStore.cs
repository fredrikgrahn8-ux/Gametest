using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The registry's storage in memory: for tests, and for a cluster started without a database.</summary>
public sealed class MemoryRegistryStore : IRegistryStore
{
    private readonly Lock gate = new();
    private readonly List<(int Server, int Player, long Fence, long Version)> owned = [];
    private readonly List<HistoryRow> history = [];
    private ServerFence[] servers = [];
    private long lastFence;
    private long lastSeq;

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
            history.Clear();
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
            foreach (var entry in map.Servers.Where(s => s.Replaced && !servers.Any(old => old.Server == s.Server && old.Replaced)))
            {
                Append(entry.Server, [], entry.Current, entry.Current);
            }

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
            Append(server, [.. players], fence, entry.Current);
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<HistoryRow>> HistoryAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            return Task.FromResult<IReadOnlyList<HistoryRow>>([.. history]);
        }
    }

    private void Append(int server, IReadOnlyList<int> players, long fence, long currentFence) =>
        history.Add(new HistoryRow(++lastSeq, server, players, fence, currentFence, TimeProvider.System.GetUtcNow()));
}
