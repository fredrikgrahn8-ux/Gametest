using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// The small parts that all the houses draw from, each with a use: what leads water off, what one climbs and holds on to, what shuts a pipe, what a thing is tied or lifted by, and how something was mended. Built in a wall's frame: x along it as
/// one sees it from outside, y up, z out of it, and the wall at z = 0.
/// </summary>
internal static partial class OutpostKit
{
    /// <summary>A spout: what a flat roof's water leaves by, far enough out that it does not run down the wall; it does all the same.</summary>
    public static void Spout(OutpostShell shell, Vector3 at, float far = 0.34f)
    {
        shell.Tube([at - new Vector3(0, 0, 0.05f), at + new Vector3(0, -0.05f, far)], 0.05f, OutpostStuff.Steel, 10, true);
        shell.Lathed([at + new Vector3(0, -0.05f, far), at + new Vector3(0, 0, -0.05f)], [0.042f, 0.042f], OutpostStuff.Black, 10, false, true);
        shell.Box(at + new Vector3(-0.1f, -0.1f, 0), at + new Vector3(0.1f, 0.1f, 0.02f), OutpostStuff.Steel, 0.006f);
    }

    /// <summary>A ladder of two rails with its rungs, held to the wall; from so high on there are hoops round whoever climbs.</summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="low">Where it begins.</param>
    /// <param name="high">Where it ends.</param>
    /// <param name="hoops">From where on it has hoops.</param>
    /// <param name="off">How far from the wall it stands.</param>
    public static void Ladder(OutpostShell shell, float low, float high, float hoops, float off = 0.15f)
    {
        const float half = 0.21f;
        foreach (var x in new[] { -half, half })
        {
            shell.Box(new(x - 0.012f, low, off - 0.028f), new(x + 0.012f, high, off + 0.028f), OutpostStuff.Hull, 0.004f, 1, 0.62f);
        }

        for (var y = low + 0.12f; y < high && shell.Level < 2; y += 0.29f)
        {
            shell.Rod(new(-half, y, off), new(half, y, off), 0.013f, OutpostStuff.Bright, 6, true);
        }

        for (var y = low + 0.3f; y < high && shell.Level < 2; y += 1.45f)
        {
            foreach (var x in new[] { -half, half })
            {
                shell.Beam(new(x, y, -0.01f), new(x, y, off), 0.04f, 0.03f, OutpostStuff.Steel, 0.004f);
            }
        }

        for (var y = hoops; y < high + 0.1f && shell.Level < 2; y += 0.75f)
        {
            shell.Tube([.. Enumerable.Range(0, 9).Select(i => MathF.PI * i / 8).Select(a => new Vector3(-0.33f * MathF.Cos(a), y, off + (0.62f * MathF.Sin(a))))], 0.014f, OutpostStuff.Steel, 5, true);
        }

        foreach (var a in hoops < high && shell.Level < 2 ? new[] { 0.7f, MathF.PI / 2, MathF.PI - 0.7f } : [])
        {
            var at = new Vector3(-0.33f * MathF.Cos(a), 0, off + (0.62f * MathF.Sin(a)));
            shell.Rod(at with { Y = hoops }, at with { Y = high + 0.05f }, 0.011f, OutpostStuff.Steel, 5, true);
        }
    }

    /// <summary>A bar to hold on to: on two feet, in the colour of what one takes hold of.</summary>
    public static void Hold(OutpostShell shell, Vector3 from, Vector3 to, float off = 0.075f)
    {
        if (shell.Level > 1)
        {
            return;
        }

        var out_ = new Vector3(0, 0, off);
        shell.Tube([from, from + out_, to + out_, to], 0.015f, OutpostStuff.Grip, 7);
        foreach (var at in shell.IsFine ? new[] { from, to } : [])
        {
            shell.Rod(at - new Vector3(0, 0, 0.005f), at + new Vector3(0, 0, 0.014f), 0.04f, OutpostStuff.Steel, 8);
        }
    }

