using System.Numerics;

namespace Gametest.Generators;

/// <summary>The parts that this world gives: hatches that keep the cold out, lamps that shine only downward, cells that show their charge, exchangers behind baffles, displays that are half dead.</summary>
internal static partial class OutpostKit
{
    /// <summary>A lamp under a ceiling or on an arm: a long housing with fins, that lets no light upward, and its glass on the underside.</summary>
    /// <returns>What shines on it.</returns>
    public static OutpostFace Bar(OutpostShell shell, Vector3 at, byte number, float wide = 0.9f)
    {
        var (half, before) = (wide / 2, shell.Lamp);
        shell.Box(at + new Vector3(-half, -0.05f, -0.08f), at + new Vector3(half, 0.02f, 0.08f), OutpostStuff.Composite, 0.015f, 0);
        for (var x = -half + 0.06f; x < half - 0.04f && shell.IsFine; x += 0.075f)
        {
            shell.Box(at + new Vector3(x, 0.02f, -0.07f), at + new Vector3(x + 0.012f, 0.055f, 0.07f), OutpostStuff.Zinc, 0.002f, 2);
        }

        // Its sides go down past the glass: from afar one sees that it shines on something, and not the lamp.
        foreach (var z in new[] { -0.08f, 0.068f })
        {
            shell.Box(at + new Vector3(-half, -0.1f, z), at + new Vector3(half, -0.05f, z + 0.012f), OutpostStuff.Composite, 0.003f, 0);
        }

        shell.Lamp = number;
        // Only its underside shines, up between the sides.
        shell.Flat([at + new Vector3(-half + 0.05f, -0.055f, -0.045f), at + new Vector3(half - 0.05f, -0.055f, -0.045f), at + new Vector3(half - 0.05f, -0.055f, 0.045f), at + new Vector3(-half + 0.05f, -0.055f, 0.045f)], OutpostStuff.Lamp, new Vector2(-half + 0.05f, 0));
        foreach (var x in new[] { -half, half - 0.05f })
        {
            shell.Box(at + new Vector3(x, -0.1f, -0.07f), at + new Vector3(x + 0.05f, -0.05f, 0.07f), OutpostStuff.Composite, 0.004f, 2);
        }

        shell.Lamp = before;
        return new(Vector3.Transform(at - new Vector3(0, 0.12f, 0), shell.Frame), Vector3.TransformNormal(new Vector3(half - 0.05f, 0, 0), shell.Frame));
    }

