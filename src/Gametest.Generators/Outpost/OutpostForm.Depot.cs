using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    private static readonly float[] DepotWindows = [3.5f, 9.5f, 15.5f];
    private static readonly (OutpostSide Side, float At)[] DepotSpouts = [(OutpostSide.South, 2.0f), (OutpostSide.South, 8.4f), (OutpostSide.West, 1.2f), (OutpostSide.West, 7.0f), (OutpostSide.West, 12.6f), (OutpostSide.North, 2.4f)];
    private static readonly float[] CasksAt = [3.05f, 3.75f];
    private const int LockerColumns = 10;
    private const float LockerWide = 0.92f;
    private const float LockerHigh = 2.06f;
    private const float LockerFoot = 0.1f;
    private const float DepotTop = 3.34f;

    /// <summary>The one that stands open, for whoever is about to go.</summary>
    private const int OpenLocker = 5;

    // The wing over the lockers: from how high at the front to how high at its eaves, how far out that is, and how deep it is folded.
    private const float WingFrom = 5.6f;
    private const float WingTo = 3.34f;
    private const float WingOut = 4.25f;

    /// <summary>
    /// The depot: walls that the machine laid, and on them what was worth more than it weighed. In the south two round tanks for what one breathes; in the middle half of a great tank, that is the roof over the store; in the north two holds as the
    /// crane set them down, one on the other, and on them the crane. Over the lockers a ship's wing has been drawn out, on the struts of a lander.
    /// </summary>
    private void Depot() => Piece("depot", s =>
    {
        var plot = OutpostPlan.Plot("depot");
        var house = new OutpostHouse(s, plot, DepotTop, 0.45f, 0.5f);
        var w = house.Wide;
        var lockers = (OutpostPlan.Stands.First(p => p.Name == "locker").ZCm - plot.On.SouthCm) / 100f;
        var door = OutpostPlan.Doors.First(o => o.Of == "depot");
        var doorAt = (door.ZCm - plot.On.SouthCm) / 100f;
        house.Hole(OutpostSide.East, lockers, LockerFoot, LockerColumns * LockerWide, 2.95f);
        house.Hole(OutpostSide.East, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        foreach (var at in DepotWindows)
        {
            house.Hole(OutpostSide.West, at, 2.0f, 1.1f, 0.55f);
        }

        house.Printed(0.12f);
        foreach (var at in DepotWindows)
        {
            OutpostKit.In(s, house.On(OutpostSide.West, at), () => OutpostKit.Pane(s, 2.0f, 1.1f, 0.55f, -0.3f, 0));
        }

        Deck(s, house, DepotTop, 0.55f, DepotSpouts);
        BreathTanks(s);
        GreatTank(s);
        var top = Holds(s);
        Arm(s, top);
        OutpostKit.In(s, house.On(OutpostSide.East, house.Deep / 2), () => DepotFront(s, house));
        OutpostKit.In(s, house.On(OutpostSide.East, lockers), () => Lockers(s));
        OutpostKit.In(s, house.On(OutpostSide.East, doorAt), () => SlidingDoor(s, door.WideCm / 100f, door.HighCm / 100f));
        OutpostKit.In(s, house.On(OutpostSide.West, 0), () => DepotBack(s));
        OutpostKit.In(s, house.On(OutpostSide.South, 0), () => DepotSouth(s));
        OutpostKit.In(s, house.On(OutpostSide.North, house.Wide / 2), () => DepotNorth(s));
        // What waits to be taken in, or out.
        StandOut(s, "crate", V(10.72f, 0f, 14.6f), 92);
        StandOut(s, "crate", V(10.7f, 0.3f, 14.62f), 84);
        StandOut(s, "heavy", V(10.68f, 0f, 18.62f), 90);
        StandOut(s, "heavy", V(10.66f, 0.18f, 18.6f), 93);
        StandOut(s, "crate", V(10.68f, 0.36f, 18.5f), 101);
        foreach (var z in CasksAt)
        {
            Cask(s, V(10.78f, s.GroundAt(house.Corner.X + 10.78f, house.Corner.Z + z) + SlabOver - house.Floor, z));
        }

        foreach (var (number, z) in new (byte, float)[] { (4, lockers - 2.3f), (5, lockers + 2.3f) })
        {
            OutpostFace face = default;
            OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 0, 2.15f) * house.On(OutpostSide.East, z), () =>
            {
                foreach (var side in new[] { -0.4f, 0.4f })
                {
                    s.Rod(V(side, WingAt(2.15f) - 0.05f, 0), V(side, 3.75f, 0), 0.012f, OutpostStuff.Steel, 6, true);
                }

                face = OutpostKit.Bar(s, V(0, 3.75f, 0), number, 1.3f);
            });
            Light(number, OutpostLampSort.Hanging, face, -Vector3.UnitY, 11, 1.1f, number == 4);
        }
    });

    /// <summary>How high the wing's lower folds are, so far out from the front.</summary>
    private static float WingAt(float far) => float.Lerp(WingFrom, WingTo, far / WingOut);

    /// <summary>What lies on a printed house's walls: a slab with an edge that stands out over them and one that stands up round it, and the spouts that its water leaves by.</summary>
    private static void Deck(OutpostShell s, OutpostHouse house, float top, float round, (OutpostSide Side, float At)[] spouts)
    {
        // Its own z is up, and its y goes south.
        OutpostKit.In(s, new Matrix4x4(1, 0, 0, 0, 0, 0, -1, 0, 0, 1, 0, 0, 0, top - 0.02f, 0, 1) * s.Frame, () =>
        {
            s.Rounded(V(-0.07f, -house.Deep - 0.07f, -0.06f), V(house.Wide + 0.07f, 0.07f, 0.12f), round + 0.07f, OutpostStuff.Composite, 0.02f, 0.3f, true);
            if (s.Level < 2)
            {
                s.Frames(V(-0.05f, -house.Deep - 0.05f, 0.1f), V(house.Wide + 0.05f, 0.05f, 0.24f), round + 0.05f, 0.05f, OutpostStuff.Hull, 0.62f);
            }
        });
        foreach (var (side, at) in spouts)
        {
            OutpostKit.In(s, house.On(side, at), () => OutpostKit.Spout(s, V(0, top - 0.17f, 0)));
        }
    }

    /// <summary>Two round tanks, each on its ring of struts: what is under pressure is round. The larger is of steel, and the smaller is wound of black thread.</summary>
    private static void BreathTanks(OutpostShell s)
    {
        foreach (var (at, radius, stuff, coat) in new[] { (V(7.3f, DepotTop + 2.55f, 2.35f), 2.0f, OutpostStuff.Hull, 0.2f), (V(3.0f, DepotTop + 1.75f, 2.0f), 1.35f, OutpostStuff.Composite, 0.1f) })
        {
            Ball(s, at, radius, stuff, coat);
        }

        // From the one to the other, and down through the slab; with what lets go when it is too much.
        s.Tube([V(7.3f, DepotTop + 4.5f, 2.35f), V(7.3f, DepotTop + 4.95f, 2.35f), V(6.9f, DepotTop + 5.05f, 2.3f), V(4.9f, DepotTop + 4.9f, 2.1f), V(4.75f, DepotTop + 4.6f, 2.1f), V(4.75f, DepotTop + 0.1f, 2.1f)], 0.06f, OutpostStuff.Zinc, 10, true);
        s.Tube([V(3.0f, DepotTop + 3.05f, 2.0f), V(3.0f, DepotTop + 3.4f, 2.0f), V(3.3f, DepotTop + 3.5f, 2.0f), V(4.75f, DepotTop + 3.5f, 2.1f)], 0.045f, OutpostStuff.Zinc, 10, true);
        OutpostKit.In(s, Matrix4x4.CreateTranslation(4.75f, DepotTop + 1.3f, 2.1f) * s.Frame, () => OutpostKit.Valve(s, Vector3.Zero, 0.06f, true));
        s.Lathed([V(7.3f, DepotTop + 4.9f, 2.35f), V(7.3f, DepotTop + 5.3f, 2.35f), V(7.3f, DepotTop + 5.36f, 2.35f), V(7.3f, DepotTop + 5.7f, 2.35f)], [0.07f, 0.07f, 0.13f, 0.13f], OutpostStuff.Steel, 12);
    }

    private static void Ball(OutpostShell s, Vector3 at, float radius, OutpostStuff stuff, float coat)
    {
        const int rings = 14;
        s.Coat = coat;
        var step = s.IsFine ? 1 : 2;
        int[] all = [.. Enumerable.Range(0, (rings / step) + 1).Select(i => i * step)];
        s.Lathed([.. all.Select(i => at - V(0, radius * MathF.Cos(MathF.PI * i / rings), 0))], [.. all.Select(i => Math.Max(radius * MathF.Sin(MathF.PI * i / rings), 0.03f))], stuff, 36, true);
        s.Coat = 0.62f;
        // The seam where its halves meet, and the ring that it is carried by.
        s.Rod(at - V(0, 0.045f, 0), at + V(0, 0.045f, 0), radius + 0.035f, OutpostStuff.Hull, 36);
        var (low, wide) = (0.5f * radius, radius * 0.88f);
        s.Rod(at - V(0, low + 0.06f, 0), at - V(0, low - 0.06f, 0), wide + 0.03f, OutpostStuff.Hull, 36);
        s.Coat = -1;
        for (var i = 0; i < 6; i++)
        {
            var (a, b) = (MathF.Tau * i / 6, MathF.Tau * (i + 1) / 6);
            var (foot, next) = (V(MathF.Cos(a) * (wide + 0.12f), DepotTop + 0.1f - at.Y, MathF.Sin(a) * (wide + 0.12f)), V(MathF.Cos(b) * wide, -low, MathF.Sin(b) * wide));
            s.Rod(at + foot, at + V(MathF.Cos(a) * wide, -low, MathF.Sin(a) * wide), 0.055f, OutpostStuff.Hull, 10);
            s.Rod(at + foot, at + next, 0.025f, OutpostStuff.Steel, 7, true);
            s.Rod(at + foot, at + foot + V(0, 0.04f, 0), 0.13f, OutpostStuff.Steel, 10);
        }

        // The lid that one looked into it by, and rungs up to it.
        OutpostKit.RoundLidUp(s, at + V(0.45f * radius, radius * 0.88f, 0), 0.2f * radius, 0.3f);
        for (var i = 0; i < 9 && s.IsFine; i++)
        {
            var a = -0.35f + (0.17f * i);
            var on = at + (radius * V(MathF.Cos(a), MathF.Sin(a), 0));
            var out_ = 0.12f * V(MathF.Cos(a), MathF.Sin(a), 0);
            s.Tube([on + V(0, 0, -0.17f), on + out_ + V(0, 0, -0.17f), on + out_ + V(0, 0, 0.17f), on + V(0, 0, 0.17f)], 0.012f, OutpostStuff.Bright, 6, true);
        }
    }

    // How the great tank's ends bulge: how far out, and how much of its section is left there.
    private static readonly (float Out, float Left)[] Bulge = [(0, 1), (0.55f, 0.97f), (1.1f, 0.86f), (1.5f, 0.68f), (1.75f, 0.42f), (1.85f, 0.12f)];

    // The coat of each ring between two of its sections, and the hoops round it: how far from its first weld, how broad, and their coat.
    private static readonly float[] TankCoats = [0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.72f, 0.8f, 0.76f, 0.2f, 0.2f, 0.2f, 0.2f, 0.2f];
    private static readonly (float At, float Half, float Coat)[] TankHoops = [(0, 0.12f, 0.62f), (1.97f, 0.05f, 0.78f), (3.93f, 0.05f, 0.78f), (5.9f, 0.12f, 0.62f)];

    /// <summary>Half of a great tank, laid down as a roof: bare metal in broad rings that were welded to each other, with the marks of the heat along each seam; the thick pipe that emptied it still goes along its side.</summary>
    private void GreatTank(OutpostShell s)
    {
        const float radius = 4.05f;
        const float from = 6.4f;
        const float to = 12.3f;
        var middle = V(5.35f, DepotTop + 0.02f, 0);
        const int parts = 12;
        List<Vector3[]> sections = [];
        sections.AddRange(Bulge.Reverse().Select(b => At(from - b.Out, b.Left)));
        sections.AddRange(new[] { from + 1.97f, from + 3.93f }.Select(z => At(z, 1)));
        sections.AddRange(Bulge.Select(b => At(to + b.Out, b.Left)));
        // Its own x goes north, and its z west.
        OutpostKit.In(s, new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, middle.X, middle.Y, 0, 1) * s.Frame, () =>
        {
            for (var i = 0; i + 1 < sections.Count; i++)
            {
                s.Worn = 1;
                s.Skin([sections[i], sections[i + 1]], V((from + to) / 2, 1, 0), (_, k) => TankStuff(i, k), TankCoats[i]);
                s.Worn = 0;
            }

            foreach (var (at, half, coat) in TankHoops)
            {
                Arch(s, from + at, radius + 0.02f, half, 0.07f, coat);
            }

            OnTank(s, radius, from, to);
        });

        static Vector3[] At(float x, float left) => [.. Enumerable.Range(0, parts + 1).Select(i => MathF.PI * i / parts).Select(a => V(x, radius * left * MathF.Sin(a), -radius * left * MathF.Cos(a)))];
    }

    // Two strips of one ring have tiles on them still.
    private static OutpostStuff TankStuff(int ring, int strip) => ring == 6 && strip is 2 or 3 ? OutpostStuff.Tile : OutpostStuff.Hull;

    /// <summary>What is on the tank: the pipes on the side toward the yard, on their saddles, a lid, what warms the store, and a rail for whoever goes up there.</summary>
    private void OnTank(OutpostShell s, float radius, float from, float to)
    {
        foreach (var (a, r) in new[] { (0.62f, 0.13f), (0.74f, 0.04f), (0.8f, 0.04f) })
        {
            var on = V(0, MathF.Sin(a), -MathF.Cos(a));
            OutpostKit.Duct(s, [(on * (radius + r + 0.06f)) + V(from - 0.6f, 0, 0), (on * (radius + r + 0.06f)) + V(from + 2.95f, 0, 0), (on * (radius + r + 0.06f)) + V(to + 0.6f, 0, 0)], r, 0.3f);
        }

        OutpostKit.RoundLidUp(s, V(from + 0.95f, radius - 0.02f, 0), 0.5f, 0.3f);
        OutpostKit.In(s, Matrix4x4.CreateTranslation(from + 2.5f, radius - 0.12f, -0.6f) * s.Frame, () => smokes.Add(new OutpostSmoke(OutpostKit.Exchanger(s, 2.4f, 1.0f, 1.0f), 0.3f, 0.22f)));
        foreach (var x in new[] { from + 0.2f, from + 2.0f, from + 3.9f, to - 0.2f })
        {
            s.Rod(V(x, radius - 0.15f, -1.1f), V(x, radius + 0.75f, -1.1f), 0.018f, OutpostStuff.Steel, 6, true);
        }

        s.Rod(V(from + 0.2f, radius + 0.73f, -1.1f), V(to - 0.2f, radius + 0.73f, -1.1f), 0.014f, OutpostStuff.Grip, 6, true);
    }

    /// <summary>A hoop over a half of something round, that lies along x.</summary>
    private static void Arch(OutpostShell s, float x, float radius, float half, float high, float chance)
    {
        const int parts = 12;
        for (var i = 0; i < parts && s.Level < 2; i++)
        {
            var (a, b) = (On(i), On(i + 1));
            s.Beam(a, b, 2 * half, high, OutpostStuff.Hull, 0.01f, Vector3.Normalize(((a + b) / 2) with { X = 0 }));
        }

        Vector3 On(int i) => V(x, radius * MathF.Sin(MathF.PI * i / parts), -radius * MathF.Cos(MathF.PI * i / parts));
    }

    /// <summary>The two holds in the north, as the crane left them: the upper is from another ship, and does not lie quite square on the lower. Their hatches look out over the yard.</summary>
    /// <returns>Where the crane stands.</returns>
    private static Vector3 Holds(OutpostShell s)
    {
        const float low = DepotTop + 0.1f;
        var turned = Matrix4x4.CreateRotationY(-MathF.PI / 2);
        OutpostKit.In(s, turned * Matrix4x4.CreateTranslation(6.3f, low, 16.55f) * s.Frame, () => OutpostKit.Container(s, V(4.5f, 3.35f, 7.6f), 0.3f, "LV-84"));
        OutpostKit.In(s, Matrix4x4.CreateRotationY(0.07f) * turned * Matrix4x4.CreateTranslation(6.9f, low + 3.45f, 16.5f) * s.Frame, () => OutpostKit.Container(s, V(4.2f, 3.0f, 5.9f), 0.6f, "3402"));
        // Up to the crane there is a ladder, on the north side.
        OutpostKit.In(s, Matrix4x4.CreateTranslation(3.4f, 0, 18.83f) * s.Frame, () => OutpostKit.Ladder(s, low, low + 3.4f, 9));
        OutpostKit.In(s, Matrix4x4.CreateTranslation(5.4f, 0, 18.7f) * s.Frame, () => OutpostKit.Ladder(s, low + 3.3f, low + 6.7f, 9));
        // What the mast hears comes in here: a pin on a bracket, and the line goes down from that into the hold.
        s.Box(V(6.12f, 9.2f, 18.45f), V(6.28f, 9.34f, 18.82f), OutpostStuff.Steel, 0.012f);
        s.Rod(V(6.2f, 9.3f, 18.75f), V(6.2f, 10f, 18.75f), 0.032f, OutpostStuff.Steel, 8);
        s.Rod(V(6.2f, 9.8f, 18.75f), V(6.2f, 9.94f, 18.75f), 0.06f, OutpostStuff.Composite, 10);
        s.Tube([V(6.2f, 9.88f, 18.75f), V(6.28f, 9.6f, 18.8f), V(6.26f, 9.2f, 18.68f), V(6.26f, 8.9f, 18.55f)], 0.022f, OutpostStuff.Black, 6);
        return V(6.6f, low + 6.45f, 16.5f);
    }

    /// <summary>The front between the lockers and the wing: plates over what the store breathes and is fed by; and the wing itself, on its spar and the four struts.</summary>
    private static void DepotFront(OutpostShell s, OutpostHouse house)
    {
        var half = house.Deep / 2;
        // Plates that somebody has cut to one height, whatever they were before.
        s.Worn = 1;
        s.Box(V(-half + 0.2f, DepotTop + 0.12f, -0.26f), V(half - 0.2f, WingFrom + 0.2f, -0.185f), OutpostStuff.Black, 0, 0);
        for (var i = 0; i < 12; i++)
        {
            var x = -half + 0.15f + (i * (house.Deep - 0.3f) / 12);
            var chance = (float)HighlandStone.Chance(i, 761);
            s.Rounded(V(x + 0.02f, DepotTop + 0.12f, -0.18f), V(x + ((house.Deep - 0.3f) / 12) - 0.02f, WingFrom + 0.25f, -0.1f + (0.03f * chance)), 0.05f, chance > 0.86f ? OutpostStuff.Tile : OutpostStuff.Hull, 0.01f, chance);
            OutpostKit.Bolts(s, V(x + 0.12f, DepotTop + 0.32f, -0.1f + (0.03f * chance)), V(x + ((house.Deep - 0.3f) / 12) - 0.12f, DepotTop + 0.32f, -0.1f + (0.03f * chance)), 5, 0.016f);
        }

        s.Worn = 0;
        for (var i = 0; i < 3; i++)
        {
            OutpostKit.Breather(s, V(-7.3f + (6.4f * i), DepotTop + 0.75f, -0.1f), 0.9f, 0.7f);
        }

        OutpostKit.Pipe(s, [V(-half + 0.4f, DepotTop + 0.42f, 0.02f), V(half - 0.4f, DepotTop + 0.42f, 0.02f)], 0.055f, OutpostStuff.Zinc, 1.6f);
        OutpostKit.Pipe(s, [V(-half + 0.4f, DepotTop + 0.56f, 0.0f), V(half - 0.4f, DepotTop + 0.56f, 0.0f)], 0.03f, OutpostStuff.Black, 1.6f);
        OutpostKit.Valve(s, V(-5.4f, DepotTop + 0.42f, 0.02f), 0.05f);
        OutpostKit.Wing(s, -half - 0.45f, 20, (house.Deep + 0.9f) / 20, WingFrom, WingTo, WingOut, 0.34f, i => i is 6 or 13 ? 0.3f : 0.85f + (0.14f * (float)HighlandStone.Chance(i, 771)));
        var out_ = ((OutpostPlan.Solids.First(o => o.Of == "depot" && o.On.WideCm < 100).On.WestCm / 100f) - house.Corner.X) - house.Wide + 0.25f;
        var under = WingAt(out_) - 0.2f;
        s.Coat = 0.3f;
        s.Rod(V(-half - 0.35f, under, out_), V(half + 0.35f, under, out_), 0.14f, OutpostStuff.Hull, 20);
        s.Coat = -1;
        // What feeds the lamps is tied along the spar.
        s.Rod(V(-half, under + 0.05f, out_ - 0.17f), V(half, under + 0.05f, out_ - 0.17f), 0.02f, OutpostStuff.Black, 6, true);
        foreach (var at in OutpostPlan.DepotPosts)
        {
            // In this frame x goes south.
            var x = half - ((at / 100f) - house.Corner.Z);
            var ground = s.GroundAt(house.Corner.X + house.Wide + out_, at / 100.0) - house.Floor;
            s.Rod(V(x - 0.16f, under, out_), V(x + 0.16f, under, out_), 0.21f, OutpostStuff.Steel, 20);
            OutpostKit.Post(s, V(x, ground, out_), under - 0.1f);
            s.Rod(V(x, 4.0f, -0.1f), V(x, under + 0.02f, out_ - 0.1f), 0.045f, OutpostStuff.Steel, 10);
        }

        // Beside the lockers: the fire's bottles, what one washes off with, and a case that counts what goes in and out.
        OutpostKit.Bottles(s, V(-half + 5.05f, -0.05f, 0), 1, 1.4f);
        OutpostKit.Case(s, V(half - 4.35f, 1.15f, -0.02f), V(half - 3.65f, 2.0f, 0.2f), 0.3f, true);
        OutpostKit.Feed(s, [V(half - 4.0f, 2.0f, 0.09f), V(half - 4.0f, DepotTop + 0.2f, 0.09f)], 0.035f);
        OutpostKit.HoseCoil(s, V(half - 1.0f, 1.85f, 0), 0.24f, 5);
        OutpostKit.Coupling(s, V(half - 1.0f, 0.75f, 0), 0.055f);
        OutpostKit.Pipe(s, [V(half - 0.6f, DepotTop, 0.08f), V(half - 0.6f, 0.75f, 0.08f), V(half - 0.95f, 0.75f, 0.08f)], 0.035f, OutpostStuff.Painted);
        OutpostKit.Valve(s, V(half - 0.6f, 1.2f, 0.08f), 0.036f, true);
        OutpostKit.Patch(s, V(half - 3.1f, 2.2f, 0), V(half - 2.2f, 2.9f, 0), 0.75f, 0.04f);
        s.Stencil("2", half - 3.2f, 0.95f, 0.55f, 0.95f, 0.006f);
    }

    /// <summary>The wall toward the weather: few openings, the pipes that go round, and what was mended. x goes with z.</summary>
    private static void DepotBack(OutpostShell s)
    {
        OutpostKit.Pipe(s, [V(1.0f, 2.85f, 0.1f), V(18.0f, 2.85f, 0.1f)], 0.06f, OutpostStuff.Zinc, 1.9f);
        OutpostKit.Valve(s, V(12.2f, 2.85f, 0.1f), 0.06f);
        foreach (var (x, y) in new[] { (5.6f, 1.0f), (11.9f, 1.0f) })
        {
            OutpostKit.Breather(s, V(x, y, 0), 0.8f, 0.6f);
        }

        // The machine that laid the wall was moved four times: where it began again the wall was tied together with a hoop of the lander's.
        foreach (var x in new[] { 0.6f, 4.2f, 10.4f, 14.7f, 18.4f })
        {
            s.Box(V(x - 0.11f, -0.4f, -0.02f), V(x + 0.11f, DepotTop - 0.05f, 0.09f), OutpostStuff.Hull, 0.02f, 1, 0.62f);
            foreach (var y in new[] { 0.35f, 1.5f, 2.6f })
            {
                s.Box(V(x - 0.2f, y - 0.07f, -0.01f), V(x + 0.2f, y + 0.07f, 0.12f), OutpostStuff.Steel, 0.012f, 0);
            }
        }

        // What it is kept cold by in there gives its warmth off to the weather side.
        foreach (var x in new[] { 1.5f, 15.4f })
        {
            s.Box(V(x, 0.55f, -0.02f), V(x + 1.7f, 1.75f, 0.07f), OutpostStuff.Hull, 0.02f, 0, 0.3f);
            for (var f = 0.1f; f < 1.6f && s.Level < 2; f += s.IsFine ? 0.075f : 0.15f)
            {
                s.Box(V(x + f, 0.65f, 0.05f), V(x + f + 0.014f, 1.65f, 0.24f), OutpostStuff.Composite, 0, 1, 0.8f);
            }
        }

        OutpostKit.Patch(s, V(7.4f, 0.7f, 0), V(8.7f, 1.7f, 0), 0.75f, -0.03f);
        OutpostKit.Patch(s, V(13.3f, 1.6f, 0), V(14.1f, 2.5f, 0), 0.9f, 0.05f);
    }

    /// <summary>
    /// The short wall toward the north: before the holds came down this was the way in, and the ring that the first tent was locked on to still sits there with a lid over it, held by two bars. Beside it what gives off the cold store's warmth, and
    /// where the snow lies against the wall longest, three plates that keep it off.
    /// </summary>
    private static void DepotNorth(OutpostShell s)
    {
        s.Worn = 1;
        s.Frames(V(-1.75f, 0.15f, -0.02f), V(0.95f, 2.85f, 0.11f), 0.75f, 0.2f, OutpostStuff.Hull, 0.62f);
        s.Rounded(V(-1.57f, 0.33f, -0.02f), V(0.77f, 2.67f, 0.05f), 0.6f, OutpostStuff.Hull, 0.02f, 0.86f);
        s.Worn = 0;
        foreach (var y in new[] { 0.95f, 2.05f })
        {
            s.Beam(V(-1.95f, y, 0.15f), V(1.15f, y, 0.15f), 0.16f, 0.09f, OutpostStuff.Hull, 0.012f, Vector3.UnitZ, chance: 0.2f);
            foreach (var x in new[] { -1.85f, 1.05f })
            {
                s.Box(V(x - 0.1f, y - 0.13f, -0.01f), V(x + 0.1f, y + 0.13f, 0.12f), OutpostStuff.Steel, 0.012f);
            }
        }

        s.Stencil("1", -0.62f, 1.22f, 0.55f, 0.95f, 0.056f);
        // What the cold store gives off its warmth by.
        s.Box(V(-4.35f, 0.85f, -0.02f), V(-2.75f, 2.35f, 0.07f), OutpostStuff.Hull, 0.02f, 0, 0.3f);
        for (var x = -4.25f; x < -2.82f && s.Level < 2; x += s.IsFine ? 0.075f : 0.15f)
        {
            s.Box(V(x, 0.95f, 0.05f), V(x + 0.014f, 2.25f, 0.24f), OutpostStuff.Composite, 0, 1, 0.8f);
        }

        OutpostKit.Pipe(s, [V(-4.1f, 2.35f, 0.09f), V(-4.1f, 2.95f, 0.09f), V(4.7f, 2.95f, 0.09f)], 0.05f, OutpostStuff.Zinc, 1.7f);
        OutpostKit.Pipe(s, [V(-3.0f, 2.35f, 0.08f), V(-3.0f, 2.78f, 0.08f), V(4.7f, 2.78f, 0.08f)], 0.032f, OutpostStuff.Black, 1.7f);
        OutpostKit.Valve(s, V(2.1f, 2.95f, 0.09f), 0.045f);
        OutpostKit.Breather(s, V(3.75f, 1.75f, 0), 0.8f, 0.6f);
        OutpostKit.Patch(s, V(2.0f, 1.6f, 0), V(3.0f, 2.4f, 0), 0.75f, 0.03f);
        foreach (var (x, wide, chance) in new[] { (1.5f, 1.05f, 0.3f), (2.6f, 1.05f, 0.75f), (3.7f, 1.05f, 0.35f) })
        {
            s.Worn = 1;
            s.Beam(V(x + (wide / 2), -0.25f, 0.2f), V(x + (wide / 2), 1.15f, 0.03f), wide, 0.03f, OutpostStuff.Hull, 0.008f, Vector3.UnitZ, chance: chance);
            s.Worn = 0;
        }
    }

    /// <summary>The short wall toward the south, under the round tanks: here they are filled. x goes from its west end toward lower values.</summary>
    private static void DepotSouth(OutpostShell s)
    {
        for (var i = 0; i < 3; i++)
        {
            var x = -7.9f + (0.42f * i);
            OutpostKit.Pipe(s, [V(x, DepotTop, 0.09f), V(x, 1.0f, 0.09f)], 0.045f, i == 1 ? OutpostStuff.Painted : OutpostStuff.Zinc);
            OutpostKit.Valve(s, V(x, 1.75f - (0.1f * i), 0.09f), 0.042f, true);
            OutpostKit.Coupling(s, V(x, 0.95f, 0), 0.055f);
        }

        OutpostKit.Case(s, V(-6.4f, 1.1f, -0.02f), V(-5.8f, 1.9f, 0.2f), 0.9f, true);
        OutpostKit.Stripes(s, -8.3f, -6.6f, 0.62f, 0.72f, 0.005f);
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-1.3f, 0, 0) * s.Frame, () => OutpostKit.Ladder(s, 0.35f, DepotTop + 1.0f, 2.7f));
        OutpostKit.Patch(s, V(-3.4f, 1.5f, 0), V(-2.5f, 2.2f, 0), 0.62f, 0.02f);
    }

    /// <summary>The arm that unloaded the holds, and still does: a shoulder on the upper one, two long limbs with a joint between, a wrist, and under it the frame that goes down over a hold's four cones.</summary>
    private static void Arm(OutpostShell s, Vector3 foot)
    {
        var (shoulder, elbow, wrist) = (foot + V(0, 0.95f, 0), foot + V(1.7f, 3.35f, -1.6f), foot + V(8.9f, 1.55f, -4.6f));
        s.Coat = 0.2f;
        s.Lathed([foot - V(0, 0.3f, 0), foot + V(0, 0.2f, 0), foot + V(0, 0.32f, 0), shoulder - V(0, 0.3f, 0)], [0.95f, 0.95f, 0.55f, 0.5f], OutpostStuff.Hull, 28);
        var side = Vector3.Normalize(Vector3.Cross(wrist - shoulder, Vector3.UnitY));
        foreach (var (at, radius) in new[] { (shoulder, 0.48f), (elbow, 0.4f), (wrist, 0.28f) })
        {
            // A joint is a drum that lies across, with a lid on each side.
            s.Rod(at - (side * 1.05f * radius), at + (side * 1.05f * radius), radius, OutpostStuff.Hull, 24);
            // The lids are of the same hull, each held by its ring of bolts, with the pin's end in the middle.
            s.Coat = 0.8f;
            s.Rod(at - (side * 1.16f * radius), at + (side * 1.16f * radius), 0.74f * radius, OutpostStuff.Composite, 20);
            s.Rod(at - (side * 1.3f * radius), at + (side * 1.3f * radius), 0.17f * radius, OutpostStuff.Steel, 10);
            for (var i = 0; i < 8 && s.IsFine; i++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * i / 8);
                var bolt = at + (0.56f * radius * ((cos * Vector3.UnitY) + (sin * Vector3.Cross(side, Vector3.UnitY))));
                s.Rod(bolt - (side * 1.21f * radius), bolt + (side * 1.21f * radius), 0.055f * radius, OutpostStuff.Steel, 6);
            }

            s.Coat = 0.2f;
        }

        s.Coat = 0.95f;
        s.Rod(shoulder, elbow, 0.24f, OutpostStuff.Composite, 20);
        s.Rod(elbow, wrist, 0.19f, OutpostStuff.Composite, 20);
        s.Coat = -1;
        foreach (var (a, b, radius) in new[] { (shoulder, elbow, 0.27f), (elbow, wrist, 0.22f) })
        {
            foreach (var share in new[] { 0.14f, 0.5f, 0.86f })
            {
                s.Rod(Vector3.Lerp(a, b, share - 0.012f), Vector3.Lerp(a, b, share + 0.012f), radius, OutpostStuff.Steel, 20);
            }

            s.Tube([Vector3.Lerp(a, b, 0.05f) + V(0, radius + 0.03f, 0), Vector3.Lerp(a, b, 0.5f) + V(0, radius + 0.05f, 0), Vector3.Lerp(a, b, 0.95f) + V(0, radius + 0.03f, 0)], 0.035f, OutpostStuff.Black, 7, true);
        }

        // It is let down by a rod that comes out of the wrist, and one could walk under it with a pack on.
        s.Rod(wrist, wrist - V(0, 1.5f, 0), 0.09f, OutpostStuff.Bright, 14);
        var grip = wrist - V(0, 1.55f, 0);
        s.Box(grip - V(0.35f, 0.1f, 0.35f), grip + V(0.35f, 0.1f, 0.35f), OutpostStuff.Painted, 0.03f);
        foreach (var (x, z) in new[] { (-0.75f, -1.3f), (0.75f, -1.3f), (-0.75f, 1.3f), (0.75f, 1.3f) })
        {
            s.Beam(grip, grip + V(x, -0.05f, z), 0.12f, 0.12f, OutpostStuff.Hull, 0.015f);
            s.Lathed([grip + V(x, 0.05f, z), grip + V(x, -0.2f, z), grip + V(x, -0.36f, z)], [0.08f, 0.08f, 0.15f], OutpostStuff.Steel, 12);
        }
    }

    /// <summary>The wall of lockers: the crew's own, that kept what each had with him tight and warm on the way down; ten wide, a high one and a low one over it. One stands open.</summary>
    private static void Lockers(OutpostShell s)
    {
        const float left = -LockerColumns * LockerWide / 2;
        // Behind them all.
        s.Box(V(left, LockerFoot, -0.42f), V(-left, LockerFoot + 2.95f, -0.36f), OutpostStuff.Lining, 0);
        for (var i = 0; i <= LockerColumns; i++)
        {
            var x = left + (i * LockerWide);
            s.Box(V(x - 0.035f, LockerFoot, -0.4f), V(x + 0.035f, LockerFoot + 2.95f, 0.012f), OutpostStuff.Composite, 0.008f, 1, 0.2f);
        }

        foreach (var y in new[] { LockerFoot, LockerFoot + LockerHigh + 0.04f, LockerFoot + 2.9f })
        {
            s.Box(V(left, y - 0.02f, -0.4f), V(-left, y + 0.05f, 0.008f), OutpostStuff.Composite, 0.008f, 0, 0.2f);
        }

        for (var i = 0; i < LockerColumns; i++)
        {
            var x = left + (i * LockerWide) + 0.045f;
            const float wide = LockerWide - 0.09f;
            if (i != OpenLocker)
            {
                OutpostKit.In(s, Matrix4x4.CreateTranslation(x, LockerFoot + 0.065f, -0.012f) * s.Frame, () => LockerDoor(s, wide, LockerHigh - 0.07f, i));
            }
            else
            {
                OutpostKit.In(s, Matrix4x4.CreateRotationY(-118 * MathF.PI / 180) * Matrix4x4.CreateTranslation(x, LockerFoot + 0.065f, 0.03f) * s.Frame, () => LockerDoor(s, wide, LockerHigh - 0.07f, i));
                InLocker(s, x, wide);
            }

            OutpostKit.In(s, Matrix4x4.CreateTranslation(x, LockerFoot + LockerHigh + 0.105f, -0.012f) * s.Frame, () => LockerDoor(s, wide, 2.85f - LockerHigh - 0.08f, i + 20));
        }
    }

    /// <summary>A locker's door: a slab with round corners on a seal, pressed deeper in its middle; dogs at its edge, a bar for a glove, whose it is as strokes that are counted, and a strip that says whether it is still tight.</summary>
    private static void LockerDoor(OutpostShell s, float wide, float high, int number)
    {
        s.Worn = 1;
        // Most are as they came; some have been changed for what there was.
        var coat = HighlandStone.Chance(number, 71) switch { < 0.62 => 0.3f, < 0.8 => 0.12f, < 0.92 => 0.62f, _ => 0.9f };
        s.Rounded(V(0, 0, -0.05f), V(wide, high, 0.012f), 0.11f, OutpostStuff.Hull, 0.014f, coat, true);
        s.Worn = 0;
        if (s.Level > 0)
        {
            return;
        }

        var isTall = high > 1;
        if (isTall)
        {
            s.Frames(V(0.12f, 0.16f, 0.008f), V(wide - 0.12f, 0.78f, 0.026f), 0.08f, 0.03f, OutpostStuff.Hull, coat);
            s.Frames(V(0.12f, 1.24f, 0.008f), V(wide - 0.12f, high - 0.16f, 0.026f), 0.08f, 0.03f, OutpostStuff.Hull, coat);
        }

        // Its number as strokes: a long one is five.
        var count = (number % 20) + 1;
        var plate = isTall ? high - 0.32f : high - 0.2f;
        for (var i = 0; i < (count / 5) + (count % 5); i++)
        {
            var isFive = i < count / 5;
            s.Box(V(0.2f + (0.045f * i), plate - (isFive ? 0.1f : 0.05f), 0.008f), V(0.218f + (0.045f * i), plate, 0.015f), OutpostStuff.Mark, 0, 1, 0.1f);
        }

        var charge = (float)HighlandStone.Chance(number, 78);
        s.Flat([V(wide - 0.2f, plate - 0.17f, 0.015f), V(wide - 0.13f, plate - 0.17f, 0.015f), V(wide - 0.13f, plate - 0.01f, 0.015f), V(wide - 0.2f, plate - 0.01f, 0.015f)], OutpostStuff.Charge, default, 0, charge > 0.75f ? 0.02f : charge);
        var grip = isTall ? 1.01f : 0.2f;
        s.Tube([V(0.22f, grip, 0.01f), V(0.22f, grip, 0.07f), V(wide - 0.18f, grip, 0.07f), V(wide - 0.18f, grip, 0.01f)], 0.014f, OutpostStuff.Grip, 8);
        foreach (var y in isTall ? new[] { 0.3f, 1.01f, high - 0.3f } : [high / 2])
        {
            s.Box(V(wide - 0.07f, y - 0.04f, 0.0f), V(wide + 0.02f, y + 0.04f, 0.035f), OutpostStuff.Steel, 0.01f, 0);
            s.Rod(V(0.0f, y - 0.07f, 0.01f), V(0.0f, y + 0.07f, 0.01f), 0.017f, OutpostStuff.Steel, 8);
        }
    }

    /// <summary>What hangs and lies in the open one: a shelf with a case and a flask, a lining that one wears under a suit, a coil of line, and two cassettes that are to come along.</summary>
    private static void InLocker(OutpostShell s, float x, float wide)
    {
        s.Box(V(x, LockerFoot + 1.72f, -0.36f), V(x + wide, LockerFoot + 1.75f, -0.02f), OutpostStuff.Composite, 0.004f);
        s.Box(V(x + 0.08f, LockerFoot + 1.75f, -0.32f), V(x + 0.44f, LockerFoot + 1.92f, -0.08f), OutpostStuff.Painted, 0.02f);
        s.Rod(V(x + 0.62f, LockerFoot + 1.75f, -0.2f), V(x + 0.62f, LockerFoot + 1.98f, -0.2f), 0.06f, OutpostStuff.Steel, 12);
        s.Rod(V(x, LockerFoot + 1.62f, -0.2f), V(x + wide, LockerFoot + 1.62f, -0.2f), 0.012f, OutpostStuff.Steel, 7, true);
        // The lining, hung by its neck.
        s.Lathed([V(x + 0.3f, LockerFoot + 1.6f, -0.2f), V(x + 0.3f, LockerFoot + 1.5f, -0.2f), V(x + 0.3f, LockerFoot + 1.38f, -0.2f), V(x + 0.3f, LockerFoot + 0.95f, -0.2f), V(x + 0.3f, LockerFoot + 0.55f, -0.2f)], [0.04f, 0.09f, 0.155f, 0.14f, 0.16f], OutpostStuff.Leather, 12);
        s.Tube([V(x + 0.17f, LockerFoot + 1.42f, -0.18f), V(x + 0.13f, LockerFoot + 1.15f, -0.15f), V(x + 0.15f, LockerFoot + 0.85f, -0.12f)], 0.05f, OutpostStuff.Leather, 8);
        OutpostKit.Cassette(s, V(x + 0.22f, LockerFoot + 0.05f, -0.22f), 0.9f, true);
        OutpostKit.Cassette(s, V(x + 0.54f, LockerFoot + 0.05f, -0.22f), 0.7f, true);
        for (var i = 0; i < 4; i++)
        {
            Coil(s, V(x + 0.66f, LockerFoot + 1.3f - (0.02f * i), -0.3f + (0.022f * i)), 0.15f);
        }
    }

    /// <summary>A coil of line, hung up: a ring that lies against the wall.</summary>
    private static void Coil(OutpostShell s, Vector3 at, float radius) =>
        s.Tube([.. Enumerable.Range(0, 17).Select(i => at + (radius * V(MathF.Sin(MathF.Tau * i / 16), MathF.Cos(MathF.Tau * i / 16) * 1.25f, 0)))], 0.011f, OutpostStuff.Black, 5, true);

    /// <summary>The great door: a hold's own, milled out of one piece so that only its skin and a net of ribs in triangles are left; it is hung on a rail and slides.</summary>
    private static void SlidingDoor(OutpostShell s, float wide, float high)
    {
        var half = wide / 2;
        s.Box(V(-half - 0.08f, 0.03f, -0.14f), V(half + 0.08f, high + 0.02f, -0.06f), OutpostStuff.Hull, 0.008f, 0, 0.75f);
        s.Frames(V(-half - 0.08f, 0.03f, -0.08f), V(half + 0.08f, high + 0.02f, 0.03f), 0.16f, 0.11f, OutpostStuff.Hull, 0.62f);
        if (s.Level < 2)
        {
            TriangleRibs(s, half - 0.02f, 0.12f, high - 0.08f);
        }

        s.Box(V(-half - 0.6f, high + 0.1f, 0), V(half + 0.6f, high + 0.22f, 0.1f), OutpostStuff.Hull, 0.015f, 0, 0.62f);
        foreach (var x in new[] { -half + 0.4f, half - 0.4f })
        {
            s.Rod(V(x, high + 0.16f, 0.08f), V(x, high + 0.16f, 0.15f), 0.1f, OutpostStuff.Steel, 16);
            s.Box(V(x - 0.05f, high - 0.3f, 0.02f), V(x + 0.05f, high + 0.12f, 0.06f), OutpostStuff.Steel, 0.008f, 1);
        }

        s.Tube([V(half - 0.32f, 0.85f, 0.0f), V(half - 0.32f, 0.85f, 0.11f), V(half - 0.32f, 1.4f, 0.11f), V(half - 0.32f, 1.4f, 0.0f)], 0.022f, OutpostStuff.Grip, 9);
        s.Box(V(-half - 0.2f, -0.05f, -0.2f), V(half + 0.2f, 0.035f, 0.12f), OutpostStuff.Bright, 0.01f, 0);
        // What keeps it from being run into: the feet of a small lander, their rods cut off.
        foreach (var x in new[] { -half - 0.32f, half + 0.32f })
        {
            s.Lathed([V(x, -0.5f, 0.22f), V(x, 0.12f, 0.22f), V(x, 0.2f, 0.22f), V(x, 0.8f, 0.22f), V(x, 0.84f, 0.22f)], [0.16f, 0.16f, 0.09f, 0.09f, 0.07f], OutpostStuff.Painted, 14);
        }
    }

    /// <summary>A net of ribs in triangles between two heights: rows lying, and between them ribs that lean one way and the other.</summary>
    private static void TriangleRibs(OutpostShell s, float half, float low, float high)
    {
        const int rows = 5;
        var (tall, step) = ((high - low) / rows, 2 * half / 5);
        for (var row = 0; row < rows; row++)
        {
            var y = low + (row * tall);
            s.Box(V(-half, y - 0.014f, -0.07f), V(half, y + 0.014f, -0.005f), OutpostStuff.Hull, 0.004f, 0, 0.75f);
            for (var i = 0; i < 10; i++)
            {
                var x = -half + (step * (i / 2));
                var isUp = (i % 2 == 0) == (row % 2 == 0);
                var (from, to) = i % 2 == 0 ? (x, x + (step / 2)) : (x + (step / 2), x + step);
                s.Beam(V(from, isUp ? y : y + tall, -0.037f), V(to, isUp ? y + tall : y, -0.037f), 0.065f, 0.028f, OutpostStuff.Hull, 0.004f, Vector3.Normalize(V(-tall, step / 2, 0)));
            }
        }
    }
}