    /// <summary>A pipe on a wall with its clamps; where it turns there is a joint.</summary>
    public static void Pipe(OutpostShell shell, IReadOnlyList<Vector3> line, float radius, OutpostStuff stuff = OutpostStuff.Zinc, float every = 0.8f)
    {
        shell.Tube(line, radius, stuff, 10, true);
        for (var i = 0; i + 1 < line.Count && shell.Level < 2; i++)
        {
            var (from, to) = (line[i], line[i + 1]);
            var length = Vector3.Distance(from, to);
            for (var at = 0.5f * every; at < length - 0.1f && shell.IsFine; at += every)
            {
                var p = Vector3.Lerp(from, to, at / length);
                var isUp = Math.Abs(to.Y - from.Y) > Math.Abs(to.X - from.X);
                var half = isUp ? new Vector3(radius + 0.035f, 0.018f, 0) : new Vector3(0.018f, radius + 0.035f, 0);
                shell.Box((p - half) with { Z = -0.005f }, (p + half) with { Z = p.Z + radius + 0.006f }, OutpostStuff.Steel, 0.005f);
            }

            if (i > 0 && radius > 0.025f)
            {
                shell.Rod(from + (0.07f * Vector3.Normalize(to - from)), from + (0.12f * Vector3.Normalize(to - from)), radius + 0.013f, OutpostStuff.Steel, 10);
            }
        }
    }

    /// <summary>A valve in a pipe: its house, and out of that the wheel.</summary>
    public static void Valve(OutpostShell shell, Vector3 at, float radius, bool isUpright = false)
    {
        var way = isUpright ? Vector3.UnitY : Vector3.UnitX;
        shell.Lathed([at - (2.4f * radius * way), at - (1.9f * radius * way), at, at + (1.9f * radius * way), at + (2.4f * radius * way)], [1.1f * radius, 1.7f * radius, 1.9f * radius, 1.7f * radius, 1.1f * radius], OutpostStuff.Painted, 12);
        shell.Rod(at, at + new Vector3(0, 0, 4.4f * radius), 0.45f * radius, OutpostStuff.Steel, 8);
        if (shell.Level > 1)
        {
            return;
        }

        var wheel = at + new Vector3(0, 0, 4.2f * radius);
        const int parts = 14;
        shell.Tube([.. Enumerable.Range(0, parts + 1).Select(i => wheel + (2.4f * radius * new Vector3(MathF.Cos(MathF.Tau * i / parts), MathF.Sin(MathF.Tau * i / parts), 0)))], 0.24f * radius, OutpostStuff.Grip, 6, true);
        shell.Rod(wheel - new Vector3(2.4f * radius, 0, 0), wheel + new Vector3(2.4f * radius, 0, 0), 0.2f * radius, OutpostStuff.Grip, 5, true);
        shell.Rod(wheel - new Vector3(0, 2.4f * radius, 0), wheel + new Vector3(0, 2.4f * radius, 0), 0.2f * radius, OutpostStuff.Grip, 5, true);
    }

    /// <summary>A case that something is shut in: its lid on a seal with two dogs, and glands under it where the cables come out. The lid's screws are not all alike.</summary>
    public static void Case(OutpostShell shell, Vector3 from, Vector3 to, float chance, bool hasDisplay = false)
    {
        shell.Rounded(from, to with { Z = to.Z - 0.03f }, 0.03f, OutpostStuff.Composite, 0.008f, chance);
        shell.Rounded(from + new Vector3(-0.012f, 0.02f, to.Z - from.Z - 0.03f), to + new Vector3(0.012f, 0.012f, 0), 0.04f, OutpostStuff.Hull, 0.01f, chance);
        if (shell.Level > 0)
        {
            return;
        }

        foreach (var y in new[] { 0.25f, 0.75f })
        {
            var at = new Vector3(to.X, float.Lerp(from.Y, to.Y, y), to.Z - 0.02f);
            shell.Box(at - new Vector3(0.05f, 0.02f, 0.01f), at + new Vector3(0.028f, 0.02f, 0.03f), OutpostStuff.Steel, 0.006f);
            shell.Rod(at with { X = from.X - 0.012f, Y = at.Y - 0.04f }, at with { X = from.X - 0.012f, Y = at.Y + 0.04f }, 0.013f, OutpostStuff.Steel, 6);
        }

        for (var x = from.X + 0.06f; x < to.X - 0.03f; x += 0.085f)
        {
            shell.Rod(new(x, from.Y - 0.045f, (from.Z + to.Z) / 2), new(x, from.Y + 0.01f, (from.Z + to.Z) / 2), 0.022f, OutpostStuff.Black, 8);
        }

        if (hasDisplay)
        {
            var (wide, middle) = (0.6f * (to.X - from.X), (from.X + to.X) / 2);
            Display(shell, new(middle, float.Lerp(from.Y, to.Y, 0.56f), to.Z + 0.006f), wide, 0.3f * (to.Y - from.Y), 0, chance);
        }
    }

