using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>What the job is done on, on either worked side: the front of armour with its hatch, and what is behind it.</content>
public static partial class SiloForm
{
    // The hole in the casing's lower tier.
    private const double HoleHalf = 600;
    private const double HoleLow = 975;
    private const double HoleHigh = 2275;

    // The front of armour over it: its rim lies on the casing, and its face stands so far out.
    private const double FrontHalf = 675;
    private const double FrontLow = 925;
    private const double FrontHigh = 2320;
    private const double FrontOut = 132;

    // The rim's width. The sides rise so steeply from it that the edges between them count as sharp, and are worn.
    private const double RimWide = 107;
    private const double FaceHalf = 500;
    private const double FaceLow = 1100;
    private const double FaceHigh = 2145;

    // The plate with the hatch is this wide, and stands so far to the right of the face's left side.
    private const double HatchHalf = 300;
    private const double HatchAt = -110;

    // The lock's bar, a broad beam, turns about its hub, and reaches from there to the keeper on the left. It lies inside the
    // front while that is whole. To be opened it is drawn out on the hub, clear of the keeper and the cut edge, and swung up.
    private const double HubAt = 184;
    private const double LockUp = 1315;
    private const double KeeperAt = -415;

    // How far past the keeper's middle the bar goes.
    private const double BarPast = 40;
    private const double BarOut = 82;
    private const double BarDrawn = 215;
    private const double BarHigh = 200;
    private const double BarThick = 70;

    // The clamps along the rail, to the left of the bar when it is up, and clear of the keeper's post.
    private static readonly double[] ClampsAt = [-300, 30];

    private static (double U, double V)[] FrontRim => CutRectangle(-FrontHalf, FrontHalf, FrontLow, FrontHigh, 100);

    private static (double U, double V)[] FrontFace => CutRectangle(-FaceHalf, FaceHalf, FaceLow, FaceHigh, 67);

    /// <summary>The casing's two worked sides, with heights from the ground.</summary>
    private static Side[] Fronts() => [.. Worked.Select(w => Facing(w).Moved(0, 0, Flat))];

    /// <summary>The plates that the hatches are on, by the middle of their lower edge: in the front, or on the piece that has been cut out of it.</summary>
    private static Side[] HatchPlates(bool isCut) => [.. Fronts().Select(s => (isCut ? HatchPiece(s) : s.Moved(0, 0, FrontOut)).Moved(HatchAt, FaceLow))];

    /// <summary>The lock boxes' covers, by the hinge in their lower right corner. That of a broken lock is torn open and stands out from the wall, sagging.</summary>
    private static Side[] Covers(SiloLock how) => [.. Fronts().Select(s => how == SiloLock.Broken
        ? s.Moved(452, LockUp - 120, 113).Swung(-62).Turned(8)
        : s.Moved(462, LockUp - 125, 113))];

    /// <summary>The front as the harvester's owner left it.</summary>
    private static IEnumerable<ThingPart> Shut()
    {
        var sides = Fronts();
        yield return new("front plates", CarbineShapes.Join(sides.Select(s => Stack(
            s, (-1, FrontRim), (14, FrontRim), (15, Inside(FrontRim, RimWide)), (FrontOut, FrontFace)))), ThingTreatment.PaintedCasing);
        yield return new("front bolts", FrontBolts(sides), ThingTreatment.DarkSteel);
        foreach (var part in Hatch(HatchPlates(false)))
        {
            yield return part;
        }

        foreach (var part in Boss(Bosses(false), false))
        {
            yield return part;
        }
    }

    /// <summary>
    /// The outer locks, by the middle of each: beside the hatch on the front; and when that has been cut up, on the narrow one of the two
    /// pieces, which is where the torch left it.
    /// </summary>
    private static Side[] Bosses(bool isCut) => [.. Fronts().Select(s => (isCut ? StripPiece(s) : s.Moved(0, 0, FrontOut)).Moved(HatchAt + 385, FaceLow + 320))];

