using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Rules.Gui;

/// <summary>What the client knows of what a click has marked (<see cref="ThingMark"/>).</summary>
public static partial class GuiMatch
{
    /// <summary>Whether something is still there: seen on the ground and not taken up, or a part of this world. A person is never asked about here.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="what">What it is.</param>
    public static bool IsThere(ClientSees sees, Pointed what)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return what.Kind switch
        {
            PointedKind.Thing => sees.Things.Any(t => t.Id == what.Id) && sees.Carried.All(c => c.Id != what.Id),
            PointedKind.Silo => sees.HasSilo,
            PointedKind.Place => sees.HasOutpost,
            PointedKind.Buoy => sees.HasOutpost && BuoyLine.WithWorld.Any(b => b.Id == what.Id),
            _ => false,
        };
    }

    /// <summary>
    /// Whether something is so near that E can be for it: a thing by the reach of a hand, a backpack as the server says it, the silo by its own reach, and in the town the
    /// place whose turn it is. A person never is, and nothing is done with a buoy. It is asked here alone.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="what">What it is.</param>
    public static bool IsInReach(ClientSees sees, Pointed what) => IsThere(sees, what) && what.Kind switch
    {
        PointedKind.Thing when Backpacks.Is(what.Id) => sees.Distress?.Near?.Backpack == what.Id,
        PointedKind.Thing => sees.Things.First(t => t.Id == what.Id) is var lies && Within(sees, lies.XCm, lies.ZCm, Cell.PickUpReachCm),
        PointedKind.Silo => Silo.InReach(sees.XCm, sees.ZCm),
        PointedKind.Place => Outpost.Nearest(sees.XCm, sees.ZCm) == (OutpostPlace)what.Id,
        _ => false,
    };

    /// <summary>The marked thing within reach of a hand, which E is for before the nearest; null when there is none. A backpack is no thing to pick up.</summary>
    /// <param name="sees">What the client knows.</param>
    public static int? MarkedThing(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return sees.Marked is { Kind: PointedKind.Thing } marked && !Backpacks.Is(marked.Id) && IsInReach(sees, marked) ? marked.Id : null;
    }
}
