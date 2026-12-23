using System.Numerics;
using Gametest.Generators.OwnToTheCarbine;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <content>The trigger and its guard, and the carbine's own grip and magazine: the first parts of their slots.</content>
public static partial class CarbineTarget
{
    // Round all the way: the oval's sixteen sides turn by up to 45 degrees at its corners.
    private const float GripCrease = 60f;

    /// <summary>Where a feed and a grip meet the carbine.</summary>
    internal static WeaponPlaces Places(CarbineLayout m) => new()
    {
        GripX = m.GripX,
        TriggerX = m.TriggerX,
        Guard = (GuardUnder, GuardRear(m), GuardFront(m)),
        FeedX = m.MagazineX,
        Well = (62, 25),
        Length = m.Magazine / WeaponRange.Carbine.Usual.MagazineMm,
        UnderHalf = CarbinePlaces.LowerHalf,
        // With the plate on the left.
        SideHalf = ReceiverHalf + 2,
        Box = new(Magazine, MagazineWears),
        // Down until its upper end is out of the well.
        BoxRemoval = m => new(MagazineMiddle(m, m.Magazine - 25) * 1000, [new(0, -45, 0)]),
        Grip = new(Grip, GripWears),
    };

    // How far under the receiver the trigger's guard goes, and where it goes up again, a little inside the well's rear.
    private const double GuardUnder = 37;

    private static double GuardRear(CarbineLayout m) => m.GripX - 32 * m.Lean.Sin + 14;

    private static double GuardFront(CarbineLayout m) => m.MagazineX - CarbinePlaces.WellHalfLength + 2.7;

    private static IEnumerable<TargetPart> Trigger(CarbineLayout m, CarbineFinish finish, CarbineFeed feed)
    {
        var top = m.Top;

        // The trigger is curved to the front.
        var x = m.TriggerX;
        yield return new("trigger", Sweep.Along(
            [At(x - 2, -top + 4), At(x - 2.6, -top - 6), At(x - 1.8, -top - 13), At(x + 0.8, -top - 20), At(x + 5, -top - 26)],
            Rectangle(9, 6.5), Crease, Vector3.UnitX), Treatment.HardenedSteel);

        var back = GuardFront(m);
        var under = -top - GuardUnder;
        var start = GuardRear(m);
        yield return new("trigger guard", Sweep.Along(
            [
                At(start, under + 5), At(start + 14, under + 2), At(start + 24, under), At(back - 23, under),
                At(back - 15.5, under + 1.3), At(back - 9, under + 5), At(back - 4, under + 10.5), At(back, under + 18),
                // It ends in the frame's own well; without that it goes all the way up.
                .. feed.Well == FeedWell.Frames ? [] : new[] { At(back, -top + 4) },
            ],
            Rectangle(16, 5), Crease), finish.Bands);
    }

    /// <summary>A flat plate over the hole where the frame's own magazine goes in, with its edges broken.</summary>
    internal static TargetPart WellCover(CarbineLayout m)
    {
        // Within the flat of the underside, whose edges are round, and which rises ahead of the well.
        var half = m.Places.UnderHalf - 6.5;
        Level At(double down, double less) => new(-m.Top - down, m.Places.FeedX - 5, 34 - less, half - less, 3 - less);
        return new("well cover", Upright(2, At(-2, 0), At(2, 0), At(3, 1)), Treatment.TreatedSteel);
    }

    private static IEnumerable<TargetPart> Grip(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        // Down the axis from the receiver's underside: the length fore and aft, and the width.
        (double Down, double Length, double Width)[] rings =
        [
            (17, 47, 30), (36, 46.3, 31.6), (54, 47.8, 33.2), (72, 49.4, 34), (91, 49.1, 33.1),
            (95.8, 47.9, 31.9), (99.3, 44.7, 28.7), (101.4, 39.5, 23.5), (102, 32, 16.5),
        ];
        // It begins level, up in the receiver, so that no corner of it looks out under the receiver when it leans far.
        const double inside = 9;
        var first = new Frame(
            At(m.GripX + inside * sin / cos, inside - m.Top), Vector3.UnitZ, Vector3.UnitX, Oval(29, 50));
        var form = Loft.Between(
            [first, .. rings.Select(g => new Frame(
                At(m.GripX - g.Down * sin, -m.Top - g.Down * cos),
                Vector3.UnitZ,
                new Vector3((float)cos, (float)-sin, 0),
                Oval(g.Width, g.Length)))],
            GripCrease);
        yield return new("grip", form, Treatment.MouldedForTheHand) { Finished = FinishedAs.Grip, Along = new((float)-sin, (float)-cos, 0) };
    }

    private static IEnumerable<TargetPart> Magazine(CarbineLayout m)
    {
        const double plate = 11;
        const double length = 62;
        const double spine = 19;
        Frame At(double down, (float U, float V)[] outline)
        {
            var (x, y, sin, cos) = m.MagazineMiddle(down);
            return new Frame(CarbineShapes.At(x, y), Vector3.UnitZ, new Vector3((float)cos, (float)sin, 0), outline);
        }

        // A thin body between a round spine in front and one behind: a broad groove down each side.
        Mesh Down(double from, (float U, float V)[] outline) => Loft.Between(
            [At(from, outline), At((m.Magazine - plate) / 3, outline), At((m.Magazine - plate) * 2 / 3, outline), At(m.Magazine - plate + 2, outline)], CoarseCrease);
        Mesh Spine(int end) => Down(
            -4, [.. Profiles.RoundedRectangle(M(25), M(spine), M(6), 3).Select(p => (p.U, p.V + M(end * (length - spine) / 2)))]);
        yield return new("magazine", Join([Down(-5, Rectangle(21.5, length - spine)), Spine(1), Spine(-1)]), Treatment.MouldedInHalves) { Finished = FinishedAs.Magazine };

        (float U, float V)[] Plate(double grown, double radius) =>
            Profiles.RoundedRectangle(M(25 + 2 * grown), M(length + 2 * grown), M(radius), 3);
        yield return new("base plate", Loft.Between(
            [At(m.Magazine - plate, Plate(2, 7)), At(m.Magazine - 2.5, Plate(2, 7)), At(m.Magazine, Plate(0, 6))], CoarseCrease),
            Treatment.Moulded) { Finished = FinishedAs.MagazineBase };
    }

    /// <summary>A grip's section: between an oval and a box with round ends.</summary>
    internal static (float U, float V)[] Oval(double width, double length, int points = 16)
    {
        return [.. Enumerable.Range(0, points).Select(i =>
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * i / points);
            // The radius of a curve |u|^2.6 + |v|^2.6 = 1 would take a power; this is close to it, with none.
            var swell = 1 + 0.16 * 4 * sin * sin * cos * cos;
            return (M(width / 2 * cos * swell), M(length / 2 * sin * swell));
        })];
    }
}