    /// <summary>The lock's outside: a boss with the keyway, whose bolt goes over the hatch's edge, and is still out when that piece has been cut loose.</summary>
    private static IEnumerable<ThingPart> Boss(Side[] locks, bool isCut)
    {
        yield return new("lock boss", CarbineShapes.Join(locks.SelectMany(s => new[]
        {
            Stack(s, (-1, CutRectangle(-78, 78, -120, 120, 34)), (38, CutRectangle(-78, 78, -120, 120, 34)), (52, CutRectangle(-62, 62, -104, 104, 28))),
            Plate(s, 4, 40, 0, Rectangle(-190, -60, -26, 26)),
        }.Concat(isCut
            // Its inner half, that nobody sees until the piece is out.
            ? [Plate(s, -CutThick - 16, -CutThick + 2, 0, (70, -104), (70, 74), (40, 104), (-70, 104), (-70, -104))]
            : Array.Empty<Mesh>()))), ThingTreatment.CastMetal);
        yield return new("boss keyway", CarbineShapes.Join(locks.Select(s => Plate(s, 40, 53, 0, Rectangle(-9, 9, -44, 40)))), ThingTreatment.Shade);
    }

    private static readonly double[] HingesUp = [300, 750];
    private static readonly double[] BoltsAcross = [-540, 540];
    private static readonly double[] BoltsUp = [1200, 2045];

    /// <summary>The bolts round the front's rim.</summary>
    private static Mesh FrontBolts(Side[] sides) => CarbineShapes.Join(sides.Select(s => s.Moved(0, 0, 14)).SelectMany(s =>
        BoltsAcross.SelectMany(u => new[] { (U: u, V: FrontLow + 28), (U: u, V: FrontHigh - 28) })
            .Concat(BoltsUp.SelectMany(v => new[] { (U: 28 - FrontHalf, V: v), (U: FrontHalf - 28, V: v) }))
            .Select(at => Bolt(s, at.U, at.V, 18, 15, square: false))));

    /// <summary>The hatch on its plate: door, hinges on the left and a handle to the right. The side's point is the middle of the plate's lower edge.</summary>
    private static IEnumerable<ThingPart> Hatch(Side[] plates)
    {
        var door = CutRectangle(-225, 225, 150, 900, 70);
        yield return new("hatch", CarbineShapes.Join(plates.Select(p => Stack(p, (-1, door), (20, door), (28, Inside(door, 9))))), ThingTreatment.PaintedCasing);
        yield return new("hatch hinges", CarbineShapes.Join(plates.SelectMany(p => HingesUp.SelectMany(up => new[]
        {
            Round(p.At(-240, up - 60, 26), p.Up, 6, (0, 22), (120, 22)),
            Plate(p, 22, 40, 0, Rectangle(-240, -60, up - 24, up + 24)),
        }))), ThingTreatment.DarkSteel);
        yield return new("hatch handle", CarbineShapes.Join(plates.SelectMany(p => new[]
        {
            Round(p.At(150, 440, 82), p.Up, 6, (0, 15), (330, 15)),
            Plate(p, 24, 84, 0, Rectangle(140, 160, 460, 480)),
            Plate(p, 24, 84, 0, Rectangle(140, 160, 730, 750)),
        })), ThingTreatment.PaintedForHands);
    }

    /// <summary>The front cut open, what was cut out of it, and what was behind.</summary>
    private static IEnumerable<ThingPart> Opened(SiloState state)
    {
        var sides = Fronts();
        yield return new("front plates", CarbineShapes.Join(sides.SelectMany((s, i) => new[]
        {
            Band(s.On(FrontRim, -1), s.On(FrontRim, 14), s.On(Inside(FrontRim, RimWide), 15), s.On(FrontFace, FrontOut - 0.5), s.On(Inside(FrontFace, 9), FrontOut - 1.2), s.On(Inside(FrontRim, RimWide + 25), -1)),
            Face(s, i),
        })), ThingTreatment.PaintedCasing);
        yield return new("front bolts", FrontBolts(sides), ThingTreatment.DarkSteel);
        foreach (var part in HoleEdges(sides).Concat(CutOut(sides)).Concat(Lock(sides, state.Lock)).Concat(Clamps(sides, state.Vessel)))
        {
            yield return part;
        }
    }

