using System.Numerics;
using Gametest.Logic;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// The precision rifle's frame. A round, closed receiver, one line with the long barrel that narrows to the front, lies in a slim chassis. Its
/// bolt is worked by hand: the handle, turned down, is pulled straight back in a slot, behind a port that is no larger than a cartridge. Under it an upright grip with
/// a shelf for the hand, a guard round the trigger that is wide enough for gloves, and a short straight magazine for five long cartridges.
/// </summary>
/// <remarks>Its measures are a proposal for the bench: no recipe for it exists, and nothing of it is frozen.</remarks>
internal static class RifleFrame
{
    // What a hand works does not grow with the receiver: from its rear face, the grip, the trigger, the bolt's handle, the port and the magazine's middle.
    private const double GripX = 44;
    private const double TriggerX = 86;
    private const double HandleX = 108;
    private const double PortBack = 122;
    private const double PortFront = 200;
    private const double MagazineX = 161;

    // How far the bolt is pulled back, and half the magazine's length.
    private const double Pull = 84;
    private const double MagazineHalf = 39.5;

    // The receiver's radius, and the bolt's in it.
    private const double Round = 21.5;
    private const double Bolt = 14.6;
    private const double ChassisHalf = 16.5;

    // The guard under the trigger, and the safety's lever: so far under the receiver, and where it turns.
    private const double Guard = 42;
    private const double SafetyX = 64;
    private const double SafetyReach = 17;

    private const int Sides = 24;

    /// <summary>The library's entry.</summary>
    public static WeaponFrame Frame { get; } = new("frame-rifle", "precision rifle")
    {
        // Barrel, its diameter in tenths, receiver, its height, stock, the grip's rake in tenths, magazine, sight.
        Range = new(new(540, 210, 250, 54, 270, 80, 70, 38), new(620, 240, 270, 60, 300, 120, 85, 45), new(700, 270, 300, 66, 330, 180, 110, 55)),
        Layout = size => new CarbineLayout(size, Measures(size), new WeaponReach(Hold: 0.24, Guard: 0.5, Narrows: 2.5)),
        Build = Build,
        Wears = Wears,
        KeptFree = KeptFree,
        MostOwnTriangles = 2460,
        MostTriangles = 5000,
        LeverArc = m => ("chassis", At(SafetyX, SafetyY(m)), M(SafetyReach + 1)),
    };

