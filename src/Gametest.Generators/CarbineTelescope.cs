using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A telescope: a tube as long as the rail is, slim in the middle, wide in front where it gathers light, and wider again at the eye. It is hollow from
/// end to end, with a lens in each. Two wheels set it, one for the height and one for the side, and two rings hold it. The caps over the lenses are folded up.
/// </summary>
internal static class CarbineTelescope
{
    private const int Sides = 16;

    // Outer radii at the eye and in the middle, and the hole in the middle.
    private const double Eye = 20;
    private const double Slim = 14.5;
    private const double Hole = 12.3;

    // Where, as parts of its length from the eye, it begins to narrow and is slim, and where it begins to widen and is wide.
    private const double Narrows = 0.2;
    private const double Slims = 0.28;
    private const double Widens = 0.69;
    private const double Wide = 0.83;

    // The rings and between them the wheels, in the same way.
    private const double RearRing = 0.385;
    private const double Wheels = 0.5;
    private const double FrontRing = 0.615;

    // How far fore and aft of the receiver's middle the foot covers the rail at least.
    private const double Bare = 34;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Sight("sight-telescope", "telescope", Build, Wears, bareRail: Bare, eyeRelief: 85);

    /// <summary>From its rear end to its front, all the room that the joint gives.</summary>
    private static (double Back, double Length) Reach(CarbineLayout m) => (15, m.Receiver - 24.5);

    /// <summary>The front's radius: as large as leaves air over the rail.</summary>
    private static double Bell(CarbineLayout m) => Math.Min(26.5, m.SightAxis - m.RailTop - 2.5);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (axis, rail, bell) = (m.SightAxis, m.RailTop, Bell(m));
        var (back, length) = Reach(m);
        double At(double part) => back + part * length;
        var front = At(1);
        yield return new("telescope", Hollow(axis, Sides,
            (back, Eye), (At(Narrows), Eye), (At(Slims), Slim), (At(Widens), Slim), (At(Wide), bell), (front, bell),
            (front, bell - 2.4), (At(Wide + 0.03), Hole), (At(Narrows), Hole), (back, Eye - 3)), Treatment.BlackAnodisedMetal);

        // Set in from both ends; the hole is a cone there.
        double Within(double from, double to, double part) => from + (to - from) * part;
        yield return new("telescope lenses", Join([
            Bulging((front - 9, axis, 0), Within(bell - 2.4, Hole, 9 / ((0.97 - Wide) * length)), 3.5),
            Bulging((back + 7, axis, 0), Within(Eye - 3, Hole, 7 / (Narrows * length)), -3),
        ]), Treatment.Glass);

        yield return new("telescope wheels", Join([
            Wheel(Axis.Y, (At(Wheels), axis, 0), 11.5, 12.5, 31), Wheel(Axis.Z, (At(Wheels), axis, 0), 11.5, 12.5, 30),
        ]), Treatment.TurnedSteel);

        // The foot goes a little further than both rings.
        var middle = m.Receiver / 2;
        var foot = At(FrontRing) - middle + 12;
        yield return new("telescope mount", Join([
            Upright(1, new(m.Top + 1, middle, foot, 13, 3), new(rail + 2.5, middle, foot, 13, 3)),
            Bolt((middle - 24, m.Top + 4), 3.2, -15.5, 15.5), Bolt((middle + 24, m.Top + 4), 3.2, -15.5, 15.5),
            .. new[] { At(RearRing), At(FrontRing) }.SelectMany(x => new[]
            {
                Upright(1, new(rail + 1, x, 7.5, 11, 2), new(axis - 12.6, x, 6, 13, 2)), Strap(x),
            }),
        ]), Treatment.AnodisedMetal);

        // A ring is a cradle below and a strap over the tube, and leaves the hole free.
        Mesh Strap(double x) => Sweep.Along(
            [.. new[] { (12.3, -13.5), (16.2, -1), (9, 15.6), (-9, 15.6), (-16.2, -1), (-12.3, -13.5) }.Select(p => CarbineShapes.At(x, axis + p.Item2, p.Item1))],
            Rectangle(3, 11), Crease, System.Numerics.Vector3.UnitX);

        // Each stands up from a hinge on the rim over its lens, and leans back over the tube.
        Mesh Cap(double end, int way, double radius)
        {
            var (sin, cos) = Math.SinCos(0.6);
            var up = new Vec(way * sin, cos, 0);
            var across = new Vec(cos, -way * sin, 0);
            var middle = new Vec(end, axis + radius + 1, 0) + up * radius;
            (double, double)[] hinge = [(-7, axis + radius - 3), (7, axis + radius - 3), (5, axis + radius + 5), (-5, axis + radius + 5)];
            return Join([Bar((end - 3, hinge), (end + 3, hinge)), Loft.Between(
                [.. new[] { -1.8, 1.8 }.Select(aside => middle + across * aside).Select(p => new Frame(
                    CarbineShapes.At(p.X, p.Y), System.Numerics.Vector3.UnitZ, up.ToVector3(), Profiles.Ellipse(M(2 * radius), M(2 * radius), 10)))],
                CoarseCrease)]);
        }

        yield return new("telescope caps", Join([Cap(back + 4, 1, Eye - 0.5), Cap(front - 4, -1, bell)]), Treatment.Rubber);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (axis, bell) = (m.SightAxis, Bell(m));
        var (back, length) = Reach(m);
        var (front, wheels) = (back + length, back + Wheels * length);
        return
        [
            .. CarbineWear.BothSides(CarbineWear.Knock("telescope front", CarbineShapes.At(front - 2, axis - 6, bell), CarbineShapes.At(front - 2, axis + 12, bell - 5), 13, 0.4)),
            CarbineWear.Knock("telescope eye", CarbineShapes.At(back + 2, axis - 8, Eye - 2), CarbineShapes.At(back + 2, axis - 8, 2 - Eye), 14, 0.3),
            CarbineWear.Touch("telescope wheels", CarbineShapes.At(wheels, axis + 28), CarbineShapes.At(wheels, axis + 31), 15, 0.9),
            CarbineWear.Touch("telescope wheels", CarbineShapes.At(wheels, axis, 27), CarbineShapes.At(wheels, axis, 30), 15, 0.9),
            CarbineWear.Rub("left telescope", CarbineShapes.At(back + 0.8 * length, axis, -bell), CarbineShapes.At(front - 6, axis, -bell), 18, 0.7),
            CarbineWear.Dirt("telescope mount", CarbineShapes.At(back + RearRing * length, m.RailTop + 3), CarbineShapes.At(back + FrontRing * length, m.RailTop + 3), 16, 0.7),
        ];
    }
}
