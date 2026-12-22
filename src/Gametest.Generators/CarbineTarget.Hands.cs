using System.Numerics;

namespace Gametest.Generators;

/// <content>What the right hand holds: grip, trigger and its guard; and the magazine.</content>
public static partial class CarbineTarget
{
    // The magazine's lean at the receiver, and how much more it leans at its foot, whatever its length.
    private const double MagazineLean = 3 * Math.PI / 180;
    private const double MagazineBend = 5 * Math.PI / 180;

    // Round all the way: the oval's twelve sides turn by up to 45 degrees at its corners.
    private const float GripCrease = 60f;

    private static IEnumerable<TargetPart> GripAndMagazine(Layout m)
    {
        yield return new("grip", Grip(m), TargetSurface.Polymer);
        var top = m.Top;

        // The trigger is curved to the front.
        var x = m.TriggerX;
        yield return new("trigger", Sweep.Along(
            [At(x - 2, -top + 4), At(x - 2.5, -top - 6), At(x - 0.5, -top - 15), At(x + 5, -top - 23)],
            Rectangle(7, 4.5), Crease, Vector3.UnitX), TargetSurface.Steel);

        var back = m.MagazineX - Layout.WellHalfLength + 2.7;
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
            (17, 47, 30, 0), (40, 46.5, 32, 0), (66, 49.5, 34, 0), (90, 49, 33, 0), (98, 44, 28, 0), (102, 34, 19, 0),
        ];
        // It begins level, up in the receiver, so that no corner of it looks out under the receiver when it leans far.
        const double inside = 9;
        var first = new Frame(
            At(m.GripX + inside * sin / cos, inside - m.Top), Vector3.UnitZ, Vector3.UnitX, Oval(29, 50));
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
        const double length = 62;
        const double spine = 19;
        Frame At(double down, (float U, float V)[] outline)
        {
            // The middle line is an arc: its lean grows evenly with the way down.
            var bend = MagazineBend / m.Magazine;
            var (sin, cos) = Math.SinCos(MagazineLean + bend * down);
            var (sin0, cos0) = Math.SinCos(MagazineLean);
            return new Frame(
                CarbineTarget.At(m.MagazineX + (cos0 - cos) / bend, -m.Top - (sin - sin0) / bend),
                Vector3.UnitZ, new Vector3((float)cos, (float)sin, 0), outline);
        }

        // A thin body between a round spine in front and one behind: a broad groove down each side.
        Mesh Down(double from, (float U, float V)[] outline) => Loft.Between(
            [At(from, outline), At((m.Magazine - plate) / 2, outline), At(m.Magazine - plate + 2, outline)], CoarseCrease);
        Mesh Spine(int end) => Down(
            -4, [.. Profiles.RoundedRectangle(M(25), M(spine), M(4), 2).Select(p => (p.U, p.V + M(end * (length - spine) / 2)))]);
        yield return new("magazine", Join([Down(-5, Rectangle(21.5, length - spine)), Spine(1), Spine(-1)]), TargetSurface.Polymer);

        (float U, float V)[] Plate(double grown, double radius) =>
            Profiles.RoundedRectangle(M(25 + 2 * grown), M(length + 2 * grown), M(radius), 2);
        yield return new("base plate", Loft.Between(
            [At(m.Magazine - plate, Plate(2, 5)), At(m.Magazine - 2.5, Plate(2, 5)), At(m.Magazine, Plate(0, 4))], CoarseCrease),
            TargetSurface.Polymer);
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
