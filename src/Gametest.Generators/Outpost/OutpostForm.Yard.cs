using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    private static readonly int[] TarpCells = [34, 14, 5];

    /// <summary>The board with the orders: planks between two posts under a roof of its own, paper on it, a lamp over it, and a bench beside it for who waits.</summary>
    private void Board() => Piece("board", s =>
    {
        var roof = OutpostPlan.Roofs.First(r => r.Of == "board");
        var on = OutpostPlan.Plot("board").On;
        var stand = OutpostPlan.Stands.First(p => p.Name == "board");
        var foot = s.GroundAt(stand.XCm / 100.0, stand.ZCm / 100.0);
        s.Frame = Matrix4x4.CreateTranslation(on.WestCm / 100f, foot, on.SouthCm / 100f);
        var w = on.WideCm / 100f;
        foreach (var x in new[] { 0.11f, w - 0.11f })
        {
            s.Box(V(x - 0.16f, -0.7f, 0.05f), V(x + 0.16f, 0.14f, 0.45f), OutpostStuff.Moulded, 0.02f);
            s.Box(V(x - 0.08f, 0.1f, 0.42f), V(x + 0.08f, 2.62f, 0.58f), OutpostStuff.Beam, 0.014f, 1);
            s.Beam(V(x, 2.5f, 0.6f), V(x, 2.34f, -1.6f), 0.09f, 0.13f, OutpostStuff.Beam, 0.01f);
            s.Beam(V(x, 1.75f, 0.46f), V(x, 2.36f, -0.25f), 0.08f, 0.09f, OutpostStuff.Beam, 0.01f);
        }

        var (west, east) = ((roof.Over.WestCm - on.WestCm) / 100f, (roof.Over.EastCm - on.WestCm) / 100f);
        var (south, north) = ((roof.Over.SouthCm - on.SouthCm) / 100f, (roof.Over.NorthCm - on.SouthCm) / 100f);
        s.Roof(V(east, 2.4f, south), V(west, 2.4f, south), V(west, 2.86f, north), V(east, 2.86f, north), 0.06f, OutpostStuff.Timber);
        // The planks, a frame round them, and a shelf below for what is put down while one reads.
        for (var y = 0.86f; y < 2.1f; y += 0.205f)
        {
            s.Box(V(0.19f, y, 0.38f), V(w - 0.19f, y + 0.195f, 0.42f), OutpostStuff.Beam, 0.008f, 0);
        }

        s.Box(V(0.15f, 0.78f, 0.24f), V(w - 0.15f, 0.83f, 0.44f), OutpostStuff.Beam, 0.01f, 0);
        s.Box(V(0.15f, 2.1f, 0.33f), V(w - 0.15f, 2.17f, 0.44f), OutpostStuff.Beam, 0.01f, 0);
        Papers(s, w);
        OutpostKit.In(s, new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, w / 2, 2.38f, 0.36f, 1) * s.Frame, () => Light(6, OutpostLampSort.Hanging, OutpostKit.WallLamp(s, 6, 0.62f), V(0, -1, 0.25f), 8, 0.42f, true));
        Bench(s, "bench", 0.46f);
    });

    /// <summary>What hangs on the board: a few sheets, one large, some of them old and curled, with a clip each. None of it can be read, and none of it has to be.</summary>
    private static void Papers(OutpostShell s, float w)
    {
        if (s.Level > 1)
        {
            return;
        }

        var (x, number) = (0.4f, 0);
        while (x < w - 0.5f)
        {
            x += Paper(s, x, number) + 0.09f + (0.12f * (float)HighlandStone.Chance(8 * number, 411));
            number++;
        }
    }

    /// <summary>One of them, or an empty place where one has been taken down.</summary>
    /// <returns>How wide it is.</returns>
    private static float Paper(OutpostShell s, float x, int number)
    {
        double Chance(int row) => HighlandStone.Chance((number * 8) + row, 411);
        // The fifth is the foundry's order.
        var isLarge = number == 4;
        var (wide, high) = isLarge ? (0.46f, 0.62f) : (0.2f + (0.09f * (float)Chance(1)), 0.27f + (0.1f * (float)Chance(2)));
        if (Chance(4) <= 0.18 && !isLarge)
        {
            return wide;
        }

        var top = isLarge ? 1.94f : 1.96f - (0.42f * (float)Chance(3));
        var (curls, own) = isLarge ? (0.004f, 1f) : (0.05f * (float)Chance(6), 0.1f + (0.75f * (float)Chance(7)));
        OutpostKit.In(s, Matrix4x4.CreateRotationZ(0.09f * (float)(Chance(5) - 0.5)) * Matrix4x4.CreateTranslation(x + (wide / 2), top, 0.376f) * s.Frame, () => Sheet(s, wide, high, curls, own));
        return wide;
    }

    /// <summary>A sheet of paper that hangs from its upper edge and curls at its lower.</summary>
    private static void Sheet(OutpostShell s, float wide, float high, float curls, float chance)
    {
        var steps = s.IsFine ? 6 : 1;
        var first = -1;
        for (var i = 0; i <= steps; i++)
        {
            var share = i / (float)steps;
            var z = -0.002f - (curls * share * share);
            var lean = Vector3.Normalize(V(0, -2 * curls * share / high, -1));
            var low = s.Point(V(wide / 2, -high * share, z), lean, -Vector3.UnitX, new Vector2(0, 1 - share), OutpostStuff.Paper, chance, 1);
            s.Point(V(-wide / 2, -high * share, z), lean, -Vector3.UnitX, new Vector2(1, 1 - share), OutpostStuff.Paper, chance, 1);
            if (first >= 0)
            {
                s.Four(low, low + 1, first + 1, first, false);
            }

            first = low;
        }

        s.Box(V(-0.03f, -0.018f, -0.014f), V(0.03f, 0.012f, 0), OutpostStuff.Steel, 0.003f);
    }

    /// <summary>A bench of two planks on blocks, its middle worn by those who wait.</summary>
    private static void Bench(OutpostShell s, string of, float high)
    {
        var on = OutpostPlan.Solids.First(o => o.Of == of).On;
        var before = s.Frame;
        var (x, z) = ((on.WestCm + on.EastCm) / 200f, (on.SouthCm + on.NorthCm) / 200f);
        s.Frame = Matrix4x4.CreateTranslation(x, s.GroundAt(x, z), z);
        var (half, deep) = (on.WideCm / 200f, on.DeepCm / 200f);
        foreach (var side in new[] { -half + 0.3f, half - 0.3f })
        {
            s.Box(V(side - 0.09f, -0.4f, -deep + 0.03f), V(side + 0.09f, high - 0.05f, deep - 0.03f), OutpostStuff.Moulded, 0.02f, 1);
        }

        s.Worn = 1;
        s.Box(V(-half, high - 0.055f, -deep), V(half, high, -0.012f), OutpostStuff.Beam, 0.014f, 0);
        s.Box(V(-half + 0.03f, high - 0.055f, 0.012f), V(half - 0.02f, high - 0.003f, deep), OutpostStuff.Beam, 0.014f, 0);
        s.Worn = 0;
        s.Frame = before;
    }

    /// <summary>What has been put down round the yard, by those who live here.</summary>
    private void Things()
    {
        Piece("things-west", s =>
        {
            Seats(s);
            Tank(s);
            Bin(s);
            Stacks(s);
            Coil(s, V(-17.45f, s.GroundAt(-17.4, -14.5) + 1.5f, -14.52f), 0.24f);
        });
        Piece("things-east", s =>
        {
            Sled(s);
            Casks(s);
            Exchangers(s);
        });
        Piece("hut", Hut);
        Piece("things-south", Peat);
    }

    /// <summary>Crates of those who go out, put down in the yard where the way in is, under no roof: they are to be fetched soon.</summary>
    private void Stacks(OutpostShell s)
    {
        s.Frame = OnGround(s, Lies("stack"), -8);
        foreach (var x in new[] { -0.5f, 0f, 0.5f })
        {
            s.Box(V(x - 0.05f, -0.05f, -1.15f), V(x + 0.05f, 0.1f, 1.15f), OutpostStuff.Composite, 0.008f, 2);
        }

        for (var z = -1.15f; z < 1.05f; z += 0.2f)
        {
            s.Box(V(-0.6f, 0.1f, z), V(0.6f, 0.125f, z + 0.15f), OutpostStuff.Composite, 0.005f, 0);
        }

        foreach (var (form, x, y, z, turn) in new[]
                 {
                     ("heavy", 0f, 0f, -0.8f, 2f), ("heavy", 0.02f, 0.18f, -0.78f, -3f), ("crate", -0.2f, 0.36f, -0.8f, 5f), ("crate", -0.28f, 0f, -0.2f, 88f), ("crate", 0.28f, 0f, -0.18f, 93f), ("crate", 0.02f, 0.3f, -0.2f, 80f),
                     ("crate", -0.26f, 0f, 0.42f, 90f), ("crate", 0.3f, 0f, 0.44f, 84f), ("heavy", 0.02f, 0.3f, 0.45f, -4f), ("crate", 0.25f, 0.48f, 0.47f, 10f),
                 })
        {
            Stand(s, form, V(x, 0.125f + y, z), turn);
        }

        s.Frame = Matrix4x4.Identity;
    }

    private static Matrix4x4 OnGround(OutpostShell s, OutpostArea on, float turnDegrees = 0)
    {
        var (x, z) = ((on.WestCm + on.EastCm) / 200f, (on.SouthCm + on.NorthCm) / 200f);
        // It lies along the ground as this rises under it, from end to end and from side to side.
        var (halfX, halfZ) = (on.WideCm / 200f, on.DeepCm / 200f);
        var right = Vector3.Normalize(V(2 * halfX, s.GroundAt(x + halfX, z) - s.GroundAt(x - halfX, z), 0));
        var up = Vector3.Normalize(Vector3.Cross(V(0, s.GroundAt(x, z + halfZ) - s.GroundAt(x, z - halfZ), 2 * halfZ), right));
        var ahead = Vector3.Cross(right, up);
        var high = ((s.GroundAt(x + halfX, z) + s.GroundAt(x - halfX, z) + s.GroundAt(x, z + halfZ) + s.GroundAt(x, z - halfZ)) / 4) + SlabOver;
        return Matrix4x4.CreateRotationY(turnDegrees * MathF.PI / 180) * new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, ahead.X, ahead.Y, ahead.Z, 0, x, high, z, 1);
    }

    private static OutpostArea Lies(string of) => OutpostPlan.Solids.First(o => o.Of == of).On;

    /// <summary>Two round tanks out of the lander's belly, in the cradle they flew in: they held what its engines burned, and hold the power house's cooling water now.</summary>
    private static void Tank(OutpostShell s)
    {
        s.Frame = OnGround(s, Lies("tank"));
        s.Box(V(-0.7f, -0.4f, -0.42f), V(0.7f, 0.22f, 0.42f), OutpostStuff.Printed, 0.04f, 0);
        foreach (var x in new[] { -0.36f, 0.36f })
        {
            const float radius = 0.44f;
            const int rings = 10;
            var middle = V(x, 0.78f, 0);
            s.Lathed([.. Enumerable.Range(0, rings + 1).Select(i => middle - V(0, radius * MathF.Cos(MathF.PI * i / rings), 0))], [.. Enumerable.Range(0, rings + 1).Select(i => Math.Max(radius * MathF.Sin(MathF.PI * i / rings), 0.02f))], OutpostStuff.Hull, 24);
            // The band that it is held by, and the ring where its halves were joined.
            s.Lathed([middle - V(0, 0.03f, 0), middle + V(0, 0.03f, 0)], [radius + 0.025f, radius + 0.025f], OutpostStuff.Steel, 24);
            s.Rod(middle + V(0, radius - 0.02f, 0), middle + V(0, radius + 0.09f, 0), 0.07f, OutpostStuff.Steel, 12);
            foreach (var z in new[] { -0.3f, 0.3f })
            {
                s.Beam(V(x * 1.7f, 0.2f, z * 1.2f), middle + V(0, 0, z * 1.45f), 0.05f, 0.05f, OutpostStuff.Steel, 0.008f);
            }
        }

        s.Tube([V(-0.36f, 1.3f, 0), V(-0.3f, 1.38f, 0), V(0.3f, 1.38f, 0), V(0.36f, 1.3f, 0)], 0.028f, OutpostStuff.Zinc, 8, true);
        s.Tube([V(-0.36f, 0.4f, 0), V(-0.36f, 0.27f, -0.2f), V(-0.95f, 0.2f, -0.3f), V(-0.95f, 0.2f, -0.9f)], 0.04f, OutpostStuff.Black, 8, true);
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>A bin of steel with a lid that slopes: grit for when the yard freezes.</summary>
    private void Bin(OutpostShell s)
    {
        s.Frame = OnGround(s, Lies("bin"));
        s.Box(V(-0.68f, -0.2f, -0.46f), V(0.68f, 0.82f, 0.46f), OutpostStuff.Painted, 0.02f, 0);
        s.Beam(V(0, 0.92f, -0.5f), V(0, 1.02f, 0.5f), 1.44f, 0.04f, OutpostStuff.Painted, 0.01f);
        s.Tube([V(-0.14f, 0.93f, -0.52f), V(-0.14f, 0.93f, -0.57f), V(0.14f, 0.93f, -0.57f), V(0.14f, 0.93f, -0.52f)], 0.012f, OutpostStuff.Grip, 7);
        s.Frame = Matrix4x4.Identity;
        // A spade that leans on it.
        Stand(s, "spade", V(-15.62f, s.GroundAt(-15.62, -9.72), -9.66f), 0, 14);
    }

    /// <summary>A sled that a crawler draws, loaded, with a tarpaulin over half of it and lashings across.</summary>
    private void Sled(OutpostShell s)
    {
        s.Frame = OnGround(s, Lies("sled"), 7);
        foreach (var x in new[] { -1.05f, 1.05f })
        {
            s.Beam(V(x, 0.11f, -2.3f), V(x, 0.11f, 2.1f), 0.16f, 0.22f, OutpostStuff.Painted, 0.02f);
            s.Beam(V(x, 0.12f, -2.3f), V(x, 0.48f, -2.85f), 0.16f, 0.14f, OutpostStuff.Painted, 0.02f);
            s.Box(V(x - 0.1f, -0.03f, -2.3f), V(x + 0.1f, 0.012f, 2.15f), OutpostStuff.Bright, 0.006f);
        }

        for (var z = -2.1f; z < 2.2f; z += 0.52f)
        {
            s.Box(V(-1.3f, 0.22f, z), V(1.3f, 0.3f, z + 0.46f), OutpostStuff.Beam, 0.012f, 0);
        }

        s.Tube([V(-1.05f, 0.4f, -2.75f), V(-0.4f, 0.32f, -3.25f), V(0, 0.28f, -3.6f), V(0.4f, 0.32f, -3.25f), V(1.05f, 0.4f, -2.75f)], 0.035f, OutpostStuff.Steel, 8);
        foreach (var (x, z) in new[] { (-1.22f, -2.0f), (1.22f, -2.0f), (-1.22f, 2.0f), (1.22f, 2.0f), (-1.22f, 0f), (1.22f, 0f) })
        {
            s.Box(V(x - 0.04f, 0.25f, z - 0.04f), V(x + 0.04f, 1.25f, z + 0.04f), OutpostStuff.Zinc, 0.006f, 1);
        }

        Tarp(s);
        Stand(s, "crate", V(-0.9f, 0.3f, -2.13f), 3);
        Stand(s, "can", V(0.2f, 0.3f, -2.12f), 88);
        Stand(s, "can", V(0.45f, 0.3f, -2.1f), 94);
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>A tarpaulin over boxes: it lies on their tops, hangs between them and is drawn in at its foot by a line.</summary>
    private static void Tarp(OutpostShell s)
    {
        var cells = TarpCells[s.Level];
        Vector3[] points = [.. Enumerable.Range(0, (cells + 1) * (cells + 1)).Select(i => TarpAt((2f * (i % (cells + 1)) / cells) - 1, (2f * (i / (cells + 1)) / cells) - 1))];
        Cloth(s, points, cells + 1, OutpostStuff.Cloth);
        // Two lashings over it, down to the sled.
        foreach (var z in new[] { -1.1f, 1.15f })
        {
            var high = z < 0 ? 1.19f : 1.38f;
            s.Tube([V(-1.32f, 0.3f, z), V(-1.27f, high - 0.05f, z), V(-1.1f, high + 0.02f, z), V(0, high + 0.035f, z), V(1.1f, high + 0.02f, z), V(1.27f, high - 0.05f, z), V(1.32f, 0.3f, z)], 0.012f, OutpostStuff.Black, 6, true);
        }
    }

    /// <summary>A point of the tarpaulin, -1 to 1 both ways: its outermost fifth hangs down the sides.</summary>
    private static Vector3 TarpAt(float u, float v)
    {
        var (x, z) = (Math.Clamp(u * 1.32f, -1, 1), Math.Clamp(v * 1.2f, -1, 1));
        var down = Math.Max(Math.Max((Math.Abs(u) - 0.76f) / 0.24f, (Math.Abs(v) - 0.83f) / 0.17f), 0);
        var smooth = Enumerable.Range(-2, 5).Average(k => Boxes(x, z + (0.11f * k)));
        var folds = 0.03f * MathF.Sin((9 * u) + (5 * v)) * MathF.Sin((13 * v) - (3 * u));
        var pleats = 0.045f * down * MathF.Sin((21 * u) + (24 * v));
        var top = 0.3f + (0.6f * smooth) + (0.4f * Math.Min(Boxes(x, z), smooth + 0.1f)) + folds;
        return V((1.24f * x) + (Math.Sign(x) * pleats), top - (down * (top - 0.34f)), (1.95f * z) + (Math.Sign(z) * pleats));

        // How high the load under it is: two heaps, and less between them.
        static float Boxes(float x, float z) => z switch { < -0.25f => 0.86f, < 0.35f => 0.61f + (0.25f * Math.Abs(x + 0.3f)), _ => 1.05f };
    }

    /// <summary>A piece of cloth from its points, row by row, seen from above.</summary>
    private static void Cloth(OutpostShell s, Vector3[] points, int side, OutpostStuff stuff)
    {
        var own = s.Chance(3);
        var first = -1;
        for (var i = 0; i < points.Length; i++)
        {
            var (column, row) = (i % side, i / side);
            var (east, north) = (points[(row * side) + Math.Min(column + 1, side - 1)] - points[(row * side) + Math.Max(column - 1, 0)], points[(Math.Min(row + 1, side - 1) * side) + column] - points[(Math.Max(row - 1, 0) * side) + column]);
            var normal = Vector3.Cross(north, east);
            var at = s.Point(points[i], normal.LengthSquared() > 1e-9f ? Vector3.Normalize(normal) : Vector3.UnitY, Vector3.UnitX, new Vector2(3f * column / side, 4f * row / side), stuff, own, 0.5f);
            first = first < 0 ? at : first;
        }

        for (var i = 0; i < (side - 1) * (side - 1); i++)
        {
            var at = first + (i / (side - 1) * side) + (i % (side - 1));
            s.Four(at, at + 1, at + side + 1, at + side, true);
        }
    }

    /// <summary>One of the Landing's modules as it came, on four feet: a shell of steel with rounded edges and ribs, a door, a round window, and the lamp of whoever is on watch.</summary>
    private void Hut(OutpostShell s)
    {
        var on = Lies("hut");
        var (x, z) = ((on.WestCm + on.EastCm) / 200f, (on.SouthCm + on.NorthCm) / 200f);
        var (half, deep) = (on.WideCm / 200f, on.DeepCm / 200f);
        var floor = Math.Max(s.GroundAt(x - half, z - deep), s.GroundAt(x - half, z + deep)) + 0.16f;
        s.Frame = Matrix4x4.CreateTranslation(x, floor, z);
        foreach (var (footX, footZ) in new[] { (-half + 0.35f, -deep + 0.4f), (half - 0.35f, -deep + 0.4f), (-half + 0.35f, deep - 0.4f), (half - 0.35f, deep - 0.4f) })
        {
            s.Box(V(footX - 0.22f, -1.3f, footZ - 0.22f), V(footX + 0.22f, 0.02f, footZ + 0.22f), OutpostStuff.Moulded, 0.03f);
        }

        s.Box(V(-half, 0, -deep), V(half, 2.62f, deep), OutpostStuff.Painted, 0.16f, 2, 0.8f);
        if (s.Level < 2)
        {
            Ribs(s, half, deep);
        }

        HutEnd(s, deep);
        // On its side to the yard: the door, a step up to it, the round window and the lamp.
        s.Frame = new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, x - half, floor, z, 1);
        s.Box(V(-2.1f, 0.06f, -0.02f), V(-1.1f, 2.14f, 0.035f), OutpostStuff.Painted, 0.05f, 1, 0.3f);
        s.Box(V(-2.0f, 0.16f, 0.03f), V(-1.2f, 2.04f, 0.055f), OutpostStuff.Painted, 0.04f, 1, 0.3f);
        s.Rod(V(-1.35f, 1.0f, 0.05f), V(-1.35f, 1.0f, 0.1f), 0.02f, OutpostStuff.Steel, 8);
        s.Tube([V(-1.47f, 1.0f, 0.1f), V(-1.23f, 1.0f, 0.1f)], 0.014f, OutpostStuff.Grip, 7);
        s.Box(V(-2.15f, -0.3f, 0.02f), V(-1.05f, -0.02f, 0.45f), OutpostStuff.Zinc, 0.01f, 0);
        s.Lathed([V(1.2f, 1.5f, -0.02f), V(1.2f, 1.5f, 0.05f)], [0.36f, 0.32f], OutpostStuff.Steel, 24, true);
        s.Lamp = 19;
        s.Flat([.. Enumerable.Range(0, 20).Select(i => V(1.2f + (0.33f * MathF.Cos(MathF.Tau * i / 20)), 1.5f + (0.33f * MathF.Sin(MathF.Tau * i / 20)), 0.02f))], OutpostStuff.LitGlass, new Vector2(0.66f, 0.33f), way: Vector3.UnitX);
        s.Lamp = 0;
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-0.75f, 2.15f, 0) * s.Frame, () => Light(19, OutpostLampSort.Hanging, OutpostKit.WallLamp(s, 19, 0.3f), V(0, -1, 0.2f), 7, 0.6f));
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>On its end to the gate the hut has a box that blows warm air in, a ladder to its roof, and a cable down from there.</summary>
    private static void HutEnd(OutpostShell s, float deep)
    {
        s.Box(V(-0.95f, 1.35f, -deep - 0.36f), V(-0.1f, 2.0f, -deep + 0.02f), OutpostStuff.Zinc, 0.03f, 0);
        foreach (var x in new[] { 0.45f, 0.85f })
        {
            s.Rod(V(x, -0.2f, -deep - 0.14f), V(x, 2.9f, -deep - 0.14f), 0.02f, OutpostStuff.Zinc, 7);
        }

        s.Tube([V(-0.5f, 1.35f, -deep - 0.18f), V(-0.5f, 0.5f, -deep - 0.06f), V(-0.75f, 0.2f, -deep - 0.05f), V(-0.8f, -0.5f, -deep - 0.02f)], 0.025f, OutpostStuff.Black, 7, true);
        if (s.Level > 1)
        {
            return;
        }

        for (var y = 1.43f; y < 1.95f; y += 0.09f)
        {
            s.Beam(V(-0.88f, y, -deep - 0.365f), V(-0.17f, y, -deep - 0.365f), 0.05f, 0.01f, OutpostStuff.Black, 0.002f, Vector3.Normalize(V(0, 1, -0.7f)));
        }

        for (var y = 0.1f; y < 2.8f; y += 0.3f)
        {
            s.Rod(V(0.45f, y, -deep - 0.14f), V(0.85f, y, -deep - 0.14f), 0.014f, OutpostStuff.Bright, 6, true);
        }
    }

    /// <summary>Ribs round the hut, but not over its door nor its window.</summary>
    private static void Ribs(OutpostShell s, float half, float deep)
    {
        for (var at = -deep + 0.5f; at < deep - 0.4f; at += 0.42f)
        {
            s.Box(V(half - 0.03f, 0.2f, at - 0.05f), V(half + 0.03f, 2.4f, at + 0.05f), OutpostStuff.Painted, 0.02f, 1, 0.8f);
            s.Box(V(-half + 0.2f, 2.59f, at - 0.05f), V(half - 0.2f, 2.65f, at + 0.05f), OutpostStuff.Painted, 0.02f, 0, 0.8f);
            if (at is not ((> -2.3f and < -0.9f) or (> 0.6f and < 1.9f)))
            {
                s.Box(V(-half - 0.03f, 0.2f, at - 0.05f), V(-half + 0.03f, 2.4f, at + 0.05f), OutpostStuff.Painted, 0.02f, 1, 0.8f);
            }
        }
    }

    /// <summary>Empty casks from the coast, that isotopes came in, waiting to be fetched.</summary>
    private static void Casks(OutpostShell s)
    {
        s.Frame = OnGround(s, Lies("drums"));
        foreach (var (x, z) in new[] { (-0.35f, -0.95f), (0.36f, -0.8f), (-0.3f, -0.15f), (0.38f, 0.0f), (0.3f, 0.9f) })
        {
            Cask(s, V(x, 0, z));
        }

        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>Along the bunk house's lee wall stands what takes its warmth away: three exchangers on one foot of layers, their plates to the yard, and the pipes in through the wall.</summary>
    private static void Exchangers(OutpostShell s)
    {
        var on = Lies("firewood");
        s.Frame = OnGround(s, on);
        var (half, deep) = (on.WideCm / 200f, on.DeepCm / 200f);
        s.Box(V(-half + 0.02f, -0.5f, -deep), V(half, 0.1f, deep), OutpostStuff.Printed, 0.04f, 2);
        var before = s.Frame;
        for (var i = 0; i < 3; i++)
        {
            var z = -deep + 0.2f + (2.62f * i);
            OutpostKit.In(s, new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, half - 0.05f, 0.1f, z, 1) * before, () => OutpostKit.Exchanger(s, 2.3f, 1.0f, 0.62f));
            foreach (var off in new[] { 0.5f, 0.75f })
            {
                s.Tube([V(half - 0.12f, 0.95f, z + off), V(half + 0.02f, 1.0f, z + off), V(half + 0.6f, 1.0f, z + off)], 0.05f, OutpostStuff.Zinc, 9, true);
            }
        }

        // The plan's block at its end is where the water is let in: a post with its wheel.
        s.Rod(V(0.1f, -0.2f, deep + 0.62f), V(0.1f, 0.5f, deep + 0.62f), 0.09f, OutpostStuff.Painted, 14);
        s.Lathed([V(0.1f, 0.55f, deep + 0.62f), V(0.1f, 0.57f, deep + 0.62f), V(0.1f, 0.59f, deep + 0.62f)], [0.09f, 0.12f, 0.09f], OutpostStuff.Grip, 14);
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>Three of the crew's own seats, out of the lander, on a rail by its wall: that is where one waits. What was soft in them is worn through.</summary>
    private static void Seats(OutpostShell s)
    {
        var on = Lies("bench-weigh");
        var (x, z) = ((on.WestCm + on.EastCm) / 200f, (on.SouthCm + on.NorthCm) / 200f);
        s.Frame = Matrix4x4.CreateTranslation(x, s.GroundAt(x, z), z);
        s.Box(V(-1f, 0.1f, -0.16f), V(1f, 0.18f, -0.06f), OutpostStuff.Steel, 0.012f, 0);
        s.Box(V(-1f, 0.1f, 0.1f), V(1f, 0.18f, 0.2f), OutpostStuff.Steel, 0.012f, 0);
        foreach (var at in new[] { -0.9f, 0.9f })
        {
            s.Box(V(at - 0.09f, -0.4f, -0.22f), V(at + 0.09f, 0.11f, 0.24f), OutpostStuff.Printed, 0.03f, 1);
        }

        for (var i = 0; i < 3; i++)
        {
            var middle = -0.67f + (0.67f * i);
            s.Box(V(middle - 0.28f, 0.16f, -0.25f), V(middle + 0.28f, 0.34f, 0.2f), OutpostStuff.Composite, 0.05f, 0, 0.7f);
            s.Worn = 1;
            s.Box(V(middle - 0.22f, 0.32f, -0.24f), V(middle + 0.22f, 0.44f, 0.16f), OutpostStuff.Leather, 0.05f, 0, 0.6f);
            s.Beam(V(middle, 0.36f, 0.2f), V(middle, 1.12f, 0.3f), 0.42f, 0.11f, OutpostStuff.Leather, 0.045f, V(0, 0, -1));
            s.Worn = 0;
            s.Beam(V(middle, 0.2f, 0.27f), V(middle, 1.2f, 0.4f), 0.56f, 0.07f, OutpostStuff.Composite, 0.03f, V(0, 0, -1));
            foreach (var side in new[] { -0.27f, 0.27f })
            {
                s.Box(V(middle + side - 0.035f, 0.3f, -0.22f), V(middle + side + 0.035f, 0.6f, 0.26f), OutpostStuff.Composite, 0.025f, 2, 0.7f);
            }

            // Straps that nobody has fastened for a lifetime.
            s.Tube([V(middle - 0.1f, 1.08f, 0.22f), V(middle - 0.09f, 0.8f, 0.17f), V(middle - 0.04f, 0.48f, 0.05f), V(middle + 0.12f, 0.45f, -0.1f)], 0.014f, OutpostStuff.Black, 5, true);
        }

        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>Peat in bricks, stacked to dry, with a sheet over it held down by stones.</summary>
    private void Peat(OutpostShell s)
    {
        var on = Lies("peat");
        s.Frame = OnGround(s, on);
        var (half, deep) = (on.WideCm / 200f, on.DeepCm / 200f);
        for (var (y, row) = (0f, 0); y < 1.05f && s.Level < 2; y += 0.13f, row++)
        {
            for (var z = -deep + (row % 2 * 0.14f); z < deep - 0.2f; z += 0.29f)
            {
                var off = 0.05f * (s.Chance(6) - 0.5f);
                s.Box(V(-half + 0.05f + off, y, z), V(half - 0.05f + off, y + 0.12f, z + 0.27f), OutpostStuff.Leather, 0.03f, 2);
            }
        }

        s.Beam(V(0, 1.21f, -deep - 0.1f), V(0, 1.23f, deep + 0.1f), (2 * half) + 0.25f, 0.03f, OutpostStuff.Zinc, 0.006f);
        s.Frame = Matrix4x4.Identity;
        // And the pallets and boxes by the loading place.
        var stack = OutpostPlan.Solids.Last(o => o.Of == "stack").On;
        s.Frame = OnGround(s, stack, 6);
        foreach (var x in new[] { -0.55f, 0f, 0.55f })
        {
            s.Box(V(x - 0.05f, 0, -0.9f), V(x + 0.05f, 0.1f, 0.9f), OutpostStuff.Beam, 0.008f, 2);
        }

        for (var z = -0.9f; z < 0.8f; z += 0.2f)
        {
            s.Box(V(-0.62f, 0.1f, z), V(0.62f, 0.125f, z + 0.15f), OutpostStuff.Beam, 0.005f, 0);
        }

        // Sacks of meal on the pallet, laid across each other.
        for (var i = 0; i < 11; i++)
        {
            var (row, place) = (i / 4, i % 4);
            var isAcross = row % 2 == 1;
            var (x, z) = isAcross ? ((place / 2 * 0.62f) - 0.32f, (place % 2 * 0.7f) - 0.4f) : ((place % 2 * 0.52f) - 0.27f, (place / 2 * 0.74f) - 0.4f);
            Stand(s, "sack", V(x, 0.125f + (0.168f * row), z), (isAcross ? 90 : 0) + (9 * (s.Chance(i % 8) - 0.5f)));
        }

        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>Round and split logs, laid row on row, their ends toward the west.</summary>
    private static void Stack(OutpostShell s, float half, float deep, float high, float radius, OutpostStuff ends, int seed)
    {
        s.Box(V(-half + 0.02f, -0.1f, -deep), V(half - 0.02f, 0.06f, deep), OutpostStuff.Beam, 0.01f, 2);
        foreach (var z in new[] { -deep, deep - 0.08f })
        {
            s.Box(V(-half + 0.1f, 0, z), V(-half + 0.18f, high + 0.1f, z + 0.08f), OutpostStuff.Beam, 0.01f, 1);
            s.Box(V(half - 0.18f, 0, z), V(half - 0.1f, high + 0.1f, z + 0.08f), OutpostStuff.Beam, 0.01f, 1);
        }

        if (s.Level > 0)
        {
            s.Box(V(-half, 0.05f, -deep + 0.08f), V(half, high, deep - 0.08f), ends, 0, 0);
            return;
        }

        var number = 0;
        for (var (y, row) = (0.06f + radius, 0); y < high; y += 1.72f * radius, row++)
        {
            for (var z = -deep + 0.09f + radius + (row % 2 * radius); z < deep - 0.09f - radius; z += 2 * radius)
            {
                number++;
                var chance = HighlandStone.Chance(number, seed);
                var off = 0.07f * (float)(HighlandStone.Chance(number, seed + 1) - 0.5);
                s.Rod(V(-half + 0.02f + off, y, z), V(half - 0.03f + off, y, z), radius * (0.82f + (0.18f * (float)chance)), OutpostStuff.Cut, 5 + (int)(3 * chance));
            }
        }
    }

    /// <summary>What hangs in the air: the line with two lamps over the yard, and the power from where it is kept to where it is used.</summary>
    private void Lines() => Piece("lines", s =>
    {
        var weigh = OutpostPlan.Plot("weigh");
        var south = OutpostPlan.Plot("bunk-south");
        var mast = OutpostPlan.Plot("mast").On;
        float Floor(OutpostPlot plot) => s.GroundAt(plot.AtXCm / 100.0, plot.AtZCm / 100.0) + 0.06f;
        var mastAt = V((mast.WestCm + mast.EastCm) / 200f, s.GroundAt((mast.WestCm + mast.EastCm) / 200.0, (mast.SouthCm + mast.NorthCm) / 200.0), (mast.SouthCm + mast.NorthCm) / 200f);
        // Over the yard, from the weigh house's gable to the bunk house's, with a lamp at each third.
        var (from, to) = (V((weigh.On.EastCm / 100f) - 1.5f, Floor(weigh) + 7.75f, 20.6f), V((south.On.WestCm / 100f) - 0.62f, Floor(south) + 7.4f, -27.0f));
        const float sag = 1.9f;
        OutpostKit.Cable(s, from, to, sag, 0.011f);
        OutpostKit.Cable(s, from + V(0, 0.12f, 0), to + V(0, 0.12f, 0), sag - 0.1f, 0.02f);
        foreach (var (number, share) in new (byte, float)[] { (16, 0.36f), (17, 0.66f) })
        {
            var at = OutpostKit.Hanging(from, to, sag, share);
            s.Rod(at, at - V(0, 0.3f, 0), 0.01f, OutpostStuff.Black, 5, true);
            Light(number, OutpostLampSort.Hanging, OutpostKit.Bar(s, at - V(0, 0.32f, 0), number, 1.1f), -Vector3.UnitY, 15, 1.5f, true);
        }

        // The power goes in a tray on two brackets, from the power house past the mast and in at the lander's end: thick, and in the open where one sees what it is that all here hangs on.
        var shed = OutpostPlan.Plot("shed");
        var (start, turn, end) = (V((shed.On.EastCm / 100f) - 1.2f, Floor(shed) + 3.75f, (shed.On.NorthCm / 100f) - 0.6f), mastAt + V(-0.75f, 5.3f, 0.2f), V(weigh.On.WestCm / 100f, Floor(weigh) + 4.45f, 20.8f));
        Tray(s, start, turn);
        Tray(s, turn, end);
        s.Beam(mastAt + V(-0.2f, 5.12f, 0.2f), mastAt + V(-1.05f, 5.12f, 0.2f), 0.09f, 0.12f, OutpostStuff.Hull, 0.01f);
        s.Beam(mastAt + V(-0.25f, 4.4f, 0.2f), mastAt + V(-0.9f, 5.08f, 0.2f), 0.06f, 0.08f, OutpostStuff.Steel, 0.01f);
        var north = OutpostPlan.Plot("bunk-north");
        OutpostKit.Cable(s, V((weigh.On.EastCm / 100f) - 1.6f, Floor(weigh) + 7.6f, 20.9f), V((north.On.WestCm + north.On.EastCm) / 200f, Floor(north) + 8.6f, 13.6f), 0.7f, 0.034f);
        OutpostKit.Cable(s, mastAt + V(-0.36f, 7.0f, 0), V(-20.9f, Floor(OutpostPlan.Plot("depot")) + 8.6f, -10.4f), 0.8f, 0.03f);
    });

    /// <summary>A tray with four thick cables in it, from one point to another.</summary>
    private static void Tray(OutpostShell s, Vector3 from, Vector3 to)
    {
        var length = Vector3.Distance(from, to);
        var before = s.Frame;
        s.Frame = OutpostShell.Between(from, to, Vector3.UnitY) * before;
        foreach (var z in new[] { -0.27f, 0.27f })
        {
            s.Box(V(-0.1f, -0.05f, z - 0.015f), V(length + 0.1f, 0.09f, z + 0.015f), OutpostStuff.Hull, 0.006f, 0);
        }

        for (var x = 0.2f; x < length && s.Level < 2; x += 0.55f)
        {
            s.Box(V(x, -0.045f, -0.26f), V(x + 0.05f, -0.02f, 0.26f), OutpostStuff.Steel, 0, 2);
        }

        foreach (var z in new[] { -0.18f, -0.06f, 0.06f, 0.18f })
        {
            s.Rod(V(-0.15f, 0.03f, z), V(length + 0.15f, 0.03f, z), 0.045f, OutpostStuff.Black, 9, true);
        }

        s.Frame = before;
    }
}
