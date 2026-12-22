using System.Globalization;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// What a service knows of each cell server's fencing number: the newest entry seen on the partition map. A message
/// from a server whose number is old is from a stale instance, and is refused.
/// </summary>
public sealed class FenceBook
{
    private readonly object _lock = new();
    private readonly Dictionary<int, ServerFence> _entries = [];

    /// <summary>Whether the offered entry is newer than the kept one: a later registration, or the same one now replaced.</summary>
    public static bool IsNewer(ServerFence? kept, ServerFence offered)
    {
        ArgumentNullException.ThrowIfNull(offered);
        return kept is null
            || offered.Registered > kept.Registered
            || (offered.Registered == kept.Registered && offered.Replaced && !kept.Replaced);
    }

    /// <summary>Takes each server entry of the map that is newer than the one kept; returns how many changed.</summary>
    public int Take(PartitionMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var changed = 0;
        lock (_lock)
        {
            foreach (var offered in map.Servers)
            {
                if (_entries.TryGetValue(offered.Server, out var kept) ? IsNewer(kept, offered) : true)
                {
                    _entries[offered.Server] = offered;
                    changed++;
                }
            }
        }

        return changed;
    }

    /// <summary>Whether a message from the server under the number is from its running instance. Server 0 is never fenced.</summary>
    public bool Accepts(int server, long fence)
    {
        if (server == 0)
        {
            return true;
        }

        lock (_lock)
        {
            return !_entries.TryGetValue(server, out var entry) || (!entry.Replaced && fence >= entry.Registered);
        }
    }

    /// <summary>The entry kept for the server, or null.</summary>
    public ServerFence? Of(int server)
    {
        lock (_lock)
        {
            return _entries.GetValueOrDefault(server);
        }
    }

    /// <summary>The line a cell server logs when told its number is old.</summary>
    public static string StopLine(int server, long fence, string refuser, string? key)
    {
        var what = key ?? "a save";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"cell server {server}: the {refuser} refused {what}: fencing number {fence} is old; it stops");
    }
}
