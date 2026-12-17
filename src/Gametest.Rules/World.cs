using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The world module's state: which player holds which preset place, and so which cell server a joiner starts on.
/// Single-threaded; the service host's one loop is the only caller.
/// </summary>
public sealed class World(Preset preset)
{
    private readonly Preset preset = preset ?? throw new ArgumentNullException(nameof(preset));
    private readonly Dictionary<int, int> placeIndex = [];

    /// <summary>The lowest free place, and the server that owns it. Throws if the player is already placed.</summary>
    public JoinReply Join(int playerId)
    {
        if (placeIndex.ContainsKey(playerId))
        {
            throw new InvalidOperationException($"Player {playerId} is already in the world.");
        }

        var taken = placeIndex.Values.ToHashSet();
        var index = 0;
        while (taken.Contains(index))
        {
            index++;
        }

        placeIndex[playerId] = index;
        var place = preset.PlaceFor(index);
        return new JoinReply(preset.Partition.OwnerOf(place.XCm, place.ZCm), place);
    }

    /// <summary>Frees the player's place; an unknown player is ignored.</summary>
    public void Leave(int playerId) => placeIndex.Remove(playerId);
}