    /// <summary>
    /// A hatch in its frame, wide enough for a heavy suit: a slab with a seal all round, four dogs that press it home, one bar for a hand in a glove, and a small thick pane to see by who comes. Open so many degrees into the room.
    /// </summary>
    public static void Hatch(OutpostShell shell, float wide, float high, float deep, float openDegrees)
    {
        var half = wide / 2;
        shell.Frames(new(-half - 0.09f, -0.02f, -0.02f), new(half + 0.09f, high + 0.09f, 0.07f), 0.26f, 0.13f, OutpostStuff.Painted, 0.1f);
        shell.Frames(new(-half + 0.03f, 0.02f, -deep), new(half - 0.03f, high - 0.03f, -deep + 0.06f), 0.18f, 0.06f, OutpostStuff.Black);
        shell.Box(new(-half, -0.05f, -deep), new(half, 0.02f, 0.1f), OutpostStuff.Bright, 0.01f, 0);
        In(shell, Matrix4x4.CreateRotationY(openDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(-half + 0.05f, 0, 0.06f - deep) * shell.Frame, () => HatchLeaf(shell, wide - 0.1f, high - 0.05f));
        if (shell.Level > 1)
        {
            return;
        }

        foreach (var y in new[] { 0.42f, high - 0.5f })
        {
            shell.Rod(new(-half + 0.02f, y, 0.1f - deep), new(-half + 0.02f, y + 0.22f, 0.1f - deep), 0.045f, OutpostStuff.Steel, 12);
        }
    }

    /// <summary>A pane as thick as a hand, in a frame that is bolted on: small, and deep in the wall or in a snout of its own.</summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="up">How high up its hole begins.</param>
    /// <param name="wide">The hole's breadth.</param>
    /// <param name="high">And its height.</param>
    /// <param name="at">Where the glass is: less than nothing within the wall, more without it.</param>
    /// <param name="lamp">The lamp behind it, or 0 for a dark room.</param>
    /// <param name="snout">How far a hood goes out round it from the wall; nothing for none.</param>
    public static void Pane(OutpostShell shell, float up, float wide, float high, float at, byte lamp, float snout = 0, float chance = -1)
    {
        var (half, before) = (wide / 2, shell.Lamp);
        shell.Lamp = lamp;
        shell.Flat([new(-half, up, at), new(half, up, at), new(half, up + high, at), new(-half, up + high, at)], lamp > 0 ? OutpostStuff.LitGlass : OutpostStuff.Glass, chance: chance);
        shell.Lamp = before;
        if (snout > 0)
        {
            shell.Frames(new(-half - 0.13f, up - 0.13f, -0.1f), new(half + 0.13f, up + high + 0.13f, snout), 0.2f, 0.12f, OutpostStuff.Hull, 0.3f);
        }

        if (shell.Level > 1)
        {
            return;
        }

        shell.Frames(new(-half - 0.02f, up - 0.02f, at - 0.02f), new(half + 0.02f, up + high + 0.02f, at + 0.05f), 0.13f, 0.075f, OutpostStuff.Steel);
        for (var i = 0; i < 4; i++)
        {
            var x = (i % 2 == 0 ? -1 : 1) * (half - 0.03f);
            Bolts(shell, new(x, up + (high * (i < 2 ? 0.35f : 0.65f)), at + 0.05f), new(x, 0, 0), 1, 0.013f);
        }
    }

    /// <summary>
    /// Somebody's cargo: a bale in its cloth, or a long flat case, with two straps round it that are drawn tight and sealed. It is nobody else's to open, and has nothing of the crates that one carries. Its middle is at its foot.
    /// </summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="isFlat">Whether it is the case.</param>
    /// <param name="hasPallet">Whether it stands on a pallet of its own, which goes a hand's breadth down from its foot.</param>
    public static void Cargo(OutpostShell shell, bool isFlat, bool hasPallet)
    {
        var (half, high, deep) = isFlat ? (0.45f, 0.18f, 0.2f) : (0.3f, 0.3f, 0.2f);
        var own = shell.Chance(3);
        shell.Box(new(-half, 0, -deep), new(half, high, deep), isFlat ? OutpostStuff.Hull : OutpostStuff.Cloth, isFlat ? 0.03f : 0.055f, 0, isFlat ? 0.3f + (0.5f * own) : own);
        if (hasPallet)
        {
            foreach (var x in new[] { -half + 0.08f, half - 0.08f })
            {
                shell.Box(new(x - 0.05f, -0.1f, -deep - 0.04f), new(x + 0.05f, -0.025f, deep + 0.04f), OutpostStuff.Composite, 0.01f, 2);
            }

            shell.Box(new(-half - 0.05f, -0.03f, -deep - 0.05f), new(half + 0.05f, -0.002f, deep + 0.05f), OutpostStuff.Composite, 0.006f, 0);
        }

        foreach (var x in shell.Level < 2 ? new[] { -0.52f * half, 0.52f * half } : [])
        {
            shell.Box(new(x - 0.024f, -0.004f, -deep - 0.007f), new(x + 0.024f, high + 0.007f, deep + 0.007f), OutpostStuff.Black, 0.006f, 1);
            if (shell.IsFine)
            {
                shell.Box(new(x - 0.036f, high - 0.01f, -0.045f), new(x + 0.036f, high + 0.02f, 0.045f), OutpostStuff.Steel, 0.006f, 0);
            }
        }

        if (shell.IsFine)
        {
            // The seal: a wire from strap to strap, and a disc of lead on it.
            shell.Tube([new(-0.5f * half, 0.62f * high, deep + 0.012f), new(0, 0.5f * high, deep + 0.012f), new(0.5f * half, 0.62f * high, deep + 0.012f)], 0.004f, OutpostStuff.Steel, 5, true);
            shell.Rod(new(0, 0.47f * high, deep + 0.004f), new(0, 0.47f * high, deep + 0.02f), 0.024f, OutpostStuff.Zinc, 12);
        }
    }

    /// <summary>
    /// A wall of small steel doors, each with its lock, as where one keeps what is worth much. They are shut: how much there is behind them is for who owns it to say.
    /// </summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="columns">How many beside each other, a third of a metre each, from x = 0.</param>
    /// <param name="rows">How many over each other.</param>
    public static void ShutPlaces(OutpostShell shell, int columns, int rows)
    {
        const float place = 0.33f;
        const float floor = 0.43f;
        shell.Box(new(-0.04f, 0, -0.24f), new((columns * place) + 0.04f, (rows * floor) + 0.08f, 0.17f), OutpostStuff.Painted, 0.01f, 1, 0.3f);
        for (var i = 0; i < columns * rows && shell.Level < 2; i++)
        {
            var at = new Vector3((i % columns * place) + 0.015f, (i / columns * floor) + 0.05f, 0);
            shell.Box(at + new Vector3(0, 0, 0.16f), at + new Vector3(place - 0.03f, floor - 0.03f, 0.19f), OutpostStuff.Hull, 0.01f, 1, (float)HighlandStone.Chance(i, 911));
            if (shell.IsFine)
            {
                shell.Rod(at + new Vector3(place - 0.075f, 0.2f, 0.185f), at + new Vector3(place - 0.075f, 0.2f, 0.205f), 0.022f, OutpostStuff.Steel, 10);
            }
        }
    }

    /// <summary>A display in a case: its face toward +z, leaning back so many degrees. Which of its parts are dead goes by its number, and with less than nothing all of it is.</summary>
    public static void Display(OutpostShell shell, Vector3 at, float wide, float high, float leansDegrees, float chance)
    {
        In(shell, Matrix4x4.CreateRotationX(-leansDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(at) * shell.Frame, () =>
        {
            var half = wide / 2;
            shell.Rounded(new(-half - 0.04f, -0.04f, -0.07f), new(half + 0.04f, high + 0.04f, 0.012f), 0.035f, OutpostStuff.Composite, 0.01f, hasBack: true);
            shell.Flat([new(-half, 0, 0.014f), new(half, 0, 0.014f), new(half, high, 0.014f), new(-half, high, 0.014f)], chance < 0 ? OutpostStuff.Glass : OutpostStuff.Display, default, 0, chance < 0 ? 0.5f : chance);
            if (shell.IsFine)
            {
                // A bar over it that takes the knocks.
                shell.Tube([new(-half - 0.02f, high + 0.03f, 0.01f), new(-half - 0.02f, high + 0.03f, 0.05f), new(half + 0.02f, high + 0.03f, 0.05f), new(half + 0.02f, high + 0.03f, 0.01f)], 0.007f, OutpostStuff.Steel, 6, true);
            }
        });
    }

    /// <summary>
    /// What gives off a house's warmth: a case with fins in it, and before them a plate that stands off, so that nobody sees the warm side from the land. From x = 0, standing on y = 0, its back at z = 0.
    /// </summary>
    /// <returns>Where the warm air comes up.</returns>
    public static Vector3 Exchanger(OutpostShell shell, float wide, float high, float deep)
    {
        shell.Box(new(0, 0, 0), new(wide, 0.09f, deep), OutpostStuff.Composite, 0.015f, 0);
        shell.Box(new(0, high - 0.05f, 0), new(wide, high, 0.6f * deep), OutpostStuff.Composite, 0.012f, 0);
        shell.Flat([new(0, 0.09f, 0.04f), new(wide, 0.09f, 0.04f), new(wide, high - 0.05f, 0.04f), new(0, high - 0.05f, 0.04f)], OutpostStuff.Black);
        foreach (var x in new[] { 0f, wide - 0.05f })
        {
            shell.Box(new(x, 0.05f, 0), new(x + 0.05f, high - 0.02f, deep), OutpostStuff.Composite, 0.01f, 1);
        }

        for (var x = 0.09f; x < wide - 0.07f && shell.Level < 2; x += shell.IsFine ? 0.05f : 0.15f)
        {
            shell.Box(new(x, 0.09f, 0.05f), new(x + 0.012f, high - 0.06f, 0.6f * deep), OutpostStuff.Zinc, 0, 1);
        }

        shell.Box(new(-0.03f, 0.2f, deep), new(wide + 0.03f, high + 0.06f, deep + 0.035f), OutpostStuff.Hull, 0.012f, 0);
        return Vector3.Transform(new(wide / 2, high + 0.02f, 0.75f * deep), shell.Frame);
    }

    /// <summary>A thick cable with its clamps along a line.</summary>
    public static void Feed(OutpostShell shell, IReadOnlyList<Vector3> line, float radius = 0.038f)
    {
        shell.Tube(line, radius, OutpostStuff.Black, 9, true);
        foreach (var end in new[] { (At: line[0], To: line[1]), (At: line[^1], To: line[^2]) })
        {
            shell.Rod(end.At, end.At + (0.12f * Vector3.Normalize(end.To - end.At)), radius + 0.016f, OutpostStuff.Steel, 10);
        }
    }

    /// <summary>The leaf of a hatch: from its hinge along x, its outer side toward +z.</summary>
    private static void HatchLeaf(OutpostShell shell, float wide, float high)
    {
        shell.Rounded(new(0, 0.03f, -0.07f), new(wide, high, 0.05f), 0.17f, OutpostStuff.Hull, 0.02f, 0.55f, true);
        if (shell.Level > 1)
        {
            return;
        }

        // Pressed deeper in its middle, above and below; between is the bar that one takes hold of.
        foreach (var (low, top) in new[] { (0.2f, 0.82f), (1.28f, high - 0.17f) })
        {
            shell.Frames(new(0.15f, low, 0.045f), new(wide - 0.15f, top, 0.068f), 0.1f, 0.035f, OutpostStuff.Hull, 0.55f);
        }

        shell.Frames(new((wide / 2) - 0.14f, 1.42f, 0.05f), new((wide / 2) + 0.14f, 1.62f, 0.085f), 0.09f, 0.045f, OutpostStuff.Steel);
        shell.Flat([new((wide / 2) - 0.1f, 1.46f, 0.056f), new((wide / 2) + 0.1f, 1.46f, 0.056f), new((wide / 2) + 0.1f, 1.58f, 0.056f), new((wide / 2) - 0.1f, 1.58f, 0.056f)], OutpostStuff.Glass);
        foreach (var z in new[] { 1, -1 })
        {
            shell.Tube([new(0.2f, 1.02f, z * 0.05f), new(0.2f, 1.02f, z * 0.13f), new(wide - 0.16f, 1.02f, z * 0.13f), new(wide - 0.16f, 1.02f, z * 0.05f)], 0.021f, OutpostStuff.Grip, 9);
        }

        foreach (var y in new[] { 0.32f, 0.95f, 1.55f, high - 0.22f })
        {
            shell.Box(new(wide - 0.12f, y, 0.05f), new(wide + 0.02f, y + 0.07f, 0.085f), OutpostStuff.Steel, 0.012f, 0);
        }
    }
}
