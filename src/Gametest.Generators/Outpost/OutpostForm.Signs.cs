using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    /// <summary>What a sign says here. There are no words on them: half of those who come have another tongue.</summary>
    private enum Says
    {
        /// <summary>The tag that hangs on the board, with its holes in rows: here is what is asked for.</summary>
        Work,

        /// <summary>The gate's hoop, and an arrow in through it: here one goes out.</summary>
        Out,

        /// <summary>A cell that lies down: here are those that count as money.</summary>
        Cells,
    }

    // What each of them is painted of, on a net of its own; and how wide and high that net is.
    private static readonly Vector2[][] WorkMarks =
    [
        [new(0, 0), new(1.1f, 0), new(1.1f, 10.4f), new(0, 11.2f)], [new(8.9f, 0), new(10, 0), new(10, 11.2f), new(8.9f, 10.4f)], [new(1.1f, 0), new(8.9f, 0), new(8.9f, 1.1f), new(1.1f, 1.1f)],
        [new(0, 11.2f), new(1.1f, 10.4f), new(2.6f, 11.9f), new(2.2f, 13)], [new(10, 11.2f), new(7.8f, 13), new(7.4f, 11.9f), new(8.9f, 10.4f)], [new(2.6f, 11.9f), new(7.4f, 11.9f), new(7.8f, 13), new(2.2f, 13)],
        [new(2, 7.8f), new(3.6f, 7.8f), new(3.6f, 9.4f), new(2, 9.4f)], [new(4.4f, 7.8f), new(8, 7.8f), new(8, 9.4f), new(4.4f, 9.4f)], [new(2, 5), new(3.6f, 5), new(3.6f, 6.6f), new(2, 6.6f)],
        [new(4.4f, 5), new(8, 5), new(8, 6.6f), new(4.4f, 6.6f)], [new(2, 2.2f), new(3.6f, 2.2f), new(3.6f, 3.8f), new(2, 3.8f)], [new(4.4f, 2.2f), new(6.6f, 2.2f), new(6.6f, 3.8f), new(4.4f, 3.8f)],
    ];

    private static readonly Vector2[][] OutMarks =
    [
        [new(0, 0), new(2, 0), new(2, 6.6f), new(0, 7.2f)], [new(0, 7.2f), new(2, 6.6f), new(3.9f, 8.6f), new(3, 10.6f)], [new(3.9f, 8.6f), new(9.1f, 8.6f), new(10, 10.6f), new(3, 10.6f)],
        [new(13, 7.2f), new(10, 10.6f), new(9.1f, 8.6f), new(11, 6.6f)], [new(11, 0), new(13, 0), new(13, 7.2f), new(11, 6.6f)],
        [new(5.6f, 0), new(7.4f, 0), new(7.4f, 3.6f), new(5.6f, 3.6f)], [new(3.7f, 3.6f), new(9.3f, 3.6f), new(6.5f, 7.2f)],
    ];

    private static readonly Vector2[][] CellMarks =
    [
        [new(0, 0), new(12, 0), new(12, 1.1f), new(0, 1.1f)], [new(0, 5.9f), new(12, 5.9f), new(12, 7), new(0, 7)], [new(0, 1.1f), new(1.1f, 1.1f), new(1.1f, 5.9f), new(0, 5.9f)],
        [new(10.9f, 1.1f), new(12, 1.1f), new(12, 5.9f), new(10.9f, 5.9f)], [new(12, 2.3f), new(13.2f, 2.3f), new(13.2f, 4.7f), new(12, 4.7f)],
        [new(2, 1.9f), new(3.7f, 1.9f), new(3.7f, 5.1f), new(2, 5.1f)], [new(4.6f, 1.9f), new(6.3f, 1.9f), new(6.3f, 5.1f), new(4.6f, 5.1f)], [new(7.2f, 1.9f), new(8.9f, 1.9f), new(8.9f, 5.1f), new(7.2f, 5.1f)],
    ];

    private static readonly Vector2[][] ArrowMarks = [[new(0, 2.6f), new(5, 2.6f), new(5, 5), new(0, 5)], [new(5, 0.6f), new(8.4f, 3.8f), new(5, 7)]];

    private static readonly Vector2 WorkNet = new(10, 13);
    private static readonly Vector2 OutNet = new(13, 10.6f);
    private static readonly Vector2 CellNet = new(13.2f, 7);
    private static readonly Vector2 ArrowNet = new(8.4f, 7.6f);

    /// <summary>
    /// A plate with one of the three signs: pale hull, and on it black through a stencil, so large that it is read across the yard. Its middle is the frame's; it is seen from +z.
    /// </summary>
    /// <param name="s">Where it is built.</param>
    /// <param name="says">What is on it.</param>
    /// <param name="size">How wide and high the plate is.</param>
    /// <param name="points">Whether an arrow says where one goes: less than nothing to the left, more to the right, 0 for none.</param>
    private static void Sign(OutpostShell s, Says says, Vector2 size, int points = 0)
    {
        const float chance = 0.3f;
        var (half, tall) = (size.X / 2, size.Y / 2);
        s.Worn = 1;
        s.Rounded(V(-half, -tall, -0.03f), V(half, tall, 0.02f), 0.09f, OutpostStuff.Hull, 0.008f, chance, true);
        s.Worn = 0;
        if (s.Level < 2)
        {
            // It is stiff by two ribs on its back.
            foreach (var y in new[] { -0.6f * tall, 0.6f * tall })
            {
                s.Box(V(-half + 0.08f, y - 0.03f, -0.08f), V(half - 0.08f, y + 0.03f, -0.028f), OutpostStuff.Steel, 0.006f, 0);
            }
        }

        var room = new Vector2(points == 0 ? size.X : size.X * 0.62f, size.Y) * 0.84f;
        var middle = points == 0 ? 0 : -MathF.Sign(points) * 0.17f * size.X;
        var (marks, net) = says switch { Says.Work => (WorkMarks, WorkNet), Says.Out => (OutMarks, OutNet), _ => (CellMarks, CellNet) };
        Painted(s, marks, net, new(middle, 0), Math.Min(room.X / net.X, room.Y / net.Y), chance);
        if (points != 0)
        {
            Painted(s, ArrowMarks, ArrowNet, new(MathF.Sign(points) * 0.33f * size.X, 0), 0.26f * size.X / ArrowNet.X, chance, points < 0);
        }
    }

    /// <summary>Paints a sign's pieces round a point, each part of its net so large; and turned about, when it is to point to the left.</summary>
    private static void Painted(OutpostShell s, Vector2[][] marks, Vector2 net, Vector2 middle, float unit, float chance, bool isTurned = false)
    {
        foreach (var mark in marks)
        {
            var corners = mark.Select(p => middle + (unit * (p - (net / 2)) * new Vector2(isTurned ? -1 : 1, 1)));
            Vector3[] on = [.. (isTurned ? corners.Reverse() : corners).Select(p => V(p.X, p.Y, 0.023f))];
            s.Flat(on, OutpostStuff.Mark, new(on[0].X, on[0].Y), 0, chance);
        }
    }

    // Where the board's posts are from its middle, and how high they go.
    private static readonly float[] BoardPosts = [-2.2f, 2.2f];
    private const float BoardHigh = 5.62f;

    /// <summary>
    /// The board's sign, that the evening begins under: a tag like those that hang there, but as high as a man and more. It hangs on two hooks from a beam between the board's own posts, and has the same on its back for whoever comes home.
    /// </summary>
    /// <param name="s">The board's shell, in the frame of the one who reads it.</param>
    private static void BoardTag(OutpostShell s)
    {
        s.Beam(V(BoardPosts[0] - 0.12f, BoardHigh - 0.06f, 0), V(BoardPosts[1] + 0.12f, BoardHigh - 0.06f, 0), 0.1f, 0.12f, OutpostStuff.Hull, 0.012f, chance: 0.62f);
        foreach (var x in BoardPosts)
        {
            s.Rod(V(x, BoardHigh - 0.62f, 0), V(x - (0.5f * MathF.Sign(x)), BoardHigh - 0.1f, 0), 0.03f, OutpostStuff.Steel, 8);
        }

        foreach (var x in new[] { -0.44f, 0.44f })
        {
            s.Rod(V(x, BoardHigh - 0.36f, 0), V(x, BoardHigh - 0.1f, 0), 0.02f, OutpostStuff.Bright, 8);
        }

        const float half = 0.86f;
        const float low = -2.2f;
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, BoardHigh - 0.34f, 0) * s.Frame, () =>
        {
            s.Worn = 1;
            s.Plate([V(-half, low, 0.02f), V(half, low, 0.02f), V(half, -0.28f, 0.02f), V(half - 0.36f, 0, 0.02f), V(-half + 0.36f, 0, 0.02f), V(-half, -0.28f, 0.02f)], 0.04f, OutpostStuff.Hull, OutpostStuff.Hull, 0.3f);
            s.Worn = 0;
            Vector2 middle = new(0, low / 2);
            const float unit = 0.157f;
            Painted(s, WorkMarks, WorkNet, middle, unit, 0.3f);
            OutpostKit.In(s, Matrix4x4.CreateRotationY(MathF.PI) * s.Frame, () => Painted(s, WorkMarks, WorkNet, middle, unit, 0.3f));
        });
    }

    /// <summary>
    /// The way out: over the hoop its own sign, toward the yard; and the hoop's legs in black and pale by turns, so that one who drives a crawler home in snow sees how wide it is.
    /// </summary>
    /// <param name="s">The gate's shell, in the frame of the hoop.</param>
    private static void GateSign(OutpostShell s)
    {
        var toYard = new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 0, 1) * s.Frame;
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-23.95f, 6.75f, 0.4f) * toYard, () =>
        {
            Sign(s, Says.Out, new(2.9f, 2.4f));
            OutpostKit.In(s, Matrix4x4.CreateRotationY(MathF.PI) * s.Frame, () => GateSignBack(s));
        });
        foreach (var z in new[] { -24.8f, -23.1f })
        {
            s.Rod(V(-0.33f, 5.2f, z), V(-0.33f, 7.6f, z), 0.045f, OutpostStuff.Steel, 10);
            s.Rod(V(0.3f, 5.35f, z), V(-0.31f, 7.0f, z), 0.03f, OutpostStuff.Steel, 8);
        }

        // On the flange, that is as broad as two hands.
        foreach (var (a, b) in new[] { (GateHoop[0], GateHoop[1]), (GateHoop[1], GateHoop[2]), (GateHoop[6], GateHoop[5]), (GateHoop[7], GateHoop[6]) })
        {
            var way = Vector2.Normalize(b - a);
            var side = 0.17f * new Vector2(way.Y, -way.X);
            for (var at = 0.55f; at + 0.4f < Vector2.Distance(a, b); at += 0.84f)
            {
                var (low, high) = (a + (at * way), a + ((at + 0.42f) * way));
                OutpostKit.In(s, toYard, () => s.Flat([On(low - side), On(low + side), On(high + side), On(high - side)], OutpostStuff.Mark, low, 0, 0.62f));
            }
        }

        static Vector3 On(Vector2 p) => V(p.X, p.Y, 0.449f);
    }

    /// <summary>
    /// The back of the gate's sign, which one sees when one comes home: the plate was a lid on a ship of the company's, and has its name still, thinly rolled over. What holds it is bolted through. It was warmed once against ice; what that costs is counted in cells now, and somebody has taken the rest of the cable.
    /// </summary>
    /// <param name="s">The gate's shell, in the frame of the sign's back: its middle, seen from +z.</param>
    private static void GateSignBack(OutpostShell s)
    {
        if (s.Level > 1)
        {
            return;
        }

        const float grey = 0.5f;
        const float high = 0.28f;
        const float post = 0.85f;
        s.Rounded(V(-1.38f, 0.12f, 0.03f), V(1.36f, 0.62f, 0.034f), 0.02f, OutpostStuff.Hull, 0, grey);
        CompanyWord(s, V(-CompanyWordLong(high) / 2, 0.24f, 0.0365f), high, Left.Under, grey);
        // A lip all round, as every lid has, and an upright at each end.
        s.Frames(V(-1.45f, -1.2f, 0.03f), V(1.45f, 1.2f, 0.075f), 0.09f, 0.05f, OutpostStuff.Hull, 0.3f);
        foreach (var x in new[] { -1.2f, 0f, 1.2f })
        {
            s.Box(V(x - 0.025f, -1.14f, 0.028f), V(x + 0.025f, x == 0 ? 0.06f : 1.14f, 0.07f), OutpostStuff.Hull, 0.005f, 1, 0.3f);
        }

        foreach (var x in new[] { -post, post })
        {
            foreach (var y in new[] { -0.72f, 0.72f })
            {
                s.Box(V(x - 0.13f, y - 0.07f, 0.078f), V(x + 0.13f, y + 0.07f, 0.128f), OutpostStuff.Zinc, 0.012f, 0);
                foreach (var side in s.IsFine ? new[] { -0.095f, 0.095f } : [])
                {
                    s.Rod(V(x + side, y, 0.12f), V(x + side, y, 0.15f), 0.018f, OutpostStuff.Steel, 6);
                }
            }
        }

        // What warmed it: a flat loop glued on, a case, and a cable that ends where it was cut.
        s.Tube([V(-0.2f, -0.5f, 0.036f), V(-0.62f, -0.5f, 0.036f), V(-0.62f, -0.3f, 0.036f), V(0.66f, -0.3f, 0.036f), V(0.66f, -0.1f, 0.036f), V(-0.62f, -0.1f, 0.036f)], 0.012f, OutpostStuff.Black, 5, true);
        OutpostKit.Case(s, V(-0.24f, -0.62f, 0.03f), V(0.14f, -0.36f, 0.14f), 0.62f);
        s.Tube([V(0.06f, -0.6f, 0.09f), V(0.07f, -0.95f, 0.12f), V(0.12f, -1.42f, 0.14f), V(0.21f, -1.74f, 0.17f)], 0.017f, OutpostStuff.Black, 7, true);
        s.Rod(V(0.21f, -1.74f, 0.17f), V(0.226f, -1.79f, 0.176f), 0.008f, OutpostStuff.Bright, 5);
        OutpostKit.Patch(s, V(-1.1f, -1.05f, 0.03f), V(-0.55f, -0.8f, 0.03f), 0.62f, 0.02f);
    }

    /// <summary>The bank's: the cell on the pipe, over the roofs; and over the mouth one such itself, out of the first string, that gave all it had and was set up here.</summary>
    /// <param name="s">The bank's shell, in its frame.</param>
    private static void BankSign(OutpostShell s)
    {
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 6.0f, 0.46f) * s.Frame, () => Sign(s, Says.Cells, new(2.5f, 1.5f)));
        foreach (var y in new[] { 5.6f, 6.4f })
        {
            s.Box(V(-0.36f, y - 0.05f, -0.3f), V(0.36f, y + 0.05f, 0.4f), OutpostStuff.Steel, 0.015f, 0);
        }

        const float foot = 2.6f;
        const float half = 0.86f;
        s.Worn = 1;
        s.Rounded(V(-half, foot, 2.35f), V(half, foot + 0.86f, 2.95f), 0.12f, OutpostStuff.Hull, 0.03f, 0.3f, true);
        s.Worn = 0;
        s.Rounded(V(half - 0.02f, foot + 0.25f, 2.45f), V(half + 0.15f, foot + 0.61f, 2.85f), 0.05f, OutpostStuff.Bright, 0.01f, 0.5f, true);
        for (var i = 0; i < 3; i++)
        {
            // Its bars stood behind glass, and are dark.
            s.Box(V(-0.62f + (0.38f * i), foot + 0.2f, 2.9f), V(-0.36f + (0.38f * i), foot + 0.66f, 2.965f), OutpostStuff.Black, 0.012f, 1);
        }

        foreach (var x in s.Level < 2 ? new[] { -half + 0.1f, half - 0.16f } : [])
        {
            s.Box(V(x, foot - 0.12f, 2.33f), V(x + 0.06f, foot + 0.88f, 2.97f), OutpostStuff.Steel, 0.01f, 1);
        }
    }

    /// <summary>Where one leaves the pad for the board and the gate, a post by the low wall says so: the same two signs, each with its arrow.</summary>
    private static void WayPost(OutpostShell s)
    {
        const float x = 21.1f;
        const float z = -6.2f;
        var foot = s.GroundAt(x, z);
        s.Rod(V(x, foot - 0.4f, z), V(x, foot + 3.95f, z), 0.06f, OutpostStuff.Composite, 14);
        s.Rod(V(x, foot + 0.3f, z), V(x, foot + 0.58f, z), 0.1f, OutpostStuff.Steel, 14);
        OutpostKit.In(s, new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, x - 0.12f, foot, z, 1) * s.Frame, () =>
        {
            foreach (var (says, y) in new[] { (Says.Work, 3.4f), (Says.Out, 2.45f) })
            {
                OutpostKit.In(s, Matrix4x4.CreateTranslation(0, y, 0) * s.Frame, () => Sign(s, says, new(1.35f, 0.88f), -1));
            }
        });
    }
}
