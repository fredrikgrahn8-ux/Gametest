using System.Numerics;

namespace Gametest.Generators;

/// <content>What the right hand holds: grip, trigger and its guard; and the magazine.</content>
public static partial class CarbineTarget
{
    // The magazine's lean at the receiver, and how much more it leans at its foot, whatever its length.
    private const double MagazineLean = 3 * Math.PI / 180;
    private const double MagazineBend = 12 * Math.PI / 180;

    // Round all the way: the oval's twelve sides turn by up to 45 degrees at its corners.
    private const float GripCrease = 60f;

    private static IEnumerable<TargetPart> GripAndMagazine(Layout m)
    {
        yield return new("grip", Grip(m), TargetSurface.Polymer);
        var front = m.GripX + 24;
        var top = m.Top;

        // The trigger hangs a finger's breadth ahead of the grip, curved to the front.
        var x = front + 21;
        yield return new("trigger", Sweep.Along(
            [At(x - 2, -top + 4), At(x - 2.5, -top - 6), At(x - 0.5, -top - 15), At(x + 5, -top - 23)],
            Rectangle(7, 4.5), Crease, Vector3.UnitX), TargetSurface.Steel);

        var back = m.MagazineX - 36;
        var under = -top - 32;
        var start = m.GripX - 26 * m.Lean.Sin + 15;
        yield return new("trigger guard", Sweep.Along(
            [
                At(start, under + 5), At(start + 14, under + 2), At(start + 24, under), At(back - 20, under),
                At(back - 12, under + 2.5), At(back - 6, under + 8), At(back, under + 18),
            ],
            Rectangle(12, 3.4), Crease), TargetSurface.Polymer);

        foreach (var part in Magazine(m))
        {
            yield return part;
        }
    }

    private static Mesh Grip(Layout m)
    {
        var (sin, cos) = m.Lean;
        // Down the axis from the receiver's underside: the length fore and aft, the width, and how far ahead of the axis.
        (double Down, double Length, double Width, double Ahead)[] rings =
        [
            (9, 51, 29.5, -2.5), (24, 44, 30, 0.5), (58, 50, 34, -0.5), (93, 49, 32, -1), (101, 53, 34, 0),
        ];
        // It begins level, up in the receiver, so that no corner of it looks out under the receiver when it leans far.
        const double inside = 9;
        var first = new Frame(
            At(m.GripX - 4 + inside * sin / cos, inside - m.Top), Vector3.UnitZ, Vector3.UnitX, Oval(31, 60));
        return Loft.Between(
            [first, .. rings.Select(g => new Frame(
                At(m.GripX - g.Down * sin + g.Ahead * cos, -m.Top - g.Down * cos - g.Ahead * sin),
                Vector3.UnitZ,
                new Vector3((float)cos, (float)-sin, 0),
                Oval(g.Width, g.Length)))],
            GripCrease);
    }

    private static IEnumerable<TargetPart> Magazine(Layout m)
    {
        const double plate = 11;
        const int steps = 4;
        Frame At(double down, double grown, double radius)
        {
            // The middle line is an arc: its lean grows evenly with the way down.
            var bend = MagazineBend / m.Magazine;
            var lean = MagazineLean + bend * down;
            var (sin, cos) = Math.SinCos(lean);
            var (sin0, cos0) = Math.SinCos(MagazineLean);
            var x = m.MagazineX + (cos0 - cos) / bend;
            var y = -m.Top - (sin - sin0) / bend;
            return new Frame(
                CarbineTarget.At(x, y), Vector3.UnitZ, new Vector3((float)cos, (float)sin, 0),
                Profiles.RoundedRectangle(M(24 + 2 * grown), M(62 + 2 * grown), M(radius), 2));
        }

        var length = m.Magazine;
        // A broad rib down each side stiffens the magazine.
        Frame Rib(double down) => At(down, 0, 4) with { Outline = Rectangle(26.8, 26) };
        double Down(int i) => -4 + (length - plate + 6) * i / steps;
        yield return new("magazine", Join([
            Loft.Between([.. Enumerable.Range(0, steps + 1).Select(i => At(Down(i), 0, 4))], CoarseCrease),
            Loft.Between([.. Enumerable.Range(0, steps + 1).Select(i => Rib(Down(i) - 0.5))], Crease),
        ]), TargetSurface.Polymer);
        yield return new("base plate", Loft.Between(
            [At(length - plate, 2, 5), At(length - 2.5, 2, 5), At(length, 0.2, 4)], CoarseCrease), TargetSurface.Polymer);
    }

    /// <summary>A grip's section: between an oval and a box with round ends, 12 points.</summary>
    private static (float U, float V)[] Oval(double width, double length)
    {
        const int points = 12;
        return [.. Enumerable.Range(0, points).Select(i =>
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * i / points);
            // The radius of a curve |u|^2.6 + |v|^2.6 = 1 would take a power; this is close to it, with none.
            var swell = 1 + 0.16 * 4 * sin * sin * cos * cos;
            return (M(width / 2 * cos * swell), M(length / 2 * sin * swell));
        })];
    }

    private static (float U, float V)[] Rectangle(double width, double height) =>
        Profiles.RoundedRectangle(M(width), M(height), 0, 1);

    private static Vector3 At(double x, double y) => new(M(x), M(y), 0);
}
