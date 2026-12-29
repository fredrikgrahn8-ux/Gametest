using System.Globalization;
using System.Security.Cryptography;
using Gametest.Logic.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Who is who at the gateway, until there are accounts (concept 16.12): a window keeps a long random key of its own, and
/// one that comes again with a key known here is the same player as before, with what is that player's in the ledger. The
/// keys are secrets; only their hashes are kept, in memory, so a gateway that starts again knows no one but those it is
/// given (<see cref="Know"/>), in a world that is kept. Single-threaded.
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
    private readonly Dictionary<int, KnownPerson> notKept = [];
    private int lastId;

    /// <summary>Begins above every number the ledger knows, so that a gateway that starts again gives no one another's goods.</summary>
    /// <param name="ledger">The ledger's answer to who holds what (<see cref="Protocol.Subjects.EconomyThings"/>).</param>
    public void StartAbove(ThingsReply ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        var accounts = ledger.Things.Select(t => t.Owner).Concat((ledger.Holdings ?? []).Select(h => h.Account));
        foreach (var account in accounts)
        {
            if (LedgerAccount.TryParse(account, out var holder)
                && holder.Kind is AccountKind.Holder or AccountKind.Locker
                && int.TryParse(holder.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                lastId = Math.Max(lastId, id);
            }
        }
    }

    /// <summary>Takes up who the saving service has kept from the evenings before, and begins above every number it has seen.</summary>
    /// <param name="kept">The saving service's answer (<see cref="Protocol.Subjects.SavingPersons"/>).</param>
    public void Know(PersonsReply kept)
    {
        ArgumentNullException.ThrowIfNull(kept);
        foreach (var person in kept.Persons)
        {
            known[Convert.ToHexString(person.KeyHash)] = person.PlayerId;
        }

        lastId = Math.Max(lastId, kept.HighestPlayer);
    }

    /// <summary>What the saving service is to keep of a player before it is let into a world that is kept.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>Its number and the hash of its key; null when it has no key, or is kept already.</returns>
    public KnownPerson? ToRemember(int playerId) => notKept.GetValueOrDefault(playerId);

    /// <summary>The saving service has kept the player, so it is not to be asked again.</summary>
    /// <param name="playerId">The player.</param>
    public void Remembered(int playerId) => notKept.Remove(playerId);

    /// <summary>
    /// Someone connects: the player its key is known for; else a new player, for whom an unknown key is remembered from now
    /// on. When that player is connected now (its window was killed, or another one is open), the gateway is to drop that
    /// connection first: there are never two with one key.
    /// </summary>
    /// <param name="key">Its key, or empty for none.</param>
    /// <param name="nowMs">The gateway's clock.</param>
    /// <returns>The player's id, whether it has been here before, how long to wait before it joins the world, and whether an older connection of its is to be dropped.</returns>
    public (int PlayerId, bool Again, long WaitMs, bool Drop) Come(ReadOnlySpan<byte> key, long nowMs)
    {
        var keyHash = key.IsEmpty ? null : SHA256.HashData(key);
        var hash = keyHash is null ? null : Convert.ToHexString(keyHash);
        if (hash is not null && known.TryGetValue(hash, out var id))
        {
            var drop = !here.Add(id);
            if (drop)
            {
                leftAtMs[id] = nowMs;
            }

            // One who was given by the saving service has not left since this gateway began, and does not wait. When the gateway
            // alone started again the cell server still has the player: where a body outlives its window the window is welcomed to
            // it, and else the join is passed over and the window waits until reopened.
            return (id, true, leftAtMs.TryGetValue(id, out var leftAt) ? Math.Max(0, leftAt + QuietMs - nowMs) : 0, drop);
        }

        id = ++lastId;
        here.Add(id);
        if (keyHash is not null && hash is not null)
        {
            known.Add(hash, id);
            notKept.Add(id, new KnownPerson(keyHash, id));
        }

        return (id, false, 0, false);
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