    /// <summary>The lock: a post behind the casing's hole with a box and a hub on it, a keeper across from it, and the bar.</summary>
    private static IEnumerable<ThingPart> Lock(Side[] sides, SiloLock how)
    {
        const double half = BarHigh / 2;
        yield return new("lock posts", CarbineShapes.Join(sides.SelectMany(s => new[]
        {
            Plate(s, -80, -Thick + 2, 0, Rectangle(340, 440, HoleLow - 40, HoleHigh + 40)),
            Plate(s, -80, -Thick + 2, 0, Rectangle(KeeperAt - 50, KeeperAt + 50, HoleLow - 40, HoleHigh + 40)),
            Plate(s, -Thick, 20, 0, Rectangle(100, 455, LockUp - 130, LockUp + 130)),
        })), ThingTreatment.PaintedFrame);
        yield return new("lock keepers", CarbineShapes.Join(sides.SelectMany(s => new[]
        {
            Plate(s, -Thick, 122, 0, Rectangle(KeeperAt - 45, KeeperAt + 45, LockUp - half - 36, LockUp - half - 5)),
            // The bar took its upper jaw with it on the way out.
            how == SiloLock.Broken
                ? Bar(s.At(KeeperAt, LockUp + half + 14, -Thick), s.At(KeeperAt - 6, LockUp + half + 66, 104), s.Up, 90, 31)
                : Plate(s, -Thick, 122, 0, Rectangle(KeeperAt - 45, KeeperAt + 45, LockUp + half + 5, LockUp + half + 36)),
            Plate(s, -Thick, BarOut - BarThick / 2 - 4, 0, Rectangle(KeeperAt - 44, KeeperAt + 44, LockUp - half - 10, LockUp + half + 10)),
        })), ThingTreatment.CastMetal);
        var barOut = how == SiloLock.Open ? BarDrawn : BarOut;
        yield return new("lock hub", CarbineShapes.Join(sides.Select(s => Round(s.At(HubAt, LockUp, 10), s.Out, 10, (0, 111), (barOut + BarThick / 2 + 5, 106)))), ThingTreatment.CastMetal);

        // The box is a frame with a floor, so that something is in it when its cover is off.
        var box = Rectangle(300, 464, LockUp - 128, LockUp + 128);
        yield return new("lock box", CarbineShapes.Join(sides.Select(s =>
            Band(s.On(box, 15), s.On(box, 112), s.On(Inside(box, 14), 112), s.On(Inside(box, 14), 15)))), ThingTreatment.CastMetal);
        var covers = Covers(how);
        yield return new("lock cover", CarbineShapes.Join(covers.SelectMany(s => new[]
        {
            Plate(s, -4, 10, 0, Rectangle(-163, 3, -4, 254)),
        })), ThingTreatment.PaintedCasing);
        yield return new("keyway", CarbineShapes.Join(covers.Select(s => Plate(s, 2, 11.5, 0, Rectangle(-88, -72, 84, 166)))), ThingTreatment.Shade);
        if (how == SiloLock.Broken)
        {
            yield return new("lock works", CarbineShapes.Join(sides.Select(s => Plate(s, 16, 40, 0, Rectangle(310, 454, LockUp - 118, LockUp + 118)))), ThingTreatment.Shade);
            yield return new("lock cover's hinge", CarbineShapes.Join(sides.Select(s => Bar(s.At(453, LockUp - 114, 109), s.At(453, LockUp + 90, 109), s.Out, 10, 16))), ThingTreatment.DarkSteel);
            yield return new("lock tumblers", CarbineShapes.Join(sides.SelectMany(s => new[]
            {
                Plate(s, 36, 72, 0, (424, LockUp + 60), (380, LockUp + 112), (330, LockUp + 74), (372, LockUp + 14)), Plate(s, 36, 82, 0, Rectangle(342, 436, LockUp - 92, LockUp - 30)),
            })), ThingTreatment.PolishedSteel);
        }

        // The lever: in the keeper; or drawn out and up; or a stub, with the rest fallen out.
        yield return new("lock bar", CarbineShapes.Join(sides.SelectMany(s => how == SiloLock.Broken
            ? new[] { Sheared(Lever(s, how), BarStub, 0, 1), Sheared(Fallen(s), BarRest, 6, 2) }
            : [Channel(Lever(s, how), HubAt - KeeperAt + BarPast)])), ThingTreatment.PaintedForHands);
        if (how == SiloLock.Broken)
        {
            yield return new("bar ends", CarbineShapes.Join(sides.SelectMany(s => new[] { Break(Lever(s, how), BarStub, 0, 1), Break(Fallen(s), BarRest, 6, 2) })), ThingTreatment.TornSteel);
        }
    }

    // How much of a broken lever is left on the hub, and how long the rest is.
    private const double BarStub = 146;
    private const double BarRest = HubAt - KeeperAt + BarPast - BarStub - 20;

    // The lever is a channel of thick steel, open towards one who stands before it: across it, and out.
    private static readonly (double U, double V)[] BarSection =
    [
        (BarHigh / 2, BarThick / 2), (BarHigh / 2 - 27, BarThick / 2), (BarHigh / 2 - 27, -8), (27 - BarHigh / 2, -8), (27 - BarHigh / 2, BarThick / 2), (-BarHigh / 2, BarThick / 2),
        (-BarHigh / 2, -BarThick / 2), (BarHigh / 2, -BarThick / 2),
    ];

