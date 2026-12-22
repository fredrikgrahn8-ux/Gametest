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
        yield return new("vessel", Round(middle, Up, 20,
            (600, 190), (1620, 930), (RailTop + 2, FlangeRadius), (RailTop + 38, FlangeRadius), (RailTop + 39, DrumRadius),
            (4230, DrumRadius), (4231, DrumRadius + 14), (4310, DrumRadius + 14), (4311, DrumRadius - 8), (5010, DrumRadius - 8),
            (5130, 890), (5245, 690), (5325, 250)), ThingTreatment.VesselSteel);
        // A skirt that keeps the rain out of the casing, with the casing's own eight sides: it tells that the vessel has been turned.
        Vec[] Eight(double flat, double half, double up) => [.. Plan(flat, half, up).Select(p => east.At(-p.Z, p.Y, p.X))];
        yield return new("skirt", Band(
            Eight(1112, 632, ShoulderTop + 34), Eight(1112, 632, ShoulderTop + 6), Eight(DrumRadius - 60, 370, ShoulderTop + 6), Eight(DrumRadius - 20, 400, ShoulderTop + 150)), ThingTreatment.PaintedCasing);
        // The way out at the bottom: a flange, a gate and its lever.
        var gate = Side.Level(middle, east.Out);
        yield return new("gate", CarbineShapes.Join([
            Round(middle, Up, 8, (430, 235), (468, 235)),
            Round(middle, Up, 8, (500, 235), (620, 200)),
            Plate(gate, 462, 506, 0, Rectangle(-215, 330, -150, 150)),
            Plate(gate, 470, 498, 0, Rectangle(320, 520, -22, 22))]), ThingTreatment.CastMetal);

        // Its half of the pipe's coupling, on a short neck, a hair from the pipe's own.
        yield return new("coupling", Round(east.At(-PipeEnd - 7, PipeTop, PipeAt), east.Right * -1, 8, (0, 168), (28, 168), (110, 112)), ThingTreatment.CastMetal);

        // The wall's upright seams, and the shoes that steer it between the posts.
        Side Around(double degrees) => east.Swung(degrees);
        yield return new("vessel seams", CarbineShapes.Join(
            Quarters.Select(a => Plate(Around(a + 4), DrumRadius - 30, DrumRadius + 11, 0, Rectangle(-42, 42, ShoulderTop + 40, 4232)))
                .Concat(Quarters.Select(a => Plate(Around(a + 45), DrumRadius - 40, DrumRadius + 96, 0, Rectangle(-55, 55, 4590, 4790))))), ThingTreatment.VesselSteel);
        yield return new("lugs", CarbineShapes.Join(new[] { -LugAt, LugAt }.SelectMany(z => new[]
        {
            Lug(east.Moved(-z, 5270)), Plate(Side.Level(middle, east.Right).Moved(-z, 0, 5270), 0, 62, 10, Rectangle(-190, 190, -95, 95)),
        })), ThingTreatment.PaintedForHands);
    }

    /// <summary>A lug, of thick plate with an eye. The side's point is on the vessel under its middle.</summary>
    private static Mesh Lug(Side side)
    {
        (double U, double V)[] outline = [(158, 40), (150, 190), (128, 330), (74, 404), (0, 428), (-74, 404), (-128, 330), (-150, 190), (-158, 40), (0, 40)];
        (double U, double V)[] eye = [.. new[] { -45, -10, 25, 58, 90, 122, 155, 190, 225, 270 }
            .Select(a => Math.SinCos(a * Math.PI / 180)).Select(a => (72 * a.Cos, 272 + 72 * a.Sin))];
        return Band(side.On(outline, 26), side.On(eye, 26), side.On(eye, -26), side.On(outline, -26));
    }

    /// <summary>The grille: two flaps from the upper beams to a ridge over the lugs, which are turned over and hang outside when the vessel is free.</summary>
    private static IEnumerable<ThingPart> Top(SiloState state)
    {
        const double half = 1262;
        const double hingeOut = 1456;
        const double hingeUp = 5246;
        const double ridgeUp = 5988;
        var open = state.Vessel != SiloVessel.Held;
        var slope = new Vec(28 - hingeOut, ridgeUp - hingeUp, 0);
        var length = slope.Length();
        var flaps = new List<Mesh>();
        foreach (var way in Worked)
        {
            var side = Facing(way);
            var up = open ? Up * -1 : (Up * slope.Y + side.Out * slope.X).Unit();
            var flap = new Side(side.At(0, hingeUp, hingeOut), side.Right, up);
            flaps.AddRange(
            [
                Plate(flap, -42, 0, 0, Rectangle(-half, half, -14, 46)), Plate(flap, -42, 0, 0, Rectangle(-half, half, length - 60, length)),
                Plate(flap, -40, -2, 0, Rectangle(2 - half, 54 - half, 40, length - 54)), Plate(flap, -40, -2, 0, Rectangle(half - 54, half - 2, 40, length - 54)),
                Plate(flap, -34, -12, 0, Rectangle(-half + 50, half - 50, 0.5 * length - 22, 0.5 * length + 22)),
            ]);
            flaps.AddRange(Enumerable.Range(1, 8).Select(i => -half + 2 * half * i / 9)
                .Select(u => Plate(flap, -30, -8, 0, Rectangle(u - 11, u + 11, 40, length - 54))));
        }

        yield return new("grille", CarbineShapes.Join(flaps), ThingTreatment.Galvanised);
        yield return new("grille hinges", CarbineShapes.Join(Worked.SelectMany(w => new[] { -900, 700 }.Select(u =>
            Bar(Facing(w).At(u, hingeUp - 12, hingeOut - 6), Facing(w).At(u + 200, hingeUp - 12, hingeOut - 6), Up + Facing(w).Out, 48, 48)))), ThingTreatment.DarkSteel);
    }
}
