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

    /// <summary>The preset the world runs.</summary>
    public Preset Preset => preset;

    /// <summary>
    /// The lowest free place, the server that owns it now, and the place's helmet. A player already placed gets the same answer again, so
    /// a join asked twice (the first answer lost) is answered.
    /// </summary>
    public JoinReply Join(int playerId)
    {
        if (placeIndex.TryGetValue(playerId, out var placed))
        {
            return Reply(placed);
        }

        var taken = placeIndex.Values.ToHashSet();
        var index = 0;
        while (taken.Contains(index))
        {
            index++;
        }

        placeIndex[playerId] = index;
        return Reply(index);
    }

    /// <summary>Frees the player's place; an unknown player is ignored.</summary>
    public void Leave(int playerId) => placeIndex.Remove(playerId);

    private JoinReply Reply(int index)
    {
        var place = preset.PlaceFor(index);
        var number = index < byte.MaxValue ? (byte)(index + 1) : (byte)0;
        return new JoinReply(registry.Partition.OwnerOf(place.XCm, place.ZCm), place, number, (byte)preset.HelmetFor(index));
    }
}