    /// <summary>Where a house breathes in: a hood that lets no snow in, and behind it slats.</summary>
    public static void Breather(OutpostShell shell, Vector3 at, float wide, float high)
    {
        var half = wide / 2;
        shell.Frames(at + new Vector3(-half, 0, -0.01f), at + new Vector3(half, high, 0.05f), 0.05f, 0.045f, OutpostStuff.Hull, 0.62f);
        shell.Flat([at + new Vector3(-half + 0.03f, 0.03f, 0.004f), at + new Vector3(half - 0.03f, 0.03f, 0.004f), at + new Vector3(half - 0.03f, high - 0.03f, 0.004f), at + new Vector3(-half + 0.03f, high - 0.03f, 0.004f)], OutpostStuff.Black);
        for (var y = 0.075f; y < high - 0.06f && shell.Level < 2; y += shell.IsFine ? 0.055f : 0.11f)
        {
            shell.Beam(at + new Vector3(-half + 0.04f, y, 0.026f), at + new Vector3(half - 0.04f, y, 0.026f), 0.045f, 0.006f, OutpostStuff.Steel, 0, Vector3.Normalize(new(0, 1, 0.8f)));
        }

        shell.Beam(at + new Vector3(0, high + 0.01f, 0.0f), at + new Vector3(0, high - 0.06f, 0.19f), wide + 0.06f, 0.016f, OutpostStuff.Hull, 0.004f);
    }

    /// <summary>A ring to tie something down by, in its plate.</summary>
    public static void TieDown(OutpostShell shell, Vector3 at)
    {
        if (shell.Level > 0)
        {
            return;
        }

        shell.Rounded(at + new Vector3(-0.075f, -0.075f, -0.005f), at + new Vector3(0.075f, 0.075f, 0.014f), 0.03f, OutpostStuff.Steel, 0.004f);
        Bolts(shell, at + new Vector3(-0.05f, 0.05f, 0.014f), at + new Vector3(0.05f, 0.05f, 0.014f), 2, 0.011f);
        shell.Tube([.. Enumerable.Range(0, 11).Select(i => MathF.Tau * i / 10).Select(a => at + new Vector3(0.05f * MathF.Sin(a), -0.045f + (0.05f * MathF.Cos(a)), 0.03f))], 0.009f, OutpostStuff.Bright, 6, true);
    }

    /// <summary>A plate that was set over what had cracked, by somebody with other screws: more of them than are needed, and a bead of sealant round it that was drawn with a thumb.</summary>
    public static void Patch(OutpostShell shell, Vector3 from, Vector3 to, float chance, float turns = 0)
    {
        var middle = (from + to) / 2;
        var (half, tall) = ((to.X - from.X) / 2, (to.Y - from.Y) / 2);
        In(shell, Matrix4x4.CreateRotationZ(turns) * Matrix4x4.CreateTranslation(middle with { Z = from.Z }) * shell.Frame, () =>
        {
            var worn = shell.Worn;
            shell.Worn = 1;
            shell.Rounded(new(-half, -tall, -0.01f), new(half, tall, 0.022f), 0.035f, OutpostStuff.Hull, 0.005f, chance);
            shell.Worn = worn;
            if (shell.Level > 0)
            {
                return;
            }

            shell.Frames(new(-half - 0.02f, -tall - 0.02f, -0.01f), new(half + 0.02f, tall + 0.02f, 0.01f), 0.05f, 0.024f, OutpostStuff.Black);
            foreach (var y in new[] { -tall + 0.045f, tall - 0.045f })
            {
                Bolts(shell, new(-half + 0.05f, y, 0.022f), new(half - 0.05f, y, 0.022f), Math.Max(2, (int)(half / 0.07f)), 0.012f);
            }

            foreach (var x in new[] { -half + 0.045f, half - 0.045f })
            {
                Bolts(shell, new(x, -tall + 0.16f, 0.022f), new(x, tall - 0.16f, 0.022f), Math.Max(1, (int)(tall / 0.09f)), 0.012f);
            }
        });
    }

    /// <summary>A thick duct that warm or stale air goes in, of one length after the other: a flange at each joint.</summary>
    public static void Duct(OutpostShell shell, IReadOnlyList<Vector3> line, float radius, float chance)
    {
        var coat = shell.Coat;
        shell.Coat = chance;
        shell.Tube(line, radius, OutpostStuff.Hull, 18, true);
        for (var i = 0; i < line.Count && shell.Level < 2; i++)
        {
            var way = Vector3.Normalize(line[Math.Min(i + 1, line.Count - 1)] - line[Math.Max(i - 1, 0)]);
            shell.Rod(line[i] - (0.022f * way), line[i] + (0.022f * way), radius + 0.035f, OutpostStuff.Steel, 18);
        }

        shell.Coat = coat;
    }

