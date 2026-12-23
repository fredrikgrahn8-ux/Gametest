using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // Where the panel with the throats is, from the shaft's middle, and how far the cheeks go out beside it.
    private const float BankPanel = 2.72f;
    private const float BankCheeks = 3.2f;
    private const float BankTop = 7.3f;

    // The front, as an angle to either side, where neither fins nor claws are: there the mouth is.
    private const float BankFront = 0.42f;

    private static readonly float[] BankLegs = [60, 180, 300];
    private static readonly Vector2[] BankCheek = [new(1.1f, -0.4f), new(3.06f, -0.4f), new(BankCheeks, -0.2f), new(BankCheeks, 1.95f), new(2.95f, 2.45f), new(1.1f, 2.45f)];
    private static readonly Vector3 BankIn = new(-0.2f, 1.2f, BankPanel);
    private static readonly Vector3 BankOut = new(0.5f, 0.74f, BankPanel);

    /// <summary>
    /// The bank: a credit is a cell in the vault, and here is the vault. It is a shaft that was bored fifteen metres down in the rock, and the sealed cells hang in it on a string, where nobody gets at them and the rock takes their warmth. What
    /// stands over the ground is the shaft's head, which came down whole and with its shield on: a bell in one piece with nothing on its outside that can be unscrewed, held by claws in a poured ring, with fins for the warmth that the rock does
    /// not take. The pipe over it is what the string is drawn up into when it is counted. Nobody works here: one lays a cell in the cradle, and it is felt over, and taken or not.
    /// </summary>
    private void Bank() => Piece("bank", s =>
    {
        var stand = OutpostPlan.Stands.First(p => p.Name == "bank");
        var foot = s.GroundAt(stand.XCm / 100.0, stand.ZCm / 100.0) + SlabOver;
        s.Frame = OutpostShell.Standing(V(OutpostPlan.BankXCm / 100f, foot, OutpostPlan.BankZCm / 100f), 180);
        BankRing(s);
        BankBell(s);
        BankPipe(s);
        BankMouth(s);
        BankJib(s);
        BankCart(s);
    });

    /// <summary>What it stands in: a ring laid by the machine, and round it the fins. There is never snow on them, and one sits there on a cold evening.</summary>
    private static void BankRing(OutpostShell s)
    {
        s.Lathed([V(0, -1.1f, 0), V(0, 0.6f, 0), V(0, 0.7f, 0)], [2.45f, 2.45f, 2.34f], OutpostStuff.Printed, 56);
        s.Lathed([V(0, 0.68f, 0), V(0, 0.82f, 0), V(0, 0.9f, 0)], [2.12f, 2.12f, 2.0f], OutpostStuff.Steel, 48);
        const int fins = 44;
        for (var i = 0; i < fins && s.Level < 2; i += s.IsFine ? 1 : 2)
        {
            var turn = MathF.Tau * (i + 0.5f) / fins;
            if (IsBehind(turn, BankFront + 0.1f))
            {
                At(s, turn, () => s.Box(V(-0.014f, 0.02f, 2.42f), V(0.014f, 0.62f, 2.7f), OutpostStuff.Composite, 0, 1, 0.2f));
            }
        }

        // The pipes that the warmth comes out to them by, one low and one high; each fin is pressed on to both.
        foreach (var high in s.Level < 2 ? new[] { 0.16f, 0.5f } : [])
        {
            s.Tube([.. Enumerable.Range(0, 33).Select(i => float.Lerp(BankFront + 0.08f, MathF.Tau - BankFront - 0.08f, i / 32f)).Select(a => V(2.56f * MathF.Sin(a), high, 2.56f * MathF.Cos(a)))], 0.032f, OutpostStuff.Zinc, 9);
        }

        const int claws = 14;
        for (var i = 0; i < claws; i++)
        {
            var turn = MathF.Tau * (i + 0.5f) / claws;
            if (IsBehind(turn, BankFront))
            {
                At(s, turn, () => Claw(s));
            }
        }
    }

    /// <summary>One of the claws that hold the bell down: it bites over its foot, and is drawn by two bolts as thick as an arm.</summary>
    private static void Claw(OutpostShell s)
    {
        s.Box(V(-0.15f, 0.62f, 1.96f), V(0.15f, 1.02f, 2.27f), OutpostStuff.Hull, 0.03f, 1, 0.9f);
        s.Box(V(-0.11f, 0.94f, 1.72f), V(0.11f, 1.12f, 2.12f), OutpostStuff.Hull, 0.03f, 2, 0.9f);
        foreach (var x in s.IsFine ? new[] { -0.075f, 0.075f } : [])
        {
            s.Rod(V(x, 1.0f, 2.19f), V(x, 1.07f, 2.19f), 0.04f, OutpostStuff.Steel, 6);
        }
    }

    /// <summary>The bell, cast in one: it has no seam, and no fastener that anybody could get at. On its crown are the tiles that it came down through the air on.</summary>
    private static void BankBell(OutpostShell s)
    {
        s.Worn = 1;
        s.Coat = 0.73f;
        s.Lathed([V(0, 0.88f, 0), V(0, 1.1f, 0), V(0, 1.6f, 0), V(0, 2.1f, 0), V(0, 2.5f, 0), V(0, 2.78f, 0)], [1.9f, 1.86f, 1.88f, 1.82f, 1.66f, 1.46f], OutpostStuff.Hull, 60, true);
        s.Worn = 0;
        s.Coat = -1;
        s.Lathed([V(0, 2.72f, 0), V(0, 2.76f, 0), V(0, 2.84f, 0), V(0, 2.88f, 0)], [1.5f, 1.55f, 1.49f, 1.4f], OutpostStuff.Steel, 48, true);
        s.Lathed([V(0, 2.84f, 0), V(0, 3.02f, 0), V(0, 3.17f, 0), V(0, 3.27f, 0)], [1.42f, 1.18f, 0.85f, 0.42f], OutpostStuff.Tile, 48, true);
        // The two eyes that it was let down by; they have been burnt off, as nobody is to lift it again.
        foreach (var turn in new[] { 1.35f, MathF.Tau - 1.35f })
        {
            At(s, turn, () =>
            {
                s.Box(V(-0.16f, 2.2f, 1.6f), V(0.16f, 2.52f, 1.86f), OutpostStuff.Hull, 0.03f, 1, 0.9f);
                OutpostKit.Weld(s, V(-0.14f, 2.3f, 1.87f), V(0.14f, 2.34f, 1.87f));
            });
        }
    }

    /// <summary>The pipe that the string of cells is drawn up into, stayed on three legs; one sees it over the houses.</summary>
    private static void BankPipe(OutpostShell s)
    {
        s.Coat = 0.3f;
        s.Rod(V(0, 3.2f, 0), V(0, BankTop - 0.2f, 0), 0.3f, OutpostStuff.Hull, 28);
        s.Coat = 0.9f;
        foreach (var (low, high) in s.Level < 2 ? new[] { (3.24f, 3.52f), (5.1f, 5.3f) } : [])
        {
            s.Lathed([V(0, low, 0), V(0, low + 0.03f, 0), V(0, high - 0.03f, 0), V(0, high, 0)], [0.4f, 0.43f, 0.43f, 0.4f], OutpostStuff.Hull, 28);
        }

        // On top is the drum that draws, in its case, and it is wider than the pipe.
        s.Coat = 0.12f;
        s.Rod(V(-0.52f, BankTop, 0), V(0.52f, BankTop, 0), 0.42f, OutpostStuff.Hull, 28);
        s.Coat = -1;
        s.Rod(V(0.5f, BankTop, 0), V(0.72f, BankTop, 0), 0.2f, OutpostStuff.Steel, 16);
        s.Rod(V(-0.62f, BankTop, 0), V(-0.5f, BankTop, 0), 0.3f, OutpostStuff.Steel, 18);
        foreach (var turn in BankLegs)
        {
            At(s, turn * MathF.PI / 180, () =>
            {
                s.Rod(V(0, 2.7f, 1.46f), V(0, 5.2f, 0.4f), 0.055f, OutpostStuff.Hull, 12);
                s.Box(V(-0.12f, 2.62f, 1.34f), V(0.12f, 2.82f, 1.6f), OutpostStuff.Steel, 0.02f, 1);
                s.Box(V(-0.09f, 5.1f, 0.3f), V(0.09f, 5.3f, 0.5f), OutpostStuff.Steel, 0.015f, 1);
            });
        }

        if (s.Level > 1)
        {
            return;
        }

        OutpostKit.Whip(s, V(-0.2f, BankTop + 0.38f, 0), 1.7f);
        At(s, 0.7f, () => OutpostKit.Eye(s, V(0, 4.4f, 0.28f), 0, 30));
        At(s, MathF.Tau - 1.5f, () => OutpostKit.Eye(s, V(0, 4.4f, 0.28f), 0, 25));
        // Whoever counts goes up behind, where the pipe has its lid.
        OutpostKit.In(s, Matrix4x4.CreateRotationY(MathF.PI) * s.Frame, () =>
        {
            OutpostKit.Feed(s, [V(0.2f, 3.1f, 0.75f), V(0.2f, 3.6f, 0.36f), V(0.2f, BankTop - 0.35f, 0.3f)], 0.03f);
            s.Rounded(V(-0.17f, 3.75f, 0.2f), V(0.17f, 4.75f, 0.33f), 0.12f, OutpostStuff.Hull, 0.02f, 0.62f);
            for (var y = 3.9f; y < 4.7f && s.IsFine; y += 0.35f)
            {
                s.Box(V(0.12f, y, 0.3f), V(0.22f, y + 0.08f, 0.36f), OutpostStuff.Steel, 0.01f, 0);
            }
        });
    }

    /// <summary>
    /// The mouth: two cheeks and a brow of the same thick casting, so far out that nobody behind sees what one has in one's hands. Between them, in the middle, is the throat that a cell goes in by, with its cradle; what one takes out comes in the
    /// lower one to the right.
    /// </summary>
    private static void BankMouth(OutpostShell s)
    {
        s.Worn = 1;
        s.Prism(BankCheek, -1.05f, -0.8f, OutpostStuff.Hull, 0.73f);
        s.Prism(BankCheek, 0.8f, 1.05f, OutpostStuff.Hull, 0.73f);
        s.Prism([new(1.1f, 2.18f), new(3.1f, 2.18f), new(3.34f, 2.24f), new(3.34f, 2.36f), new(2.95f, 2.56f), new(1.1f, 2.56f)], -1.09f, 1.09f, OutpostStuff.Hull, 0.73f);
        s.Box(V(-0.82f, -0.4f, 1.1f), V(0.82f, 2.2f, BankPanel), OutpostStuff.Composite, 0, 1, 0.35f);
        s.Worn = 0;
        // The step that wears bright, for whoever is not tall.
        s.Box(V(-0.8f, -0.3f, BankPanel - 0.1f), V(0.8f, 0.09f, BankCheeks - 0.03f), OutpostStuff.Steel, 0.012f, 0);
        if (s.Level > 1)
        {
            return;
        }

        BankThroat(s);
        BankGives(s);
        OutpostKit.Display(s, V(0.42f, 1.5f, BankPanel + 0.07f), 0.38f, 0.26f, 8, 0.35f);
        foreach (var x in new[] { -0.8f, 0.8f })
        {
            // What one leans on while it weighs and feels.
            s.Box(V(x - 0.02f, 0.92f, BankPanel), V(x + 0.02f, 1.02f, BankCheeks - 0.02f), OutpostStuff.Black, 0.01f, 2);
        }

        // The seals of cells that it would not have: it cuts them off, and people hang them here, to be laughed at.
        s.Rod(V(-0.68f, 1.86f, BankPanel), V(-0.68f, 1.88f, BankPanel + 0.16f), 0.007f, OutpostStuff.Steel, 6);
        for (var i = 0; i < 7 && s.IsFine; i++)
        {
            var (at, round) = (V(-0.68f + (0.012f * ((i % 3) - 1)), 1.815f, BankPanel + 0.03f + (0.018f * i)), 0.05f + (0.008f * (i % 2)));
            s.Tube([.. Enumerable.Range(0, 13).Select(k => MathF.Tau * k / 12).Select(a => at + V(round * MathF.Sin(a), round * MathF.Cos(a), 0.012f * MathF.Sin(a + i)))], 0.006f, i % 3 == 1 ? OutpostStuff.Grip : OutpostStuff.Zinc, 5, true);
        }
    }

    /// <summary>Where the cell goes in: a cradle in the shape of its case, a square throat as wide as that, and round it the heavy ring that feels the seal over and shuts. The lever by it sends it down.</summary>
    private static void BankThroat(OutpostShell s)
    {
        var (x, y, z) = (BankIn.X, BankIn.Y, BankIn.Z);
        const float half = 0.155f;
        s.Rod(V(x, y, z - 0.02f), V(x, y, z + 0.045f), 0.45f, OutpostStuff.Steel, 44);
        s.Coat = 0.9f;
        s.Lathed([V(x, y, z + 0.03f), V(x, y, z + 0.13f), V(x, y, z + 0.165f)], [0.4f, 0.39f, 0.35f], OutpostStuff.Hull, 44);
        s.Coat = -1;
        // The throat itself, dark, with a rim that cases have worn bright.
        s.Flat([V(x - half, y - 0.19f, z + 0.168f), V(x + half, y - 0.19f, z + 0.168f), V(x + half, y + 0.19f, z + 0.168f), V(x - half, y + 0.19f, z + 0.168f)], OutpostStuff.Black);
        s.Frames(V(x - half - 0.045f, y - 0.235f, z + 0.15f), V(x + half + 0.045f, y + 0.235f, z + 0.195f), 0.06f, 0.05f, OutpostStuff.Bright);
        for (var i = 0; i < 12 && s.IsFine; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 12);
            s.Rod(V(x + (0.425f * cos), y + (0.425f * sin), z + 0.04f), V(x + (0.425f * cos), y + (0.425f * sin), z + 0.065f), 0.016f, OutpostStuff.Bright, 6);
        }

        // The cradle: a bed between two sides, open toward whoever stands there.
        s.Box(V(x - half, y - 0.225f, z + 0.17f), V(x + half, y - 0.2f, BankCheeks - 0.06f), OutpostStuff.Bright, 0.006f, 2);
        foreach (var side in new[] { -1, 1 })
        {
            s.Box(V(x + (side * (half + 0.012f)) - 0.012f, y - 0.225f, z + 0.17f), V(x + (side * (half + 0.012f)) + 0.012f, y - 0.12f, BankCheeks - 0.1f), OutpostStuff.Steel, 0.005f, 2);
            s.Beam(V(x + (side * 0.12f), y - 0.24f, BankCheeks - 0.12f), V(x + (side * 0.12f), y - 0.62f, z), 0.04f, 0.05f, OutpostStuff.Steel, 0.006f);
        }

        // The lever, on its boss.
        s.Rod(V(0.36f, 1.12f, z), V(0.36f, 1.12f, z + 0.1f), 0.075f, OutpostStuff.Steel, 18);
        s.Beam(V(0.36f, 1.12f, z + 0.09f), V(0.5f, 1.38f, z + 0.13f), 0.045f, 0.025f, OutpostStuff.Steel, 0.006f, V(0, 0, 1));
        s.Rod(V(0.475f, 1.333f, z + 0.15f), V(0.55f, 1.473f, z + 0.17f), 0.026f, OutpostStuff.Grip, 12);
        OutpostKit.Stripes(s, -0.76f, 0.1f, 0.33f, 0.41f, z + 0.004f);
    }

    /// <summary>Where a pack comes out: a lower throat with a lip that it stops against.</summary>
    private static void BankGives(OutpostShell s)
    {
        var (x, y, z) = (BankOut.X, BankOut.Y, BankOut.Z);
        s.Flat([V(x - 0.17f, y - 0.17f, z + 0.006f), V(x + 0.17f, y - 0.17f, z + 0.006f), V(x + 0.17f, y + 0.15f, z + 0.006f), V(x - 0.17f, y + 0.15f, z + 0.006f)], OutpostStuff.Black);
        s.Frames(V(x - 0.23f, y - 0.23f, z - 0.01f), V(x + 0.23f, y + 0.21f, z + 0.06f), 0.07f, 0.06f, OutpostStuff.Steel);
        s.Box(V(x - 0.18f, y - 0.2f, z), V(x + 0.18f, y - 0.175f, z + 0.3f), OutpostStuff.Bright, 0.006f, 2);
        s.Box(V(x - 0.18f, y - 0.2f, z + 0.28f), V(x + 0.18f, y - 0.11f, z + 0.305f), OutpostStuff.Bright, 0.008f, 0);
    }

    /// <summary>The jib from the pipe out over whoever stands before the mouth: ten cells in one case are more than one lifts, and under its end hangs the lamp.</summary>
    private void BankJib(OutpostShell s)
    {
        var (root, end) = (V(0, 4.75f, 0.25f), V(0, 4.35f, 4.35f));
        s.Beam(root, end, 0.1f, 0.16f, OutpostStuff.Hull, 0.012f, chance: 0.12f);
        s.Rod(V(0, 6.6f, 0.28f), Vector3.Lerp(root, end, 0.72f) + V(0, 0.08f, 0), 0.022f, OutpostStuff.Steel, 8);
        s.Box(V(-0.12f, 6.5f, 0.2f), V(0.12f, 6.7f, 0.38f), OutpostStuff.Steel, 0.015f, 1);
        s.Box(V(-0.16f, 4.6f, 0.2f), V(0.16f, 4.92f, 0.42f), OutpostStuff.Steel, 0.02f, 1);
        var lamp = V(0, 3.62f, 4.2f);
        foreach (var x in new[] { -0.3f, 0.3f })
        {
            s.Rod(lamp + V(x, 0, 0), V(0.2f * x, 4.32f, 4.2f), 0.012f, OutpostStuff.Steel, 6, true);
        }

        var face = OutpostKit.Bar(s, lamp, 20, 1.2f);
        Light(20, OutpostLampSort.Hanging, face, -Vector3.UnitY + (0.3f * Vector3.TransformNormal(-Vector3.UnitZ, s.Frame)), 9, 0.9f);
        if (s.Level > 1)
        {
            return;
        }

        // The runner, pushed in to the pipe, and its hook over everybody's head.
        var at = Vector3.Lerp(root, end, 0.6f);
        s.Box(at + V(-0.09f, -0.2f, -0.13f), at + V(0.09f, -0.06f, 0.13f), OutpostStuff.Painted, 0.015f, 2);
        s.Rod(at - V(0.12f, 0.14f, 0), at + V(0.12f, -0.14f, 0), 0.05f, OutpostStuff.Steel, 12);
        s.Rod(at - V(0, 0.2f, 0), at - V(0, 1.15f, 0), 0.007f, OutpostStuff.Steel, 5, true);
        s.Lathed([at - V(0, 1.02f, 0), at - V(0, 1.16f, 0)], [0.055f, 0.035f], OutpostStuff.Painted, 12);
        s.Tube([.. Enumerable.Range(0, 7).Select(i => 0.7f * i).Select(a => at + V(0.055f * MathF.Sin(a), -1.215f + (0.055f * MathF.Cos(a)), 0))], 0.014f, OutpostStuff.Grip, 6);
    }

    /// <summary>The cart that cells are drawn here on, set down where it is in nobody's way: two cassettes on it, that somebody waits to have fetched.</summary>
    private static void BankCart(OutpostShell s)
    {
        var at = V(-3.3f, 0, 2.15f);
        var there = Vector3.Transform(at, s.Frame);
        at.Y = s.GroundAt(there.X, there.Z) - s.Frame.Translation.Y;
        OutpostKit.In(s, Matrix4x4.CreateTranslation(at) * s.Frame, () =>
        {
            s.Rounded(V(-0.34f, -0.58f, 0), V(0.34f, 0.58f, 0.05f), 0.08f, OutpostStuff.Hull, 0.008f, 0.62f, true, new Matrix4x4(1, 0, 0, 0, 0, 0, -1, 0, 0, 1, 0, 0, 0, 0.3f, 0, 1));
            foreach (var (x, z) in new[] { (-0.33f, -0.38f), (0.33f, -0.38f), (-0.33f, 0.38f), (0.33f, 0.38f) })
            {
                s.Rod(V(x - 0.05f, 0.15f, z), V(x + 0.05f, 0.15f, z), 0.15f, OutpostStuff.Black, 18);
                s.Rod(V(x - 0.055f, 0.15f, z), V(x + 0.055f, 0.15f, z), 0.07f, OutpostStuff.Zinc, 12);
            }

            s.Tube([V(-0.24f, 0.3f, -0.55f), V(-0.24f, 0.92f, -0.66f), V(0.24f, 0.92f, -0.66f), V(0.24f, 0.3f, -0.55f)], 0.02f, OutpostStuff.Steel, 9);
            s.Rod(V(-0.17f, 0.92f, -0.66f), V(0.17f, 0.92f, -0.66f), 0.027f, OutpostStuff.Grip, 10);
            OutpostKit.Cassette(s, V(-0.15f, 0.352f, 0.22f), 0.95f);
            OutpostKit.Cassette(s, V(0.15f, 0.352f, 0.2f), 0.9f);
        });
    }

    /// <summary>What is built within has its front so far round from the mouth.</summary>
    private static void At(OutpostShell s, float turn, Action build) => OutpostKit.In(s, Matrix4x4.CreateRotationY(turn) * s.Frame, build);

    /// <summary>Whether something so far round, from 0 to a whole turn, is clear of the front.</summary>
    private static bool IsBehind(float turn, float front) => turn > front && turn < MathF.Tau - front;
}
