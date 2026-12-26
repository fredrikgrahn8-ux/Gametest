using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // The counter's hole in the front: its middle from the house's west end, how high up, how wide and how high.
    private const float CounterAt = 8.5f;
    private const float CounterUp = 1.02f;
    private const float CounterWide = 3.9f;
    private const float CounterHigh = 1.5f;

    // The bay that stands open in the lander's side, and how high its upper edge is.
    private const float BayWest = 1.1f;
    private const float BayEast = 14.9f;
    private const float BayHigh = 3.95f;
    private const float InfillAt = 0.12f;
    private const float InfillThick = 0.5f;

    // Whoever sells stands so far from the house's west end, and the lamp over the counter leans in to that one so far, a turn being tau.
    private const float SellerAt = 8.05f;
    private const float SellersLampLeans = 0.6f;

    // Which of the hull plate's colours the lander has.
    private const float LanderPaint = 0.2f;

    // The lander's section, as z and y, from the ground on its south side over its back to the ground on its north; and how far each of its ends is drawn in, and where.
    private static readonly Vector2[] Section =
    [
        new(0, -1.3f), new(0, 1.5f), new(0, BayHigh), new(0.12f, 4.25f), new(1.72f, 7.25f), new(2.05f, 7.55f), new(2.45f, 7.65f), new(5.95f, 7.65f), new(6.35f, 7.55f), new(6.68f, 7.25f), new(8.28f, 4.25f), new(8.4f, BayHigh), new(8.4f, 1.5f),
        new(8.4f, -1.3f),
    ];

    private static readonly (float X, float Side, float Up)[] Ends = [(0, 0.85f, 0.7f), (0.4f, 0.93f, 0.87f), (BayWest, 1, 1), (BayEast, 1, 1), (15.6f, 0.93f, 0.87f), (16, 0.85f, 0.7f)];

    private static readonly bool[] BothSides = [false, true];
    private static readonly float[] Hoops = [1.16f, 4.6f, 8f, 11.4f, 14.84f];

    /// <summary>
    /// The weigh house: a lander that came down here with the first cargo and never left. Its bay stands open behind the counter, walled up since with layers of concrete; its bay door, swung up, is the deep roof; its two long
    /// legs stand out before it, and its engines hang out at its corners so that they should not dig a pit under it.
    /// </summary>
    private void WeighHouse() => Piece("weigh", s =>
    {
        var plot = OutpostPlan.Plot("weigh");
        var house = new OutpostHouse(s, plot, BayHigh, InfillThick);
        Hull(s);
        // Its corners are drawn in, and so is the kerb there.
        house.Footing(0.7f, OutpostSide.West, OutpostSide.North, OutpostSide.East);
        HullEnds(s, house);
        EndParts(s, house);
        HullBack(s);
        Shoulders(s);
        Engines(s);
        Marks(s);
        BayWall(s, plot);
        BayDoor(s);
        foreach (var isEast in BothSides)
        {
            Leg(s, house, isEast);
        }

        BayRoom(s);
        Counter(s);
        // Under the door stands what has been weighed and not yet fetched.
        StandOut(s, true, V(15.3f, 0f, -0.4f), 3);
        StandOut(s, true, V(15.32f, 0.18f, -0.42f), -2);
        StandOut(s, false, V(14.6f, 0f, -0.36f), 3);
        StandOut(s, false, V(14.58f, 0.3f, -0.34f), -5);
        StandOut(s, false, V(0.8f, 0f, -0.42f), 6);
        StandOut(s, false, V(1.42f, 0f, -0.4f), -3);
        StandOut(s, false, V(1.08f, 0.31f, -0.41f), 12);
        SellersLamp(s);
    });

    /// <summary>The lander's skin: tiles as far up as it was hottest, plate over that, and nothing where the bay is.</summary>
    private static void Hull(OutpostShell s)
    {
        Vector3[][] sections = [.. Ends.Select(e => Section.Select(p => V(e.X, p.Y > BayHigh ? BayHigh + ((p.Y - BayHigh) * e.Up) : p.Y, 4.2f + ((p.X - 4.2f) * e.Side))).ToArray())];
        s.Skin(sections, V(8, 3, 4.2f), (i, k) => (i, k) switch
        {
            (2, 0) or (2, 1) => null,
            (_, 0 or 12) => OutpostStuff.Tile,
            _ => OutpostStuff.Hull,
        }, LanderPaint);
        // Each end is one piece of plate, with tiles on its foot.
        foreach (var points in new[] { sections[0], sections[^1] })
        {
            Vector3[] foot = [points[0], points[1], points[^2], points[^1]];
            Vector3[] upper = [.. points[1..^1]];
            s.Facet(foot, [.. foot.Select(p => new Vector2(p.Z, p.Y))], V(8, 3, 4.2f), Vector3.UnitZ, OutpostStuff.Tile, LanderPaint);
            s.Facet(upper, [.. upper.Select(p => new Vector2(p.Z, p.Y))], V(8, 3, 4.2f), Vector3.UnitZ, OutpostStuff.Hull, LanderPaint);
        }

        // The hoops that carry it stand out of the skin.
        foreach (var x in Hoops)
        {
            for (var k = 2; k < 11 && s.Level < 2; k++)
            {
                var (a, b) = (Section[k], Section[k + 1]);
                var middle = (a + b) / 2;
                s.Beam(V(x, a.Y, a.X), V(x, b.Y, b.X), 0.2f, 0.07f, OutpostStuff.Hull, 0.012f, Vector3.Normalize(V(0, middle.Y - 3, middle.X - 4.2f)), LanderPaint);
            }
        }
    }

    /// <summary>What is on the lander's two ends: the ring that it was once joined to others by, panes, and in the west where the cables go in.</summary>
    private static void HullEnds(OutpostShell s, OutpostHouse house)
    {
        OutpostKit.In(s, house.On(OutpostSide.East, 4.2f), () =>
        {
            // The ring, with the hatch in it that nobody has opened since: it is where one went in when there was no ground under it.
            s.Lathed([V(0, 3.3f, -0.02f), V(0, 3.3f, 0.2f), V(0, 3.3f, 0.26f)], [1.12f, 1.12f, 1.04f], OutpostStuff.Painted, 36, true);
            s.Lathed([V(0, 3.3f, 0.26f), V(0, 3.3f, 0.12f)], [0.9f, 0.86f], OutpostStuff.Painted, 36, true, true);
            Ring(s, V(0, 3.3f, 0.26f), 0.9f, 1.04f, OutpostStuff.Painted);
            s.Rod(V(0, 3.3f, 0.0f), V(0, 3.3f, 0.12f), 0.87f, OutpostStuff.Hull, 36, false);
            for (var i = 0; i < 12 && s.IsFine; i++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * i / 12);
                s.Rod(V(0.97f * cos, 3.3f + (0.97f * sin), 0.25f), V(0.97f * cos, 3.3f + (0.97f * sin), 0.3f), 0.035f, OutpostStuff.Steel, 8);
            }

            s.Tube([V(-0.4f, 3.05f, 0.12f), V(-0.4f, 3.05f, 0.2f), V(0.4f, 3.05f, 0.2f), V(0.4f, 3.05f, 0.12f)], 0.02f, OutpostStuff.Steel, 7);
        });
        foreach (var at in new[] { 2.1f, 6.3f })
        {
            OutpostKit.In(s, house.On(OutpostSide.East, at), () => OutpostKit.Pane(s, 1.75f, 0.62f, 0.62f, 0.06f, (byte)(at < 3 ? 3 : 0), 0.2f));
        }

        OutpostKit.In(s, house.On(OutpostSide.West, 4.2f), () =>
        {
            s.Rounded(V(-1.3f, 3.6f, -0.05f), V(1.3f, 5.3f, 0.14f), 0.2f, OutpostStuff.Hull, 0.03f, 0.62f);
            foreach (var x in new[] { -0.9f, -0.45f, 0f, 0.45f, 0.9f })
            {
                s.Rod(V(x, 4.45f, 0.12f), V(x, 4.45f, 0.24f), 0.12f, OutpostStuff.Steel, 14);
            }
        });
    }

    /// <summary>A flat ring that faces +z.</summary>
    private static void Ring(OutpostShell s, Vector3 at, float inner, float outer, OutpostStuff stuff)
    {
        var sides = s.Level switch { 0 => 36, 1 => 18, _ => 12 };
        var own = s.Chance(4);
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (On(i), On(i + 1));
            s.Flat([at + (outer * a), at + (outer * b), at + (inner * b), at + (inner * a)], stuff, chance: own);
        }

        Vector3 On(int i) => V(MathF.Cos(MathF.Tau * i / sides), MathF.Sin(MathF.Tau * i / sides), 0);
    }

    /// <summary>What sits on the lander's back: the collar it was joined and lifted by, the exchangers that were put there since, and a hump with what once steered it.</summary>
    private void HullBack(OutpostShell s)
    {
        const float deck = 7.65f;
        s.Lathed([V(3.6f, deck - 0.05f, 4.2f), V(3.6f, deck + 0.55f, 4.2f), V(3.6f, deck + 0.66f, 4.2f)], [1.05f, 1.05f, 0.95f], OutpostStuff.Hull, 32, true);
        s.Lathed([V(3.6f, deck + 0.66f, 4.2f), V(3.6f, deck + 0.4f, 4.2f)], [0.86f, 0.82f], OutpostStuff.Steel, 32, true, true);
        s.Lathed([V(3.6f, deck + 0.655f, 4.2f), V(3.6f, deck + 0.66f, 4.2f)], [0.95f, 0.86f], OutpostStuff.Steel, 32, true);
        // A cloth has been tied over it since, for the rain.
        s.Lathed([V(3.6f, deck + 0.42f, 4.2f), V(3.6f, deck + 0.62f, 4.2f), V(3.6f, deck + 0.78f, 4.2f)], [1.1f, 1.04f, 0.05f], OutpostStuff.Cloth, 24, true);
        s.Prism([new(3.1f, deck - 0.02f), new(5.3f, deck - 0.02f), new(5.1f, deck + 0.42f), new(4.8f, deck + 0.56f), new(3.6f, deck + 0.56f), new(3.3f, deck + 0.42f)], 11.2f, 14.4f, OutpostStuff.Hull, LanderPaint);
        s.Rounded(V(12.0f, deck + 0.02f, 3.0f), V(13.4f, deck + 0.3f, 3.12f), 0.05f, OutpostStuff.Tile);
        for (var i = 0; i < 2; i++)
        {
            var x = 6.2f + (2.35f * i);
            var at = Vector3.Zero;
            OutpostKit.In(s, new Matrix4x4(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x, deck, 3.6f, 1) * s.Frame, () => at = OutpostKit.Exchanger(s, 2.0f, 0.95f, 0.9f));
            // It gives off a little: warmth that nobody could take care of.
            if (i == 0)
            {
                smokes.Add(new OutpostSmoke(at, 0.3f, 0.32f));
            }

            s.Tube([V(x + 0.3f, deck + 0.3f, 3.6f), V(x + 0.3f, deck + 0.3f, 3.35f), V(x + 0.3f, deck - 0.05f, 3.2f)], 0.06f, OutpostStuff.Zinc, 8, true);
        }

        // Rails along both shoulders, that one held on to where nothing weighs anything; and by its ends the small nozzles that turned it.
        foreach (var isNorth in new[] { false, true })
        {
            var (z, sign) = isNorth ? (6.62f, 1) : (1.78f, -1);
            for (var x = 4.8f; x < 11 && s.Level < 2; x += 2.15f)
            {
                s.Tube([V(x, 7.2f, z), V(x, 7.27f, z + (sign * 0.13f)), V(x + 1.8f, 7.27f, z + (sign * 0.13f)), V(x + 1.8f, 7.2f, z)], 0.02f, OutpostStuff.Steel, 7, true);
            }

            foreach (var x in new[] { 1.7f, 14.3f })
            {
                Turner(s, V(x, 7.62f, isNorth ? 6.1f : 2.3f), sign);
            }
        }
    }

    /// <summary>A block of small nozzles that turned the lander while it still flew.</summary>
    private static void Turner(OutpostShell s, Vector3 at, int sign)
    {
        s.Box(at + V(-0.22f, -0.1f, -0.2f), at + V(0.22f, 0.26f, 0.2f), OutpostStuff.Hull, 0.05f, 0, 0.62f);
        foreach (var way in new[] { V(-1, 0, 0), V(1, 0, 0), V(0, 0, sign), V(0, 1, 0) })
        {
            var from = at + V(0, 0.1f, 0) + (way * 0.17f);
            s.Lathed([from, from + (way * 0.09f), from + (way * 0.2f)], [0.035f, 0.06f, 0.1f], OutpostStuff.Steel, 12, true);
            s.Lathed([from + (way * 0.2f), from + (way * 0.07f)], [0.095f, 0.03f], OutpostStuff.Black, 12, false, true);
        }
    }

    /// <summary>The four pods with what the lander's engines burned, high on its shoulders. The one in the south-west has been repaired with a plate of another coat.</summary>
    private static void Shoulders(OutpostShell s)
    {
        foreach (var isNorth in new[] { false, true })
        {
            foreach (var x in new[] { 2.75f, 13.25f })
            {
                Pod(s, x, isNorth);
            }
        }
    }

    /// <summary>One pod: its round housing between two end plates.</summary>
    private static void Pod(OutpostShell s, float x, bool isNorth)
    {
        var isMended = !isNorth && x < 8;
        Vector2 Z(float z, float y) => new(isNorth ? 8.4f - z : z, y);
        s.Prism([Z(1.35f, 6.95f), Z(0.35f, 6.95f), Z(-0.35f, 6.5f), Z(-0.62f, 5.9f), Z(-0.62f, 5.2f), Z(-0.2f, 4.95f), Z(0.55f, 4.95f)], x - 1.3f, x + 1.3f, OutpostStuff.Hull, isMended ? 0.62f : LanderPaint);
        foreach (var side in new[] { -1.32f, 1.24f })
        {
            s.Prism([Z(1.35f, 7.02f), Z(0.33f, 7.02f), Z(-0.41f, 6.54f), Z(-0.69f, 5.92f), Z(-0.69f, 5.15f), Z(-0.22f, 4.88f), Z(0.5f, 4.88f)], x + side, x + side + 0.08f, OutpostStuff.Hull, 0.62f);
        }

        if (s.IsFine)
        {
            // Its lids, that one fills and mends it by.
            foreach (var off in new[] { -0.55f, 0.55f })
            {
                s.Rounded(V(x + off - 0.3f, 5.3f, -0.02f), V(x + off + 0.3f, 5.8f, 0.012f), 0.07f, OutpostStuff.Hull, 0.005f, off < 0 ? 0.5f : 0.3f, false, isNorth ? Matrix4x4.CreateTranslation(0, 0, 9.02f) : new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, 2 * x, 0, -0.62f, 1));
            }
        }
    }

    /// <summary>The number it flew under, on the shoulder over the bay: somebody painted over it when it no longer belonged to anyone, and that did not last. And the marks by the points it was lifted in.</summary>
    private static void Marks(OutpostShell s)
    {
        var up = Vector3.Normalize(V(0, 3.0f, 1.6f));
        var before = s.Frame;
        // As one sees it from the yard: x to the right is toward the west.
        s.Frame = new Matrix4x4(-1, 0, 0, 0, 0, up.Y, up.Z, 0, 0, up.Z, -up.Y, 0, 10.9f, 4.25f + (0.008f * up.Z), 0.12f - (0.008f * up.Y), 1) * before;
        s.Stencil("LV-3407", 0.1f, 0.85f, 1.15f, 0.1f);
        if (s.Level < 2)
        {
            foreach (var (from, to, chance) in new[] { (V(2.55f, 0.6f, 0), V(5.2f, 1.36f, 0.006f), 0.5f), (V(3.4f, 1.3f, 0), V(6.15f, 2.2f, 0.006f), 0.62f), (V(-0.3f, 1.7f, 0), V(0.5f, 2.2f, 0.006f), 0.5f) })
            {
                s.Rounded(from, to, 0.02f, OutpostStuff.Hull, 0, chance);
            }
        }

        LanderName(s);
        ShoulderParts(s);
        foreach (var x in new[] { -1.0f, 6.6f })
        {
            // A lug that a crane took it by, and a ring of paint round it.
            s.Rod(V(x, 2.5f, -0.02f), V(x, 2.5f, 0.07f), 0.17f, OutpostStuff.Steel, 18);
            s.Tube([V(x - 0.09f, 2.5f, 0.05f), V(x - 0.09f, 2.52f, 0.2f), V(x + 0.09f, 2.52f, 0.2f), V(x + 0.09f, 2.5f, 0.05f)], 0.03f, OutpostStuff.Steel, 8);
            for (var i = 0; i < 4 && s.Level < 2; i++)
            {
                OutpostKit.In(s, Matrix4x4.CreateRotationZ(MathF.PI / 2 * i) * Matrix4x4.CreateTranslation(x, 2.5f, 0.004f) * s.Frame, () =>
                    s.Flat([V(0.26f, -0.12f, 0), V(0.36f, -0.12f, 0), V(0.36f, 0.12f, 0), V(0.26f, 0.12f, 0)], OutpostStuff.Mark, chance: 0.1f));
            }
        }

        s.Frame = before;
    }

    /// <summary>The wall that was laid in the open bay: thick, in layers, with round corners in its holes; and round it the bay's own rim, with its seal and what the door was held shut by.</summary>
    private static void BayWall(OutpostShell s, OutpostPlot plot)
    {
        var door = OutpostPlan.Doors.First(d => d.Of == "weigh");
        var doorAt = (door.XCm - plot.On.WestCm) / 100f;
        var (doorWide, doorHigh) = (door.WideCm / 100f, door.HighCm / 100f);
        // As one sees it from the yard: from the east to the west.
        const float low = -1f;
        OutpostHole[] holes = [Seen(doorAt, 0, doorWide, doorHigh), Seen(CounterAt, CounterUp, CounterWide, CounterHigh), Seen(3.1f, 1.45f, 0.8f, 0.6f)];
        var foot = V(BayEast, 0, InfillAt);
        s.Wall(foot + V(0, low, 0), -Vector3.UnitX, (BayEast - BayWest, BayHigh - low, InfillThick), (OutpostStuff.Printed, OutpostStuff.Lining), [.. holes.Select(h => h with { Up = h.Up - low })]);
        foreach (var hole in holes)
        {
            s.Hollow(foot + V(-hole.Along, hole.Up, 0), -Vector3.UnitX, -Vector3.UnitZ, new Vector2(hole.Wide, hole.High), hole.Wide > 2 ? 0.3f : 0.22f, InfillThick, OutpostStuff.Printed);
        }

        foreach (var x in new[] { BayWest, BayEast })
        {
            s.Box(V(x - 0.13f, -1f, -0.09f), V(x + 0.13f, BayHigh + 0.05f, InfillAt + 0.02f), OutpostStuff.Hull, 0.02f, 1, 0.62f);
            for (var y = 0.7f; y < BayHigh - 0.4f && s.IsFine; y += 0.85f)
            {
                s.Box(V(x - 0.07f, y, -0.16f), V(x + 0.07f, y + 0.24f, -0.08f), OutpostStuff.Steel, 0.02f, 1);
            }
        }

        s.Box(V(BayWest, BayHigh - 0.2f, -0.06f), V(BayEast, BayHigh + 0.08f, InfillAt + 0.03f), OutpostStuff.Hull, 0.02f, 0, 0.62f);
        s.Box(V(BayWest + 0.13f, BayHigh - 0.28f, -0.02f), V(BayEast - 0.13f, BayHigh - 0.2f, 0.06f), OutpostStuff.Black, 0.02f, 0);
        OutpostKit.In(s, Seat(3.1f), () => OutpostKit.Pane(s, 1.45f, 0.8f, 0.6f, -0.34f, 0));
        OutpostKit.In(s, Seat(doorAt), () => OutpostKit.Hatch(s, doorWide, doorHigh, InfillThick, 100));
        BayParts(s, Seat);

        OutpostHole Seen(float at, float up, float wide, float high) => new(BayEast - at - (wide / 2), up, wide, high);

        Matrix4x4 Seat(float at) => new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, at, 0, InfillAt, 1) * s.Frame;
    }

    // The door's line from its hinges to its front edge, as one sees it from the side: how far out, and how high. It stands so high and ends so near that whoever trades is seen past it from behind, with the counter and its lamp.
    private static readonly Vector2[] DoorLine = [new(0.02f, BayHigh + 0.42f), new(-2.6f, 4.28f), new(-3.7f, 4.14f), new(DoorEdge, 3.92f)];
    private const float DoorEdge = -4.3f;
    private const float DoorThick = 0.17f;

    /// <summary>The bay door, swung up on its hinges: tiles on what was its outer side, and under it the ribs that it was milled with. Two rams of its own hold it, and lamps have been hung in it.</summary>
    private void BayDoor(OutpostShell s)
    {
        s.Bent(DoorLine, BayWest + 0.05f, BayEast - 0.05f, DoorThick, OutpostStuff.Tile, OutpostStuff.Hull, 0.2f);
        DoorRibs(s);
        DoorHinges(s);
        Ram(s, BayWest + 0.4f);
        Ram(s, BayEast - 0.4f);

        DoorLamps(s);
    }

    // How high the door's under side is, so far out.
    private static float Under(float z)
    {
        var i = 0;
        while (i < 2 && z <= DoorLine[i + 1].X)
        {
            i++;
        }

        return float.Lerp(DoorLine[i].Y, DoorLine[i + 1].Y, (DoorLine[i].X - z) / (DoorLine[i].X - DoorLine[i + 1].X)) - DoorThick - 0.01f;
    }

    /// <summary>The ribs along and across, and a stronger one all round with the seal in it.</summary>
    private static void DoorRibs(OutpostShell s)
    {
        for (var x = BayWest + 0.15f; x < BayEast && s.Level < 2; x += 0.8375f)
        {
            var isEdge = x < BayWest + 0.3f || x > BayEast - 0.4f;
            for (var i = 0; i + 1 < DoorLine.Length; i++)
            {
                var (from, to) = (DoorLine[i] - new Vector2(0, DoorThick), DoorLine[i + 1] - new Vector2(0, DoorThick));
                s.Beam(V(x, from.Y - 0.06f, from.X), V(x, to.Y - 0.06f, to.X), isEdge ? 0.2f : 0.045f, isEdge ? 0.2f : 0.15f, OutpostStuff.Hull, 0.008f);
            }
        }

        DoorRibsAcross(s);
    }

    private static void DoorRibsAcross(OutpostShell s)
    {
        foreach (var z in new[] { -0.2f, -1.0f, -1.8f, -2.6f, -3.4f, DoorEdge + 0.1f })
        {
            var isEdge = z is > -0.3f or < -4f;
            s.Box(V(BayWest + 0.1f, Under(z) - (isEdge ? 0.14f : 0.12f), z - (isEdge ? 0.09f : 0.022f)), V(BayEast - 0.1f, Under(z) + 0.05f, z + (isEdge ? 0.09f : 0.022f)), OutpostStuff.Hull, 0.008f, 0, 0.2f);
        }

        s.Beam(V(BayWest + 0.2f, Under(DoorEdge + 0.1f) - 0.15f, DoorEdge + 0.1f), V(BayEast - 0.2f, Under(DoorEdge + 0.1f) - 0.15f, DoorEdge + 0.1f), 0.09f, 0.04f, OutpostStuff.Black, 0.01f);
    }

    /// <summary>Hinges as thick as a thigh, and out at the edge what the door was locked by.</summary>
    private static void DoorHinges(OutpostShell s)
    {
        for (var x = BayWest + 1.2f; x < BayEast && s.Level < 2; x += 2.9f)
        {
            s.Rod(V(x - 0.3f, BayHigh + 0.36f, -0.02f), V(x + 0.3f, BayHigh + 0.36f, -0.02f), 0.15f, OutpostStuff.Steel, 16);
            s.Box(V(x - 0.4f, BayHigh + 0.1f, -0.1f), V(x - 0.3f, BayHigh + 0.62f, 0.3f), OutpostStuff.Hull, 0.02f, 1, 0.62f);
            s.Box(V(x + 0.3f, BayHigh + 0.1f, -0.1f), V(x + 0.4f, BayHigh + 0.62f, 0.3f), OutpostStuff.Hull, 0.02f, 1, 0.62f);
            s.Rod(V(x - 0.09f, Under(DoorEdge + 0.2f) - 0.2f, DoorEdge + 0.28f), V(x + 0.09f, Under(DoorEdge + 0.2f) - 0.2f, DoorEdge + 0.28f), 0.05f, OutpostStuff.Steel, 10);
        }
    }

    /// <summary>The lamps that have been hung in the ribs, and what feeds them.</summary>
    private void DoorLamps(OutpostShell s)
    {
        foreach (var (number, x) in new (byte, float)[] { (1, CounterAt - 0.4f), (2, 13.0f) })
        {
            var hook = V(x, Under(-1.9f) - 0.1f, -1.9f);
            foreach (var side in new[] { -0.4f, 0.4f })
            {
                s.Rod(hook + V(side, 0.05f, 0), hook + V(side, -0.4f, 0), 0.012f, OutpostStuff.Steel, 6, true);
            }

            var at = OutpostKit.Bar(s, hook - V(0, 0.42f, 0), number, 1.3f);
            Light(number, OutpostLampSort.Hanging, at, -Vector3.UnitY, number == 1 ? 11 : 9, number == 1 ? 1.25f : 0.8f, number == 1);
        }

        // What feeds the lamps goes along the ribs.
        OutpostKit.Feed(s, [V(CounterAt - 0.4f, Under(-1.9f) - 0.14f, -1.95f), V(CounterAt + 2.3f, Under(-1.9f) - 0.15f, -1.95f), V(13.0f, Under(-1.9f) - 0.14f, -1.95f)], 0.016f);
        OutpostKit.Feed(s, [V(CounterAt + 2.3f, Under(-1.9f) - 0.15f, -1.95f), V(CounterAt + 2.3f, Under(-0.4f) - 0.15f, -0.4f), V(CounterAt + 2.3f, 3.68f, 0.05f), V(CounterAt + 2.3f, 3.5f, InfillAt - 0.07f)], 0.016f);
    }

    // How far before the wall the legs of the plan stand.
    private const float PostsAt = -4.7f;

    /// <summary>One of the door's own two rams, that hold it as they always did: from the bay's rim up to its ribs, at its end, so that nothing stands on the ground before the counter.</summary>
    private static void Ram(OutpostShell s, float x)
    {
        var (foot, head) = (V(x, 2.75f, -0.14f), V(x, Under(-2.9f) - 0.16f, -2.9f));
        var middle = Vector3.Lerp(foot, head, 0.55f);
        s.Box(V(x - 0.16f, 2.5f, -0.16f), V(x + 0.16f, 3.0f, -0.02f), OutpostStuff.Steel, 0.03f);
        s.Rod(V(x - 0.12f, foot.Y, foot.Z), V(x + 0.12f, foot.Y, foot.Z), 0.09f, OutpostStuff.Steel, 14);
        s.Rod(foot, middle, 0.1f, OutpostStuff.Composite, 18);
        s.Rod(Vector3.Lerp(foot, head, 0.52f), Vector3.Lerp(foot, head, 0.57f), 0.125f, OutpostStuff.Steel, 18);
        s.Rod(middle, head, 0.06f, OutpostStuff.Bright, 16);
        s.Box(head + V(-0.12f, -0.06f, -0.12f), head + V(0.12f, 0.14f, 0.12f), OutpostStuff.Steel, 0.03f);
    }

    /// <summary>One of the lander's long legs: out from the shoulder on an arm, down from the arm's knee, and on a foot that was cast into the first concrete they laid.</summary>
    private static void Leg(OutpostShell s, OutpostHouse house, bool isEast)
    {
        var x = (OutpostPlan.WeighPosts[isEast ? ^1 : 0] / 100f) - house.Corner.X;
        var foot = s.GroundAt(house.Corner.X + x, house.Corner.Z + PostsAt) - house.Floor;
        var side = isEast ? 1 : -1;
        var knee = V(x, 4.05f, PostsAt);
        var root = V(x - (side * 0.35f), 5.1f, 0.55f);
        // The arm: two plates with what draws it in between them.
        foreach (var off in new[] { -0.17f, 0.17f })
        {
            s.Beam(root + V(off, 0, 0), knee + V(off * 0.8f, 0, 0), 0.07f, 0.42f, OutpostStuff.Painted, 0.02f);
        }

        s.Beam(root, knee, 0.26f, 0.22f, OutpostStuff.Composite, 0.03f);
        s.Rod(root + V(-0.32f, 0, 0), root + V(0.32f, 0, 0), 0.2f, OutpostStuff.Painted, 18);
        s.Rod(knee + V(-0.26f, 0, 0), knee + V(0.26f, 0, 0), 0.23f, OutpostStuff.Painted, 20);
        // The strut under it, that took the landing.
        s.Rod(V(root.X, 4.0f, 0.4f), V(x, 3.05f, -3.6f), 0.07f, OutpostStuff.Steel, 12);
        s.Rod(V(x, 3.05f, -3.6f), V(x, 2.8f, PostsAt + 0.1f), 0.045f, OutpostStuff.Bright, 10);
        // The leg itself, and its foot.
        s.Rod(knee, V(x, foot + 1.55f, PostsAt), 0.165f, OutpostStuff.Composite, 20);
        s.Rod(V(x, foot + 1.5f, PostsAt), V(x, foot + 1.66f, PostsAt), 0.2f, OutpostStuff.Steel, 20);
        OutpostKit.Bellows(s, V(x, foot + 0.4f, PostsAt), V(x, foot + 1.52f, PostsAt), 0.135f);
        s.Lathed([V(x, foot + 0.42f, PostsAt), V(x, foot + 0.32f, PostsAt), V(x, foot + 0.2f, PostsAt), V(x, foot + 0.05f, PostsAt)], [0.13f, 0.2f, 0.5f, 0.56f], OutpostStuff.Painted, 24);
        s.Lathed([V(x, foot - 0.5f, PostsAt), V(x, foot + 0.07f, PostsAt), V(x, foot + 0.12f, PostsAt)], [0.64f, 0.64f, 0.5f], OutpostStuff.Printed, 24);
        OutpostKit.Feed(s, [root + V(side * 0.1f, -0.2f, 0), Vector3.Lerp(root, knee, 0.5f) - V(0, 0.36f, 0), knee + V(0, -0.35f, 0.2f), V(x, foot + 1.75f, PostsAt + 0.19f)], 0.022f);
        OutpostKit.In(s, OutpostShell.Standing(V(x, foot, PostsAt), 180 - (side * 50)) * s.Frame, () => OnLeg(s, knee.Y - foot));
        if (isEast && s.Level < 2)
        {
            OutpostKit.In(s, OutpostShell.Standing(V(x, foot, PostsAt), 180 + 25) * s.Frame, () => CastPlate(s));
        }
    }

    /// <summary>What is on a leg, from its foot and with z out from the hull: the clamps that its lines are held by, the block that it is filled and let down at.</summary>
    private static void OnLeg(OutpostShell s, float knee)
    {
        if (s.Level > 1)
        {
            return;
        }

        foreach (var y in new[] { 1.98f, knee - 0.62f })
        {
            s.Rod(V(0, y, 0), V(0, y + 0.07f, 0), 0.182f, OutpostStuff.Steel, 20);
            s.Box(V(-0.05f, y - 0.005f, 0.16f), V(0.05f, y + 0.075f, 0.23f), OutpostStuff.Steel, 0.008f);
            s.Rod(V(-0.065f, y + 0.035f, 0.205f), V(0.065f, y + 0.035f, 0.205f), 0.013f, OutpostStuff.Bright, 7);
        }

        // The block, with the line from the knee, and the cap that nobody has lost yet.
        s.Box(V(-0.085f, 2.12f, 0.12f), V(0.085f, 2.44f, 0.27f), OutpostStuff.Painted, 0.014f, 1, 0.3f);
        s.Rod(V(0, 2.2f, 0.26f), V(0, 2.2f, 0.33f), 0.03f, OutpostStuff.Steel, 12);
        s.Rod(V(0, 2.2f, 0.32f), V(0, 2.2f, 0.36f), 0.038f, OutpostStuff.Steel, 12);
        OutpostKit.Bolts(s, V(-0.055f, 2.39f, 0.27f), V(0.055f, 2.39f, 0.27f), 2, 0.012f);
        s.Tube([V(0.04f, 2.43f, 0.2f), V(0.04f, 2.6f, 0.215f), V(0.04f, knee - 0.7f, 0.2f), V(0.04f, knee - 0.2f, 0.16f)], 0.016f, OutpostStuff.Black, 7, true);
        // It was drawn from one plate and welded down its back; and a number, as there were four of them.
        OutpostKit.Weld(s, V(-0.166f, 1.7f, 0), V(-0.166f, knee - 0.25f, 0));
        s.Rounded(V(-0.07f, 1.72f, 0.12f), V(0.07f, 1.9f, 0.172f), 0.02f, OutpostStuff.Hull, 0.004f, 0.3f);
        s.Stencil("4", -0.027f, 1.76f, 0.1f, 0.3f, 0.174f);
    }

    /// <summary>What is seen of the bay through the door and over the counter: the hoops inside, the lashing rails in its floor, the racks with the buyer's cells, cases with samples, a desk, and a lamp over it.</summary>
    private void BayRoom(OutpostShell s)
    {
        const float t = InfillAt + InfillThick;
        var (west, east, back, high) = (5.6f, 14.9f, 8.1f, 3.35f);
        s.Flat([V(east, 0.01f, t), V(west, 0.01f, t), V(west, 0.01f, back), V(east, 0.01f, back)], OutpostStuff.Hull, chance: 0.9f);
        s.Flat([V(west, high, t), V(east, high, t), V(east, high, back), V(west, high, back)], OutpostStuff.Lining);
        s.Flat([V(east, 0, back), V(west, 0, back), V(west, high, back), V(east, high, back)], OutpostStuff.Lining);
        s.Flat([V(west, 0, back), V(west, 0, t), V(west, high, t), V(west, high, back)], OutpostStuff.Lining);
        s.Flat([V(east, 0, t), V(east, 0, back), V(east, high, back), V(east, high, t)], OutpostStuff.Lining);
        var lamp = V(9.6f, 2.75f, 3.0f);
        foreach (var side in new[] { -0.4f, 0.4f })
        {
            s.Rod(lamp + V(side, 0.6f, 0), lamp + V(side, 0, 0), 0.012f, OutpostStuff.Steel, 6, true);
        }

        // It leans toward the counter: there one counts what is laid down, and from the yard one sees that it is lit.
        OutpostFace face = default;
        OutpostKit.In(s, Matrix4x4.CreateRotationX(0.9f) * Matrix4x4.CreateTranslation(lamp) * s.Frame, () => face = OutpostKit.Bar(s, Vector3.Zero, 3, 1.3f));
        Light(3, OutpostLampSort.Room, face, -Vector3.UnitY, 10, 1.15f);
        if (s.Level > 1)
        {
            return;
        }

        foreach (var x in new[] { 8f, 11.4f })
        {
            s.Box(V(x - 0.1f, 0, back - 0.16f), V(x + 0.1f, high, back), OutpostStuff.Lining, 0.03f, 1);
            s.Box(V(x - 0.1f, high - 0.16f, t), V(x + 0.1f, high, back), OutpostStuff.Lining, 0.03f, 2);
        }

        for (var z = 1.6f; z < back; z += 1.5f)
        {
            s.Box(V(west, 0.01f, z), V(east, 0.03f, z + 0.12f), OutpostStuff.Bright, 0.004f, 0);
        }

        // The buyer's treasury: what the ore is paid with, each place shut, and bars drawn before all of it. How much there is only the buyer says.
        foreach (var (x, columns) in new[] { (6.0f, 6), (8.25f, 9), (11.65f, 6) })
        {
            OutpostKit.In(s, new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, x + (0.33f * columns), 0.12f, back - 0.5f, 1) * s.Frame, () => OutpostKit.ShutPlaces(s, columns, 6));
        }

        Desk(s);
        for (var x = 5.9f; x < east - 0.15f && s.Level < 2; x += 0.16f)
        {
            s.Rod(V(x, 0.1f, back - 0.95f), V(x, 2.9f, back - 0.95f), 0.014f, OutpostStuff.Steel, 6, true);
        }

        s.Box(V(5.7f, 2.9f, back - 1.0f), V(east - 0.1f, 2.98f, back - 0.9f), OutpostStuff.Steel, 0.01f, 0);
        Stand(s, true, V(12.35f, 0.02f, 5.3f), 8);
        Stand(s, true, V(12.4f, 0.2f, 5.28f), 3);
        Stand(s, true, V(12.3f, 0.38f, 5.3f), -6);
        Stand(s, false, V(13.3f, 0.02f, 5.2f), 88);
        Stand(s, false, V(13.3f, 0.32f, 5.24f), 95);
        Stand(s, false, V(11.0f, 0.02f, 6.2f), 80);
        Cask(s, V(13.9f, 0.02f, 3.4f));
        Cask(s, V(13.9f, 0.02f, 2.5f));
    }

    /// <summary>
    /// The lamp in the counter's hole, between the two who trade: it hangs under the upper edge and leans in toward whoever sells, so that it falls on hands, plate and face. The room's own lamp hangs behind that one's back, and the one under the
    /// door is too high up and too far out to come in to a face. It reaches no farther than it has to: each part of the picture that a lamp may reach costs, and here it hangs close before one's eyes.
    /// </summary>
    private void SellersLamp(OutpostShell s)
    {
        const float over = CounterUp + CounterHigh;
        var at = V(SellerAt, over - 0.3f, InfillAt + 0.33f);
        foreach (var side in new[] { -0.36f, 0.36f })
        {
            s.Rod(at + V(side, 0.32f, 0), at + V(side, 0, 0), 0.011f, OutpostStuff.Steel, 6, true);
        }

        OutpostFace face = default;
        OutpostKit.In(s, Matrix4x4.CreateRotationX(-SellersLampLeans) * Matrix4x4.CreateTranslation(at) * s.Frame, () => face = OutpostKit.Bar(s, Vector3.Zero, 21, 0.95f));
        var (sin, cos) = MathF.SinCos(SellersLampLeans);
        Light(21, OutpostLampSort.Hanging, face, Vector3.TransformNormal(V(0, -cos, sin), s.Frame), 1.9f, 0.36f, true, 30);
        OutpostKit.Feed(s, [at + V(0.3f, 0.03f, 0), at + V(0.42f, 0.27f, 0.08f), at + V(0.42f, 0.27f, 0.24f), at + V(0.42f, 0.7f, 0.26f)], 0.012f);
    }

    /// <summary>The buyer's desk behind the counter: a plate on two cases and a display.</summary>
    private static void Desk(OutpostShell s)
    {
        s.Box(V(7.1f, 0.72f, 2.3f), V(9.3f, 0.78f, 3.05f), OutpostStuff.Hull, 0.012f, 0, 0.55f);
        foreach (var x in new[] { 7.2f, 8.75f })
        {
            s.Rounded(V(x, 0, 2.4f), V(x + 0.45f, 0.72f, 2.95f), 0.05f, OutpostStuff.Composite, 0.015f, hasBack: true);
        }

        OutpostKit.In(s, new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, 0, 0, 0, 1) * s.Frame, () => OutpostKit.Display(s, V(-7.75f, 0.84f, -2.65f), 0.5f, 0.32f, 14, 0.3f));
    }

    /// <summary>A cask that isotopes travel in: thick, with ribs, and a lid with its bolts.</summary>
    private static void Cask(OutpostShell s, Vector3 at)
    {
        s.Lathed([at, at + V(0, 0.05f, 0), at + V(0, 0.8f, 0), at + V(0, 0.86f, 0)], [0.27f, 0.31f, 0.31f, 0.25f], OutpostStuff.Painted, 22);
        for (var y = 0.12f; y < 0.78f && s.Level < 2; y += 0.105f)
        {
            s.Lathed([at + V(0, y, 0), at + V(0, y + 0.018f, 0), at + V(0, y + 0.036f, 0)], [0.3f, 0.36f, 0.3f], OutpostStuff.Painted, 22, true);
        }

        for (var i = 0; i < 6 && s.IsFine; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 6);
            s.Rod(at + V(0.2f * cos, 0.85f, 0.2f * sin), at + V(0.2f * cos, 0.89f, 0.2f * sin), 0.022f, OutpostStuff.Steel, 6);
        }

        s.Tube([at + V(-0.1f, 0.86f, 0), at + V(-0.1f, 0.94f, 0), at + V(0.1f, 0.94f, 0), at + V(0.1f, 0.86f, 0)], 0.014f, OutpostStuff.Grip, 7);
    }

    /// <summary>The counter: a plate worn bright where ore is drawn over it, on it the chamber that says what the ore is and the reader that says what a cell holds; beside it the load plate that says what it weighs.</summary>
    private static void Counter(OutpostShell s)
    {
        const float half = CounterWide / 2;
        // In the hole, and out over the front: from inside to where the ore is put.
        s.Worn = 1;
        s.Box(V(CounterAt - half + 0.02f, 0.98f, -0.6f), V(CounterAt + half - 0.02f, 1.05f, InfillAt + 0.75f), OutpostStuff.Bright, 0.014f, 0);
        s.Worn = 0;
        s.Prism([new(InfillAt + 0.02f, -0.7f), new(-0.4f, -0.7f), new(-0.46f, 0.25f), new(-0.58f, 0.98f), new(InfillAt + 0.02f, 0.98f)], CounterAt - 1.85f, CounterAt + 1.85f, OutpostStuff.Printed);
        // The shutter that is let down at night, in its case over the hole.
        s.Prism([new(InfillAt + 0.02f, 2.5f), new(-0.12f, 2.56f), new(-0.16f, 2.8f), new(InfillAt + 0.02f, 2.88f)], CounterAt - half - 0.12f, CounterAt + half + 0.12f, OutpostStuff.Hull, 0.62f);
        foreach (var x in new[] { CounterAt - half, CounterAt + half - 0.07f })
        {
            s.Box(V(x, 1.05f, InfillAt - 0.05f), V(x + 0.07f, 2.54f, InfillAt + 0.06f), OutpostStuff.Steel, 0.008f, 1);
        }

        // From here on as the one sees it who sells: x to the right.
        var before = s.Frame;
        s.Frame = new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, CounterAt, 1.05f, 0, 1) * before;
        Assay(s);
        Reader(s);
        s.Frame = new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, 11.2f, 0, -0.6f, 1) * before;
        LoadPlate(s);
        s.Frame = before;
    }

    /// <summary>The chamber: a drum of thick steel that lies on its side, with a round door toward who sells, a lead-grey hood, fins for its warmth, and a display.</summary>
    private static void Assay(OutpostShell s)
    {
        const float x = -1.0f;
        s.Rounded(V(x - 0.36f, 0, -0.5f), V(x + 0.36f, 0.62f, 0.14f), 0.09f, OutpostStuff.Composite, 0.025f, hasBack: true);
        s.Lathed([V(x - 0.04f, 0.32f, 0.12f), V(x - 0.04f, 0.32f, 0.2f), V(x - 0.04f, 0.32f, 0.24f)], [0.25f, 0.25f, 0.2f], OutpostStuff.Steel, 28);
        s.Lathed([V(x - 0.04f, 0.32f, 0.238f), V(x - 0.04f, 0.32f, 0.25f)], [0.09f, 0.085f], OutpostStuff.Glass, 18);
        for (var i = 0; i < 6 && s.Level < 2; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 6);
            s.Rod(V(x - 0.04f + (0.21f * cos), 0.32f + (0.21f * sin), 0.2f), V(x - 0.04f + (0.21f * cos), 0.32f + (0.21f * sin), 0.265f), 0.028f, OutpostStuff.Bright, 8);
        }

        s.Tube([V(x + 0.17f, 0.22f, 0.22f), V(x + 0.19f, 0.22f, 0.3f), V(x + 0.19f, 0.42f, 0.3f), V(x + 0.17f, 0.42f, 0.22f)], 0.014f, OutpostStuff.Grip, 8);
        for (var at = x - 0.3f; at < x + 0.3f && s.IsFine; at += 0.04f)
        {
            s.Box(V(at, 0.61f, -0.44f), V(at + 0.01f, 0.72f, 0.02f), OutpostStuff.Zinc, 0, 2);
        }

        OutpostKit.Feed(s, [V(x - 0.2f, 0.5f, -0.5f), V(x - 0.2f, 0.7f, -0.62f), V(x - 0.25f, 1.6f, -0.66f), V(x - 0.25f, 2.3f, -0.7f)], 0.03f);
        // Its display stands beside it, turned to both.
        s.Rod(V(x + 0.68f, 0, -0.06f), V(x + 0.68f, 0.22f, -0.06f), 0.03f, OutpostStuff.Steel, 10);
        OutpostKit.Display(s, V(x + 0.68f, 0.22f, -0.02f), 0.42f, 0.27f, 12, 0.72f);
        // Trays with what is to be tried.
        for (var i = 0; i < 3; i++)
        {
            var tray = V(x + 0.62f + (0.17f * i), 0.002f, 0.3f);
            s.Lathed([tray, tray + V(0, 0.035f, 0)], [0.05f, 0.065f], OutpostStuff.Bright, 14, true);
            s.Lathed([tray + V(0, 0.034f, 0), tray + V(0, 0.012f, 0)], [0.062f, 0.045f], i == 1 ? OutpostStuff.Leather : OutpostStuff.Black, 14, false, true);
        }
    }

    /// <summary>The reader: four sockets in a slanting block, for the cells that one is paid with or comes with.</summary>
    private static void Reader(OutpostShell s)
    {
        const float x = 0.95f;
        s.Rounded(V(x - 0.4f, 0, -0.3f), V(x + 0.4f, 0.13f, 0.2f), 0.04f, OutpostStuff.Composite, 0.02f, hasBack: true);
        foreach (var at in new[] { -0.27f, -0.09f, 0.09f, 0.27f })
        {
            s.Rod(V(x + at, 0.12f, 0.0f), V(x + at, 0.15f, 0.0f), 0.062f, OutpostStuff.Steel, 16);
            s.Rod(V(x + at, 0.145f, 0.0f), V(x + at, 0.153f, 0.0f), 0.045f, OutpostStuff.Black, 14);
        }

        OutpostKit.Display(s, V(x, 0.17f, -0.2f), 0.5f, 0.14f, 20, 0.45f);
    }

    /// <summary>The plate that one sets down on what is to be weighed, with cells for the load in its corners; and its display on a post at the height of the eyes.</summary>
    private static void LoadPlate(OutpostShell s)
    {
        s.Rounded(V(-0.4f, -0.2f, -0.42f), V(0.4f, 0.03f, 0.42f), 0.02f, OutpostStuff.Painted, 0);
        s.Box(V(-0.42f, -0.14f, -0.42f), V(0.42f, 0.04f, 0.42f), OutpostStuff.Painted, 0.02f);
        s.Box(V(-0.38f, 0.04f, -0.38f), V(0.38f, 0.065f, 0.38f), OutpostStuff.Bright, 0.008f);
        s.Box(V(-0.06f, 0.0f, -0.52f), V(0.06f, 1.16f, -0.43f), OutpostStuff.Composite, 0.02f, 1);
        OutpostKit.Display(s, V(0, 1.12f, -0.4f), 0.36f, 0.2f, 16, 0.9f);
        OutpostKit.Feed(s, [V(0.03f, 0.2f, -0.52f), V(0.04f, 0.12f, -0.6f), V(0.3f, 0.02f, -0.62f), V(0.9f, 0.0f, -0.64f)], 0.018f);
    }
}