    /// <summary>A tank with round ends, held down by straps on two saddles; along x.</summary>
    public static void Tank(OutpostShell shell, Vector3 from, float length, float radius, OutpostStuff stuff, float chance)
    {
        var (coat, x) = (shell.Coat, Vector3.UnitX);
        shell.Coat = chance;
        shell.Lathed([from, from + (0.12f * radius * x), from + (0.45f * radius * x), from + (radius * x), from + ((length - radius) * x), from + ((length - (0.45f * radius)) * x), from + ((length - (0.12f * radius)) * x), from + (length * x)],
            [0.2f * radius, 0.55f * radius, 0.86f * radius, radius, radius, 0.86f * radius, 0.55f * radius, 0.2f * radius], stuff, 24);
        shell.Coat = coat;
        foreach (var at in shell.Level < 2 ? new[] { radius + 0.1f, length - radius - 0.1f } : [])
        {
            shell.Rod(from + ((at - 0.03f) * x), from + ((at + 0.03f) * x), radius + 0.012f, OutpostStuff.Steel, 24, true);
            shell.Box(from + new Vector3(at - 0.05f, -radius - 0.18f, -0.7f * radius), from + new Vector3(at + 0.05f, -0.66f * radius, 0.7f * radius), OutpostStuff.Hull, 0.01f, 2, 0.62f);
        }

        if (shell.IsFine)
        {
            // How full it is, and what one fills it by.
            shell.Rod(from + new Vector3(length / 2, radius - 0.02f, 0), from + new Vector3(length / 2, radius + 0.09f, 0), 0.07f, OutpostStuff.Steel, 12);
            shell.Rod(from + new Vector3(-0.09f, 0, 0), from + new Vector3(0.05f, 0, 0), 0.045f, OutpostStuff.Steel, 10);
        }
    }

