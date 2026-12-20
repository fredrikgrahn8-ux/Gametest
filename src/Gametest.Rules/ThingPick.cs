using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>What the client picks from what it sees when a backpack key is pressed.</summary>
public static class ThingPick
{
    /// <summary>
    /// The id of the nearest crate whose centre is within <paramref name="reachCm"/> of the feet (ground plane), the
    /// lowest id among equals; 0 when the client sees none, so the server may choose. A crate the player already carries
    /// (<paramref name="carried"/>), still shown on the ground until the next picture comes, is left out.
    /// </summary>
    public static int NearestCrate(IReadOnlyList<ThingSeen> seen, int xCm, int zCm, int reachCm, IReadOnlyCollection<int>? carried = null)
    {
        ArgumentNullException.ThrowIfNull(seen);
        var best = 0;
        var bestSquared = long.MaxValue;
        foreach (var thing in seen)
        {
            if (carried is not null && carried.Contains(thing.Id))
            {
                continue;
            }

            var squared = Squared(thing.XCm - xCm, thing.ZCm - zCm);
            if (squared <= (long)reachCm * reachCm && (squared < bestSquared || (squared == bestSquared && thing.Id < best)))
            {
                best = thing.Id;
                bestSquared = squared;
            }
        }

        return best;
    }

    /// <summary>
    /// The id of the nearest player, within reach or not (the server refuses one out of reach with its own words); 0 when
    /// there is no player at all.
    /// </summary>
    public static int NearestPlayer(IEnumerable<(int Id, int XCm, int ZCm)> players, int xCm, int zCm)
    {
        ArgumentNullException.ThrowIfNull(players);
        var best = 0;
        var bestSquared = long.MaxValue;
        foreach (var (id, px, pz) in players)
        {
            var squared = Squared(px - xCm, pz - zCm);
            if (squared < bestSquared || (squared == bestSquared && id < best))
            {
                best = id;
                bestSquared = squared;
            }
        }

        return best;
    }

    /// <summary>
    /// What a hand key asks for: the thing in the tool hand goes to the backpack (it, 0); with none there, the tool
    /// is taken in hand (0, 17), the server choosing which. A missing or short places list reads 0.
    /// </summary>
    public static (int ThingId, byte Place) ForHand(IReadOnlyList<int> carried, IReadOnlyList<byte>? places)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var id = FirstIn(carried, places, 17, 17);
        return id != 0 ? (id, (byte)0) : (0, (byte)17);
    }

    /// <summary>
    /// What the wear key asks for: the first carried thing in a place 1 to 14 comes off (it, 0); with none worn, the
    /// server is asked to put on in the chest plate (0, 3).
    /// </summary>
    public static (int ThingId, byte Place) ForWear(IReadOnlyList<int> carried, IReadOnlyList<byte>? places)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var id = FirstIn(carried, places, 1, 14);
        return id != 0 ? (id, (byte)0) : (0, (byte)3);
    }

    private static int FirstIn(IReadOnlyList<int> carried, IReadOnlyList<byte>? places, int low, int high)
    {
        for (var i = 0; i < carried.Count && places is not null && i < places.Count; i++)
        {
            if (places[i] >= low && places[i] <= high)
            {
                return carried[i];
            }
        }

        return 0;
    }

    private static long Squared(int dx, int dz) => ((long)dx * dx) + ((long)dz * dz);
}