    /// <summary>A lever that is whole, on a side whose way to the right is along it.</summary>
    private static Mesh Channel(Side bar, double length) => Tube(BarSection, BarLoop(bar, 0, 0), BarLoop(bar, length, 0));

    /// <summary>A loop round a lever: so far along, bent up by so much, drawn in by a share, and each of its corners further along by its own number of millimetres.</summary>
    private static Vec[] BarLoop(Side bar, double along, double bent, double share = 1, double[]? uneven = null) =>
        [.. BarSection.Select((p, i) => bar.At(along + (uneven?[i] ?? 0), p.U * share, p.V * share + bent))];

    // How the steel went, corner by corner: one flange was drawn out long before it tore, the web cracked straight across and the other flange broke short. The stub has the other half of it.
    private static double[] Torn(int seed) => [.. new double[] { 34, 30, 6, -8, -16, -20, -14, 26 }.Select((far, i) => (seed % 2 == 1 ? -0.5 * far : far) + 9 * (Chance(1200 + 10 * seed + i, 3) - 0.5))];

    /// <summary>What is left of the lever with its coat, from one end to where that has cracked off: straight, and bent near the break.</summary>
    private static Mesh Sheared(Side bar, double length, double bent, int seed) => bent > 0
        ? Tube(BarSection, BarLoop(bar, 0, 0), BarLoop(bar, length - 130, 0), BarLoop(bar, length, bent, 1, Torn(seed)))
        : Tube(BarSection, BarLoop(bar, 0, 0), BarLoop(bar, length, 0, 1, Torn(seed)));

    /// <summary>The break itself: the steel stands out of the coat, and has been drawn thinner before it went.</summary>
    private static Mesh Break(Side bar, double length, double bent, int seed) => Tube(
        BarSection,
        [
            BarLoop(bar, length - 30, bent * 0.7 - 1.2, 0.93, Torn(seed)), BarLoop(bar, length + 9, bent * 1.1, 0.965, [.. Torn(seed + 2).Select(t => 1.15 * t)]),
            // On the ledge one sees it from near, and how it was drawn thin.
            .. bent > 0 ? [BarLoop(bar, length + 27, bent * 1.6 + 3, 0.86, [.. Torn(seed + 4).Select(t => 1.35 * t)])] : Array.Empty<Vec[]>(),
        ]);

    /// <summary>
    /// The lever that has been driven out of its keeper, by its own middle at the end that was in it: it lies on its broad side on the ledge, a little askew, with a corner over the edge.
    /// </summary>
    private static Side Fallen(Side side) => Side.Level(side.At(-556, BaseHigh + BarThick / 2 - 0.6, 135), side.Right).Turned(-5.5);

    /// <summary>What the vessel stands on: two rails, on brackets on the casing's sides.</summary>
    private static IEnumerable<ThingPart> Cradle()
    {
        yield return new("rails", CarbineShapes.Join(Fronts().Select(s =>
            Plate(s, RailIn - Flat, RailOut - Flat, 0, Rectangle(-850, 850, 1530, RailTop)))), ThingTreatment.PolishedSteel);
        yield return new("rail brackets", CarbineShapes.Join(Fronts().SelectMany(s => new[] { -690, 690 }.Select(u =>
            Plate(s, RailOut - Flat - 5, 4 - Thick, 0, Rectangle(u - 40, u + 40, 1540, 1680))))), ThingTreatment.PaintedFrame);
    }

    /// <summary>At each rail two clamps, whose claws are over the vessel's flange, or up.</summary>
    private static IEnumerable<ThingPart> Clamps(Side[] sides, SiloVessel vessel)
    {
        yield return new("clamps", CarbineShapes.Join(sides.SelectMany(s => ClampsAt.SelectMany(u =>
        {
            // The claw turns about the block's head.
            var head = s.Moved(u, RailTop + 62, RailOut + 28 - Flat);
            var claw = vessel == SiloVessel.Held ? head : head.Tipped(78);
            return new[]
            {
                Plate(s, RailOut - Flat - 4, RailOut + 52 - Flat, 0, Rectangle(u - 55, u + 55, 1560, RailTop + 84)),
                Plate(claw, -118, 40, 0, Rectangle(-38, 38, -18, 24)),
            };
        }))), ThingTreatment.PaintedForHands);
    }
}
