using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // How far the pad's top is over the ground, and how far from its edge it is all of that; beyond the edge it goes down into the soil.
    private const float PadOver = 0.034f;
    private const float PadSunk = 0.16f;
    private const float PadRounds = 0.5f;

    // Half-way out from its middle a heap on the rim is still so much of its height.
    private const float LumpHalf = 0.55f;
    private const float LumpSide = 0.72f;

    // How far apart the pad's points are, on each level.
    private static readonly float[] PadCells = [0.4f, 0.8f, 1.6f];

    // Where it was poured: from west to east and from south to north, in metres. It goes in under the walls that stand on it.
    private static readonly (float West, float South, float East, float North)[] Pours =
    [
        (-18.4f, -29.9f, -9.4f, -9f), (-10f, -16.4f, 20.7f, -9.4f), (-6.8f, -10f, 2.6f, 8f), (-14.2f, 6.8f, 2.8f, 17.4f), (2f, 7.1f, 13f, 9.3f), (12f, 7f, 19.7f, 15f), (4.4f, -24.2f, 14.9f, -15.6f), (29.2f, 2.2f, 42.8f, 12.3f),
    ];

    // The ways that were laid in one pass of the machine, as wide as it was: from one place to the next, and how wide.
    private static readonly (Vector2 From, Vector2 To, float Half)[] Passes =
    [
        (new(-13.6f, 7.6f), new(-19.8f, 5f), 0.75f), (new(-19.8f, 5f), new(-21.5f, 5f), 0.85f), (new(-14.5f, 10.2f), new(-17.5f, 11.2f), 0.8f), (new(-17.5f, 11.2f), new(-17.4f, 11.2f), 2.1f), (new(18.6f, 8.3f), new(21.6f, 7.4f), 0.75f),
        (new(20.2f, -13.2f), new(27.4f, -15.6f), 0.8f), (new(27.4f, -15.4f), new(34f, -15.3f), 1.0f), (new(30.2f, -14f), new(30.3f, -14f), 2.1f),
    ];

    // The duct from the pad to the bank's mouth.
    internal static readonly Vector2[] BankWay = [new(10.4f, 8.9f), new(10f, 17.4f), new(10f, 28.9f)];

    /// <summary>
    /// The yard: what was poured under the first ship that came down here, and has been poured on to since, as far as anybody had use for it; it goes in under the walls, and at its edge down into the soil. Beside it there are only ways that have
    /// been trodden, with a covered duct across, and on the way out plates where it is soft; and over it all goes what the houses feed each other with.
    /// </summary>
    private void Yard() => Piece("yard", s =>
    {
        Pad(s);
        Rims(s);
        SoftPlaces(s);
        Hoses(s);
        Terraces(s);
        WayPost(s);
    });

    /// <summary>How far within the pad's edge a point is, in metres; less than nothing outside it. The edge is as uneven as what was poured by hand.</summary>
    internal static float WithinPad(float x, float z)
    {
        var most = float.NegativeInfinity;
        foreach (var (west, south, east, north) in Pours)
        {
            // Its corners are round.
            const float round = 0.9f;
            var (dx, dz) = (Math.Abs(x - ((west + east) / 2)) - ((east - west) / 2) + round, Math.Abs(z - ((south + north) / 2)) - ((north - south) / 2) + round);
            var outside = new Vector2(Math.Max(dx, 0), Math.Max(dz, 0)).Length() + Math.Min(Math.Max(dx, dz), 0) - round;
            most = Math.Max(most, -outside);
        }

        foreach (var (from, to, half) in Passes)
        {
            var share = Math.Clamp(Vector2.Dot(new Vector2(x, z) - from, to - from) / (to - from).LengthSquared(), 0, 1);
            most = Math.Max(most, half - Vector2.Distance(new(x, z), Vector2.Lerp(from, to, share)));
        }

        return most + (0.16f * MathF.Sin((1.9f * x) + (1.1f * MathF.Sin(0.9f * z)))) + (0.12f * MathF.Sin((2.7f * z) - (0.8f * x))) - 0.05f;
    }

    /// <summary>The pad as one skin over the ground: its U and V are the outpost's own metres, and how far under an edge it is says how near its rim one is.</summary>
    private static void Pad(OutpostShell s)
    {
        var cell = PadCells[s.Level];
        const float west = -20.8f;
        const float south = -31.2f;
        var (wide, deep) = ((int)MathF.Ceiling(65f / cell), (int)MathF.Ceiling(50f / cell));
        var points = new int[(wide + 1) * (deep + 1)];
        for (var row = 0; row < deep; row++)
        {
            for (var column = 0; column < wide; column++)
            {
                (int X, int Z)[] corners = [(column, row), (column, row + 1), (column + 1, row + 1), (column + 1, row)];
                if (corners.Any(c => WithinPad(west + (c.X * cell), south + (c.Z * cell)) > -0.05f))
                {
                    var (a, b, c, d) = (On(corners[0]), On(corners[1]), On(corners[2]), On(corners[3]));
                    s.Four(a, b, c, d, false);
                }
            }
        }

        int On((int X, int Z) at)
        {
            ref var known = ref points[(at.Z * (wide + 1)) + at.X];
            if (known == 0)
            {
                var (x, z) = (west + (at.X * cell), south + (at.Z * cell));
                var within = WithinPad(x, z);
                const float near = 0.3f;
                var normal = Vector3.Normalize(V(s.GroundAt(x - near, z) - s.GroundAt(x + near, z), 2 * near, s.GroundAt(x, z - near) - s.GroundAt(x, z + near)));
                known = 1 + s.Point(V(x, s.GroundAt(x, z) + PadTop(within), z), normal, Vector3.UnitX, new Vector2(x, z), OutpostStuff.Slab, 0.5f, 1 - Math.Clamp(within / 1.6f, 0, 1));
            }

            return known - 1;
        }
    }

    /// <summary>How far over the ground the pad's top is, so far within its edge.</summary>
    private static float PadTop(float within)
    {
        var share = Math.Clamp(within / PadRounds, -1, 1);
        return share > 0 ? float.Lerp(-0.02f, PadOver, MathF.Sqrt(share)) : (share * PadSunk) - 0.02f;
    }

    /// <summary>What has come in over the pad's rim since it was poured, where no feet go: low heaps of soil, and stones and broken bits of its own edge in them. Without that it ends like something cut out and laid down.</summary>
    private static void Rims(OutpostShell s)
    {
        const float cell = 0.55f;
        for (var i = 0; i < 119 * 91 && s.Level < 2; i++)
        {
            var on = new Vector2(-20.8f + (cell * ((i % 119) + By(0))), -31.2f + (cell * ((i / 119) + By(1))));
            var within = WithinPad(on.X, on.Y);
            if (Math.Abs(within) > 0.3f)
            {
                continue;
            }

            // What has come in lies on what was poured, just within its rim.
            var inward = Vector2.Normalize(new(WithinPad(on.X + 0.1f, on.Y) - WithinPad(on.X - 0.1f, on.Y), WithinPad(on.X, on.Y + 0.1f) - WithinPad(on.X, on.Y - 0.1f)));
            on += inward * (0.12f + (0.25f * By(2)) - within);
            if (OutpostHappened.Feet(on.X, on.Y) < 0.65 || !OutpostPlan.HasRoom(100 * on.X, 100 * on.Y, 50))
            {
                continue;
            }

            // One that lies all under what was poured is seen by nobody.
            var (wide, high) = (0.12f + (0.24f * By(3)), 0.015f + (0.02f * By(4)));
            within = WithinPad(on.X, on.Y);
            if (high > PadTop(within) || LumpSide * high > PadTop(within - (LumpHalf * wide)))
            {
                Lump(s, on, wide, high, true, i);
            }

            for (var k = 0; k < (int)(3.2f * By(4)) && s.IsFine; k++)
            {
                var beside = on + (0.5f * new Vector2(By(5 + k) - 0.5f, By(8 + k) - 0.5f));
                var size = 0.018f + (0.08f * MathF.Pow(By(11 + k), 4));
                Lump(s, beside, size, 0.015f + (0.5f * size), false, i + (7 * k));
            }

            float By(int row) => (float)HighlandStone.Chance((i * 16) + row, 7_901);
        }
    }

    /// <summary>One of them, soil or a bit of what was poured: low, out of true, and with its foot in the ground.</summary>
    private static void Lump(OutpostShell s, Vector2 at, float wide, float high, bool isSoil, int number)
    {
        var (sides, rim) = isSoil ? (9, 0.84f) : (5, 0f);
        var turn = (float)HighlandStone.Chance(number, 7_903);
        var top = s.Point(V(at.X, s.GroundAt(at.X, at.Y) + high, at.Y), Vector3.UnitY, Vector3.UnitX, at, OutpostStuff.Slab, 0.5f, rim);
        foreach (var (share, up) in new[] { (LumpHalf, LumpSide), (1f, -0.5f) })
        {
            for (var k = 0; k < sides; k++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * (k + turn) / sides);
                var far = wide * share * (0.7f + (0.5f * (float)HighlandStone.Chance((number * 16) + k, 7_907)));
                var on = at + (far * new Vector2(cos, sin));
                s.Point(V(on.X, s.GroundAt(on.X, on.Y) + (up * high), on.Y), Vector3.Normalize(V(cos * high, 1.6f * wide, sin * high)), Vector3.UnitX, on, OutpostStuff.Slab, 0.5f, rim);
            }
        }

        for (var k = 0; k < sides; k++)
        {
            var (a, b) = (top + 1 + k, top + 1 + ((k + 1) % sides));
            s.Three(top, b, a);
            s.Four(a, b, b + sides, a + sides, false);
        }
    }

    /// <summary>Plates of hull that have been laid down over what is soft: up the way from the gate one for each low step, and from door to door where many go.</summary>
    private static void SoftPlaces(OutpostShell s)
    {
        var way = OutpostPlan.Way;
        for (var i = 1; i < 3; i++)
        {
            var (from, to) = (new Vector2(way[i].XCm, way[i].ZCm) / 100, new Vector2(way[i + 1].XCm, way[i + 1].ZCm) / 100);
            var along = Vector2.Normalize(to - from);
            var aside = new Vector2(-along.Y, along.X);
            for (var (at, k) = (i == 1 ? 0.4f : 0.3f, 0); at < Vector2.Distance(from, to) - 4; at += 1.55f, k++)
            {
                var middle = from + (along * at);
                var (left, right) = (middle - (aside * 1.8f), middle + (aside * 1.75f));
                s.Worn = 1;
                s.Beam(V(left.X, s.GroundAt(left.X, left.Y) - 0.035f, left.Y), V(right.X, s.GroundAt(right.X, right.Y) - 0.035f, right.Y), k % 3 == 1 ? 0.62f : 0.34f, 0.12f, k % 3 == 1 ? OutpostStuff.Hull : OutpostStuff.Composite, 0.02f, chance: (float)HighlandStone.Chance((4 * i) + k, 781));
                s.Worn = 0;
            }
        }

        DuctOver(s, new(9.2f, -9.4f), new(13.6f, 7.2f));
        DuctToBank(s);
    }

    /// <summary>The bank's own line goes straight to it: one that follows that stands before the mouth.</summary>
    private static void DuctToBank(OutpostShell s)
    {
        for (var i = 0; i + 1 < BankWay.Length; i++)
        {
            var (from, to) = (BankWay[i], BankWay[i + 1]);
            var turn = 0.62f * Vector2.Normalize(to - from);
            DuctOver(s, from + (i > 0 ? turn : default), to - (i + 2 < BankWay.Length ? turn : default));
            if (i > 0)
            {
                Well(s, from, MathF.Atan2(turn.X, turn.Y));
            }
        }
    }

    /// <summary>
    /// A duct that was dug across the soft yard, for what bunk-north is fed with: lid against lid from the one pad to the other, so that one walks on it dry; every third is a grating that water goes down by. It lies in the soil, with its two rims
    /// hardly over that.
    /// </summary>
    private static void DuctOver(OutpostShell s, Vector2 from, Vector2 to)
    {
        const float half = 0.42f;
        var length = Vector2.Distance(from, to);
        var along = (to - from) / length;
        var count = (int)(length / 1.18f);
        for (var i = 0; i < count; i++)
        {
            var at = from + (along * length * ((i + 0.5f) / count));
            var deep = (length / count / 2) - 0.008f;
            var number = i;
            OutpostKit.In(s, Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateRotationY(MathF.Atan2(along.X, along.Y)) * Leaning(s, at, 0), () => DuctLid(s, half, deep, number));
        }
    }

    /// <summary>Half-way along the duct there is a pit under it, with a lid that is lifted by two rings.</summary>
    private static void Well(OutpostShell s, Vector2 at, float turns) => OutpostKit.In(s, Matrix4x4.CreateRotationY(turns) * Leaning(s, at, 0), () =>
    {
        s.Box(V(-0.62f, -0.14f, -0.62f), V(0.62f, 0.026f, 0.62f), OutpostStuff.Zinc, 0.012f);
        s.Worn = 1;
        s.Box(V(-0.55f, 0f, -0.55f), V(0.55f, 0.036f, 0.55f), OutpostStuff.Hull, 0.008f, chance: 0.75f);
        s.Worn = 0;
        foreach (var x in s.IsFine ? new[] { -0.4f, 0.4f } : [])
        {
            s.Box(V(x - 0.02f, 0.03f, -0.07f), V(x + 0.02f, 0.0375f, 0.07f), OutpostStuff.Black, 0.003f);
        }
    });

    /// <summary>One length of the duct: its two rims, and between them a lid with two holes to lift it by, or a grating over the dark.</summary>
    private static void DuctLid(OutpostShell s, float half, float deep, int number)
    {
        foreach (var side in new[] { -1, 1 })
        {
            s.Box(V((side * (half + 0.035f)) - 0.035f, -deep - 0.008f, -0.12f), V((side * (half + 0.035f)) + 0.035f, deep + 0.008f, 0.03f), OutpostStuff.Zinc, 0.006f, 1);
        }

        if (number % 3 != 1)
        {
            s.Worn = 1;
            s.Box(V(-half, -deep, -0.1f), V(half, deep, 0.022f), OutpostStuff.Hull, 0.006f, 1, (float)HighlandStone.Chance(number, 788));
            s.Worn = 0;
            foreach (var y in s.IsFine ? new[] { -deep + 0.14f, deep - 0.14f } : [])
            {
                s.Box(V(-0.075f, y - 0.018f, 0f), V(0.075f, y + 0.018f, 0.0235f), OutpostStuff.Black, 0.004f);
            }

            return;
        }

        s.Box(V(-half, -deep, -0.12f), V(half, deep, 0.008f), OutpostStuff.Black, 0);
        for (var y = -deep + 0.02f; y < deep - 0.02f && s.Level < 2; y += s.IsFine ? 0.05f : 0.1f)
        {
            s.Box(V(-half, y, 0f), V(half, y + 0.012f, 0.026f), OutpostStuff.Zinc, 0);
        }
    }

    /// <summary>The frame of what lies on the ground and leans as that does, so far over it.</summary>
    private static Matrix4x4 Leaning(OutpostShell s, Vector2 at, float over)
    {
        var (east, north) = ((s.GroundAt(at.X + 0.4f, at.Y) - s.GroundAt(at.X - 0.4f, at.Y)) / 0.8f, (s.GroundAt(at.X, at.Y + 0.4f) - s.GroundAt(at.X, at.Y - 0.4f)) / 0.8f);
        var right = Vector3.Normalize(V(1, east, 0));
        var up = Vector3.Normalize(Vector3.Cross(V(0, north, 1), right));
        var ahead = Vector3.Cross(right, up);
        return new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, ahead.X, ahead.Y, ahead.Z, 0, at.X, s.GroundAt(at.X, at.Y) + over, at.Y, 1);
    }

    /// <summary>What lies over the yard: thick lines for power and thin ones for water, side by side as they were first laid out for a week; and where crawlers cross them, a ramp of two halves over them.</summary>
    private static void Hoses(OutpostShell s)
    {
        Vector2[] main = [new(-20.2f, 3.3f), new(-16.8f, 1.2f), new(-10.6f, -0.6f), new(-3.4f, -2.2f), new(3.6f, -4.4f), new(8.2f, -10.4f), new(9.9f, -17.2f), new(8.7f, -23.2f)];
        Vector2[] east = [new(3.6f, -4.4f), new(10.6f, -1.2f), new(18.4f, 1.9f), new(21.2f, 2.2f), new(22.55f, 3.02f)];
        foreach (var (line, off, radius) in new (Vector2[], float, float)[] { (main, 0, 0.034f), (main, 0.11f, 0.034f), (main, -0.13f, 0.022f), (east, 0.05f, 0.03f), (east, -0.07f, 0.02f) })
        {
            Lying(s, line, off, radius);
        }

        // Each ends in a box at the wall of what it feeds; out of the wall one sees it no more.
        foreach (var (at, turns) in new[] { (new Vector2(-20.41f, 3.3f), 90f), (new Vector2(8.7f, -23.41f), 0f), (new Vector2(22.55f, 3.21f), 180f) })
        {
            OutpostKit.In(s, OutpostShell.Standing(V(at.X, s.GroundAt(at.X, at.Y), at.Y), turns) * s.Frame, () => LineBox(s));
        }

        // Where two went apart there is one more, on the ground.
        OutpostKit.In(s, Matrix4x4.CreateRotationY(0.5f) * Leaning(s, new(3.7f, -4.35f), 0), () => s.Rounded(V(-0.4f, -0.36f, 0), V(0.4f, 0.36f, 0.2f), 0.08f, OutpostStuff.Hull, 0.03f, 0.62f, true, new Matrix4x4(1, 0, 0, 0, 0, 0, -1, 0, 0, 1, 0, 0, 0, 0, 0, 1)));

        foreach (var (at, turns) in new[] { (new Vector2(9.0f, -13.2f), 1.35f), (new Vector2(-3.4f, -2.2f), 1.25f) })
        {
            // Each half is a wedge whose thin edge lies on the pad.
            OutpostKit.In(s, Matrix4x4.CreateRotationY(turns) * Leaning(s, at, PadOver), () =>
            {
                foreach (var side in new[] { -1, 1 })
                {
                    s.Plate([V(side * 0.66f, 0.004f, 1.5f * side), V(side * 0.66f, 0.004f, -1.5f * side), V(side * 0.01f, 0.115f, -1.5f * side), V(side * 0.01f, 0.115f, 1.5f * side)], 0.1f, OutpostStuff.Composite);
                }
            });
        }
    }

    /// <summary>What lines go in to a house by: a low box with its lid, and a collar for each of the three toward the yard, which is +z.</summary>
    private static void LineBox(OutpostShell s)
    {
        s.Box(V(-0.36f, -0.4f, -0.2f), V(0.36f, 0.3f, 0.12f), OutpostStuff.Printed, 0.03f, 0);
        s.Box(V(-0.39f, 0.3f, -0.2f), V(0.39f, 0.35f, 0.15f), OutpostStuff.Hull, 0.012f, 0, 0.62f);
        foreach (var x in s.Level < 2 ? new[] { -0.13f, 0f, 0.13f } : [])
        {
            s.Rod(V(x, 0.05f, 0.1f), V(x, 0.05f, 0.18f), 0.055f, OutpostStuff.Steel, 12);
        }
    }

    /// <summary>A line that lies on the ground, from place to place, so far aside, and never quite straight.</summary>
    private static void Lying(OutpostShell s, Vector2[] line, float off, float radius)
    {
        List<Vector3> points = [];
        var step = s.Level switch { 0 => 0.5f, 1 => 1.2f, _ => 3f };
        for (var i = 0; i + 1 < line.Length; i++)
        {
            var (from, to) = (line[i], line[i + 1]);
            var count = Math.Max(1, (int)(Vector2.Distance(from, to) / step));
            for (var k = 0; k < count + (i + 2 == line.Length ? 1 : 0); k++)
            {
                // A line drawn softly through its places.
                var (before, after) = (line[Math.Max(i - 1, 0)], line[Math.Min(i + 2, line.Length - 1)]);
                var p = Softly(before, from, to, after, k / (float)count);
                var way = Vector2.Normalize(to - from);
                var drift = off + (0.09f * MathF.Sin((0.9f * p.X) + (30 * off))) + (0.06f * MathF.Sin((1.7f * p.Y) + (50 * off)));
                p += drift * new Vector2(-way.Y, way.X);
                points.Add(V(p.X, s.GroundAt(p.X, p.Y) + (WithinPad(p.X, p.Y) > 0.3f ? PadOver : 0) + (0.7f * radius), p.Y));
            }
        }

        s.Tube(points, radius, OutpostStuff.Black, 7, true);
        for (var i = 6; i < points.Count - 1 && s.IsFine; i += 17)
        {
            s.Rod(points[i], Vector3.Lerp(points[i], points[i + 1], 0.45f), radius + 0.014f, OutpostStuff.Steel, 8);
        }
    }

    /// <summary>A point between two others, on a line that goes softly on from the one before them to the one after.</summary>
    private static Vector2 Softly(Vector2 before, Vector2 from, Vector2 to, Vector2 after, float share)
    {
        var (first, second) = ((to - before) / 2, (after - from) / 2);
        var (squared, cubed) = (share * share, share * share * share);
        return (((2 * cubed) - (3 * squared) + 1) * from) + ((cubed - (2 * squared) + share) * first) + (((3 * squared) - (2 * cubed)) * to) + ((cubed - squared) * second);
    }

    /// <summary>The low walls along the yard's edges, stepped down with the ground: the machine laid them, and on them one sits, on lids of what the lander was lined with.</summary>
    private static void Terraces(OutpostShell s)
    {
        foreach (var wall in OutpostPlan.Terraces)
        {
            var isAlongX = wall.WideCm > wall.DeepCm;
            var length = Math.Max(wall.WideCm, wall.DeepCm) / 100f;
            var count = Math.Max(1, (int)MathF.Round(length / 1.8f));
            for (var i = 0; i < count; i++)
            {
                var (from, to) = (length * i / count, (length * (i + 1) / count) - 0.02f);
                var (west, south) = (wall.WestCm / 100f, wall.SouthCm / 100f);
                var least = isAlongX ? V(west + from, 0, south) : V(west, 0, south + from);
                var most = isAlongX ? V(west + to, 0, wall.NorthCm / 100f) : V(wall.EastCm / 100f, 0, south + to);
                var ground = Math.Max(s.GroundAt(least.X, least.Z), s.GroundAt(most.X, most.Z));
                s.Box(least with { Y = ground - 0.9f }, most with { Y = ground + (OutpostPlan.TerraceCm / 100f) }, OutpostStuff.Printed, 0.05f, isAlongX ? 0 : 2);
                s.Box(least + V(-0.03f, ground + (OutpostPlan.TerraceCm / 100f), -0.03f), most + V(0.03f, ground + (OutpostPlan.TerraceCm / 100f) + 0.06f, 0.03f), OutpostStuff.Composite, 0.02f, isAlongX ? 0 : 2);
            }
        }
    }
}