    /// <summary>An eye that sees warmth: a case on a foot, its glass under a brow.</summary>
    public static void Eye(OutpostShell shell, Vector3 at, float turnsDegrees, float looksDownDegrees)
    {
        shell.Rod(at, at + new Vector3(0, 0, 0.16f), 0.022f, OutpostStuff.Steel, 8);
        shell.Rod(at + new Vector3(0, -0.05f, 0.16f), at + new Vector3(0, 0.07f, 0.16f), 0.034f, OutpostStuff.Steel, 10);
        In(shell, Matrix4x4.CreateRotationX(looksDownDegrees * MathF.PI / 180) * Matrix4x4.CreateRotationY(turnsDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(at + new Vector3(0, 0.13f, 0.16f)) * shell.Frame, () =>
        {
            shell.Box(new(-0.07f, -0.06f, -0.12f), new(0.07f, 0.06f, 0.14f), OutpostStuff.Composite, 0.014f, 2, 0.2f);
            shell.Box(new(-0.08f, 0.055f, -0.1f), new(0.08f, 0.068f, 0.2f), OutpostStuff.Hull, 0.004f, 2, 0.3f);
            shell.Rod(new(0, 0, 0.13f), new(0, 0, 0.155f), 0.042f, OutpostStuff.Steel, 14);
            shell.Rod(new(0, 0, 0.15f), new(0, 0, 0.158f), 0.032f, OutpostStuff.Glass, 14);
        });
    }

    /// <summary>A hose hung up on its hook in so many turns, with its coupling.</summary>
    public static void HoseCoil(OutpostShell shell, Vector3 at, float radius, int turns)
    {
        shell.Tube([at, at + new Vector3(0, 0, 0.2f), at + new Vector3(0, 0.05f, 0.22f)], 0.016f, OutpostStuff.Steel, 7);
        for (var i = 0; i < turns && shell.Level < 2; i++)
        {
            var (own, z) = (radius * (0.86f + (0.2f * (float)HighlandStone.Chance(i, 611))), 0.03f + (0.034f * i));
            var steps = shell.IsFine ? 18 : 10;
            shell.Tube([.. Enumerable.Range(0, steps + 1).Select(k => MathF.Tau * k / steps).Select(a => at + new Vector3(own * MathF.Sin(a), (own * 1.2f * (MathF.Cos(a) - 1)) + 0.02f, z))], 0.018f, OutpostStuff.Black, 6, true);
        }

        var end = at + new Vector3(0.6f * radius, -2.3f * radius, 0.07f);
        shell.Tube([at + new Vector3(0.9f * radius, -1.4f * radius, 0.07f), at + new Vector3(0.75f * radius, -1.9f * radius, 0.08f), end], 0.018f, OutpostStuff.Black, 6, true);
        shell.Rod(end + new Vector3(0, 0.03f, 0), end - new Vector3(0, 0.09f, 0), 0.03f, OutpostStuff.Bright, 10);
    }

    /// <summary>Where a hose is joined on: a flange, a neck with two ears, and a cap on its chain.</summary>
    public static void Coupling(OutpostShell shell, Vector3 at, float radius)
    {
        shell.Rod(at - new Vector3(0, 0, 0.01f), at + new Vector3(0, 0, 0.025f), 1.7f * radius, OutpostStuff.Steel, 14);
        shell.Rod(at, at + new Vector3(0, 0, 0.11f), radius, OutpostStuff.Steel, 14);
        shell.Rod(at + new Vector3(0, 0, 0.1f), at + new Vector3(0, 0, 0.145f), 1.25f * radius, OutpostStuff.Grip, 12);
        if (shell.IsFine)
        {
            shell.Box(at + new Vector3(-1.7f * radius, -0.014f, 0.11f), at + new Vector3(1.7f * radius, 0.014f, 0.135f), OutpostStuff.Grip, 0.005f);
            shell.Tube([at + new Vector3(0, -radius, 0.12f), at + new Vector3(0.4f * radius, -2.6f * radius, 0.06f), at + new Vector3(radius, -1.3f * radius, 0.02f)], 0.005f, OutpostStuff.Steel, 4, true);
        }
    }

    /// <summary>A round lid that one opens by its bar: on a ring, with its dogs.</summary>
    public static void RoundLid(OutpostShell shell, Vector3 at, float radius, float chance)
    {
        var coat = shell.Coat;
        shell.Coat = 0.62f;
        shell.Rod(at - new Vector3(0, 0, 0.1f), at + new Vector3(0, 0, 0.05f), radius + 0.09f, OutpostStuff.Hull, 32);
        shell.Coat = chance;
        shell.Lathed([at + new Vector3(0, 0, 0.04f), at + new Vector3(0, 0, 0.09f), at + new Vector3(0, 0, 0.125f), at + new Vector3(0, 0, 0.13f)], [radius, radius - 0.03f, 0.6f * radius, 0.08f], OutpostStuff.Hull, 32);
        shell.Coat = coat;
        if (shell.Level > 1)
        {
            return;
        }

        for (var i = 0; i < 8; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 8);
            shell.Beam(at + new Vector3((radius - 0.09f) * cos, (radius - 0.09f) * sin, 0.105f), at + new Vector3((radius + 0.07f) * cos, (radius + 0.07f) * sin, 0.075f), 0.055f, 0.03f, OutpostStuff.Steel, 0.006f, Vector3.UnitZ);
        }

        Hold(shell, at + new Vector3(-0.45f * radius, 0, 0.12f), at + new Vector3(0.45f * radius, 0, 0.12f));
        shell.Rod(at + new Vector3(-radius - 0.06f, -0.16f, 0.09f), at + new Vector3(-radius - 0.06f, 0.16f, 0.09f), 0.032f, OutpostStuff.Steel, 10);
    }

    /// <summary>The same, on something's back.</summary>
    public static void RoundLidUp(OutpostShell shell, Vector3 at, float radius, float chance) =>
        In(shell, new Matrix4x4(1, 0, 0, 0, 0, 0, -1, 0, 0, 1, 0, 0, at.X, at.Y, at.Z, 1) * shell.Frame, () => RoundLid(shell, Vector3.Zero, radius, chance));

    /// <summary>A seam that was welded by hand: a bead that is not quite even.</summary>
    public static void Weld(OutpostShell shell, Vector3 from, Vector3 to)
    {
        if (shell.Level > 0)
        {
            return;
        }

        var steps = Math.Max(2, (int)(Vector3.Distance(from, to) / 0.22f));
        shell.Lathed([.. Enumerable.Range(0, steps + 1).Select(i => Vector3.Lerp(from, to, i / (float)steps))], [.. Enumerable.Range(0, steps + 1).Select(i => 0.009f + (0.006f * (float)HighlandStone.Chance(i, 617)))], OutpostStuff.Steel, 5, true);
    }

