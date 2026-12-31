using Gametest.Logic;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The world module's state: which player holds which preset place, and so which cell server a joiner starts on.
/// Single-threaded; the service host's one loop is the only caller.
/// </summary>
public sealed class World(Preset preset, Registry registry)
{
    private readonly Preset preset = preset ?? throw new ArgumentNullException(nameof(preset));
    private readonly Registry registry = registry ?? throw new ArgumentNullException(nameof(registry));
    private readonly Dictionary<int, int> placeIndex = [];
    private readonly Dictionary<int, LastSeen> lastSeen = [];

    // What was last seen of each player here when it came: an old word once it leaves again.
    private readonly Dictionary<int, LastSeen?> cameFrom = [];

    /// <summary>The preset the world runs.</summary>
    public Preset Preset => preset;

    /// <summary>
    /// The lowest free place, the server that owns it now, and the place's helmet. A player already placed gets the same answer again, so
    /// a join asked twice (the first answer lost) is answered. A player that has been here before and left comes back where
    /// it was last judged to be, and as it was (<see cref="Saw"/>): leaving is not a way home. When nothing is known of it, a
    /// new player or one that no server found after its own fell (<see cref="LeaveUnfound"/>), it starts at the place, and does not
    /// return (<see cref="JoinReply.Returns"/>).
    /// </summary>
    public JoinReply Join(int playerId)
    {
        if (placeIndex.TryGetValue(playerId, out var placed))
        {
            return Reply(playerId, placed);
        }

        var taken = placeIndex.Values.ToHashSet();
        var index = 0;
        while (taken.Contains(index))
        {
            index++;
        }

        placeIndex[playerId] = index;
        cameFrom[playerId] = lastSeen.GetValueOrDefault(playerId);
        return Reply(playerId, index);
    }

    /// <summary>
    /// Frees the player's place; an unknown player is ignored. What was seen of it before it came is forgotten: where it is
    /// now, its cell server says (<see cref="Saw"/>), before this or after.
    /// </summary>
    public void Leave(int playerId)
    {
        if (placeIndex.Remove(playerId) && cameFrom.Remove(playerId, out var old) && old is not null && ReferenceEquals(old, lastSeen.GetValueOrDefault(playerId)))
        {
            lastSeen.Remove(playerId);
        }
    }

    /// <summary>
    /// Frees the place of a player whose window was gone before it came in: no cell server ever had it, so where it was last
    /// judged to be still holds, and closing the window while it waits to be let in is no way home. An unknown player is ignored.
    /// </summary>
    public void LeaveUnseen(int playerId)
    {
        placeIndex.Remove(playerId);
        cameFrom.Remove(playerId);
    }

    /// <summary>
    /// Frees the place of a player whose cell server fell and whom the next one never found. Where a body outlives its window
    /// (<see cref="Preset.LogOut"/>) one that was known to stand is still where that was: it had not been saved since it came in, so
    /// nothing newer is known, and a server that falls as one comes in is no way home. Else what was seen of it before is forgotten
    /// (<see cref="Leave"/>), as of one who lay down, whose row the next server reads however old it is.
    /// </summary>
    public void LeaveUnfound(int playerId)
    {
        if (preset.LogOut && lastSeen.TryGetValue(playerId, out var last) && last.Body != (byte)BodyState.Downed)
        {
            LeaveUnseen(playerId);
        }
        else
        {
            Leave(playerId);
        }
    }

    /// <summary>Where a player that has left was last judged to be, and what it was then, from the cell server that had it.</summary>
    public void Saw(int playerId, LastSeen last) => lastSeen[playerId] = last;

    /// <summary>
    /// The players that are kept from an evening before. Where a body outlives its window (<see cref="Preset.LogOut"/>) those who
    /// stood are known where they stood and as they were: a night is no way home. Where one who is down wakes in the outpost, those
    /// who lay down when all was closed are known as they lay, so that when they come in again their time is long up, and what they
    /// had stays where they fell. The others are left out, and begin at their places, whole. Whether one was leaving then, or had
    /// just come back, says nothing now: to come in is a coming back of its own (<see cref="JoinReply.Returns"/>).
    /// </summary>
    /// <param name="saved">Every saved player.</param>
    public void Resume(IReadOnlyList<SavedPlayer> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        foreach (var (player, turn) in saved.Select(s => (s.Player, s.Turn)))
        {
            var isDown = player.Body == (byte)BodyState.Downed;
            if (isDown ? preset.Outpost && preset.Distress : preset.LogOut)
            {
                Saw(player.PlayerId, new LastSeen(player.State, player.Suit, player.Body, !isDown ? 0 : player.CalledAt != 0 ? player.CalledAt : turn, player.Fight?.BodyTenths));
            }
        }
    }

    private JoinReply Reply(int playerId, int index)
    {
        var returns = lastSeen.TryGetValue(playerId, out var seen);
        var last = seen ?? new LastSeen(preset.PlaceFor(index));
        var place = last.Place;

        // The last number is not a player's (Watch.Place): from there on it is not known, which is 0.
        var number = index + 1 < Watch.Place ? (byte)(index + 1) : (byte)0;
        return new JoinReply(registry.Partition.OwnerOf(place.XCm, place.ZCm), place, number, (byte)preset.HelmetFor(index), last.Suit, last.Body, last.CalledAt, returns, last.BodyTenths);
    }
}
