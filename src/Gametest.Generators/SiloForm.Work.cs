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

    // The lock's bar turns about its hub, and reaches from there to the keeper on the left.
    private const double HubAt = 235;
    private const double LockUp = 1290;
    private const double KeeperAt = -440;

    // How far past the keeper's middle the bar goes.
    private const double BarPast = 40;
    private const double BarOut = 82;
    private const double BarRadius = 48;

    // The clamps along the rail, to the left of the bar when it is up.
    private static readonly double[] ClampsAt = [-330, 60];

    private static (double U, double V)[] FrontRim => CutRectangle(-FrontHalf, FrontHalf, FrontLow, FrontHigh, 100);

    private static (double U, double V)[] FrontFace => CutRectangle(-FaceHalf, FaceHalf, FaceLow, FaceHigh, 67);

    /// <summary>The casing's two worked sides, with heights from the ground.</summary>
    private static Side[] Fronts() => [.. Worked.Select(w => Facing(w).Moved(0, 0, Flat))];

    /// <summary>The plates that the hatches are on, by the middle of their lower edge: in the front, or cut out and leaning to its left.</summary>
    private static Side[] HatchPlates(bool isCut) => [.. Fronts().Select(s => isCut
        ? s.Moved(-975, BaseHigh - 1, 258).Tipped(-9).Turned(-1.2)
        : s.Moved(HatchAt, FaceLow, FrontOut))];

    /// <summary>The lock boxes' covers, by the bolt in their lower left corner, which the cover of a broken lock hangs by.</summary>
    private static Side[] Covers(SiloLock how) => [.. Fronts().Select(s => how == SiloLock.Broken
        ? s.Moved(318, LockUp - 122, 144).Turned(-58).Tipped(7)
        : s.Moved(318, LockUp - 122, 113))];

    /// <summary>The front as the harvester's owner left it.</summary>
    private static IEnumerable<ThingPart> Shut()
    {
        var sides = Fronts();
        yield return new("front plates", Join(sides.Select(s => Stack(
            s, (-1, FrontRim), (14, FrontRim), (15, Inside(FrontRim, RimWide)), (FrontOut, FrontFace)))), ThingTreatment.PaintedCasing);
        yield return new("front bolts", FrontBolts(sides), ThingTreatment.DarkSteel);
        foreach (var part in Hatch(HatchPlates(false)))
        {
            yield return part;
        }

        // The lock's outside: a boss with the keyway, beside the hatch, whose bolt goes over the hatch's edge.
        var locks = sides.Select(s => s.Moved(HatchAt + 385, 1420, FrontOut)).ToArray();
        yield return new("lock boss", Join(locks.SelectMany(s => new[]
        {
            Stack(s, (-1, CutRectangle(-78, 78, -120, 120, 34)), (38, CutRectangle(-78, 78, -120, 120, 34)), (52, CutRectangle(-62, 62, -104, 104, 28))),
            Plate(s, 4, 40, 0, Rectangle(-190, -60, -26, 26)),
        })), ThingTreatment.CastMetal);
        yield return new("keyway", Join(locks.Select(s => Plate(s, 40, 53, 0, Rectangle(-9, 9, -44, 40)))), ThingTreatment.Shade);
    }

    private static readonly double[] HingesUp = [300, 750];
    private static readonly double[] BoltsAcross = [-540, 0, 540];
    private static readonly double[] BoltsUp = [1200, 2045];

    /// <summary>The bolts round the front's rim.</summary>
    private static Mesh FrontBolts(Side[] sides) => Join(sides.SelectMany(s =>
        BoltsAcross.SelectMany(u => new[] { Bolt(s.Moved(0, 0, 14), u, FrontLow + 28, 18, 14), Bolt(s.Moved(0, 0, 14), u, FrontHigh - 28, 18, 14) })
            .Concat(BoltsUp.SelectMany(v => new[] { Bolt(s.Moved(0, 0, 14), 28 - FrontHalf, v, 18, 14), Bolt(s.Moved(0, 0, 14), FrontHalf - 28, v, 18, 14) }))));

    /// <summary>The hatch on its plate: door, hinges on the left and a handle to the right. The side's point is the middle of the plate's lower edge.</summary>
    private static IEnumerable<ThingPart> Hatch(Side[] plates)
    {
        var door = CutRectangle(-225, 225, 150, 900, 70);
        yield return new("hatch", Join(plates.Select(p => Stack(p, (-1, door), (20, door), (28, Inside(door, 9))))), ThingTreatment.PaintedCasing);
        yield return new("hatch hinges", Join(plates.SelectMany(p => HingesUp.SelectMany(up => new[]
        {
            Round(p.At(-240, up - 60, 26), p.Up, 6, (0, 22), (120, 22)),
            Plate(p, 22, 40, 0, Rectangle(-240, -60, up - 24, up + 24)),
        }))), ThingTreatment.DarkSteel);
        yield return new("hatch handle", Join(plates.SelectMany(p => new[]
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
        var cut = Cut();
        yield return new("front plates", Join(sides.Select(s =>
        {
            Vec[] On((double U, double V)[] points, double @out) => [.. points.Select(p => s.At(p.U, p.V, @out))];
            return Band(On(FrontRim, -1), On(FrontRim, 14), On(Inside(FrontRim, RimWide), 15), On(FrontFace, FrontOut), On(Inside(FrontRim, RimWide + 25), -1));
        })), ThingTreatment.PaintedCasing);
        yield return new("cut edge", Join(sides.Select(s =>
        {
            Vec[] On((double U, double V)[] points, double @out) => [.. points.Select(p => s.At(p.U, p.V, @out))];
            var whole = Twice(Inside(FrontFace, -1));
            return Band(On(whole, FrontOut - 6), On(cut, FrontOut + 2), On(cut, FrontOut - 22));
        })), ThingTreatment.BurntSteel);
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
        double[] wander = [16, 34, 14, 41, 18, 47, 20, 33, 12, 40, 25, 52];
        return [.. Twice(FrontFace).Select((p, i) =>
        {
            var middle = (FaceLow + FaceHigh) / 2;
            var (u, v) = (p.U / FaceHalf, (p.V - middle) / (FaceHigh - middle));
            // Inwards from the sides that the point is near.
            return (p.U - Math.Round(u) * wander[i], p.V - Math.Round(v) * wander[i]);
        })];
    }

    /// <summary>The two pieces cut out of the face. Both stand on the lower beam and lean on the casing: the one with the hatch to the left.</summary>
    private static IEnumerable<ThingPart> CutOut(Side[] sides)
    {
        const double tall = 1000;
        var hatches = HatchPlates(true);
        var strips = sides.Select(s => s.Moved(985, BaseHigh - 1, 250).Tipped(-9.5).Turned(2.5)).ToArray();
        (double U, double V)[] hatch = [(292, tall - 26), (120, tall - 6), (-150, tall), (-288, tall - 10), (-300, 420), (-290, 10), (40, 0), (296, 12)];
        (double U, double V)[] strip = [(160, tall - 30), (30, tall - 8), (-168, tall), (-184, 380), (-172, 4), (20, 0), (180, 14), (186, 560)];
        yield return new("cut plates", Join(hatches.Select(s => Plate(s, -24, 0, 0, Inside(hatch, 9))).Concat(strips.Select(s => Plate(s, -24, 0, 0, Inside(strip, 9))))), ThingTreatment.PaintedCasing);
        yield return new("cut plates' edges", Join(hatches.Select(s => Plate(s, -21, -3, 0, hatch)).Concat(strips.Select(s => Plate(s, -21, -3, 0, strip)))), ThingTreatment.BurntSteel);
        foreach (var part in Hatch(hatches))
        {
            yield return part;
        }
    }

    /// <summary>The lock: a post behind the casing's hole with a box and a hub on it, a keeper across from it, and the bar.</summary>
    private static IEnumerable<ThingPart> Lock(Side[] sides, SiloLock how)
    {
        (double U, double V)[] box = CutRectangle(300, 480, LockUp - 140, LockUp + 140, 12);
        yield return new("lock posts", Join(sides.SelectMany(s => new[]
        {
            Plate(s, -80, -Thick + 2, 0, Rectangle(340, 440, HoleLow - 40, HoleHigh + 40)),
            Plate(s, -80, -Thick + 2, 0, Rectangle(KeeperAt - 50, KeeperAt + 50, HoleLow - 40, HoleHigh + 40)),
            Plate(s, -Thick, 20, 0, Rectangle(150, 470, LockUp - 130, LockUp + 130)),
        })), ThingTreatment.PaintedFrame);
        yield return new("lock keepers", Join(sides.SelectMany(s => new[]
        {
            Plate(s, -Thick, BarOut + 44, 0, Rectangle(KeeperAt - 45, KeeperAt + 45, LockUp - 106, LockUp - BarRadius - 3)),
            Plate(s, -Thick, BarOut + 44, 0, Rectangle(KeeperAt - 45, KeeperAt + 45, LockUp + BarRadius + 3, LockUp + 106)),
            Plate(s, -Thick, BarOut - BarRadius - 3, 0, Rectangle(KeeperAt - 44, KeeperAt + 44, LockUp - 60, LockUp + 60)),
        })), ThingTreatment.CastMetal);
        yield return new("lock hub", Join(sides.Select(s => Round(s.At(HubAt, LockUp, 10), s.Out, 8, (0, 78), (BarOut + 48, 70)))), ThingTreatment.CastMetal);

        // The box is a frame with a floor, so that something is in it when its cover is off.
        yield return new("lock box", Join(sides.Select(s =>
        {
            Vec[] On((double U, double V)[] points, double @out) => [.. points.Select(p => s.At(p.U, p.V, @out))];
            return Band(On(box, 15), On(box, 112), On(Inside(box, 14), 112), On(Inside(box, 14), 15));
        })), ThingTreatment.CastMetal);
        var covers = Covers(how);
        yield return new("lock cover", Join(covers.SelectMany(s => new[]
        {
            Plate(s, -4, 10, 4, CutRectangle(-16, 160, -16, 260, 12)),
            Bolt(s.Moved(0, 0, 10), 6, 6, 12, 10, square: false), Bolt(s.Moved(0, 0, 10), 138, 238, 12, 10, square: false),
        })), ThingTreatment.CastMetal);
        yield return new("keyway", Join(covers.Select(s => Plate(s, 2, 11.5, 0, Rectangle(64, 80, 84, 168)))), ThingTreatment.Shade);

        if (how == SiloLock.Broken)
        {
            yield return new("lock works", Join(sides.Select(s => Plate(s, 16, 40, 0, Rectangle(310, 470, LockUp - 130, LockUp + 130)))), ThingTreatment.Shade);
            yield return new("lock cover's pin", Join(sides.Select(s => Bolt(s.Moved(0, 0, 100), 314, LockUp - 114, 9, 48))), ThingTreatment.DarkSteel);
            yield return new("lock tumblers", Join(sides.SelectMany(s => new[]
            {
                Round(s.At(386, LockUp + 64, 38), s.Out, 6, (0, 52), (34, 52)), Round(s.At(406, LockUp - 58, 38), s.Out, 6, (0, 44), (46, 44)),
            })), ThingTreatment.PolishedSteel);
        }

        // The bar, whose other end is in the keeper, or up, or broken off and dropped.
        const double whole = HubAt - KeeperAt + BarPast;
        yield return new("lock bar", Join(sides.SelectMany(s =>
        {
            var hub = s.At(HubAt, LockUp, BarOut);
            var keeper = s.At(KeeperAt - BarPast, LockUp + 6, BarOut);
            return how switch
            {
                SiloLock.Shut => new[] { Beam(hub, s.Right * -1, whole) },
                SiloLock.Open => [Beam(hub, s.Turned(94).Right, whole)],
                _ => [Beam(hub, s.Right * -1, 190), Beam(keeper, s.Turned(-13).Right, 480)],
            };
        })), ThingTreatment.PaintedForHands);
        if (how == SiloLock.Broken)
        {
            yield return new("bar ends", Join(sides.SelectMany(s =>
            {
                var turned = s.Turned(-13).Right;
                return new[]
                {
                    Round(s.At(HubAt - 180, LockUp, BarOut), s.Right * -1, 8, (0, BarRadius + 2), (30, 22)),
                    Round(s.At(KeeperAt - BarPast, LockUp + 6, BarOut) + turned * 472, turned, 8, (0, BarRadius + 2), (30, 24)),
                };
            })), ThingTreatment.BurntSteel);
        }

        static Mesh Beam(Vec from, Vec way, double length) => Round(from, way, 8, (0, BarRadius), (length, BarRadius));
    }

    /// <summary>What the vessel stands on: two rails, on brackets on the casing's sides.</summary>
    private static IEnumerable<ThingPart> Cradle()
    {
        yield return new("rails", Join(Fronts().Select(s =>
            Plate(s, RailIn - Flat, RailOut - Flat, 0, Rectangle(-850, 850, 1530, RailTop)))), ThingTreatment.PolishedSteel);
        yield return new("rail brackets", Join(Fronts().SelectMany(s => new[] { -690, 690 }.Select(u =>
            Plate(s, RailOut - Flat - 5, 4 - Thick, 0, Rectangle(u - 40, u + 40, 1540, 1680))))), ThingTreatment.PaintedFrame);
    }

    /// <summary>At each rail two clamps, whose claws are over the vessel's flange, or up.</summary>
    private static IEnumerable<ThingPart> Clamps(Side[] sides, SiloVessel vessel)
    {
        yield return new("clamps", Join(sides.SelectMany(s => ClampsAt.SelectMany(u =>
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