    /// <summary>Slanting strokes: here something moves, or falls. Between two heights, so many.</summary>
    public static void Stripes(OutpostShell shell, float from, float to, float low, float high, float z)
    {
        var tall = high - low;
        for (var x = from; x + tall < to && shell.IsFine; x += 1.5f * tall)
        {
            shell.Flat([new(x, low, z), new(x + (0.7f * tall), low, z), new(x + (1.2f * tall), high, z), new(x + (0.5f * tall), high, z)], OutpostStuff.Mark, new Vector2(x, low), 0, 0.1f);
        }
    }

    /// <summary>A bracket out from a wall that carries something: an arm, and a stay under it.</summary>
    public static void Bracket(OutpostShell shell, Vector3 at, float far)
    {
        shell.Box(at + new Vector3(-0.05f, -0.4f * far, -0.01f), at + new Vector3(0.05f, 0.03f, 0.02f), OutpostStuff.Steel, 0.005f, 1);
        shell.Beam(at, at + new Vector3(0, 0, far), 0.05f, 0.05f, OutpostStuff.Hull, 0.006f);
        shell.Beam(at + new Vector3(0, -0.36f * far, 0), at + new Vector3(0, -0.02f, 0.75f * far), 0.035f, 0.035f, OutpostStuff.Steel, 0.005f);
    }

    /// <summary>Bottles for what is under pressure, beside each other in a frame against the wall.</summary>
    public static void Bottles(OutpostShell shell, Vector3 at, int count, float high)
    {
        const float place = 0.31f;
        for (var i = 0; i < count; i++)
        {
            var foot = at + new Vector3((i + 0.5f) * place, 0.05f, 0.2f);
            shell.Coat = i % 3 == 1 ? 0.75f : 0.3f;
            shell.Lathed([foot, foot + new Vector3(0, 0.06f, 0), foot + new Vector3(0, high - 0.2f, 0), foot + new Vector3(0, high - 0.08f, 0), foot + new Vector3(0, high - 0.02f, 0)], [0.1f, 0.13f, 0.13f, 0.09f, 0.035f], OutpostStuff.Hull, 16);
            shell.Coat = -1;
            shell.Rod(foot + new Vector3(0, high - 0.03f, 0), foot + new Vector3(0, high + 0.05f, 0), 0.028f, OutpostStuff.Steel, 8);
            if (shell.IsFine)
            {
                shell.Rod(foot + new Vector3(-0.045f, high + 0.04f, 0), foot + new Vector3(0.045f, high + 0.04f, 0), 0.014f, OutpostStuff.Grip, 6);
                shell.Tube([foot + new Vector3(0, high, 0.02f), foot + new Vector3(0, high + 0.05f, -0.08f), foot + new Vector3(0, high + 0.16f, -0.15f)], 0.009f, OutpostStuff.Steel, 5, true);
            }
        }

        var wide = count * place;
        shell.Box(at + new Vector3(-0.03f, 0, 0.03f), at + new Vector3(wide + 0.03f, 0.05f, 0.38f), OutpostStuff.Hull, 0.01f, 0, 0.62f);
        foreach (var y in new[] { 0.42f, high - 0.42f })
        {
            shell.Box(at + new Vector3(-0.02f, y, 0.33f), at + new Vector3(wide + 0.02f, y + 0.05f, 0.35f), OutpostStuff.Steel, 0.004f, 0);
            foreach (var x in new[] { -0.02f, wide - 0.01f })
            {
                shell.Box(at + new Vector3(x, y, 0), at + new Vector3(x + 0.03f, y + 0.05f, 0.35f), OutpostStuff.Steel, 0.004f, 2);
            }
        }

        shell.Rod(at + new Vector3(0, high + 0.21f, 0.05f), at + new Vector3(wide, high + 0.21f, 0.05f), 0.02f, OutpostStuff.Steel, 8);
    }

    /// <summary>A thin mast that sends and hears, on its foot, with stays.</summary>
    public static void Whip(OutpostShell shell, Vector3 at, float high)
    {
        shell.Rod(at, at + new Vector3(0, 0.3f, 0), 0.045f, OutpostStuff.Composite, 10);
        shell.Lathed([at + new Vector3(0, 0.3f, 0), at + new Vector3(0, 0.6f * high, 0), at + new Vector3(0, high, 0)], [0.022f, 0.016f, 0.007f], OutpostStuff.Steel, 6);
        shell.Rod(at + new Vector3(0, 0.55f * high, 0), at + new Vector3(0, (0.55f * high) + 0.14f, 0), 0.04f, OutpostStuff.Composite, 8);
    }
}