    /// <summary>Where it is held and aimed, and about what it weighs.</summary>
    private static CarbineMeasures Measures(WeaponSize s)
    {
        static int Whole(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
        var (sin, cos) = Math.SinCos(s.GripAngleTenthDeg / 10.0 * Math.PI / 180);
        var radius = s.BarrelDiameterTenthMm / 20.0;
        // Steel in grams for a cubic centimetre: the barrel with its bore, a third of the receiver; and 1,500 for all the rest.
        var weight = 7.85 / 1000 * (Math.PI * (radius * radius - 16) * s.BarrelMm + Math.PI * Round * Round * s.ReceiverMm / 3) + 1500;
        return new(
            s.StockMm + s.ReceiverMm + s.BarrelMm,
            Whole(weight),
            new(-s.StockMm, 0),
            new(Whole(GripX - 60 * sin), Whole(-s.ReceiverHeightMm / 2.0 - 60 * cos)),
            new(Whole(s.ReceiverMm + 0.24 * s.BarrelMm), Whole(-radius - 20)),
            new(Whole(s.ReceiverMm / 2.0), Whole(s.ReceiverHeightMm / 2.0 + s.SightHeightMm)));
    }

    private static double SafetyY(CarbineLayout m) => -m.Top + 11;

    private static IEnumerable<TargetPart> Build(CarbineLayout m, CarbineParts parts, CarbineFinish finish)
    {
        var (top, end) = (m.Top, m.Receiver);
        // On the receiver it is only a low bridge under the rail, whose feet rest on the round side over the port.
        const double feet = 15.8;
        yield return CarbineTarget.Spine(m, parts, new(-8, top - 25, top), new(1.5, feet, top), new(end - 1.5, feet, top), new(end, m.BarrelClear, top));

        // The slot for the handle, a port in line with it that is higher to both sides, and the bolt that is seen in both.
        (double, double)[] rings = [(0, Round), (HandleX - Pull - 5, Round), (HandleX + 5, Round), (PortBack, Round), (PortFront, Round), (end, Round)];
        yield return new("receiver", Drum(Sides, rings, new(1, 2, 0, 2, 8.5), new(3, 4, -1, 3, 8.5)), Treatment.TreatedSteel);
        yield return new("bolt", CarbineShapes.Round(Axis.X, default, 20, (HandleX - Pull - 8, Bolt), (PortFront + 3, Bolt)), Treatment.PolishedSteel);
        yield return new("bolt handle", Handle(), Treatment.TurnedSteel);

        // The chassis is level all the way under the receiver, and rises a little to the stock.
        Section Under(double x, double raised, double radius) => new(
            x, -top + raised, -7, HalfBottom: ChassisHalf - 2, HalfTop: ChassisHalf, RadiusTop: 0, radius);
        var rise = 0.13 * m.Height;
        yield return new("chassis", Along(0, 3,
            Under(1, rise, 5), Under(12, 0.8 * rise, 5), Under(24, 0.2 * rise, 6), Under(34, 0, 6), Under(end - 1, 0, 6)), Treatment.Painted);
        yield return new("chassis bolts", Join(
            [CarbineShapes.Bolt((20, -top + rise + 6), 3.4, -ChassisHalf - 1, ChassisHalf + 1), CarbineShapes.Bolt((end - 20, -top + 11), 3.4, -ChassisHalf - 1, ChassisHalf + 1)]), Treatment.PlatedSteel);
        var safety = SafetyY(m);
        Mesh Lever(int side) => Bar(
            (SafetyX - SafetyReach, [(side * 13, safety - 2.2), (side * 13, safety + 2.2), (side * 20, safety + 2.2), (side * 20, safety - 2.2)]),
            (SafetyX + 3, [(side * 13, safety - 4), (side * 13, safety + 4), (side * 18.6, safety + 4), (side * 18.6, safety - 4)]));
        yield return new("safety", Join([CarbineShapes.Round(Axis.Z, (SafetyX, safety, 0), 12, (-19.2, 5.2), (19.2, 5.2)), Lever(-1), Lever(1)]), Treatment.TreatedSteel);

        yield return CarbineTarget.Rail(m, parts);
        foreach (var band in CarbineTarget.Bands(m, finish.Bands))
        {
            yield return band;
        }

        yield return new("barrel", CarbineShapes.Round(Axis.X, default, 18,
            (end - 6, m.BarrelRadius + 2.2), (end + 40, m.BarrelRadius + 3), (end + 48, m.BarrelRadius), (m.NarrowsFrom, m.BarrelRadius),
            (m.NarrowsTo, m.MuzzleRadius), (m.Muzzle - parts[CarbineSlot.Muzzle].BarrelBehindMuzzle, m.MuzzleRadius)), Treatment.BluedSteel);

        yield return new("grip", Grip(m), finish.Grip) { Along = new((float)-m.Lean.Sin, (float)-m.Lean.Cos, 0) };
        yield return new("trigger", Sweep.Along(
            [At(TriggerX - 1, -top + 4), At(TriggerX - 2, -top - 7), At(TriggerX - 1, -top - 15), At(TriggerX + 2, -top - 22), At(TriggerX + 6.5, -top - 28)],
            Rectangle(10, 6), Crease, Vector3.UnitX), Treatment.HardenedSteel);
        var (from, to, under) = (GripX - 36 * m.Lean.Sin + 12, MagazineX - MagazineHalf - 9, -top - Guard);
        yield return new("trigger guard", Sweep.Along(
            [
                At(from, under + 7), At(from + 10, under + 2), At(from + 20, under), At(to - 19, under), At(to - 10, under + 2.5),
                At(to - 4, under + 8.5), At(to - 1, under + 17), At(to, -top + 4),
            ],
            Rectangle(15, 4.5), Crease), finish.Bands);
        foreach (var part in Magazine(m, finish))
        {
            yield return part;
        }
    }

    /// <summary>
    /// The bolt's handle: a stem that comes straight out through the slot, thickens, and bends down and a little back in one bow to a knob to take hold of.
    /// </summary>
    private static Mesh Handle()
    {
        // The middle of the slot is so much over level. From there on: so far back, up and to the right, and the radius.
        var (sin, cos) = Math.SinCos(Math.PI / 12);
        (Vec At, double Radius)[] stem =
        [
            (new(0, 13.6 * sin, 13.6 * cos), 3.3), (new(0, 23 * sin, 23 * cos), 3.4), (new(-0.4, 7.4, 30.5), 4.2), (new(-1.6, 5.4, 37.5), 4.6),
            (new(-3.6, 0.6, 43.2), 4.7), (new(-6, -6.4, 47.2), 4.5), (new(-8.6, -14, 50), 4.2),
            (new(-9.6, -16.8, 51), 6.6), (new(-11, -21, 52.5), 8.8), (new(-12.9, -26.6, 54.5), 9.3), (new(-14.9, -32.6, 56.6), 7.6), (new(-16, -35.8, 57.8), 4),
        ];
        return Loft.Between(
            [.. stem.Select((p, i) =>
            {
                // Square to the way between the places before and after.
                var way = (stem[Math.Min(i + 1, stem.Length - 1)].At - stem[Math.Max(i - 1, 0)].At).Unit();
                var right = way.Cross(new Vec(1, 0, 0)).Unit();
                var (place, across) = (p.At + new Vec(HandleX, 0, 0), M(2 * p.Radius));
                return new Frame(At(place.X, place.Y, place.Z), right.ToVector3(), right.Cross(way).Unit().ToVector3(), Profiles.Ellipse(across, across, 12));
            })],
            50f,
            capsFromMiddle: true);
    }

    /// <summary>The grip: more upright than the carbine's and slimmer at the neck, and at its foot a shelf that the hand rests on.</summary>
    private static Mesh Grip(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        // Down the axis from the receiver's underside: the length fore and aft, and the width.
        (double Down, double Length, double Width)[] rings =
            [(16, 45, 28), (34, 42.5, 29.5), (54, 44.5, 32), (74, 47, 32.5), (88, 49, 32.5), (95, 53, 35), (99, 55, 37), (103.5, 55, 37), (106, 51, 33)];
        const double inside = 9;
        return Loft.Between(
            [new Frame(At(GripX + inside * sin / cos, inside - m.Top), Vector3.UnitZ, Vector3.UnitX, CarbineTarget.Oval(27, 46)), .. rings.Select(g => new Frame(
                At(GripX - g.Down * sin, -m.Top - g.Down * cos), Vector3.UnitZ, new Vector3((float)cos, (float)-sin, 0), CarbineTarget.Oval(g.Width, g.Length)))],
            60f);
    }

    /// <summary>The magazine is a plain straight box: a well round its upper end, a stiffening field on each side and a plate under it. The catch is a paddle behind it.</summary>
    private static IEnumerable<TargetPart> Magazine(CarbineLayout m, CarbineFinish finish)
    {
        var (top, foot) = (-m.Top, -m.Top - m.Magazine);
        yield return new("magazine well", Upright(2,
            new(top + 8, MagazineX, MagazineHalf + 4, ChassisHalf + 1.2, 6), new(top - 9, MagazineX, MagazineHalf + 4, ChassisHalf + 1.2, 6),
            new(top - 11.5, MagazineX, MagazineHalf + 1.8, ChassisHalf - 1, 4.5)), Treatment.Painted);
        (double, double)[] field = [(MagazineX - 28, foot + 17), (MagazineX + 28, foot + 17), (MagazineX + 28, top - 4), (MagazineX - 28, top - 4)];
        yield return new("magazine", Join([
            Upright(2, new(foot + 6, MagazineX, MagazineHalf, 12, 4), new(top + 4, MagazineX, MagazineHalf, 12, 4)), Plate(-13.3, 13.3, 1.3, field),
        ]), finish.Magazine);
        yield return new("base plate", Upright(2,
            new(foot, MagazineX + 1, MagazineHalf + 1, 12.5, 4), new(foot + 2.5, MagazineX + 1, MagazineHalf + 3, 14.5, 5), new(foot + 9, MagazineX + 1, MagazineHalf + 3, 14.5, 5)),
            finish.MagazineBase);
        var behind = MagazineX - MagazineHalf - 6;
        yield return new("magazine catch", Bar(
            (behind - 2, [(8, top - 19), (8, top + 3), (-8, top + 3), (-8, top - 19)]), (behind + 1.5, [(8, top - 21), (8, top + 3), (-8, top + 3), (-8, top - 21)])), Treatment.TreatedSteel);
    }

    private static IEnumerable<CarbineSpace> KeptFree(CarbineLayout m)
    {
        var under = -m.Top;
        return
        [
            new("the trigger hand", new(GripX - 105 * m.Lean.Sin - 50, TriggerX + 24, under - 108, under - 1, 45)),
            // Straight down out of its well.
            new("the magazine and its way out", new(MagazineX - 46, MagazineX + 47, under - m.Magazine - 60, under - 13, 16)),
            new("the sight line", new(-m.Stock, m.Muzzle, m.SightAxis + 0.5, m.SightAxis + 8, 4), IsLookedThrough: true),
            new("the ejection port", new(PortBack - 8, PortFront + 6, -9, 18, Round, 100)),
            new("the bolt's handle and its way back", new(HandleX - Pull - 18, HandleX + 6, -40, 16, 26, 68)),
            new("the bore", new(m.Muzzle - 20, m.Muzzle + 50, -2.8, 2.8, 2.8)),
        ];
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var grip = m.Measures.GripHand;
        var (sin, cos) = m.Lean;
        var (top, end, safety) = (m.Top, m.Receiver, SafetyY(m));
        var foot = -top - m.Magazine;
        return
        [
            CarbineWear.Touch("grip hand", At(grip.X + 46 * sin, grip.Y + 46 * cos), At(grip.X - 28 * sin, grip.Y - 28 * cos), 34, 1),
            CarbineWear.Touch("trigger", At(TriggerX - 1, -top - 9), At(TriggerX + 3, -top - 25), 14, 1),
            // The palm takes the knob at every shot.
            CarbineWear.Touch("bolt handle", At(HandleX - 9, -16, 51), At(HandleX - 15, -33, 57), 15, 1),
            CarbineWear.Knock("bolt handle", At(HandleX - 13, -27, 55), At(HandleX - 15, -33, 57), 14, 0.7),
            CarbineWear.Touch("magazine catch", At(MagazineX - MagazineHalf - 8, -top - 12), At(MagazineX - MagazineHalf - 8, -top - 19), 10, 0.9),
            .. CarbineWear.BothSides(CarbineWear.Touch("safety", At(SafetyX - 14, safety, 20), At(SafetyX - 2, safety, 20), 13, 0.7)),
            CarbineWear.Touch("magazine hand", At(MagazineX, foot + 16), At(MagazineX, foot + 16), 40, 0.6),

            CarbineWear.Slide("bolt", At(HandleX - Pull, 5, 14), At(PortFront, 5, 14), 15, 1, Vector3.UnitX),
            CarbineWear.Slide("slot", At(HandleX - Pull, 0, Round), At(HandleX, 0, Round), 5, 0.9, Vector3.UnitX),
            CarbineWear.Slide("port edge", At(PortBack + 6, -5, Round), At(PortFront - 6, -5, Round), 5, 0.8, Vector3.UnitX),
            CarbineWear.Slide("magazine well", At(MagazineX - 34, -top - 11), At(MagazineX + 34, -top - 11), 20, 0.7, Vector3.UnitY),

            CarbineWear.Knock("magazine base", At(MagazineX - 38, foot + 2), At(MagazineX + 38, foot + 2), 26, 1),
            CarbineWear.Knock("magazine well", At(MagazineX - 42, -top - 9), At(MagazineX + 42, -top - 9), 22, 0.6),
            CarbineWear.Knock("rail", At(15, m.RailTop), At(end - 10, m.RailTop), 14, 0.7),
            CarbineWear.Knock("grip foot", At(GripX - 104 * sin, -top - 104 * cos), At(GripX - 104 * sin, -top - 104 * cos), 34, 0.6),
            CarbineWear.Rub("left side", At(24, 0, -24), At(end - 20, 0, -24), 30, 0.9),
            CarbineWear.Rub("chassis", At(40, -top + 8, -18), At(end - 14, -top + 8, -18), 20, 0.6),

            .. CarbineWear.BothSides(CarbineWear.Dirt("safety", At(SafetyX - 14, safety - 4, 17), At(SafetyX, safety - 4, 17), 9, 0.8)),
            CarbineWear.Dirt("rail", At(14, top + 3), At(end - 10, top + 3), 13, 0.8),
            CarbineWear.Dirt("magazine base", At(MagazineX - 36, foot + 8), At(MagazineX + 36, foot + 8), 20, 0.7),
            CarbineWear.Dirt("slot", At(HandleX - Pull, 8, 18), At(HandleX - 8, 8, 18), 8, 0.5),
            CarbineWear.Gas("port", At(PortBack + 4, 6, 18), At(PortFront - 6, 6, 18), 20, 0.45),
        ];
    }
}
