using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// The parts that the outpost's houses have in common: windows, doors, lamps, flues, stairs, pipes and cables. Each is built in the frame that is set: x along the wall as one sees it from outside, y up, z out of it.
/// </summary>
internal static partial class OutpostKit
{
    /// <summary>Builds something in a frame of its own, and sets the one before again.</summary>
    public static void In(OutpostShell shell, Matrix4x4 frame, Action build)
    {
        var before = shell.Frame;
        shell.Frame = frame;
        build();
        shell.Frame = before;
    }

    /// <summary>A small window deep in the wall: a steel frame, a sill that leads the water off, and a drip over it.</summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="up">How high up its hole begins.</param>
    /// <param name="wide">The hole's breadth.</param>
    /// <param name="high">And its height.</param>
    /// <param name="deep">How far in the glass is.</param>
    /// <param name="lamp">The lamp behind it, or 0 for a dark room.</param>
    /// <param name="hasShutter">Whether it has a steel shutter, folded back beside it.</param>
    public static void Window(OutpostShell shell, float up, float wide, float high, float deep, byte lamp, bool hasShutter = false)
    {
        var (half, z) = (wide / 2, -deep);
        var before = shell.Lamp;
        shell.Lamp = lamp;
        shell.Flat([new(-half, up, z), new(half, up, z), new(half, up + high, z), new(-half, up + high, z)], lamp > 0 ? OutpostStuff.LitGlass : OutpostStuff.Glass);
        shell.Lamp = before;
        if (shell.Level > 1)
        {
            return;
        }

        const float bar = 0.045f;
        shell.Box(new(-half, up, z - 0.01f), new(-half + bar, up + high, z + 0.05f), OutpostStuff.Painted, 0.006f);
        shell.Box(new(half - bar, up, z - 0.01f), new(half, up + high, z + 0.05f), OutpostStuff.Painted, 0.006f);
        shell.Box(new(-half, up + high - bar, z - 0.01f), new(half, up + high, z + 0.05f), OutpostStuff.Painted, 0.006f);
        shell.Box(new(-half, up, z - 0.01f), new(half, up + bar, z + 0.05f), OutpostStuff.Painted, 0.006f);
        shell.Box(new(-0.014f, up, z - 0.005f), new(0.014f, up + high, z + 0.03f), OutpostStuff.Painted, 0.004f);
        // The sill stands out of the wall, and so does the drip.
        shell.Beam(new(0, up - 0.012f, z), new(0, up - 0.05f, 0.075f), wide + 0.1f, 0.028f, OutpostStuff.Zinc, 0.004f);
        shell.Box(new(-half - 0.06f, up + high, -0.02f), new(half + 0.06f, up + high + 0.03f, 0.06f), OutpostStuff.Zinc, 0.006f);
        if (!hasShutter)
        {
            return;
        }

        shell.Box(new(half + 0.05f, up - 0.03f, 0.015f), new(half + 0.05f + wide, up + high + 0.03f, 0.04f), OutpostStuff.Painted, 0.006f, 1);
        foreach (var share in shell.IsFine ? new[] { 0.2f, 0.8f } : [])
        {
            var y = up + (share * high);
            shell.Box(new(half + 0.0f, y - 0.025f, 0.03f), new(half + wide - 0.02f, y + 0.025f, 0.052f), OutpostStuff.Zinc, 0.004f);
        }
    }

