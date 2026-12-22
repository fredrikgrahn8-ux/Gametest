using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>The vessel, and the grille over its lugs.</content>
public static partial class SiloForm
{
    private const double RailIn = 905;
    private const double RailOut = 1015;
    private const double RailTop = 1700;

    // The vessel's flange on the rails, and its own wall.
    private const double FlangeRadius = 1008;
    private const double DrumRadius = 950;

    // How far it is turned out when it is free: along the rails, and about itself.
    private const double TurnedOut = 88;
    private const double TurnedDegrees = 13;

    // Where the lugs stand on its top, to the north and the south of its middle.
    private const double LugAt = 470;

    // The gauge on its wall: how far round from straight ahead, half its width, and its height, where the hole in the front lets one see it.
    private const double GaugeDegrees = 8;
    private const double GaugeHalf = 66;
    private const double GaugeLow = 1790;
    private const double GaugeHigh = 2010;

    // Where along its side a flap has its two hinges, from the left.
    private static readonly double[] FlapHinges = [-880, 720];

    // The hopper's ribs, in degrees round.
    private static readonly double[] RibsRound = [-24, 21, 156, 201];

    private static readonly double[] Quarters = [0, 90, 180, 270];

    /// <summary>The middle of the ground under the vessel, and the side of it that looked east before it was turned out.</summary>
    private static (Vec Middle, Side East) VesselAt(SiloVessel vessel)
    {
        var free = vessel == SiloVessel.Free;
        var middle = North * (free ? TurnedOut : 0);
        return (middle, Side.Facing(middle, East).Swung(free ? TurnedDegrees : 0));
    }

    private static IEnumerable<ThingPart> Vessel(SiloState state)
    {
        var (middle, east) = VesselAt(state.Vessel);
        // The hopper has the pale coat of what is inside the casing, so that whoever works there sees; the wall is bare.
        yield return new("hopper", CarbineShapes.Join(
            [
                Round(middle, Up, 14, (600, 190), (1622, 932)),
                // Ribs down its side, where it is seen from the holes.
                .. RibsRound.Select(a => east.Swung(a)).Select(r => Bar(r.At(0, 700, 262), r.At(0, 1600, 916), r.Right.Cross(new Vec(0, 1, 0)), 16, 84)),
            ]), ThingTreatment.PaintedInside);
        yield return new("vessel", Round(middle, Up, 20,
            (1600, 940), (RailTop + 2, FlangeRadius), (RailTop + 38, FlangeRadius), (RailTop + 39, DrumRadius),
            (RingTop - 44, DrumRadius + 4), (RingTop - 43, RingRadius), (RingTop, RingRadius), (RingTop + 1, DrumRadius - 8), (5010, DrumRadius - 8),
            (5150, 870), (5325, 250)), ThingTreatment.VesselSteel);
        // How full it is: behind a frame on the wall, to either worked side, a glass with the ore against it.
        var gauges = new[] { Quarters[0], Quarters[2] }.Select(a => east.Swung(a + GaugeDegrees).Moved(0, 0, DrumRadius)).ToArray();
        yield return new("gauge frames", CarbineShapes.Join(gauges.SelectMany(g =>
        {
            var (outer, inner) = (Rectangle(-GaugeHalf - 24, GaugeHalf + 24, GaugeLow - 24, GaugeHigh + 24), Rectangle(-GaugeHalf, GaugeHalf, GaugeLow, GaugeHigh));
            return new[]
            {
                Band(g.On(outer, -24), g.On(outer, 40), g.On(inner, 40), g.On(inner, -24)),
            };
        })), ThingTreatment.CastMetal);
        yield return new("ore", CarbineShapes.Join(gauges.Select(g => Plate(g, -24, 2, 0, Rectangle(-GaugeHalf - 4, GaugeHalf + 4, GaugeLow - 4, GaugeHigh + 4)))), ThingTreatment.Ore);
        // A skirt that keeps the rain out of the casing, with the casing's own eight sides: it tells that the vessel has been turned.
        Vec[] Eight(double flat, double half, double up) => [.. Plan(flat, half, up).Select(p => east.At(-p.Z, p.Y, p.X))];
        yield return new("skirt", Band(
            Eight(1112, 632, ShoulderTop + 34), Eight(1112, 632, ShoulderTop + 6), Eight(DrumRadius - 20, 400, ShoulderTop + 150)), ThingTreatment.PaintedCasing);
        // The way out at the bottom: a flange, a gate and its lever.
        var gate = Side.Level(middle, east.Out);
        yield return new("gate", CarbineShapes.Join([
            Round(middle, Up, 8, (430, 235), (620, 212)),
            Plate(gate, 462, 506, 0, Rectangle(-215, 330, -150, 150)),
            Plate(gate, 470, 498, 0, Rectangle(320, 520, -22, 22))]), ThingTreatment.CastMetal);

        // Its half of the pipe's coupling, on a short neck, a hair from the pipe's own.
        yield return new("coupling", Round(east.At(-PipeEnd - 7, PipeTop, PipeAt), east.Right * -1, 8, (0, 168), (28, 168), (110, 112)), ThingTreatment.CastMetal);

        // The wall's upright seams, and the shoes that steer it between the posts.
        Side Around(double degrees) => east.Swung(degrees);
        yield return new("vessel seams", CarbineShapes.Join(
            Quarters.Select(a => Plate(Around(a + 4), DrumRadius - 30, DrumRadius + 19, 0, Rectangle(-42, 42, ShoulderTop + 40, 4232)))
                .Concat(Quarters.Select(a => Plate(Around(a + 45), DrumRadius - 40, DrumRadius + 96, 0, Rectangle(-55, 55, 4590, 4790))))), ThingTreatment.VesselSteel);
        yield return new("lugs", CarbineShapes.Join(new[] { -LugAt, LugAt }.SelectMany(z => new[]
        {
            Lug(east.Moved(-z, 5270)), Plate(Side.Level(middle, east.Right).Moved(-z, 0, 5270), 0, 62, 10, Rectangle(-190, 190, -95, 95)),
        })), ThingTreatment.PaintedForHands);
    }

