namespace Gametest.Logic.Things;

/// <summary>One move of a thing from a place to a place; <see cref="GearPlace.None"/> is the backpack.</summary>
/// <param name="Thing">The thing's id.</param>
/// <param name="From">Where it is.</param>
/// <param name="To">Where it goes.</param>
/// <param name="DoneAt">The turn the move is done.</param>
/// <param name="Out">The thing that leaves <paramref name="To"/> for the backpack when the move ends; 0 when this is not a swap.</param>
public readonly record struct GearMove(int Thing, GearPlace From, GearPlace To, uint DoneAt, int Out = 0)
{
    /// <summary>Whether this move swaps the thing in <see cref="To"/> out for <see cref="Thing"/>.</summary>
    public bool IsSwap => Out != 0;
}

/// <summary>Why a move did not start. The values are fixed.</summary>
public enum GearRefusal : byte
{
    /// <summary>Nothing refused.</summary>
    None = 0,

    /// <summary>The thing's kind does not go in that place.</summary>
    DoesNotGoThere = 1,

    /// <summary>Another thing is in that place.</summary>
    PlaceTaken = 2,

    /// <summary>Another move is under way.</summary>
    Busy = 3,
}

/// <summary>What one member has in the seventeen places, and the one move that can be under way. Single-threaded.</summary>
public sealed class Gear
{
    private readonly SortedDictionary<GearPlace, int> placed = [];

    /// <summary>The move under way, or null.</summary>
    public GearMove? Moving { get; private set; }

    /// <summary>The things in places, in place order.</summary>
    public IReadOnlyList<(int Thing, GearPlace Place)> Placed => [.. placed.Select(p => (p.Value, p.Key))];

    /// <summary>The place a thing is in; none for a thing in no place.</summary>
    public GearPlace PlaceOf(int thing)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(thing, 1);
        foreach (var (place, id) in placed)
        {
            if (id == thing)
            {
                return place;
            }
        }

        return GearPlace.None;
    }

    /// <summary>The thing in a place; 0 when it is empty.</summary>
    public int In(GearPlace place)
    {
        CheckPlace(place, allowNone: false);
        return placed.GetValueOrDefault(place);
    }

    /// <summary>Starts moving a thing to a place (none: the backpack); see <see cref="GearRefusal"/>.</summary>
    public GearRefusal Start(int thing, ThingKind kind, GearPlace to, uint turn, int turnsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(thing, 1);
        CheckPlace(to, allowNone: true);
        if (Moving is not null)
        {
            return GearRefusal.Busy;
        }

        var from = PlaceOf(thing);
        if (from == to)
        {
            return GearRefusal.None;
        }

        if (to != GearPlace.None && !GearPlaces.Goes(kind, to))
        {
            return GearRefusal.DoesNotGoThere;
        }

        if (to != GearPlace.None && placed.ContainsKey(to))
        {
            return GearRefusal.PlaceTaken;
        }

        Moving = new GearMove(thing, from, to, turn + (uint)(GearPlaces.MoveSeconds(from, to) * turnsPerSecond));
        return GearRefusal.None;
    }

    /// <summary>
    /// Starts swapping a thing from the backpack with the one in a full hand place; refused with
    /// <see cref="GearRefusal.Busy"/> during a move, and with <see cref="GearRefusal.DoesNotGoThere"/> when the place is
    /// not a hand, the kind does not go there, the thing is in a place, or the hand is empty.
    /// </summary>
    public GearRefusal StartSwap(int thing, ThingKind kind, GearPlace to, uint turn, int turnsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(thing, 1);
        CheckPlace(to, allowNone: false);
        if (Moving is not null)
        {
            return GearRefusal.Busy;
        }

        if (GearPlaces.GroupOf(to) != GearGroup.Hands || !GearPlaces.Goes(kind, to) || PlaceOf(thing) != GearPlace.None
            || !placed.TryGetValue(to, out var outgoing))
        {
            return GearRefusal.DoesNotGoThere;
        }

        Moving = new GearMove(thing, GearPlace.None, to, turn + (uint)(GearPlaces.SwapSeconds * turnsPerSecond), outgoing);
        return GearRefusal.None;
    }

    /// <summary>Applies the move under way when its turn has come; returns it, or null.</summary>
    public GearMove? Finish(uint turn)
    {
        if (Moving is not { } move || turn < move.DoneAt)
        {
            return null;
        }

        Moving = null;
        if (move.From != GearPlace.None)
        {
            placed.Remove(move.From);
        }

        if (move.To != GearPlace.None)
        {
            placed[move.To] = move.Thing;
        }

        return move;
    }

    /// <summary>Empties a thing's place and drops a move of it.</summary>
    public void Forget(int thing)
    {
        var place = PlaceOf(thing);
        if (place != GearPlace.None)
        {
            placed.Remove(place);
        }

        if (Moving is { } move && (move.Thing == thing || move.Out == thing))
        {
            Moving = null;
        }
    }

    /// <summary>Drops the move under way.</summary>
    public void Cancel() => Moving = null;

    /// <summary>Puts a thing in a place at once, for a hand-over or a save; false, and the thing in no place, when it does not go there or the place holds another.</summary>
    public bool Set(int thing, ThingKind kind, GearPlace place)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(thing, 1);
        CheckPlace(place, allowNone: true);
        var from = PlaceOf(thing);
        if (from != GearPlace.None)
        {
            placed.Remove(from);
        }

        if (place == GearPlace.None)
        {
            return true;
        }

        if (!GearPlaces.Goes(kind, place) || placed.ContainsKey(place))
        {
            return false;
        }

        placed[place] = thing;
        return true;
    }

    private static void CheckPlace(GearPlace place, bool allowNone)
    {
        if (!(allowNone && place == GearPlace.None) && !GearPlaces.IsPlace((byte)place))
        {
            throw new ArgumentOutOfRangeException(nameof(place), place, "place is not one of the seventeen places.");
        }
    }
}