    /// <summary>A door of boards with steel across it, in its frame, open so many degrees into the room.</summary>
    public static void Door(OutpostShell shell, float wide, float high, float deep, float openDegrees, OutpostStuff stuff = OutpostStuff.Timber)
    {
        var half = wide / 2;
        const float jamb = 0.07f;
        shell.Box(new(-half, 0, -deep), new(-half + jamb, high, 0.02f), OutpostStuff.Beam, 0.008f, 1);
        shell.Box(new(half - jamb, 0, -deep), new(half, high, 0.02f), OutpostStuff.Beam, 0.008f, 1);
        shell.Box(new(-half, high - jamb, -deep), new(half, high, 0.02f), OutpostStuff.Beam, 0.008f, 0);
        shell.Box(new(-half, -0.03f, -deep), new(half, 0.02f, 0.06f), OutpostStuff.Bright, 0.01f, 0);
        var z = openDegrees > 0 ? 0.03f - deep : -0.1f;
        In(shell, Matrix4x4.CreateRotationY(openDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(-half + jamb, 0, z) * shell.Frame, () => Leaf(shell, wide - (2 * jamb) - 0.01f, high - jamb - 0.03f, stuff));
    }

    /// <summary>A lamp in a cage under a dish, on an arm out from the wall; its frame's middle is where the arm sits.</summary>
    /// <returns>Where its light comes from.</returns>
    public static Vector3 WallLamp(OutpostShell shell, byte number, float out_ = 0.45f)
    {
        shell.Box(new(-0.06f, -0.1f, 0), new(0.06f, 0.1f, 0.03f), OutpostStuff.Zinc, 0.006f);
        if (shell.Level < 2)
        {
            shell.Tube([new(0, 0, 0.02f), new(0, 0.06f, 0.12f), new(0, 0.1f, 0.6f * out_), new(0, 0.07f, out_ - 0.05f), new(0, 0, out_)], 0.014f, OutpostStuff.Zinc, 7);
        }

        return Dish(shell, new Vector3(0, 0, out_), number);
    }

    /// <summary>The dish and the glass of a lamp that hangs from a point.</summary>
    public static Vector3 Dish(OutpostShell shell, Vector3 at, byte number)
    {
        var before = shell.Lamp;
        shell.Lathed([at + new Vector3(0, 0.03f, 0), at, at - new Vector3(0, 0.03f, 0), at - new Vector3(0, 0.1f, 0)], [0.03f, 0.05f, 0.09f, 0.17f], OutpostStuff.Painted, 14, true);
        shell.Lamp = number;
        shell.Lathed([at - new Vector3(0, 0.098f, 0), at - new Vector3(0, 0.03f, 0)], [0.16f, 0.085f], OutpostStuff.Zinc, 14, true, true);
        shell.Lathed([at - new Vector3(0, 0.03f, 0), at - new Vector3(0, 0.1f, 0), at - new Vector3(0, 0.16f, 0), at - new Vector3(0, 0.185f, 0)], [0.045f, 0.062f, 0.05f, 0.012f], OutpostStuff.Lamp, 10);
        shell.Lamp = before;
        return Vector3.Transform(at - new Vector3(0, 0.12f, 0), shell.Frame);
    }

    /// <summary>A bare globe that hangs in a room and lights its ceiling too.</summary>
    /// <returns>Where its light comes from.</returns>
    public static Vector3 Globe(OutpostShell shell, Vector3 at, byte number)
    {
        var before = shell.Lamp;
        shell.Rod(at + new Vector3(0, 0.02f, 0), at - new Vector3(0, 0.04f, 0), 0.035f, OutpostStuff.Zinc, 10);
        shell.Lamp = number;
        shell.Lathed([at - new Vector3(0, 0.035f, 0), at - new Vector3(0, 0.055f, 0), at - new Vector3(0, 0.1f, 0), at - new Vector3(0, 0.145f, 0), at - new Vector3(0, 0.165f, 0)], [0.03f, 0.055f, 0.072f, 0.05f, 0.012f], OutpostStuff.Lamp, 12);
        shell.Lamp = before;
        return Vector3.Transform(at - new Vector3(0, 0.1f, 0), shell.Frame);
    }

    /// <summary>A flue of steel with a cowl.</summary>
    /// <returns>Where the smoke comes out.</returns>
    public static Vector3 Flue(OutpostShell shell, Vector3 foot, float high, float radius)
    {
        var top = foot + new Vector3(0, high, 0);
        shell.Rod(foot, top, radius, OutpostStuff.Zinc, 14);
        for (var y = 0.9f; y < high - 0.2f && shell.Level < 2; y += 1.0f)
        {
            shell.Rod(foot + new Vector3(0, y, 0), foot + new Vector3(0, y + 0.05f, 0), radius + 0.012f, OutpostStuff.Steel, 14);
        }

        shell.Lathed([top + new Vector3(0, 0.09f, 0), top + new Vector3(0, 0.12f, 0), top + new Vector3(0, 0.24f, 0)], [radius + 0.1f, radius + 0.1f, 0.02f], OutpostStuff.Sheet, 14);
        foreach (var turn in shell.IsFine ? new[] { 0f, 2.1f, 4.2f } : [])
        {
            var side = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)) * (radius - 0.01f);
            shell.Beam(top + side - new Vector3(0, 0.05f, 0), top + side + new Vector3(0, 0.12f, 0), 0.02f, 0.006f, OutpostStuff.Zinc, 0);
        }

