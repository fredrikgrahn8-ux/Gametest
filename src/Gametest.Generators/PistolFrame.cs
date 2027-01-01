using System.Numerics;
using Gametest.Logic;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// The pistol's frame, which is held in one hand and has no stock and no handguard. A flat, closed body of two halves lies over a leaning grip; four large bolts that cannot fall out hold the halves together, and between
/// them a seal is seen. Nothing slides on its outside: the bolt goes inside, and is drawn by a knob with wings on the right. A round guard, closed and wide enough for a glove, goes round a broad trigger; a short barrel stands
/// out in front, held by a nut, so that it can be changed.
/// </summary>
/// <remarks>Its measures are a proposal, and it is a draft: see <see cref="CarbineLibrary"/>.</remarks>
internal static class PistolFrame
{
    // What a hand works does not grow with the receiver: from its rear face, the grip, the trigger and the bolt's knob.
    private const double GripX = 36;
    private const double TriggerX = GripX + 43;
    private const double KnobX = 106;

    // The guard: so much is free under the receiver and ahead of the trigger inside it, and so thick is the bar that it is bent of.
    private const double Under = 40;
    private const double Ahead = 38;
    private const double Bar = 5;
    private const double GuardUnder = Under + Bar / 2;
    private const double GuardFront = TriggerX + 5 + Ahead + Bar / 2;

    // Half the width of the body's two halves, and how far under its top the upper one ends, with the spine over it.
    private const double UpperHalf = 16.5;
    private const double LowerHalf = 15.7;
    private const double Shoulder = 7;

    // From the body's side to the knob's outer end.
    private const double KnobOut = 13;

    /// <summary>The magazine's usual length.</summary>
    internal const int Usual = 108;

    /// <summary>The library's entry.</summary>
    public static WeaponFrame Frame { get; } = new("frame-pistol", "pistol")
    {
        Slots = [CarbineSlot.Sight, CarbineSlot.Muzzle, CarbineSlot.Feed, CarbineSlot.Grip],
        First = new Dictionary<CarbineSlot, string>
        {
            [CarbineSlot.Sight] = "sight-irons", [CarbineSlot.Muzzle] = "muzzle-flush", [CarbineSlot.Feed] = "feed-grip", [CarbineSlot.Grip] = "grip-plain",
        },
        Takes = new HashSet<string>
        {
            "sight-irons", "sight-trestle", "sight-guarded", "sight-tube", "muzzle-rings", "muzzle-square", "muzzle-flush", "muzzle-slim", "feed-grip", "grip-plain", "grip-scales",
        },
        // Barrel, its diameter in tenths, receiver, its height, stock, the grip's rake in tenths, magazine, sight.
        Range = new(new(62, 170, 140, 36, 0, 120, 106, 30), new(70, 190, 150, 40, 0, 150, Usual, 34), new(90, 210, 165, 44, 0, 180, 130, 44)),
        Layout = size => new CarbineLayout(size, Measures(size), null, Places),
        Build = Build,
        Wears = (m, _) => Wears(m),
        KeptFree = KeptFree,
        FeedSitsIn = ["lower half"],
        MostOwnTriangles = 850,
        MostTriangles = 4600,
        Handling = WeaponHandling.OneHanded,
    };

    /// <summary>Where a feed and a grip meet it.</summary>
    private static WeaponPlaces Places(CarbineLayout m) => new()
    {
        GripX = GripX,
        TriggerX = TriggerX,
        Guard = (GuardUnder, GuardRear(m).X, GuardFront),
        // What feeds it comes up through the grip.
        FeedX = GripX,
        Well = (34, 0),
        Length = m.Magazine / Usual,
        UnderHalf = LowerHalf,
        SideHalf = UpperHalf,
        // It has no magazine of its own: what is in the grip is a part.
        Box = new(_ => [], _ => []),
        BoxRemoval = _ => new(default, []),
        Grip = new(Grip, GripWears),
    };

