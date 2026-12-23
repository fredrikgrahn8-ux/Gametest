using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    /// <summary>
    /// The board: an instrument wall out of a control room, that somebody set up where all pass. On the display that still sees all day stands what is asked for; the dead ones have been left in, and on hooks between them hang the plates that one
    /// takes with one when one has said yes. Over it is a lid with its ribs, and beside it a plank for who waits.
    /// </summary>
    private void Board() => Piece("board", s =>
    {
        var on = OutpostPlan.Plot("board").On;
        var stand = OutpostPlan.Stands.First(p => p.Name == "board");
        var foot = s.GroundAt(stand.XCm / 100.0, stand.ZCm / 100.0);
        s.Frame = Matrix4x4.CreateTranslation(on.WestCm / 100f, foot, on.SouthCm / 100f);
        var w = on.WideCm / 100f;
        foreach (var x in new[] { 0.11f, w - 0.11f })
        {
            s.Lathed([V(x, -0.7f, 0.5f), V(x, 0.1f, 0.5f), V(x, 0.16f, 0.5f)], [0.24f, 0.24f, 0.17f], OutpostStuff.Printed, 24);
            s.Rod(V(x, 0.1f, 0.5f), V(x, 2.72f, 0.5f), 0.075f, OutpostStuff.Composite, 18);
            s.Rod(V(x, 0.7f, 0.5f), V(x, 0.8f, 0.5f), 0.1f, OutpostStuff.Steel, 18);
            // What carries the lid: an arm, and the strut under it.
            s.Beam(V(x, 2.74f, 0.75f), V(x, 2.42f, -1.55f), 0.07f, 0.12f, OutpostStuff.Hull, 0.012f, chance: 0.62f);
            s.Rod(V(x, 1.98f, 0.44f), V(x, 2.44f, -0.5f), 0.035f, OutpostStuff.Bright, 10);
        }

        // The lid, its ribs downward; it leans to the front, so that what drips does so before whoever reads.
        OutpostKit.In(s, new Matrix4x4(1, 0, 0, 0, 0, 0.137f, 0.99f, 0, 0, -0.99f, 0.137f, 0, w / 2, 2.6f, -0.45f, 1) * s.Frame, () => BoardLid(s));
        // Its frame as one sees it who reads: x to the right.
        OutpostKit.In(s, new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, w / 2, 0, 0.4f, 1) * s.Frame, () =>
        {
            Instruments(s, (w / 2) - 0.2f);
            var face = OutpostKit.Bar(s, V(0, 2.4f, 0.62f), 6, 1.5f);
            Light(6, OutpostLampSort.Hanging, face, V(0, -1, 0.25f), 8, 0.42f, true);
            foreach (var x in new[] { -0.5f, 0.5f })
            {
                s.Rod(V(x, 2.4f, 0.62f), V(x, 2.56f, 0.62f), 0.012f, OutpostStuff.Steel, 6, true);
            }
        });
        Bench(s, "bench", 0.46f);
    });

    /// <summary>The lid over the board, from its middle: x along it, z down through it.</summary>
    private static void BoardLid(OutpostShell s)
    {
        s.Worn = 1;
        s.Rounded(V(-2.95f, -1.6f, -0.05f), V(2.95f, 1.6f, 0.04f), 0.35f, OutpostStuff.Hull, 0.02f, 0.12f, true);
        s.Worn = 0;
        if (s.Level > 1)
        {
            return;
        }

        s.Frames(V(-2.92f, -1.57f, 0.03f), V(2.92f, 1.57f, 0.11f), 0.33f, 0.07f, OutpostStuff.Hull, 0.62f);
        for (var x = -2.4f; x < 2.5f; x += 0.6f)
        {
            s.Box(V(x - 0.016f, -1.52f, 0.03f), V(x + 0.016f, 1.52f, 0.1f), OutpostStuff.Hull, 0.004f, 1, 0.62f);
        }

        foreach (var y in new[] { -0.55f, 0.5f })
        {
            s.Box(V(-2.86f, y - 0.016f, 0.03f), V(2.86f, y + 0.016f, 0.09f), OutpostStuff.Hull, 0.004f, 0, 0.62f);
        }
    }

    /// <summary>What is on the wall: a plate with what sat in it, half of that dead, and the hooks; under it a ledge that is worn where hands have been.</summary>
    private static void Instruments(OutpostShell s, float half)
    {
        s.Worn = 1;
        s.Rounded(V(-half, 0.86f, -0.08f), V(half, 2.2f, 0), 0.12f, OutpostStuff.Hull, 0.015f, 0.62f, true);
        s.Worn = 0;
        s.Frames(V(-half - 0.02f, 0.84f, -0.09f), V(half + 0.02f, 2.22f, 0.025f), 0.14f, 0.06f, OutpostStuff.Hull, 0.3f);
        s.Box(V(-half + 0.1f, 0.8f, 0), V(half - 0.1f, 0.85f, 0.17f), OutpostStuff.Bright, 0.012f, 0);
        OutpostKit.Display(s, V(-0.15f, 1.36f, 0.035f), 1.05f, 0.62f, 0, 0.93f);
        OutpostKit.Display(s, V(-1.45f, 1.55f, 0.035f), 0.52f, 0.38f, 0, 0.02f);
        OutpostKit.Display(s, V(-1.45f, 1.02f, 0.035f), 0.34f, 0.26f, 0, 0.4f);
        OutpostKit.Display(s, V(1.62f, 1.02f, 0.035f), 0.3f, 0.2f, 0, 0.6f);
        if (s.Level > 0)
        {
            return;
        }

        foreach (var x in new[] { -0.62f, -0.3f, 0.02f, 0.34f })
        {
            // Four that one turned, and that turn nothing.
            s.Rod(V(x, 1.12f, 0), V(x, 1.12f, 0.035f), 0.045f, OutpostStuff.Composite, 14);
            s.Rod(V(x, 1.12f, 0.03f), V(x, 1.12f, 0.055f), 0.03f, OutpostStuff.Steel, 12);
        }

        for (var i = 0; i < 24; i++)
        {
            var hook = V(0.68f + (0.185f * (i % 6)), 2.06f - (0.21f * (i / 6)), 0);
            var chance = (float)HighlandStone.Chance(i, 811);
            if (hook is { X: > 1.4f, Y: < 1.4f })
            {
                continue;
            }

            s.Rod(hook, hook + V(0, 0.008f, 0.045f), 0.005f, OutpostStuff.Bright, 5);
            if (chance > 0.38f)
            {
                // A plate as large as a hand's palm, with what it is about punched into it.
                OutpostKit.In(s, Matrix4x4.CreateRotationZ(0.24f * (chance - 0.7f)) * Matrix4x4.CreateTranslation(hook + V(0, 0, 0.03f)) * s.Frame, () => Tag(s, i, chance));
            }
        }

        s.Tube([V(half - 0.25f, 0.88f, 0.0f), V(half - 0.25f, 0.7f, 0.06f), V(half - 0.12f, 0.45f, 0.0f), V(half + 0.0f, 0.1f, -0.1f), V(half + 0.02f, -0.4f, -0.12f)], 0.024f, OutpostStuff.Black, 7, true);
        OutpostKit.Stripes(s, -half + 0.2f, -half + 0.9f, 2.08f, 2.14f, 0.004f);
    }

    /// <summary>One of the plates that hang there: its holes are a pattern that a reader knows, and one says how much is paid.</summary>
    private static void Tag(OutpostShell s, int number, float chance)
    {
        s.Worn = 1;
        s.Rounded(V(-0.055f, -0.155f, -0.004f), V(0.055f, 0.012f, 0.004f), 0.015f, chance > 0.8f ? OutpostStuff.Composite : OutpostStuff.Hull, 0.002f, chance > 0.6f ? 0.75f : 0.3f);
        s.Worn = 0;
        for (var i = 0; i < 9; i++)
        {
            if (HighlandStone.Chance((number * 9) + i, 813) > 0.45)
            {
                var at = V(-0.032f + (0.032f * (i % 3)), -0.055f - (0.034f * (i / 3)), 0.0045f);
                s.Flat([at + V(-0.009f, -0.009f, 0), at + V(0.009f, -0.009f, 0), at + V(0.009f, 0.009f, 0), at + V(-0.009f, 0.009f, 0)], OutpostStuff.Black);
            }
        }
    }

    /// <summary>A plank of hull on two blocks that the machine laid, its middle worn by those who wait.</summary>
    private static void Bench(OutpostShell s, string of, float high)
    {
        var on = OutpostPlan.Solids.First(o => o.Of == of).On;
        var before = s.Frame;
        var (x, z) = ((on.WestCm + on.EastCm) / 200f, (on.SouthCm + on.NorthCm) / 200f);
        s.Frame = Matrix4x4.CreateTranslation(x, s.GroundAt(x, z), z);
        var (half, deep) = (on.WideCm / 200f, on.DeepCm / 200f);
        foreach (var side in new[] { -half + 0.3f, half - 0.3f })
        {
            s.Box(V(side - 0.12f, -0.4f, -deep + 0.03f), V(side + 0.12f, high - 0.06f, deep - 0.03f), OutpostStuff.Printed, 0.03f, 0);
        }

        s.Worn = 1;
        s.Box(V(-half, high - 0.065f, -deep), V(half, high, deep), OutpostStuff.Hull, 0.02f, 0, 0.75f);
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
        Piece("things-south", Fallout);
    }

    /// <summary>What those who go out have set down where the way in is, under no roof: two cradles, as they came from the coast, with crates strapped down in them.</summary>
    private void Stacks(OutpostShell s)
    {
        s.Frame = OnGround(s, Lies("stack"), -4);
        var before = s.Frame;
        foreach (var z in new[] { -0.62f, 0.62f })
        {
            OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 0.06f, z) * before, () => OutpostKit.Cradle(s, 0.62f, 0.56f));
        }

        foreach (var (form, x, y, z, turn) in new[]
                 {
                     ("heavy", 0f, 0f, -0.8f, 2f), ("heavy", 0.02f, 0.18f, -0.78f, -3f), ("crate", -0.2f, 0.36f, -0.8f, 5f), ("crate", 0.02f, 0f, -0.34f, 3f), ("crate", 0.0f, 0.3f, -0.36f, -2f), ("crate", -0.26f, 0f, 0.42f, 90f),
                     ("heavy", 0.02f, 0.3f, 0.62f, -4f), ("crate", 0.28f, 0f, 0.44f, 88f), ("crate", 0.0f, 0f, 0.92f, 1f),
                 })
        {
            Stand(s, form, V(x, 0.185f + y, z), turn);
        }

        foreach (var z in new[] { -0.85f, 0.75f })
        {
            s.Tube([V(-0.6f, 0.2f, z), V(-0.5f, 0.68f, z), V(-0.3f, 0.86f, z), V(0.3f, 0.86f, z), V(0.5f, 0.68f, z), V(0.6f, 0.2f, z)], 0.012f, OutpostStuff.Black, 6, true);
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

    /// <summary>A small hold with its hatch toward the yard: in it is what one strews when the pad freezes.</summary>
    private static void Bin(OutpostShell s)
    {
        s.Frame = Matrix4x4.CreateRotationY(0.03f) * OnGround(s, Lies("bin"));
        var before = s.Frame;
        OutpostKit.In(s, Matrix4x4.CreateRotationY(MathF.PI / 2) * before, () => OutpostKit.Container(s, V(0.9f, 0.98f, 1.34f), 0.62f, "4"));
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>What a crawler draws: a deck on two runners, on it a hold of the size that one crane takes, strapped down over its corners, and before that what did not go in it.</summary>
    private void Sled(OutpostShell s)
    {
        s.Frame = OnGround(s, Lies("sled"), 7);
        foreach (var x in new[] { -1.05f, 1.05f })
        {
            s.Beam(V(x, 0.11f, -2.3f), V(x, 0.11f, 2.1f), 0.16f, 0.22f, OutpostStuff.Hull, 0.02f, chance: 0.3f);
            s.Beam(V(x, 0.12f, -2.3f), V(x, 0.48f, -2.85f), 0.16f, 0.14f, OutpostStuff.Hull, 0.02f, chance: 0.3f);
            s.Box(V(x - 0.1f, -0.03f, -2.3f), V(x + 0.1f, 0.012f, 2.15f), OutpostStuff.Bright, 0.006f);
        }

        s.Box(V(-1.3f, 0.22f, -2.12f), V(1.3f, 0.31f, 2.24f), OutpostStuff.Composite, 0.02f, 0, 0.6f);
        for (var z = -1.9f; z < 2.2f && s.IsFine; z += 0.5f)
        {
            s.Box(V(-1.28f, 0.305f, z), V(1.28f, 0.32f, z + 0.04f), OutpostStuff.Steel, 0.003f, 0);
        }

        s.Tube([V(-1.05f, 0.4f, -2.75f), V(-0.4f, 0.32f, -3.25f), V(0, 0.28f, -3.6f), V(0.4f, 0.32f, -3.25f), V(1.05f, 0.4f, -2.75f)], 0.035f, OutpostStuff.Steel, 8);
        var before = s.Frame;
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 0.31f, 0.45f) * before, () => OutpostKit.Container(s, V(2.1f, 1.2f, 3.4f), 0.1f, "80"));
        foreach (var z in new[] { -0.6f, 1.5f })
        {
            s.Tube([V(-1.28f, 0.3f, z), V(-1.09f, 1.3f, z), V(-0.84f, 1.55f, z), V(0.84f, 1.55f, z), V(1.09f, 1.3f, z), V(1.28f, 0.3f, z)], 0.016f, OutpostStuff.Black, 6, true);
            s.Box(V(1.12f, 0.62f, z - 0.05f), V(1.25f, 0.82f, z + 0.05f), OutpostStuff.Steel, 0.012f, 1);
        }

        Stand(s, "crate", V(-0.8f, 0.31f, -1.72f), 3);
        Stand(s, "heavy", V(0.1f, 0.31f, -1.7f), 88);
        OutpostKit.Cassette(s, V(0.72f, 0.31f, -1.7f), 0.3f, true);
        OutpostKit.Cassette(s, V(1.03f, 0.31f, -1.68f), 0.9f, true);
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>The watch's cabin: the small hull that a crew of three once lived in for a month, set down on its own feet. Its lower side is tiled, its edges are broken off so that nothing catches on them, and there is a window like a bull's eye.</summary>
    private void Hut(OutpostShell s)
    {
        var on = Lies("hut");
        var (x, z) = ((on.WestCm + on.EastCm) / 200f, (on.SouthCm + on.NorthCm) / 200f);
        var (half, deep) = (on.WideCm / 200f, on.DeepCm / 200f);
        var floor = Math.Max(s.GroundAt(x - half, z - deep), s.GroundAt(x - half, z + deep)) + 0.2f;
        s.Frame = Matrix4x4.CreateTranslation(x, floor, z);
        foreach (var (footX, footZ) in new[] { (-half + 0.35f, -deep + 0.6f), (half - 0.35f, -deep + 0.6f), (-half + 0.35f, deep - 0.6f), (half - 0.35f, deep - 0.6f) })
        {
            var low = s.GroundAt(x + footX, z + footZ) - floor;
            s.Lathed([V(footX, low - 0.4f, footZ), V(footX, low + 0.04f, footZ), V(footX, low + 0.12f, footZ)], [0.34f, 0.32f, 0.12f], OutpostStuff.Painted, 20);
            s.Rod(V(footX, low, footZ), V(footX, 0.3f, footZ), 0.09f, OutpostStuff.Bright, 14);
        }

        // Its own x goes along it.
        OutpostKit.In(s, new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 0, 1) * s.Frame, () => HutHull(s, half, deep));
        s.Frame = new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, x - half, floor, z, 1);
        HutSide(s);
        s.Frame = Matrix4x4.CreateTranslation(x, floor, z);
        HutEnd(s, deep);
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>The cabin's hull, along x: its skin, the hoops, and what sits on its back.</summary>
    private static void HutHull(OutpostShell s, float half, float deep)
    {
        Vector2[] section = [new(-half + 0.42f, 0), new(-half + 0.08f, 0.3f), new(-half + 0.02f, 0.85f), new(-half, 1.95f), new(-half + 0.45f, 2.6f), new(half - 0.45f, 2.6f), new(half, 1.95f), new(half - 0.02f, 0.85f), new(half - 0.08f, 0.3f), new(half - 0.42f, 0), new(-half + 0.42f, 0)];
        const float drawn = 0.8f;
        Vector3[] At(float x, float left) => [.. section.Select(p => V(x, 1.25f + (left * (p.Y - 1.25f)), left * p.X))];
        Vector3[][] sections = [At(-deep, drawn), At(-deep + 0.35f, 1), At(-0.9f, 1), At(1.1f, 1), At(deep - 0.35f, 1), At(deep, drawn)];
        for (var i = 0; i + 1 < sections.Length; i++)
        {
            s.Skin([sections[i], sections[i + 1]], V(0, 1.25f, 0), (_, k) => k is 0 or 1 or 7 or 8 or 9 ? OutpostStuff.Tile : OutpostStuff.Hull, i == 2 ? 0.55f : 0.22f);
        }

        s.Worn = 1;
        foreach (var end in new[] { sections[0], sections[^1] })
        {
            s.Facet(end.AsSpan(1), [.. end.Skip(1).Select(p => new Vector2(p.Z, p.Y))], V(0, 1.25f, 0), Vector3.UnitZ, OutpostStuff.Hull, 0.62f);
        }

        s.Worn = 0;
        OutpostKit.Hoops(s, section.AsSpan(1, 8), [-deep + 0.42f, -0.9f, 1.1f, deep - 0.42f], new Vector2(0.1f, 0.05f), 0.62f);
        // On its back: a lid, a bar along it, and what hears.
        OutpostKit.RoundLidUp(s, V(-1.9f, 2.6f, 0), 0.36f, 0.3f);
        OutpostKit.Case(s, V(0.2f, 2.58f, -0.3f), V(0.95f, 2.95f, 0.3f), 0.3f);
        OutpostKit.Whip(s, V(1.9f, 2.6f, -0.4f), 1.9f);
        s.Tube([V(-1.2f, 2.6f, 0.62f), V(-1.2f, 2.72f, 0.62f), V(1.6f, 2.72f, 0.62f), V(1.6f, 2.6f, 0.62f)], 0.016f, OutpostStuff.Grip, 7);
    }

    /// <summary>The cabin's side to the yard: the hatch with a step up to it, the round window, and the lamp of whoever is on watch.</summary>
    private void HutSide(OutpostShell s)
    {
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-1.6f, 0.1f, 0.0f) * s.Frame, () => OutpostKit.Hatch(s, 0.98f, 1.95f, -0.02f, 0));
        s.Box(V(-2.15f, -0.34f, 0.02f), V(-1.05f, -0.06f, 0.42f), OutpostStuff.Steel, 0.01f, 0);
        OutpostKit.Hold(s, V(-0.94f, 0.75f, 0), V(-0.94f, 1.5f, 0));
        s.Lathed([V(1.0f, 1.5f, -0.02f), V(1.0f, 1.5f, 0.07f)], [0.44f, 0.38f], OutpostStuff.Hull, 28, true);
        Ring(s, V(1.0f, 1.5f, 0.07f), 0.31f, 0.38f, OutpostStuff.Steel);
        s.Lamp = 19;
        s.Flat([.. Enumerable.Range(0, 20).Select(i => V(1.0f + (0.33f * MathF.Cos(MathF.Tau * i / 20)), 1.5f + (0.33f * MathF.Sin(MathF.Tau * i / 20)), 0.05f))], OutpostStuff.LitGlass, new Vector2(0.66f, 0.33f), way: Vector3.UnitX);
        s.Lamp = 0;
        OutpostKit.Pipe(s, [V(-0.62f, 0.62f, 0.05f), V(2.4f, 0.62f, 0.05f)], 0.03f);
        s.Stencil("3-1", 1.72f, 1.62f, 0.3f, 0.1f, 0.008f);
        OutpostKit.Bracket(s, V(-1.6f, 2.24f, -0.06f), 0.42f);
        var face = OutpostKit.Bar(s, V(-1.6f, 2.2f, 0.32f), 19, 0.7f);
        Light(19, OutpostLampSort.Hanging, face, V(-0.2f, -1, 0), 7, 0.6f);
    }

    /// <summary>On its end to the gate the cabin has what gives off its warmth, a ladder to its back, and the lines in.</summary>
    private static void HutEnd(OutpostShell s, float deep)
    {
        OutpostKit.In(s, new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, 0, 0, -deep, 1) * s.Frame, () =>
        {
            OutpostKit.In(s, Matrix4x4.CreateTranslation(0.05f, 1.98f, 0) * s.Frame, () => OutpostKit.Exchanger(s, 0.8f, 0.62f, 0.36f));
            OutpostKit.Bracket(s, V(0.2f, 1.98f, 0), 0.36f);
            OutpostKit.Bracket(s, V(0.7f, 1.98f, 0), 0.36f);
            OutpostKit.In(s, Matrix4x4.CreateTranslation(-0.55f, 0, 0) * s.Frame, () => OutpostKit.Ladder(s, -0.05f, 2.95f, 9));
            OutpostKit.Feed(s, [V(0.55f, 0.75f, 0.0f), V(0.55f, 0.72f, 0.12f), V(0.58f, 0.3f, 0.14f), V(0.62f, -0.25f, 0.2f)], 0.03f);
            OutpostKit.Coupling(s, V(0.3f, 0.75f, 0), 0.05f);
        });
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

    /// <summary>What has been gathered of what falls from orbit, sorted: plates on their edge in a rack, by what they are of; at its end a bell that nobody has found a use for. And by the loading place a cradle that goes back full.</summary>
    private void Fallout(OutpostShell s)
    {
        var on = Lies("peat");
        s.Frame = OnGround(s, on);
        var (half, deep) = (on.WideCm / 200f, on.DeepCm / 200f);
        foreach (var x in new[] { -half + 0.05f, half - 0.05f })
        {
            s.Box(V(x - 0.05f, -0.1f, -deep), V(x + 0.05f, 0.1f, deep - 1.15f), OutpostStuff.Hull, 0.012f, 2, 0.62f);
            for (var z = -deep + 0.05f; z < deep - 1.1f; z += 1.13f)
            {
                s.Box(V(x - 0.04f, 0.05f, z - 0.04f), V(x + 0.04f, 0.95f, z + 0.04f), OutpostStuff.Hull, 0.01f, 1, 0.62f);
                s.Box(V(-half + 0.05f, 0.1f, z - 0.03f), V(half - 0.05f, 0.15f, z + 0.03f), OutpostStuff.Hull, 0.008f, 0, 0.62f);
            }
        }

        Sorted(s, half, deep);
        OldBell(s, V(0, 0.1f, deep - 0.56f));
        var stack = OutpostPlan.Solids.Last(o => o.Of == "stack").On;
        s.Frame = Matrix4x4.CreateTranslation(0, 0.06f, 0) * OnGround(s, stack, 6);
        OutpostKit.Cradle(s, 0.62f, 0.92f);
        // Cassettes that are to be filled at the coast; one place is empty.
        foreach (var i in Enumerable.Range(0, 8).Where(i => i != 5))
        {
            OutpostKit.Cassette(s, V(-0.42f + (0.28f * (i % 4)), 0.125f, -0.62f + (0.5f * (i / 4))), 0.02f + (0.1f * (i % 3)), true);
        }

        Stand(s, "crate", V(-0.05f, 0.125f, 0.56f), 4);
        Stand(s, "heavy", V(-0.02f, 0.425f, 0.56f), -5);
        s.Frame = Matrix4x4.Identity;
    }

    /// <summary>The plates in the rack, on their edge.</summary>
    private static void Sorted(OutpostShell s, float half, float deep)
    {
        for (var (z, i) = (-deep + 0.16f, 0); z < deep - 1.2f; i++)
        {
            var chance = (float)HighlandStone.Chance(i, 821);
            // Hull lies by hull, and tile by tile.
            var stuff = z < -deep + 2.6f ? OutpostStuff.Hull : z < -deep + 3.4f ? OutpostStuff.Tile : OutpostStuff.Hull;
            var (wide, high) = (half - 0.1f - (0.2f * chance), 0.75f + (0.42f * (float)HighlandStone.Chance(i, 822)));
            s.Worn = 1;
            OutpostKit.In(s, Matrix4x4.CreateRotationX(-0.16f - (0.1f * chance)) * Matrix4x4.CreateTranslation(0.12f * (chance - 0.5f), 0.12f, z) * s.Frame, () => s.Rounded(V(-wide, 0, -0.02f), V(wide, high, 0.02f), 0.05f + (0.1f * chance), stuff, 0.008f, (float)HighlandStone.Chance(i, 823), true));
            s.Worn = 0;
            z += 0.09f + (0.1f * chance);
        }
    }

    /// <summary>The bell stands on its rim, on two sleepers.</summary>
    private static void OldBell(OutpostShell s, Vector3 bell)
    {
        s.Lathed([bell, bell + V(0, 0.3f, 0), bell + V(0, 0.62f, 0), bell + V(0, 0.88f, 0), bell + V(0, 1.02f, 0)], [0.52f, 0.46f, 0.33f, 0.18f, 0.12f], OutpostStuff.Steel, 28);
        s.Rod(bell + V(0, 1.0f, 0), bell + V(0, 1.12f, 0), 0.2f, OutpostStuff.Hull, 20);
        foreach (var y in s.Level < 2 ? new[] { 0.03f, 0.34f, 0.66f } : [])
        {
            s.Rod(bell + V(0, y, 0), bell + V(0, y + 0.05f, 0), 0.545f - (0.3f * y * (0.55f + (0.45f * y))), OutpostStuff.Hull, 28);
        }

        foreach (var z in new[] { -0.3f, 0.3f })
        {
            s.Box(bell + V(-0.6f, -0.14f, z - 0.07f), bell + V(0.6f, 0, z + 0.07f), OutpostStuff.Composite, 0.015f, 0);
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
        var (from, to) = (V((weigh.On.EastCm / 100f) - 1.5f, Floor(weigh) + 7.75f, 20.6f), V((south.On.WestCm / 100f) + 0.45f, Floor(south) + 8.75f, -27.2f));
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
        OutpostKit.Cable(s, V((weigh.On.EastCm / 100f) - 1.6f, Floor(weigh) + 7.6f, 20.9f), V((north.On.WestCm / 100f) + 1.35f, Floor(north) + 8.35f, 16.1f), 0.5f, 0.034f);
        OutpostKit.Cable(s, mastAt + V(-0.36f, 7.0f, 0), V(-21.8f, Floor(OutpostPlan.Plot("depot")) + 9.9f, -10.75f), 0.8f, 0.03f);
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
