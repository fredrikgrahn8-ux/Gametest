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

    /// <summary>A cable that hangs between two points by its own weight.</summary>
    public static void Cable(OutpostShell shell, Vector3 from, Vector3 to, float sags, float radius = 0.012f)
    {
        const int pieces = 14;
        var steps = Math.Max(4, pieces >> shell.Level);
        shell.Tube([.. Enumerable.Range(0, steps + 1).Select(i => Hanging(from, to, sags, i / (float)steps))], radius, OutpostStuff.Black, 5, true);
    }

    /// <summary>A point of such a cable, so much of the way.</summary>
    public static Vector3 Hanging(Vector3 from, Vector3 to, float sags, float share) => Vector3.Lerp(from, to, share) - new Vector3(0, 4 * sags * share * (1 - share), 0);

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

    /// <summary>Bolts in a row, from one point to another, each standing out along z.</summary>
    public static void Bolts(OutpostShell shell, Vector3 from, Vector3 to, int count, float radius = 0.014f)
    {
        for (var i = 0; i < count && shell.IsFine; i++)
        {
            var at = Vector3.Lerp(from, to, count > 1 ? i / (float)(count - 1) : 0.5f);
            shell.Rod(at, at + new Vector3(0, 0, 0.012f), radius, OutpostStuff.Zinc, 6);
        }
    }
}