    // The guard ends behind in the grip's front, before it comes to the magazine that is in there.
    private static (double X, double Y) GuardRear(CarbineLayout m) => (GripX - 27 * m.Lean.Sin + 20 * m.Lean.Cos, -m.Top - 27 * m.Lean.Cos - 20 * m.Lean.Sin);

    /// <summary>Where it is held and aimed, and about what it weighs.</summary>
    private static CarbineMeasures Measures(WeaponSize s)
    {
        static int Whole(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
        var (sin, cos) = Math.SinCos(s.GripAngleTenthDeg / 10.0 * Math.PI / 180);
        var radius = s.BarrelDiameterTenthMm / 20.0;
        // Steel in grams for a cubic centimetre: the barrel with its bore as far back as the grip, a quarter of the receiver; and 450 for all the rest.
        var weight = 7.85 / 1000 * (Math.PI * (radius * radius - 16) * (s.BarrelMm + s.ReceiverMm - GripX) + 2 * UpperHalf * s.ReceiverHeightMm * s.ReceiverMm / 4) + 450;
        var hand = new Point2(Whole(GripX - 60 * sin), Whole(-s.ReceiverHeightMm / 2.0 - 60 * cos));
        // It has no butt, and the other hand, if there is one, is where the first is: the layout says so.
        return new(s.ReceiverMm + s.BarrelMm, Whole(weight), new(0, 0), hand, hand, new(Whole(s.ReceiverMm / 2.0), Whole(s.ReceiverHeightMm / 2.0 + s.SightHeightMm)));
    }

    // How high the knob is over the bore.
    private const double KnobY = 2;

    private static IEnumerable<TargetPart> Build(CarbineLayout m, CarbineParts parts, CarbineFinish finish)
    {
        var (top, seam, end) = (m.Top, m.Seam, m.Receiver);
        // One flat line from behind to in front, drawn down behind.
        yield return CarbineTarget.Spine(m, parts, new(4, top - 15, top - 7), new(13, top - 15, top), new(end - 5, top - 15, top), new(end - 1.4, top - 15, top - 3));

        // The body's end behind is bowed: over the web of the thumb it is furthest back at the bore's height.
        Section Upper(double x, double less, double high) => new(x, seam + 0.8, high, half: UpperHalf - less, radiusTop: 4.5, radiusBottom: 0);
        yield return new("upper half", Along(2, 0,
            Upper(0, 3, top - Shoulder - 8), Upper(7, 0, top - Shoulder), Upper(end - 4, 0, top - Shoulder), Upper(end, 3, top - Shoulder - 2.4)), Treatment.Painted);
        Section Core(double x) => new(x, seam - 2.5, seam + 2.5, half: 14.2, radiusTop: 0, radiusBottom: 0);
        yield return new("seal", Along(0, 0, Core(2.6), Core(end - 1.4)), Treatment.Rubber);

        // Under it the lower half is flat all the way, and square in front, as a pistol's is.
        Section Lower(double x, double raised, double less) => new(x, -top + raised, seam - 0.8, HalfBottom: LowerHalf - 1 - less, HalfTop: LowerHalf - less, RadiusTop: 0, RadiusBottom: 3);
        yield return new("lower half", Along(0, 2,
            Lower(1.5, 4.5, 3), Lower(8, 0.5, 0), Lower(16, 0, 0), Lower(end - 4, 0, 0), Lower(end - 0.4, 4, 2.6)), Treatment.Painted);

        // Four that go right through, two at each end, on both sides of the seam.
        Mesh Through(double x, double y) => Bolt((x, y), 4, -UpperHalf - 1.4, UpperHalf + 1.4);
        yield return new("body bolts", Join(
        [
            Through(11, seam + 7), Through(13.5, seam - 5.6), Through(end - 11, seam + 7), Through(end - 15, seam - 5.6),
        ]), Treatment.PlatedSteel);

        yield return new("bolt", DrawnBolt(m), Treatment.TurnedSteel);
        // Plain irons need none, and then the top is flat and bare.
        if (parts[CarbineSlot.Sight].LowLine is null)
        {
            yield return CarbineTarget.Rail(m, parts);
        }

        yield return new("barrel", Round(Axis.X, default, 16, (end - 6, m.BarrelRadius), (m.Muzzle - parts[CarbineSlot.Muzzle].BarrelBehindMuzzle, m.BarrelRadius)), Treatment.BluedSteel);
        // Eight flats, for a wrench.
        var nut = m.BarrelRadius + 4.6;
        yield return new("barrel nut", Round(Axis.X, default, 8, (end - 3, nut - 1.4), (end + 1, nut), (end + 7.4, nut), (end + 9, nut - 1.8)), Treatment.PhosphatedSteel);

        yield return new("trigger", Sweep.Along(
            [At(TriggerX - 1, -top + 4), At(TriggerX - 2.4, -top - 7), At(TriggerX - 1.6, -top - 15), At(TriggerX + 1, -top - 22), At(TriggerX + 5, -top - 28)],
            Rectangle(12, 6), Crease, Vector3.UnitX), Treatment.HardenedSteel);
        var ((from, high), under) = (GuardRear(m), -top - GuardUnder);
        yield return new("trigger guard", Sweep.Along(
            [
                // Drawn up at the rear, where the middle finger is, and round in front.
                At(from, high), At(from + 10, under + 7.5), At(from + 20, under + 2.2), At(from + 29, under), At(GuardFront - 16, under), At(GuardFront - 8, under + 2.1),
                At(GuardFront - 2.1, under + 8), At(GuardFront, under + 16), At(GuardFront, -top + 4),
            ],
            Rectangle(15, Bar), Crease), finish.Bands);

        // A loop for a cord at the grip's heel.
        (double Down, double Ahead)[] heel = [(75, -21), (77, -32), (80.5, -34), (86.5, -34), (89.5, -31), (89.5, -21)];
        yield return new("cord loop", Sweep.Along([.. heel.Select(p => m.OnGrip(p.Down, p.Ahead)).Select(p => At(p.X, p.Y))], Rectangle(4, 4), CoarseCrease), Treatment.BluedSteel);
    }

    /// <summary>The bolt inside, and through the right side its shaft with the knob, whose two wings a glove takes hold of.</summary>
    private static Mesh DrawnBolt(CarbineLayout m)
    {
        const double outer = UpperHalf + KnobOut;
        return Join(
        [
            Round(Axis.X, default, 8, (30, 7), (m.Receiver - 10, 7)),
            Round(Axis.Z, (KnobX, KnobY, 0), 12, (4, 8.4), (UpperHalf + 5, 8.4), (UpperHalf + 6.4, 7)),
            Plate(UpperHalf + 4, outer, 1.4, (KnobX - 15, KnobY - 3), (KnobX + 13, KnobY - 3.6), (KnobX + 15, KnobY + 3), (KnobX - 13, KnobY + 3.6)),
        ]);
    }

    /// <summary>The grip: round the palm it is the carbine's own.</summary>
    private static IEnumerable<TargetPart> Grip(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        // Down the axis from the receiver's underside: the length fore and aft, and the width.
        (double Down, double Length, double Width)[] rings =
            [(17, 47, 30), (36, 46.3, 31.6), (54, 47.8, 33.2), (72, 49.4, 34), (91, 49.1, 33.1), (96, 47.5, 31.5), (101.5, 38, 22)];
        const double inside = 9;
        var form = Loft.Between(
            [new Frame(At(GripX + inside * sin / cos, inside - m.Top), Vector3.UnitZ, Vector3.UnitX, CarbineTarget.Oval(29, 50)), .. rings.Select(g => new Frame(
                At(GripX - g.Down * sin, -m.Top - g.Down * cos), Vector3.UnitZ, new Vector3((float)cos, (float)-sin, 0), CarbineTarget.Oval(g.Width, g.Length)))],
            60f);
        yield return new("grip", form, Treatment.MouldedForTheHand) { Finished = FinishedAs.Grip, Along = new((float)-sin, (float)-cos, 0) };
    }

    private static IEnumerable<CarbineSpace> KeptFree(CarbineLayout m, CarbineParts parts)
    {
        var (under, line) = (-m.Top, parts[CarbineSlot.Sight].SightAxis(m));
        return
        [
            new("the trigger hand", new(GripX - 105 * m.Lean.Sin - 50, TriggerX + 30, under - 105, under - 1, 45)) { Holds = ["trigger", "trigger guard", "cord loop"], For = CarbineSlot.Grip },
            new("the finger in the guard", new(TriggerX + 9, TriggerX + 4.5 + Ahead, under - 26, under - 1, 9)),
            new("the sight line", new(0, m.Muzzle, line + 0.5, line + 8, 4), IsLookedThrough: true),
            // Beside the body, and no higher: over it a sight's mount may reach out to the sides.
            new("the bolt's knob and the hand at it", new(KnobX - 20, KnobX + 20, -18, m.Top - 0.5, UpperHalf + 1.6, 60)) { Holds = ["bolt"] },
            new("the bore", new(m.Muzzle - 20, m.Muzzle + 50, -2.8, 2.8, 2.8)),
        ];
    }

    private static IEnumerable<WearPlace> GripWears(CarbineLayout m)
    {
        var grip = m.Measures.GripHand;
        var (sin, cos) = m.Lean;
        return [CarbineWear.Touch("grip hand", At(grip.X + 46 * sin, grip.Y + 46 * cos), At(grip.X - 28 * sin, grip.Y - 28 * cos), 34, 1)];
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (top, seam, end) = (m.Top, m.Seam, m.Receiver);
        return
        [
            CarbineWear.Touch("trigger", At(TriggerX - 1, -top - 9), At(TriggerX + 3, -top - 25), 14, 1),
            CarbineWear.Touch("bolt knob", At(KnobX - 10, KnobY, UpperHalf + KnobOut - 2), At(KnobX + 10, KnobY, UpperHalf + KnobOut - 2), 12, 1),
            // Drawn out of the sheath and put back it goes by its front, and most by the edges there.
            .. CarbineWear.BothSides(CarbineWear.Knock("front edge", At(end - 4, top - Shoulder - 3, UpperHalf - 2), At(end - 2, -top + 6, LowerHalf - 2), 14, 0.8)),
            CarbineWear.Knock("front edge", At(end - 16, -top + 3), At(end - 2, -top + 6), 15, 0.7),
            CarbineWear.Knock("guard", At(TriggerX + 10, -top - GuardUnder), At(GuardFront - 6, -top - GuardUnder + 5), 14, 0.7),
            .. CarbineWear.BothSides(CarbineWear.Rub("body side", At(40, seam, UpperHalf), At(end - 14, seam, UpperHalf), 20, 0.7)),
            CarbineWear.Knock("barrel nut", At(end + 2, 11), At(end + 7, 11), 16, 0.6),
            .. CarbineWear.BothSides(CarbineWear.Dirt("seam", At(8, seam, UpperHalf - 1), At(end - 8, seam, UpperHalf - 1), 8, 0.8)),
            CarbineWear.Dirt("bolt knob", At(KnobX - 6, KnobY, UpperHalf + 2), At(KnobX + 6, KnobY, UpperHalf + 2), 12, 0.7),
            CarbineWear.Dirt("cord loop", At(m.OnGrip(81, -31).X, m.OnGrip(81, -31).Y), At(m.OnGrip(87, -31).X, m.OnGrip(87, -31).Y), 10, 0.7),
        ];
    }
}
