using Gametest.Logic.Things;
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

    /// <summary>What the key for the nearest thing asks for: a backpack somebody left is emptied, and so is the open silo; anything else is picked up.</summary>
    /// <param name="thingId">The thing, from <see cref="NearestCrate"/>, or the silo's (<see cref="Gametest.Logic.Work.Silo.ThingId"/>); 0 lets the server choose.</param>
    /// <returns>The message to send.</returns>
    public static IMessage Take(int thingId) => Gametest.Logic.Outposts.Backpacks.Is(thingId) || thingId == Gametest.Logic.Work.Silo.ThingId ? new EmptyBackpack(thingId) : new PickUp(thingId);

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
    /// What a hand key asks for: with a tool in the tool hand, the next carried thing in no place whose kind goes in the
    /// tool hand, searching from just after the one in hand and wrapping, is asked for (it, 17) so the tools swap; with
    /// none, the one in hand goes to the backpack (it, 0). With none in hand, the next tool
    /// in the backpack is taken in hand (it, 17): the first carried thing in no place whose kind goes in the tool hand,
    /// searching from just after <paramref name="lastHeld"/> in carried order and wrapping (from the start when it is 0
    /// or not carried). With no tool, (0, 17), so the server answers as it does. A missing or short places list reads 0.
    /// </summary>
    /// <param name="carried">The ids of the carried things.</param>
    /// <param name="recipes">The recipe of each carried thing, in carried order.</param>
    /// <param name="places">The place of each carried thing, or null.</param>
    /// <param name="lastHeld">The id of the tool last in hand, or 0.</param>
    /// <returns>The thing and the place to ask for.</returns>
    /// <exception cref="ArgumentException"><paramref name="recipes"/> is shorter than <paramref name="carried"/>.</exception>
    public static (int ThingId, byte Place) ForHand(IReadOnlyList<int> carried, IReadOnlyList<CrateRecipe> recipes, IReadOnlyList<byte>? places, int lastHeld)
    {
        ArgumentNullException.ThrowIfNull(carried);
        ArgumentNullException.ThrowIfNull(recipes);
        if (recipes.Count < carried.Count)
        {
            throw new ArgumentException("recipes must have one for each carried thing.", nameof(recipes));
        }

        var handIndex = -1;
        for (var i = 0; i < carried.Count && places is not null && i < places.Count; i++)
        {
            if (places[i] == 17)
            {
                handIndex = i;
                break;
            }
        }

        if (handIndex >= 0)
        {
            // A second tool in the backpack is swapped in; with none the one in hand goes back.
            for (var n = 1; n < carried.Count; n++)
            {
                var i = (handIndex + n) % carried.Count;
                var place = i < places!.Count ? places[i] : 0;
                if (place == 0 && GearPlaces.Goes(CellThings.KindOf(recipes[i]), GearPlace.Tool))
                {
                    return (carried[i], 17);
                }
            }

            return (carried[handIndex], 0);
        }

        var start = 0;
        for (var i = 0; i < carried.Count; i++)
        {
            if (lastHeld != 0 && carried[i] == lastHeld)
            {
                start = i + 1;
                break;
            }
        }

        for (var n = 0; n < carried.Count; n++)
        {
            var i = (start + n) % carried.Count;
            var place = places is not null && i < places.Count ? places[i] : 0;
            if (place == 0 && GearPlaces.Goes(CellThings.KindOf(recipes[i]), GearPlace.Tool))
            {
                return (carried[i], 17);
            }
        }

        return (0, 17);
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