        return Vector3.Transform(top + new Vector3(0, 0.12f, 0), shell.Frame);
    }

    /// <summary>A cable that hangs between two points by its own weight.</summary>
    public static void Cable(OutpostShell shell, Vector3 from, Vector3 to, float sags, float radius = 0.012f)
    {
        const int pieces = 14;
        var steps = Math.Max(4, pieces >> shell.Level);
        shell.Tube([.. Enumerable.Range(0, steps + 1).Select(i => Hanging(from, to, sags, i / (float)steps))], radius, OutpostStuff.Black, 5, true);
    }

    /// <summary>A point of such a cable, so much of the way.</summary>
    public static Vector3 Hanging(Vector3 from, Vector3 to, float sags, float share) => Vector3.Lerp(from, to, share) - new Vector3(0, 4 * sags * share * (1 - share), 0);

    /// <summary>A pipe down a wall from a gutter's outlet, with its clamps and its shoe.</summary>
    public static void DownPipe(OutpostShell shell, float high, float from)
    {
        shell.Tube([new(0, high, 0.09f), new(0, from + 0.16f, 0.09f), new(0, from + 0.06f, 0.13f), new(0, from + 0.02f, 0.24f)], 0.045f, OutpostStuff.Zinc, 10);
        for (var y = from + 0.5f; y < high && shell.IsFine; y += 1.1f)
        {
            shell.Box(new(-0.06f, y, 0), new(0.06f, y + 0.04f, 0.14f), OutpostStuff.Zinc, 0.004f);
        }
    }

    /// <summary>A gutter along an eaves, open upward.</summary>
    public static void Gutter(OutpostShell shell, Vector3 from, Vector3 to)
    {
        if (shell.Level > 1)
        {
            return;
        }

        shell.Beam(from, to, 0.13f, 0.02f, OutpostStuff.Zinc, 0.004f);
        var way = Vector3.Normalize(to - from);
        var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)) * 0.065f;
        shell.Beam(from + side + new Vector3(0, 0.05f, 0), to + side + new Vector3(0, 0.05f, 0), 0.012f, 0.11f, OutpostStuff.Zinc, 0.003f);
        shell.Beam(from - side + new Vector3(0, 0.05f, 0), to - side + new Vector3(0, 0.05f, 0), 0.012f, 0.11f, OutpostStuff.Zinc, 0.003f);
    }

    /// <summary>A stair of steel up along a wall: its foot at the frame's middle, going toward x, on two stringers with a rail on its outer side.</summary>
    public static void Stair(OutpostShell shell, float rises, float goes, float wide, float landing)
    {
        var steps = (int)Math.Round(rises / 0.19f);
        var (up, on) = (rises / steps, goes / steps);
        foreach (var z in new[] { 0.03f, wide - 0.03f })
        {
            shell.Beam(new(0, -0.05f, z), new(goes, rises - 0.05f, z), 0.05f, 0.2f, OutpostStuff.Painted, 0.008f);
        }

        for (var i = 1; i <= steps; i++)
        {
            shell.Box(new((i - 1) * on, (i * up) - 0.04f, 0.05f), new((i * on) + 0.03f, i * up, wide - 0.05f), OutpostStuff.Zinc, 0.006f, 2);
        }

        shell.Box(new(goes, rises - 0.12f, 0), new(goes + landing, rises, wide), OutpostStuff.Zinc, 0.01f, 0);
        shell.Beam(new(goes + landing - 0.06f, rises - 0.1f, wide - 0.06f), new(goes + landing - 0.06f, -1.2f, wide - 0.06f), 0.08f, 0.08f, OutpostStuff.Painted);
        shell.Beam(new(goes + 0.06f, rises - 0.1f, wide - 0.06f), new(goes + 0.06f, -1.2f, wide - 0.06f), 0.08f, 0.08f, OutpostStuff.Painted);
        // The rail: what the hand has been along is worn bright.
        var rail = new Vector3(0, 0.95f, 0);
        shell.Tube([new Vector3(0, up, wide) + rail, new Vector3(goes, rises, wide) + rail, new Vector3(goes + landing, rises, wide) + rail, new Vector3(goes + landing, rises, 0.05f) + rail], 0.022f, OutpostStuff.Bright, 8);
        for (var x = 0.02f; x < goes + landing; x += 0.95f)
        {
            var y = Math.Min(x / goes, 1) * rises;
            shell.Rod(new(x, y - 0.1f, wide), new(x, y + 0.95f, wide), 0.017f, OutpostStuff.Painted, 6, true);
            if (shell.IsFine && x + 0.95f < goes)
            {
                shell.Rod(new(x, y + 0.48f, wide), new(x + 0.95f, y + 0.48f + (0.95f / goes * rises), wide), 0.01f, OutpostStuff.Painted, 5, true);
            }
        }
    }

    /// <summary>
    /// A band of concrete that stands up over a roof's end, along the line that the roof has there, eaves, ridge and eaves; at each eaves it ends in a block. So wide along the ridge, and so high.
    /// </summary>
    public static void Coping(OutpostShell shell, ReadOnlySpan<Vector3> line, float wide, float high)
    {
        for (var i = 0; i + 1 < line.Length; i++)
        {
            var way = Vector3.Normalize(line[i + 1] - line[i]);
            // On past the ridge, so that the two meet there.
            var (from, to) = (line[i] - (i > 0 ? way * 0.24f : default), line[i + 1] + (i + 2 < line.Length ? way * 0.24f : default));
            shell.Beam(from, to, wide, high, OutpostStuff.Cast, 0.035f);
        }

        foreach (var end in new[] { line[0], line[^1] })
        {
            shell.Box(end - new Vector3(wide / 2, 0.5f * high, wide / 2) - new Vector3(0.03f), end + new Vector3(wide / 2, 0.42f * high, wide / 2) + new Vector3(0.03f), OutpostStuff.Moulded, 0.03f);
        }
    }

    /// <summary>Bolts in a row, from one point to another, each standing out along z.</summary>
    public static void Bolts(OutpostShell shell, Vector3 from, Vector3 to, int count, float radius = 0.014f)
    {
        for (var i = 0; i < count && shell.IsFine; i++)
        {
            var at = Vector3.Lerp(from, to, count > 1 ? i / (float)(count - 1) : 0.5f);
            shell.Rod(at, at + new Vector3(0, 0, 0.012f), radius, OutpostStuff.Zinc, 6);
        }
    }

    /// <summary>One of a door's leaves: from its hinge along x.</summary>
    private static void Leaf(OutpostShell shell, float wide, float high, OutpostStuff stuff)
    {
        shell.Box(new(0, 0.02f, -0.025f), new(wide, high, 0.025f), stuff, 0.006f, 1);
        foreach (var y in new[] { 0.28f, high - 0.32f })
        {
            shell.Box(new(0, y, 0.02f), new(wide - 0.06f, y + 0.07f, 0.034f), OutpostStuff.Zinc, 0.004f, 0);
            Bolts(shell, new(0.08f, y + 0.035f, 0.034f), new(wide - 0.14f, y + 0.035f, 0.034f), 4, 0.011f);
        }

        // One takes hold here, on both sides.
        shell.Tube([new(wide - 0.12f, 0.95f, 0.025f), new(wide - 0.12f, 0.95f, 0.075f), new(wide - 0.12f, 1.2f, 0.075f), new(wide - 0.12f, 1.2f, 0.025f)], 0.012f, OutpostStuff.Grip, 7);
        shell.Tube([new(wide - 0.12f, 1.2f, -0.025f), new(wide - 0.12f, 1.2f, -0.075f), new(wide - 0.12f, 0.95f, -0.075f), new(wide - 0.12f, 0.95f, -0.025f)], 0.012f, OutpostStuff.Grip, 7);
    }
}
