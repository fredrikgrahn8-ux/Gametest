using System.Security.Cryptography;

namespace Gametest.Rules;

/// <summary>
/// Who is who at the gateway, until there are accounts (concept 16.12): a window keeps a long random key of its own, and
/// one that comes again with a key known here is the same player as before, with what is that player's in the ledger. The
/// keys are secrets; only their hashes are kept, in memory, so a gateway that starts again knows no one. Single-threaded.
/// </summary>
public sealed class Persons
{
    /// <summary>
    /// How long after a player left it may be let in again, in milliseconds, so that every server has heard that it left
    /// before it hears that it came. The AI's first figure of 23 December 2026.
    /// </summary>
    public const long QuietMs = 3_000;

    private readonly Dictionary<string, int> known = [];
    private readonly HashSet<int> here = [];
    private readonly Dictionary<int, long> leftAtMs = [];
    private int lastId;

    /// <summary>
    /// Someone connects: the player its key is known for, when that player is not connected now; else a new player, for
    /// whom an unknown key is remembered from now on.
    /// </summary>
    /// <param name="key">Its key, or empty for none.</param>
    /// <param name="nowMs">The gateway's clock.</param>
    /// <returns>The player's id, whether it has been here before, and how long to wait before it joins the world.</returns>
    public (int PlayerId, bool Again, long WaitMs) Come(ReadOnlySpan<byte> key, long nowMs)
    {
        var hash = key.IsEmpty ? null : Convert.ToHexString(SHA256.HashData(key));
        if (hash is not null && known.TryGetValue(hash, out var id) && here.Add(id))
        {
            return (id, true, Math.Max(0, leftAtMs[id] + QuietMs - nowMs));
        }

        id = ++lastId;
        here.Add(id);
        if (hash is not null)
        {
            known.TryAdd(hash, id);
        }

        return (id, false, 0);
    }

    /// <summary>A player's connection has ended.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="nowMs">The gateway's clock.</param>
    public void Leave(int playerId, long nowMs)
    {
        if (here.Remove(playerId))
        {
            leftAtMs[playerId] = nowMs;
        }
    }
}