    /// <summary>A lug, of thick plate with an eye. The side's point is on the vessel under its middle.</summary>
    private static Mesh Lug(Side side)
    {
        (double U, double V)[] outline = [(156, 40), (148, 210), (106, 372), (0, 428), (-106, 372), (-148, 210), (-156, 40), (0, 40)];
        (double U, double V)[] eye = [.. new[] { -45, 0, 45, 90, 135, 180, 225, 270 }
            .Select(a => Math.SinCos(a * Math.PI / 180)).Select(a => (72 * a.Cos, 272 + 72 * a.Sin))];
        return Band(side.On(outline, 26), side.On(eye, 26), side.On(eye, -26), side.On(outline, -26));
    }

    /// <summary>The grille: two flaps from the upper beams to a ridge over the lugs, which are turned over and hang outside when the vessel is free, against stops on the posts. The lower half of each is
    /// plate, that keeps the rain off, and only its upper half is bars.</summary>
    private static IEnumerable<ThingPart> Top(SiloState state)
    {
        const double half = 1262;
        const double hingeOut = 1456;
        const double hingeUp = 5246;
        const double ridgeUp = 5988;
        var open = state.Vessel != SiloVessel.Held;
        var slope = new Vec(28 - hingeOut, ridgeUp - hingeUp, 0);
        var length = slope.Length();
        var (flaps, sheets, hinges) = (new List<Mesh>(), new List<Mesh>(), new List<Mesh>());
        foreach (var way in Worked)
        {
            var side = Facing(way);
            var up = open ? Up * -1 : (Up * slope.Y + side.Out * slope.X).Unit();
            var flap = new Side(side.At(0, hingeUp, hingeOut), side.Right, up);
            flaps.AddRange(
            [
                Plate(flap, -42, 0, 0, Rectangle(-half, half, -14, 46)), Plate(flap, -42, 0, 0, Rectangle(-half, half, length - 60, length)),
                Plate(flap, -40, -2, 0, Rectangle(2 - half, 54 - half, 40, length - 54)), Plate(flap, -40, -2, 0, Rectangle(half - 54, half - 2, 40, length - 54)),
                Plate(flap, -36, -8, 0, Rectangle(-half + 50, half - 50, 0.46 * length - 26, 0.46 * length + 26)),
            ]);
            flaps.AddRange(Enumerable.Range(1, 8).Select(i => -half + 2 * half * i / 9)
                .Select(u => Plate(flap, -32, -10, 0, Rectangle(u - 13, u + 13, 0.46 * length, length - 54))));
            foreach (var u in FlapHinges)
            {
                // A knuckle on the beam, and its strap out over the plate.
                hinges.Add(Bar(side.At(u, hingeUp - 12, hingeOut - 6), side.At(u + 160, hingeUp - 12, hingeOut - 6), Up + side.Out, 50, 50));
                hinges.Add(Plate(flap, -22, 6, 0, Rectangle(u + 45, u + 115, -10, 330)));
            }

            sheets.Add(Plate(flap, -28, -18, 0, Rectangle(-half + 50, half - 50, 40, 0.46 * length)));
        }

        yield return new("roof plates", CarbineShapes.Join(sheets), ThingTreatment.PaintedCasing);

        yield return new("grille", CarbineShapes.Join(flaps), ThingTreatment.Galvanised);
        yield return new("grille hinges", CarbineShapes.Join(hinges), ThingTreatment.DarkSteel);
        // What the turned flaps come to rest against: two arms from the posts on each side, with a buffer.
        yield return new("flap stops", CarbineShapes.Join(Worked.SelectMany(w => new[] { -1, 1 }.Select(hand =>
            Bar(Facing(w).At(hand * (Post - 60), 3790, hingeOut - 26.5), Facing(w).At(hand * 1196, 3790, hingeOut - 26.5), Up, 58, 70)))), ThingTreatment.PaintedFrame);
    }
}
