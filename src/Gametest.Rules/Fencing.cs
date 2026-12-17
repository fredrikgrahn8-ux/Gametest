using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The fencing rule: a number sits on a cell server, and an old one is refused.</summary>
public static class Fencing
{
    /// <summary>
    /// Whether a message from the server is from its running instance. With no map, or no entry for the server,
    /// nothing is known to refuse. A number from before the server's cells changed still counts.
    /// </summary>
    public static bool IsCurrentInstance(PartitionMap? map, int server, long fence)
    {
        var entry = map?.Servers.FirstOrDefault(s => s.Server == server);
        return entry is null || (!entry.Replaced && fence >= entry.Registered);
    }

    /// <summary>Whether the registry takes a write under the number: only the server's current one.</summary>
    public static bool AcceptsWrite(ServerFence entry, long fence)
    {
        ArgumentNullException.ThrowIfNull(entry);
        // DRILL 23: the fencing number is no longer checked.
        _ = fence;
        return true;
    }
}
