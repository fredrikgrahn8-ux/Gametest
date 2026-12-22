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

    // How the narrow one of the two pieces stands: aslant on a corner, with its head towards the opening, and so otherwise than the one with the hatch.
    private const double StripAt = 1010;
    private const double StripUp = 26;
    private const double StripOut = 249;
    private const double StripTipped = -12.2;
    private const double StripTurned = 9.5;

    // The clamps along the rail, to the left of the bar when it is up, and clear of the keeper's post.
    private static readonly double[] ClampsAt = [-300, 30];

    private static (double U, double V)[] FrontRim => CutRectangle(-FrontHalf, FrontHalf, FrontLow, FrontHigh, 100);

    private static (double U, double V)[] FrontFace => CutRectangle(-FaceHalf, FaceHalf, FaceLow, FaceHigh, 67);

    /// <summary>The casing's two worked sides, with heights from the ground.</summary>
    private static Side[] Fronts() => [.. Worked.Select(w => Facing(w).Moved(0, 0, Flat))];

    /// <summary>The plates that the hatches are on, by the middle of their lower edge: in the front, or cut out and leaning to its left.</summary>
    private static Side[] HatchPlates(bool isCut) => [.. Fronts().Select(s => isCut
        ? s.Moved(-975, BaseHigh + 4, 258).Tipped(-12.5).Turned(-1.2)
        : s.Moved(HatchAt, FaceLow, FrontOut))];

    /// <summary>The lock boxes' covers, by the hinge in their lower right corner. That of a broken lock is torn open and stands out from the wall, sagging.</summary>
    private static Side[] Covers(SiloLock how) => [.. Fronts().Select(s => how == SiloLock.Broken
        ? s.Moved(452, LockUp - 120, 113).Swung(-70).Turned(8)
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

        foreach (var part in Boss(Bosses(false)))
        {
            yield return part;
        }
    }

    /// <summary>
    /// The outer locks, by the middle of each: beside the hatch on the front; and when that has been cut up, on the narrow one of the two
    /// pieces, which is where the torch left it.
    /// </summary>
    private static Side[] Bosses(bool isCut) => isCut
        ? [.. CutOutlines(Fronts()).Skip(2).Select(p => p.Side.Moved(-70, 320))]
        : [.. Fronts().Select(s => s.Moved(HatchAt + 385, FaceLow + 320, FrontOut))];

    /// <summary>The lock's outside: a boss with the keyway, whose bolt goes over the hatch's edge, and is still out when the pieces lean on the casing.</summary>
    private static IEnumerable<ThingPart> Boss(Side[] locks)
    {
        yield return new("lock boss", CarbineShapes.Join(locks.SelectMany(s => new[]
        {
            Stack(s, (-1, CutRectangle(-78, 78, -120, 120, 34)), (38, CutRectangle(-78, 78, -120, 120, 34)), (52, CutRectangle(-62, 62, -104, 104, 28))),
            Plate(s, 4, 40, 0, Rectangle(-190, -60, -26, 26)),
        })), ThingTreatment.CastMetal);
        yield return new("boss keyway", CarbineShapes.Join(locks.Select(s => Plate(s, 40, 53, 0, Rectangle(-9, 9, -44, 40)))), ThingTreatment.Shade);
    }

    private static readonly double[] HingesUp = [300, 750];
    private static readonly double[] BoltsAcross = [-540, 0, 540];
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

    /// <summary>The front cut open, the plates that were cut out leaning beside it, and what was behind them.</summary>
    private static IEnumerable<ThingPart> Opened(SiloState state)
    {
        var sides = Fronts();
        var (whole, cut) = (Twice(Inside(FrontFace, -5)), Cut());
        yield return new("front plates", CarbineShapes.Join(sides.Select(s => Band(
            s.On(FrontRim, -1), s.On(FrontRim, 14), s.On(Inside(FrontRim, RimWide), 15), s.On(FrontFace, FrontOut), s.On(Inside(FrontRim, RimWide + 25), -1)))), ThingTreatment.PaintedCasing);
        yield return new("cut edge", CarbineShapes.Join(sides.Select(s => Band(s.On(whole, FrontOut - 6), s.On(cut, FrontOut + 2), s.On(cut, FrontOut - 22)))), ThingTreatment.BurntSteel);
        yield return new("front bolts", FrontBolts(sides), ThingTreatment.DarkSteel);
        foreach (var part in CutOut(sides).Concat(Lock(sides, state.Lock)).Concat(Clamps(sides, state.Vessel)))
        {
            yield return part;
        }
    }

    /// <summary>An outline with a point more on each of its long sides, which are every other one from the second point.</summary>
    private static (double U, double V)[] Twice((double U, double V)[] outline) =>
        [.. outline.SelectMany((p, i) => i % 2 == 0 ? new[] { p } : [p, Between(p, outline[(i + 1) % outline.Length], 0.43)])];

    private static (double U, double V) Between((double U, double V) a, (double U, double V) b, double way) => (a.U + (b.U - a.U) * way, a.V + (b.V - a.V) * way);

    /// <summary>The torch's way along the face's edge: never quite straight.</summary>
    private static (double U, double V)[] Cut()
    {
        double[] wander = [16, 34, 14, 41, 18, 30, 20, 33, 12, 28, 18, 26];
        return [.. Twice(FrontFace).Select((p, i) =>
        {
            var middle = (FaceLow + FaceHigh) / 2;
            var (u, v) = (p.U / FaceHalf, (p.V - middle) / (FaceHigh - middle));
            // Inwards from the sides that the point is near.
            return (p.U - Math.Round(u) * wander[i], p.V - Math.Round(v) * wander[i]);
        })];
    }

    /// <summary>The two pieces cut out of each face, by their side and their outline. Both stand on the lower beam and lean on the casing: first those with the hatches, to the left, and then the narrow ones with the outer locks.</summary>
    private static (Side Side, (double U, double V)[] Outline)[] CutOutlines(Side[] sides)
    {
        const double tall = 1000;
        (double U, double V)[] hatch = [(292, tall - 26), (-150, tall), (-288, tall - 10), (-300, 420), (-290, 10), (40, 0), (296, 12)];
        (double U, double V)[] strip = [(160, tall - 30), (30, tall - 8), (-168, tall), (-184, 380), (-172, 4), (180, 14), (186, 560)];
        return
        [
            .. HatchPlates(true).Select(s => (s, hatch)),
            .. sides.Select(s => (s.Moved(StripAt, BaseHigh + StripUp, StripOut).Tipped(StripTipped).Turned(StripTurned), strip)),
        ];
    }

    /// <summary>Those pieces, with their burnt edges and the hatches that are still on them.</summary>
    private static IEnumerable<ThingPart> CutOut(Side[] sides)
    {
        var plates = CutOutlines(sides);
        yield return new("cut plates", CarbineShapes.Join(plates.Select(p => Plate(p.Side, -24, 0, 0, Inside(p.Outline, 9)))), ThingTreatment.PaintedCasing);
        yield return new("cut plates' edges", CarbineShapes.Join(plates.Select(p => Plate(p.Side, -21, -3, 0, p.Outline))), ThingTreatment.BurntSteel);
        foreach (var part in Hatch(HatchPlates(true)).Concat(Boss(Bosses(true))))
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
            Plate(s, -Thick, 122, 0, Rectangle(KeeperAt - 45, KeeperAt + 45, LockUp + half + 5, LockUp + half + 36)),
            Plate(s, -Thick, BarOut - BarThick / 2 - 4, 0, Rectangle(KeeperAt - 44, KeeperAt + 44, LockUp - half - 10, LockUp + half + 10)),
        })), ThingTreatment.CastMetal);
        var barOut = how == SiloLock.Open ? BarDrawn : BarOut;
        yield return new("lock hub", CarbineShapes.Join(sides.Select(s => Round(s.At(HubAt, LockUp, 10), s.Out, 12, (0, 111), (barOut + BarThick / 2 + 5, 106)))), ThingTreatment.CastMetal);

        // The box is a frame with a floor, so that something is in it when its cover is off.
        var box = CutRectangle(300, 464, LockUp - 128, LockUp + 128, 12);
        yield return new("lock box", CarbineShapes.Join(sides.Select(s =>
            Band(s.On(box, 15), s.On(box, 112), s.On(Inside(box, 14), 112), s.On(Inside(box, 14), 15)))), ThingTreatment.CastMetal);
        var covers = Covers(how);
        yield return new("lock cover", CarbineShapes.Join(covers.SelectMany(s => new[]
        {
            Plate(s, -4, 10, 4, CutRectangle(-163, 3, -4, 254, 12)),
            Bolt(s.Moved(0, 0, 10), -18, 16, 12, 10), Bolt(s.Moved(0, 0, 10), -142, 234, 12, 10),
        })), ThingTreatment.PaintedCasing);
        yield return new("keyway", CarbineShapes.Join(covers.Select(s => Plate(s, 2, 11.5, 0, Rectangle(-88, -72, 84, 166)))), ThingTreatment.Shade);
        if (how == SiloLock.Broken)
        {
            yield return new("lock works", CarbineShapes.Join(sides.Select(s => Plate(s, 16, 40, 0, Rectangle(310, 454, LockUp - 118, LockUp + 118)))), ThingTreatment.Shade);
            yield return new("lock cover's hinge", CarbineShapes.Join(sides.Select(s => Bar(s.At(453, LockUp - 114, 109), s.At(453, LockUp + 90, 109), s.Out, 10, 16))), ThingTreatment.DarkSteel);
            yield return new("lock tumblers", CarbineShapes.Join(sides.SelectMany(s => new[]
            {
                Round(s.At(376, LockUp + 64, 38), s.Out, 6, (0, 52), (34, 52)), Plate(s, 36, 82, 0, Rectangle(342, 436, LockUp - 92, LockUp - 30)),
            })), ThingTreatment.PolishedSteel);
        }

        // The bar: in the keeper; or drawn out and up, a little past upright; or a stub, with the rest fallen out over the edge.
        const double whole = HubAt - KeeperAt + BarPast;
        const double stub = 120;
        const double rest = whole - stub - 20;
        yield return new("lock bar", CarbineShapes.Join(sides.SelectMany(s =>
        {
            var hub = s.At(HubAt, LockUp, barOut);
            return how switch
            {
                SiloLock.Shut => new[] { Beam(hub, s.Right * -1, s.Up, whole) },
                SiloLock.Open => [Beam(hub, s.Turned(94).Right, s.Turned(94).Up, whole)],
                _ => [Beam(hub, s.Right * -1, s.Up, stub), Beam(Fallen(s).At(0, half, -BarThick / 2), Fallen(s).Right, Fallen(s).Up, rest)],
            };
        })), ThingTreatment.PaintedForHands);
        if (how == SiloLock.Broken)
        {
            yield return new("bar ends", CarbineShapes.Join(sides.SelectMany(s => new[]
            {
                Torn(s with { Right = s.Right * -1 }, s.At(HubAt - stub, LockUp, BarOut)),
                Torn(Fallen(s), Fallen(s).At(rest, half, -BarThick / 2)),
            })), ThingTreatment.BurntSteel);
        }

        static Mesh Beam(Vec from, Vec way, Vec up, double length) => Bar(from, from + way * length, up, BarThick, BarHigh, 9);

        // An end where the bar has been sheared: a little wider than the bar, and then slanting to nothing much.
        static Mesh Torn(Side side, Vec at) => Stack(
            new Side(at - side.Right * 6, side.Up, side.Out),
            (0, Rectangle(-half - 2, half + 2, -BarThick / 2 - 2, BarThick / 2 + 2)), (34, Rectangle(-half + 8, half - 60, -16, 16)));
    }

    /// <summary>
    /// The bar that has fallen out, by its lower corner to the left: that stands on the ledge, and the bar slants from there up over the opening's
    /// lower edge, which it leans on.
    /// </summary>
    private static Side Fallen(Side side) => side.Moved(-450, BaseHigh + 18.5, 270).Tipped(-18.7).Turned(28);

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
