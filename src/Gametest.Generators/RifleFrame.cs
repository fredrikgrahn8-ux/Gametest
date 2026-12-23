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
    private const double GripX = 40;
    private const double TriggerX = 82;
    private const double HandleX = 124;
    private const double PortBack = 140;
    private const double PortFront = 218;
    private const double MagazineX = 179;

    // How far the bolt is pulled back, where it ends behind its handle, and half the magazine's length.
    private const double Pull = 84;
    private const double BoltBack = HandleX - 12;
    private const double MagazineHalf = 39.5;
    private const double Cut = 14;

    // The magazine's usual length.
    private const int Usual = 85;

    // The guard round the trigger goes up again so far ahead, a little behind the well.
    private const double GuardFront = MagazineX - MagazineHalf - 9.5;

    private static double GuardRear(CarbineLayout m) => GripX - 36 * m.Lean.Sin + 12;

    // The receiver's radius, and the bolt's in it.
    private const double Round = 21.5;
    private const double Bolt = 14.6;
    private const double Rod = 13.2;
    private const double Recess = 2.2;
    private const double ChassisHalf = 16.5;

    // The guard under the trigger, with how much room there is ahead of that; and the safety's lever: so far under the receiver, and where it turns.
    private const double Guard = 42;
    private const double Finger = 38;
    private const double SafetyX = 64;
    private const double SafetyReach = 17;

    private const int Sides = 24;

    /// <summary>The library's entry.</summary>
    public static WeaponFrame Frame { get; } = new("frame-rifle", "precision rifle")
    {
        // Barrel, its diameter in tenths, receiver, its height, stock, the grip's rake in tenths, magazine, sight.
        Range = new(new(540, 210, 250, 54, 270, 80, 70, 38), new(620, 240, 270, 60, 300, 120, Usual, 45), new(700, 270, 300, 66, 330, 180, 110, 55)),
        Layout = size => new CarbineLayout(size, Measures(size), new WeaponReach(Hold: 0.24, Guard: 0.5, Narrows: 2.5), Places),
        Build = Build,
        Wears = Wears,
        KeptFree = KeptFree,
        FeedSitsIn = ["magazine well", "chassis"],
        MostOwnTriangles = 1950,
        MostTriangles = 7000,
        // The grip stands more upright, and the finger waits between the chassis and the bolt's knob. The long stock is met by leaning in to it with the butt well in, and aiming with the head down.
        Handling = WeaponHandling.Usual with
        {
            GripLower = 0.002f, ForefingerIn = (0.08f, 0.35f), LeansMore = 7, ButtIn = 0.012f, MuzzleRaised = 8, HeadFurther = (8, 4),
            Arms =
            [
                new("at rest", new(new(-158, 80, -284), new(-310, -84, -71), new(-305, 110, -236)), new(new(-246, -79, -213), new(-302, -90, 76), new(-465, -32, -108))),
                new("ready", new(new(-258, -38, -214), new(-326, -115, 44), new(-482, 56, -56)), new(new(-258, -38, -214), new(-304, -72, 72), new(-482, 56, -56))),
                new("aiming", new(new(-241, -121, -186), new(-324, -108, 74), new(-474, 74, -16)), new(new(-241, -121, -186), new(-304, -68, 108), new(-474, 73, -16))),
            ],
        },
        LeverArc = m => ("chassis", At(SafetyX, SafetyY(m)), M(SafetyReach + 1)),
    };

    /// <summary>Where a feed and a grip meet it.</summary>
    private static WeaponPlaces Places(CarbineLayout m) => new()
    {
        GripX = GripX,
        TriggerX = TriggerX,
        Guard = (Guard, GuardRear(m), GuardFront),
        FeedX = MagazineX,
        Well = (2 * MagazineHalf, 11.5),
        Length = m.Magazine / Usual,
        UnderHalf = ChassisHalf,
        SideHalf = Round,
        BoltPull = Pull,
        Box = new(Magazine, MagazineWears),
        // Down until its upper end is out of the well.
        BoxRemoval = m => new(At(MagazineX, -m.Top - m.Magazine + 16) * 1000, [new(0, -30, 0)]),
        Grip = new(Grip, GripWears),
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
        var feed = parts.Feeding;
        // On the receiver it is only a low bridge under the rail, whose feet rest on the round side over the port.
        const double feet = 15.8;
        yield return CarbineTarget.Spine(m, parts, new(-8, top - 25, top), new(1.5, feet, top), new(end - 1.5, feet, top), new(end, m.BarrelClear, top));

        // The slot for the handle, a port in line with it that is higher to both sides, and the bolt that is seen in both. On the left two shallow
        // fields lie as they do; in the rear one is the lever that lets the bolt out.
        (double, double)[] rings = [(0, Round), (HandleX - Pull - 5, Round), (HandleX + 5, Round), (PortBack, Round), (PortFront, Round), (end, Round)];
        Pocket[] fields = [new(1, 2, 11, 13, Recess), new(3, 4, 11, 13, Recess)];
        yield return new("receiver", Drum(Sides, rings, feed.HasPort ? [new(1, 2, 0, 2, 8.5), new(3, 4, -1, 3, 8.5), .. fields] : fields), Treatment.TreatedSteel);
        foreach (var part in feed.HasPort ? Mechanism() : [])
        {
            yield return part;
        }

        // The chassis is level all the way under the receiver, and rises a little to the stock. Its upper side is just under the bolt.
        Section Under(double x, double raised, double radius) => new(
            x, -top + raised, -Bolt - 0.3, HalfBottom: ChassisHalf - 2, HalfTop: ChassisHalf, RadiusTop: 0, radius);
        // Never so much that the round receiver comes out under it, which it would where it is low.
        var rise = Math.Min(0.13 * m.Height, top - Round - 0.6);
        yield return new("chassis", Along(0, 3,
            Under(1, rise, 5), Under(12, 0.8 * rise, 5), Under(24, 0.2 * rise, 6), Under(34, 0, 6), Under(end - 1, 0, 6)), Treatment.Painted);
        yield return new("chassis bolts", Join(
            [CarbineShapes.Bolt((20, -top + rise + 6), 3.4, -ChassisHalf - 1, ChassisHalf + 1), CarbineShapes.Bolt((end - 20, -top + 11), 3.4, -ChassisHalf - 1, ChassisHalf + 1)]), Treatment.PlatedSteel);
        var safety = SafetyY(m);
        Mesh Lever(int side) => Bar(
            (SafetyX - SafetyReach, [(side * 13, safety - 2.2), (side * 13, safety + 2.2), (side * 20, safety + 2.2), (side * 20, safety - 2.2)]),
            (SafetyX + 3, [(side * 13, safety - 4), (side * 13, safety + 4), (side * 18.6, safety + 4), (side * 18.6, safety - 4)]));
        yield return new("safety", Join([
            // One on each side, and not one right through: between them the bolt goes back.
            CarbineShapes.Round(Axis.Z, (SafetyX, safety, 0), 10, (-19.2, 5.2), (-13, 5.2)), CarbineShapes.Round(Axis.Z, (SafetyX, safety, 0), 10, (13, 5.2), (19.2, 5.2)), Lever(-1), Lever(1),
        ]), Treatment.TreatedSteel);

        yield return CarbineTarget.Rail(m, parts);
        foreach (var band in CarbineTarget.Bands(m, finish.Bands, (4.5, 6.5)))
        {
            yield return band;
        }

        yield return new("barrel", CarbineShapes.Round(Axis.X, default, 18,
            (end - 6, m.BarrelRadius + 2.2), (end + 40, m.BarrelRadius + 3), (end + 48, m.BarrelRadius), (m.NarrowsFrom, m.BarrelRadius),
            (m.NarrowsTo, m.MuzzleRadius), (m.Muzzle - parts[CarbineSlot.Muzzle].BarrelBehindMuzzle, m.MuzzleRadius)), Treatment.BluedSteel);

        yield return new("trigger", Sweep.Along(
            [At(TriggerX - 1, -top + 4), At(TriggerX - 2, -top - 7), At(TriggerX - 1, -top - 15), At(TriggerX + 2, -top - 22), At(TriggerX + 6.5, -top - 28)],
            Rectangle(10, 6), Crease, Vector3.UnitX), Treatment.HardenedSteel);
        var (from, to, under) = (GuardRear(m), GuardFront, -top - Guard);
        yield return new("trigger guard", Sweep.Along(
            [
                // Drawn up at the rear, where the middle finger is.
                At(from, under + 11), At(from + 12, under + 8), At(from + 27, under + 3), At(from + 38, under), At(to - 14, under), At(to - 7, under + 2.5),
                At(to - 2.5, under + 8), At(to - 0.5, under + 14), At(to, -top + 4),
            ],
            Rectangle(15, 4.5), Crease), finish.Bands);
        if (feed.Well == FeedWell.Frames)
        {
            // A well round the magazine's upper end, and behind it the catch, a paddle.
            yield return new("magazine well", Upright(2,
                new(-top + 8, MagazineX, MagazineHalf + 4, ChassisHalf + 1.2, 6), new(-top - 9, MagazineX, MagazineHalf + 4, ChassisHalf + 1.2, 6),
                new(-top - 11.5, MagazineX, MagazineHalf + 1.8, ChassisHalf - 1, 4.5)), Treatment.Painted);
            var behind = MagazineX - MagazineHalf - 6;
            yield return new("magazine catch", Bar(
                (behind - 2, [(8, -top - 19), (8, -top + 3), (-8, -top + 3), (-8, -top - 19)]), (behind + 1.5, [(8, -top - 21), (8, -top + 3), (-8, -top + 3), (-8, -top - 21)])), Treatment.TreatedSteel);
        }
        else if (feed.Well == FeedWell.Covered)
        {
            yield return CarbineTarget.WellCover(m);
        }
    }

    /// <summary>The bolt with its claw and its handle, the rod that it slides on, and the lever on the left that lets it out.</summary>
    private static IEnumerable<TargetPart> Mechanism()
    {
        // It ends just behind its handle, and slides back over a fixed rod that is seen in the slot; and it has a claw that pulls the cases out.
        (double, double)[] claw = [.. new[] { (22.0, 13.5), (22.0, 15.6), (44.0, 15.6), (44.0, 13.5) }.Select(p => (p.Item2 * Math.Cos(p.Item1 * Math.PI / 180), p.Item2 * Math.Sin(p.Item1 * Math.PI / 180)))];
        yield return new("bolt", CarbineShapes.Round(Axis.X, default, 20, (BoltBack, Bolt - 1.6), (BoltBack + 1.6, Bolt), (PortFront + 3, Bolt)), Treatment.PolishedSteel);
        yield return new("bolt claw", Bar((PortBack + 22, claw), (PortFront + 2, claw)), Treatment.HardenedSteel);
        yield return new("bolt rod", CarbineShapes.Round(Axis.X, default, 16, (HandleX - Pull - 8, Rod), (BoltBack + 4, Rod)), Treatment.BlackAnodisedMetal);
        yield return new("bolt handle", Handle(), Treatment.BluedSteel);
        (double, double)[] Field(double half, double proud) => [(-16, -half), (-16, half), (-proud, half), (-proud, -half)];
        yield return new("bolt stop", Join([
            Bar((HandleX - Pull + 12, Field(3.6, Round - 0.4)), (HandleX - 8, Field(2.8, Round - 0.4))), Bar((HandleX - Pull + 15, Field(3.2, Round + 1.6)), (HandleX - Pull + 27, Field(3, Round + 0.8))),
        ]), Treatment.TreatedSteel);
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
    private static IEnumerable<TargetPart> Grip(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        // Down the axis from the receiver's underside: the length fore and aft, and the width.
        (double Down, double Length, double Width)[] rings =
            [(16, 45, 28), (34, 42.5, 29.5), (54, 44.5, 32), (74, 47, 32.5), (88, 49, 32.5), (95, 53, 35), (99, 55, 37), (103.5, 55, 37), (106, 51, 33)];
        const double inside = 9;
        var form = Loft.Between(
            [new Frame(At(GripX + inside * sin / cos, inside - m.Top), Vector3.UnitZ, Vector3.UnitX, CarbineTarget.Oval(27, 46)), .. rings.Select(g => new Frame(
                At(GripX - g.Down * sin, -m.Top - g.Down * cos), Vector3.UnitZ, new Vector3((float)cos, (float)-sin, 0), CarbineTarget.Oval(g.Width, g.Length)))],
            60f);
        yield return new("grip", form, Treatment.MouldedForTheHand) { Finished = FinishedAs.Grip, Along = new((float)-sin, (float)-cos, 0) };
    }

    /// <summary>The magazine is a straight box: a stiffening field on each side, and a sole that is bent up over the cut corner in front.</summary>
    private static IEnumerable<TargetPart> Magazine(CarbineLayout m)
    {
        var (top, foot) = (-m.Top, -m.Top - m.Magazine);
        // Seen from the side its lower corner in front is cut, so that it finds the well; the sole goes up over the cut.
        var (rear, front) = (MagazineX - MagazineHalf, MagazineX + MagazineHalf);
        (double, double)[] Side(double less, double under, double over) =>
            [(rear + less, foot + under), (front - Cut - 0.4 * less, foot + under), (front - less, foot + under + Cut - 0.6 * less), (front - less, over), (rear + less, over)];
        yield return new("magazine", Join([Plate(-12.2, 12.2, 3, Side(0, 5, top + 4)), Plate(-13.4, 13.4, 1.3, Side(10.5, 15, top - 17))]), Treatment.MouldedInHalves) { Finished = FinishedAs.Magazine };
        yield return new("base plate", Sweep.Along(
            [At(rear - 2.5, foot + 3.5), At(front - Cut + 1, foot + 3.5), At(front + 2.2, foot + 3.5 + Cut + 1.2)], Profiles.RoundedRectangle(M(29), M(7), M(2), 1), Crease),
            Treatment.Moulded) { Finished = FinishedAs.MagazineBase };
    }

    private static IEnumerable<CarbineSpace> KeptFree(CarbineLayout m, CarbineParts parts)
    {
        var under = -m.Top;
        var feed = parts.Feeding;
        return
        [
            new("the trigger hand", new(GripX - 105 * m.Lean.Sin - 50, TriggerX + 42, under - 108, under - 1, 45))
            {
                Holds = ["trigger", "trigger guard"], For = CarbineSlot.Grip,
            },
            // As much ahead of the trigger as on the carbine, for a glove is thick.
            new("the finger in the guard", new(TriggerX + 9, TriggerX + 4.5 + Finger, under - 26, under - 1, 9)),
            new("the sight line", new(-m.Stock, m.Muzzle, m.SightAxis + 0.5, m.SightAxis + 8, 4), IsLookedThrough: true),
            .. feed is { HasPort: true, Cases: CaseWay.Right } ? [new("the ejection port", new(PortBack + 1, PortFront + 6, -9, 18, Round + 0.5, 100))] : Array.Empty<CarbineSpace>(),
            .. feed.HasPort ? [new("the bolt's handle and its way back", new(HandleX - Pull - 18, HandleX + 14, -48, 16, 26, 74)) { Holds = ["bolt handle"] }] : Array.Empty<CarbineSpace>(),
            new("the bore", new(m.Muzzle - 20, m.Muzzle + 50, -2.8, 2.8, 2.8)),
        ];
    }

    private static IEnumerable<WearPlace> GripWears(CarbineLayout m)
    {
        var grip = m.Measures.GripHand;
        var (sin, cos) = m.Lean;
        return
        [
            CarbineWear.Touch("grip hand", At(grip.X + 46 * sin, grip.Y + 46 * cos), At(grip.X - 28 * sin, grip.Y - 28 * cos), 34, 1),
            CarbineWear.Knock("grip foot", At(GripX - 104 * sin, -m.Top - 104 * cos), At(GripX - 104 * sin, -m.Top - 104 * cos), 34, 0.6),
        ];
    }

    private static IEnumerable<WearPlace> MagazineWears(CarbineLayout m)
    {
        var foot = -m.Top - m.Magazine;
        return
        [
            CarbineWear.Touch("magazine hand", At(MagazineX, foot + 16), At(MagazineX, foot + 16), 40, 0.6),
            CarbineWear.Knock("magazine base", At(MagazineX - 38, foot + 2), At(MagazineX + 38, foot + 2), 26, 1),
            CarbineWear.Dirt("magazine base", At(MagazineX - 36, foot + 8), At(MagazineX + 36, foot + 8), 20, 0.7),
        ];
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m, CarbineParts parts)
    {
        var (top, end, safety) = (m.Top, m.Receiver, SafetyY(m));
        var feed = parts.Feeding;
        return
        [
            CarbineWear.Touch("trigger", At(TriggerX - 1, -top - 9), At(TriggerX + 3, -top - 25), 14, 1),
            .. CarbineWear.BothSides(CarbineWear.Touch("safety", At(SafetyX - 14, safety, 20), At(SafetyX - 2, safety, 20), 13, 0.7)),
            .. feed.HasPort ? BoltWears() : [],
            .. feed.Well == FeedWell.Frames ? WellWears(top) : [],

            CarbineWear.Knock("rail", At(15, m.RailTop), At(end - 10, m.RailTop), 14, 0.7),
            CarbineWear.Rub("left side", At(24, 0, -24), At(end - 20, 0, -24), 30, 0.9),
            CarbineWear.Rub("chassis", At(40, -top + 8, -18), At(end - 14, -top + 8, -18), 20, 0.6),

            .. CarbineWear.BothSides(CarbineWear.Dirt("safety", At(SafetyX - 14, safety - 4, 17), At(SafetyX, safety - 4, 17), 9, 0.8)),
            CarbineWear.Dirt("rail", At(14, top + 3), At(end - 10, top + 3), 13, 0.8),
        ];
    }

    /// <summary>What is worked and shot through: the bolt, its handle and its slot, and the port.</summary>
    private static WearPlace[] BoltWears() =>
    [
        // The palm takes the knob at every shot.
        CarbineWear.Touch("bolt handle", At(HandleX - 9, -16, 51), At(HandleX - 15, -33, 57), 15, 1),
        CarbineWear.Knock("bolt handle", At(HandleX - 9, -16, 51), At(HandleX - 15, -33, 57), 17, 1),
        CarbineWear.Touch("bolt stop", At(HandleX - Pull + 18, 0, -22), At(HandleX - Pull + 25, 0, -22), 11, 0.8),

        // Close round the bolt, so that it does not reach the receiver's outside, on which nothing slides.
        CarbineWear.Slide("bolt", At(BoltBack + 4, 3.5, 10), At(PortFront - 2, 3.5, 10), 11, 1, Vector3.UnitX),
        CarbineWear.Slide("bolt rod", At(HandleX - Pull, 3.5, 9), At(BoltBack, 3.5, 9), 11, 0.6, Vector3.UnitX),
        CarbineWear.Slide("slot", At(HandleX - Pull, 0, Round), At(HandleX, 0, Round), 5, 0.9, Vector3.UnitX),
        // Hand and glove go over the knob the same way every time, and wear the blueing off it.
        CarbineWear.Slide("bolt handle", At(HandleX - 9, -15, 51), At(HandleX - 15, -33, 57), 18, 1, Vector3.UnitX),
        CarbineWear.Slide("port edge", At(PortBack + 6, -5, Round), At(PortFront - 6, -5, Round), 5, 0.8, Vector3.UnitX),

        CarbineWear.Dirt("slot", At(HandleX - Pull, 8, 18), At(HandleX - 8, 8, 18), 8, 0.5),
        CarbineWear.Gas("port", At(PortBack + 4, 6, 18), At(PortFront - 6, 6, 18), 20, 0.45),
    ];

    private static WearPlace[] WellWears(double top) =>
    [
        CarbineWear.Touch("magazine catch", At(MagazineX - MagazineHalf - 8, -top - 12), At(MagazineX - MagazineHalf - 8, -top - 19), 10, 0.9),
        CarbineWear.Slide("magazine well", At(MagazineX - 34, -top - 11), At(MagazineX + 34, -top - 11), 20, 0.7, Vector3.UnitY),
        CarbineWear.Knock("magazine well", At(MagazineX - 42, -top - 9), At(MagazineX + 42, -top - 9), 22, 0.6),
    ];
}
