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

    private static long Squared(int dx, int dz) => ((long)dx * dx) + ((long)dz * dz);
}
