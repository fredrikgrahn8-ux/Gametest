using System.Numerics;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Bodies;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// What stands beside the pointer: the name of what it is on, and never more than that. Of a person it is what stands over the head, so how it is with one who lies there or
/// leaves too; not whether they are a friend, how far off they are, how they fare or what they carry. The boxes round persons and things are made here.
/// </summary>
public static class GuiPointed
{
    /// <summary>
    /// This far off a thing on the ground has its name over it, in metres from the camera, and no farther off is it said, at any hour: what grows is higher than most things are, and the
    /// pointer would else find what nobody sees. In the dark and in fog buoys and the outpost's places are said this far from the player. People and the silo are said at any distance.
    /// </summary>
    public const float NamedWithinMetres = 30;

    /// <summary>So high over the top of a thing the name over it stands, in metres: over all that grows, also where that hides the thing itself.</summary>
    public const float NameOverMetres = 0.4f;

    // The highland's silo (Gametest.Generators.SiloForm, in metres): its casing's lowest beam, and the middle and the width of a leg.
    private const float SiloLegsMetres = 0.76f;
    private const float SiloLegAtMetres = 1.37f;
    private const float SiloLegWideMetres = 0.2f;

    // How far behind the feet the middle of one who lies there is, along the body, in metres (FallenBody).
    private const double LyingBehindMetres = 0.63;

    /// <summary>The words for what the pointer is on. Those of one who lies there or leaves are two lines.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="at">What the pointer is on.</param>
    /// <returns>The words; null for nothing, and for what is not told: nobody and nothing that is not drawn, and neither the gate nor the car.</returns>
    public static string? Says(ClientSees sees, Pointed at)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return at.Kind switch
        {
            PointedKind.Player when sees.Others.FirstOrDefault(o => o.Id == at.Id) is { } other => NamesOver.Of(sees, at.Id, sees.Places?.Of(at.Id) ?? other.Place),
            PointedKind.Thing when sees.Things.Where(t => t.Id == at.Id).Select(t => ((int, int)?)(t.XCm, t.ZCm)).FirstOrDefault() is { } lies && IsNear(sees, lies) => NameOf(sees.Things.First(t => t.Id == at.Id)),
            PointedKind.Silo when sees.HasSilo => GuiWords.TheSilo,
            PointedKind.Place when sees.HasOutpost && NameOf((OutpostPlace)at.Id) is { } name && Outpost.Of((OutpostPlace)at.Id) is var spot && IsMadeOut(sees, (spot.XCm, spot.ZCm)) => name,
            PointedKind.Buoy when BuoyLine.WithWorld.Where(b => b.Id == at.Id).Select(b => ((int, int)?)(b.XCm, b.ZCm)).FirstOrDefault() is { } stands && IsMadeOut(sees, stands) => GuiWords.TheBuoyAt((byte)at.Id),
            _ => null,
        };
    }

    /// <summary>The box round a person who stands.</summary>
    /// <param name="id">The player.</param>
    /// <param name="feet">Where the feet are.</param>
    public static PointedBox Standing(int id, Vector3 feet) => new(new(PointedKind.Player, id), feet, 0.7f, 1.9f, 0.7f);

    /// <summary>The box round a person who lies there.</summary>
    /// <param name="id">The player.</param>
    /// <param name="feet">Where the player is.</param>
    /// <param name="lies">How the body lies.</param>
    /// <param name="groundAt">The height of the ground, by x and z.</param>
    public static PointedBox Lying(int id, Vector3 feet, FallenBody lies, Func<float, float, float> groundAt)
    {
        ArgumentNullException.ThrowIfNull(groundAt);
        var (x, z) = lies.Middle(LyingBehindMetres);
        var (east, south) = (feet.X + (float)x, feet.Z + (float)z);
        return new(new(PointedKind.Player, id), new(east, groundAt(east, south), south), 0.7f, 0.5f, 1.9f, (float)lies.HeadingDegrees);
    }

    /// <summary>The box round a thing on the ground.</summary>
    /// <param name="id">The thing.</param>
    /// <param name="recipe">What it is.</param>
    /// <param name="foot">Where it stands.</param>
    /// <param name="turnDegrees">How far it is turned, clockwise seen from above.</param>
    public static PointedBox Thing(int id, CrateRecipe recipe, Vector3 foot, float turnDegrees = 0)
    {
        var measures = CrateMeasures.Of(recipe);
        return new(new(PointedKind.Thing, id), foot, measures.WidthMm / 1_000f, measures.HeightMm / 1_000f, measures.DepthMm / 1_000f, turnDegrees);
    }

    /// <summary>The boxes round the silo: one as the rules have it, or where it is drawn on its legs one round the casing and one round each leg, so that one points between them at what is seen there.</summary>
    /// <param name="foot">The middle of the ground under it.</param>
    /// <param name="hasLegs">Whether it is drawn on its legs, as in the highland; else it is a plain box to the ground.</param>
    public static IReadOnlyList<PointedBox> Silo(Vector3 foot, bool hasLegs)
    {
        const float Wide = Logic.Work.Silo.WidthCm / 100f, High = Logic.Work.Silo.HeightCm / 100f, Deep = Logic.Work.Silo.DepthCm / 100f;
        var what = new Pointed(PointedKind.Silo);
        PointedBox Leg(int x, int z) => new(what, foot + new Vector3(x * SiloLegAtMetres, 0, z * SiloLegAtMetres), SiloLegWideMetres, SiloLegsMetres, SiloLegWideMetres);
        return hasLegs
            ? [new(what, foot + (SiloLegsMetres * Vector3.UnitY), Wide, High - SiloLegsMetres, Deep), Leg(1, 1), Leg(-1, 1), Leg(-1, -1), Leg(1, -1)]
            : [new(what, foot, Wide, High, Deep)];
    }

    private static string? NameOf(OutpostPlace place) => place switch
    {
        OutpostPlace.Board => GuiWords.TheBoard,
        OutpostPlace.Counter => GuiWords.TheBuyer,
        OutpostPlace.Locker => GuiWords.YourLocker,
        OutpostPlace.Bank => GuiWords.TheBank,
        _ => null,
    };

    // What lies in a backpack is looked for at arm's length, and whose it is the card says.
    private static string? NameOf(ThingSeen thing)
    {
        if (Backpacks.Is(thing.Id))
        {
            return GuiWords.Bag;
        }

        try
        {
            return GuiWords.Thing(CellThings.KindOf(thing.Recipe.ToRecipe()));
        }
        catch (ArgumentOutOfRangeException)
        {
            // A recipe out of range is not drawn.
            return null;
        }
    }

    private static bool IsMadeOut(ClientSees sees, (int XCm, int ZCm) at) => !(sees.Night || sees.Weather == Weather.Fog) || IsNear(sees, at);

    private static bool IsNear(ClientSees sees, (int XCm, int ZCm) at)
    {
        var (dx, dz) = ((at.XCm - sees.XCm) / 100.0, (at.ZCm - sees.ZCm) / 100.0);
        return (dx * dx) + (dz * dz) <= NamedWithinMetres * NamedWithinMetres;
    }
}
