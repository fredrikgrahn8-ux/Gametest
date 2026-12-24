using System.Numerics;

namespace Gametest.Generators;

/// <summary>What the houses have from ships and stations that were not to fly again: cabins that were joined end to end in orbit, the ports they were joined by, wings that gave off their warmth, and the struts that something once stood on.</summary>
internal static partial class OutpostKit
{
    private const int CabinSides = 12;

    /// <summary>How one plate of a cabin's outer skin is.</summary>
    /// <param name="Coat">Which coat it has, or less than nothing where it is gone.</param>
    /// <param name="Stuff">What it is of.</param>
    public readonly record struct Plating(float Coat, OutpostStuff Stuff = OutpostStuff.Hull);

    /// <summary>
    /// A cabin from a station: a tight shell, and a hand off it an outer skin of plates that took what flew about up there; between their rows the hoops that it is stiff by, with the pins that it was lifted and held by. It stands on y = 0; at
    /// its upper end are a shoulder and the port that the next was joined to.
    /// </summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="radius">From its middle line to a plate's middle.</param>
    /// <param name="rows">How many rows of plates.</param>
    /// <param name="tall">How high a row is.</param>
    /// <param name="cone">How high the shoulder is.</param>
    /// <param name="plate">What a plate is like, by its row from the foot and its side, 0 toward the frame's z and on toward its x; null where nobody can see one.</param>
    public static void Cabin(OutpostShell shell, float radius, int rows, float tall, float cone, Func<int, int, Plating?> plate)
    {
        var high = rows * tall;
        shell.Coat = 0.1f;
        shell.Rod(new(0, 0, 0), new(0, high, 0), radius - 0.05f, OutpostStuff.Composite, 48);
        shell.Coat = -1;
        var worn = shell.Worn;
        shell.Worn = 1;
        for (var i = 0; i < rows * CabinSides; i++)
        {
            var (row, side) = (i / CabinSides, i % CabinSides);
            if (plate(row, side) is { } how)
            {
                In(shell, Matrix4x4.CreateRotationY(MathF.Tau * side / CabinSides) * shell.Frame, () => Plate(shell, radius, row * tall, tall, side, how));
            }
        }

        for (var side = 0; side < CabinSides; side++)
        {
            In(shell, Matrix4x4.CreateRotationY(MathF.Tau * side / CabinSides) * shell.Frame, () => Shoulder(shell, radius, high, cone, side));
        }

        shell.Worn = worn;
        for (var row = 0; row <= rows; row++)
        {
            Hoop(shell, radius, row * tall, row == 0 || row == rows);
        }

        Port(shell, high + cone, PortRadius);
    }

    /// <summary>How wide a port is, from its middle.</summary>
    public const float PortRadius = 0.98f;

    /// <summary>The port that two were joined by: a ring with its latches, the lid within, and three guides that led the other ring home. All of these were of one kind, whoever had built them.</summary>
    public static void Port(OutpostShell shell, float at, float radius)
    {
        shell.Coat = 0.62f;
        shell.Rod(new(0, at - 0.12f, 0), new(0, at + 0.3f, 0), radius, OutpostStuff.Hull, 36, true);
        shell.Rod(new(0, at + 0.06f, 0), new(0, at + 0.14f, 0), radius + 0.13f, OutpostStuff.Steel, 36);
        shell.Lathed([new(0, at + 0.3f, 0), new(0, at + 0.301f, 0)], [radius, radius - 0.12f], OutpostStuff.Steel, 36, true);
        shell.Lathed([new(0, at + 0.3f, 0), new(0, at + 0.1f, 0)], [radius - 0.12f, radius - 0.14f], OutpostStuff.Steel, 36, true, true);
        shell.Coat = 0.3f;
        shell.Lathed([new(0, at + 0.1f, 0), new(0, at + 0.19f, 0), new(0, at + 0.23f, 0)], [radius - 0.13f, 0.5f * radius, 0.05f], OutpostStuff.Hull, 32, true);
        shell.Coat = -1;
        for (var i = 0; i < 3; i++)
        {
            In(shell, Matrix4x4.CreateRotationY((MathF.Tau * i / 3) + 0.4f) * shell.Frame, () =>
            {
                // It leans in a little, and is as thick as two fingers.
                shell.Plate([new(-0.4f, at + 0.28f, radius - 0.02f), new(0.4f, at + 0.28f, radius - 0.02f), new(0.17f, at + 0.68f, radius - 0.17f), new(-0.17f, at + 0.68f, radius - 0.17f)], 0.05f, OutpostStuff.Hull, OutpostStuff.Steel, 0.75f);
                shell.Box(new(-0.3f, at + 0.1f, radius - 0.02f), new(0.3f, at + 0.36f, radius + 0.06f), OutpostStuff.Steel, 0.014f);
            });
        }

        for (var i = 0; i < 12 && shell.IsFine; i++)
        {
            In(shell, Matrix4x4.CreateRotationY(MathF.Tau * (i + 0.5f) / 12) * shell.Frame, () => shell.Box(new(-0.05f, at - 0.02f, radius + 0.02f), new(0.05f, at + 0.2f, radius + 0.15f), OutpostStuff.Painted, 0.012f, 1));
        }
    }

    /// <summary>
    /// A ship's wing that gave off its warmth, drawn out as a roof: plates that fold against each other on their hinges, and are stiff only as long as they stand half open. It begins high at z = 0 and comes down along z; its folds go up and
    /// down along x.
    /// </summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="from">Where it begins along x.</param>
    /// <param name="plates">How many plates.</param>
    /// <param name="wide">How far each reaches along x.</param>
    /// <param name="high">How high it begins.</param>
    /// <param name="low">How high it ends.</param>
    /// <param name="far">How far out that is.</param>
    /// <param name="deep">How deep the folds are.</param>
    /// <param name="coat">Which coat a plate has.</param>
    public static void Wing(OutpostShell shell, float from, int plates, float wide, float high, float low, float far, float deep, Func<int, float> coat)
    {
        var worn = shell.Worn;
        for (var i = 0; i < plates; i++)
        {
            var (x, next) = (from + (wide * i), from + (wide * (i + 1)));
            var (up, nextUp) = (i % 2 == 0 ? 0 : deep, i % 2 == 0 ? deep : 0);
            shell.Worn = 1;
            shell.Plate([new(x, low + up, far), new(next, low + nextUp, far), new(next, high + nextUp, 0), new(x, high + up, 0)], 0.045f, OutpostStuff.Hull, OutpostStuff.Composite, coat(i));
            shell.Worn = worn;
            Hinge(shell, new(x, high + up, 0), new(x, low + up, far), i % 2 == 1);
            // The channels its warmth ran in are seen as low ribs.
            foreach (var share in shell.IsFine ? new[] { 0.25f, 0.5f, 0.75f } : [])
            {
                var (a, b) = (new Vector3(float.Lerp(x, next, share), high + float.Lerp(up, nextUp, share), 0.1f), new Vector3(float.Lerp(x, next, share), low + float.Lerp(up, nextUp, share), far - 0.12f));
                shell.Beam(a, b, 0.035f, 0.02f, OutpostStuff.Hull, 0.004f, Vector3.Normalize(new((up - nextUp) / wide, 1, 0)));
            }
        }

        var last = plates % 2 == 0 ? 0 : deep;
        Hinge(shell, new(from + (wide * plates), high + last, 0), new(from + (wide * plates), low + last, far), plates % 2 == 1);
    }

    /// <summary>A strut that a lander stood on, set up as a post: its pad on what was poured round it, the rod in its black folds, and the cylinder over that.</summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="at">Its place; its height is the ground's there.</param>
    /// <param name="top">How high it goes.</param>
    public static void Post(OutpostShell shell, Vector3 at, float top)
    {
        Vector3 On(float y) => at with { Y = at.Y + y };
        shell.Lathed([On(-0.6f), On(0.06f), On(0.11f)], [0.5f, 0.5f, 0.4f], OutpostStuff.Printed, 24);
        shell.Lathed([On(0.05f), On(0.18f), On(0.28f), On(0.36f)], [0.43f, 0.38f, 0.17f, 0.12f], OutpostStuff.Painted, 24);
        Bellows(shell, On(0.34f), On(1.4f), 0.14f);
        shell.Rod(On(1.36f), On(1.54f), 0.2f, OutpostStuff.Steel, 20);
        shell.Coat = 0.3f;
        shell.Rod(On(1.4f), at with { Y = top }, 0.16f, OutpostStuff.Hull, 20);
        shell.Rod(at with { Y = top - 0.24f }, at with { Y = top - 0.12f }, 0.19f, OutpostStuff.Hull, 20);
        shell.Coat = -1;
        shell.Tube([On(1.3f) + new Vector3(0, 0, 0.21f), On(1.9f) + new Vector3(0, 0, 0.2f), at with { Y = top - 0.15f, Z = at.Z + 0.2f }], 0.02f, OutpostStuff.Black, 7, true);
    }

    /// <summary>What is drawn over the bright part of a strut, so that no grit comes in where it goes in and out: black folds, nearly as thick as the strut is over them.</summary>
    public static void Bellows(OutpostShell shell, Vector3 from, Vector3 to, float radius)
    {
        var folds = shell.Level switch { 0 => 11, 1 => 5, _ => 0 };
        if (folds == 0)
        {
            shell.Rod(from, to, radius, OutpostStuff.Composite, 12, true);
            return;
        }

        var coat = shell.Coat;
        shell.Coat = 0.15f;
        shell.Lathed([.. Enumerable.Range(0, (2 * folds) + 1).Select(i => Vector3.Lerp(from, to, i / (2f * folds)))], [.. Enumerable.Range(0, (2 * folds) + 1).Select(i => i % 2 == 0 ? radius - 0.028f : radius)], OutpostStuff.Black, 16, true);
        shell.Coat = coat;
    }

    /// <summary>
    /// A lid off something larger, as thick as a hand, with the ribs it was milled with on its underside: it is set over a door on two struts that were somebody's landing gear, and a lamp hangs under it.
    /// </summary>
    /// <param name="shell">Where it is built, in the door's frame.</param>
    /// <param name="number">The lamp.</param>
    /// <param name="lamp">Where it hangs.</param>
    /// <param name="chance">Which coat it has.</param>
    /// <returns>What shines on the lamp.</returns>
    public static OutpostFace Lid(OutpostShell shell, byte number, Vector3 lamp, float chance)
    {
        In(shell, new Matrix4x4(1, 0, 0, 0, 0, 0.17f, -0.985f, 0, 0, 0.985f, 0.17f, 0, 0, 2.66f, 1.2f, 1) * shell.Frame, () =>
        {
            shell.Worn = 1;
            shell.Rounded(new(-1.3f, 0, 0), new(1.3f, 1.2f, 0.09f), 0.22f, OutpostStuff.Hull, 0.025f, chance, true);
            shell.Frames(new(-1.26f, 0.04f, -0.07f), new(1.26f, 1.2f, 0.01f), 0.2f, 0.06f, OutpostStuff.Hull, 0.6f);
            for (var x = -0.84f; x < 1 && shell.Level < 2; x += 0.42f)
            {
                shell.Box(new(x - 0.014f, 0.06f, -0.06f), new(x + 0.014f, 1.18f, 0.01f), OutpostStuff.Hull, 0.004f, 1, 0.6f);
            }

            shell.Box(new(-1.24f, 0.55f, -0.055f), new(1.24f, 0.58f, 0.01f), OutpostStuff.Hull, 0.004f, 0, 0.6f);
            shell.Worn = 0;
        });
        foreach (var x in new[] { -1.12f, 1.12f })
        {
            shell.Rod(new(x, 2.05f, 0.03f), new(x, 2.36f, 0.5f), 0.05f, OutpostStuff.Composite, 12);
            shell.Rod(new(x, 2.34f, 0.47f), new(x, 2.62f, 0.9f), 0.03f, OutpostStuff.Bright, 10);
            shell.Box(new(x - 0.09f, 1.96f, -0.01f), new(x + 0.09f, 2.16f, 0.05f), OutpostStuff.Painted, 0.012f);
        }

        return Bar(shell, lamp, number, 0.8f);
    }

    /// <summary>Hoops that stand out of a shell at some places along x.</summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="section">The shell's section there, as z and y.</param>
    /// <param name="at">Where along x.</param>
    /// <param name="size">How wide along x, and how far out.</param>
    /// <param name="chance">Which coat they have.</param>
    public static void Hoops(OutpostShell shell, ReadOnlySpan<Vector2> section, float[] at, Vector2 size, float chance)
    {
        if (shell.Level > 1)
        {
            return;
        }

        var middle = Vector2.Zero;
        foreach (var p in section)
        {
            middle += p / section.Length;
        }

        for (var k = 0; k + 1 < section.Length; k++)
        {
            var (a, b) = (section[k], section[k + 1]);
            // Square off the shell there, and away from its middle.
            var out_ = new Vector2(b.Y - a.Y, a.X - b.X);
            out_ *= MathF.Sign(Vector2.Dot(out_, ((a + b) / 2) - middle));
            foreach (var x in at)
            {
                // Each goes on a little, so that it meets the next in the bend.
                var more = 0.4f * size.Y * Vector2.Normalize(b - a);
                Slat(shell, new(x, a.Y - more.Y, a.X - more.X), new(x, b.Y + more.Y, b.X + more.X), size, Vector3.Normalize(new(0, out_.Y, out_.X)), chance);
            }
        }
    }

    /// <summary>
    /// A hold that was made to be taken by a crane: a case with its long edges broken off, a cone at each corner that a hook's frame goes down over, hoops round it, and a hatch at one end. It lies along z, its middle at its foot; the hatch looks
    /// toward lower z.
    /// </summary>
    /// <param name="shell">Where it is built.</param>
    /// <param name="size">How wide, how high and how long it is.</param>
    /// <param name="chance">Which coat it has.</param>
    /// <param name="number">What it is called.</param>
    public static void Container(OutpostShell shell, Vector3 size, float chance, string number)
    {
        var (half, high, deep) = (size.X / 2, size.Y, size.Z / 2);
        var cut = 0.11f * size.X;
        // The case's own frame: x along it, and its section as z and y.
        In(shell, new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 0, 1) * shell.Frame, () =>
        {
            Vector2[] section = [new(-half, cut), new(-half, high - cut), new(-half + cut, high), new(half - cut, high), new(half, high - cut), new(half, cut), new(half - cut, 0.04f), new(-half + cut, 0.04f)];
            shell.Prism(section, -deep, deep, OutpostStuff.Hull, chance);
            Vector2[] over = [.. section[..6]];
            Hoops(shell, over, [-deep + 0.09f, -deep / 3, deep / 3, deep - 0.09f], new Vector2(0.14f, 0.05f), 0.62f);
            foreach (var (x, z) in new[] { (-deep + 0.09f, -half + cut), (deep - 0.09f, -half + cut), (-deep + 0.09f, half - cut), (deep - 0.09f, half - cut) })
            {
                shell.Box(new(x - 0.09f, 0, z - 0.09f), new(x + 0.09f, 0.1f, z + 0.09f), OutpostStuff.Steel, 0.012f);
                shell.Lathed([new(x, high + 0.02f, z), new(x, high + 0.08f, z), new(x, high + 0.17f, z)], [0.075f, 0.075f, 0.03f], OutpostStuff.Steel, 12);
            }
        });
        // Its end toward -z: the hatch, a bar to open it by, and how much is in it.
        In(shell, new Matrix4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, 0, 0, -deep, 1) * shell.Frame, () => HoldEnd(shell, half, high, cut, chance, number));
    }

    /// <summary>A hold's end: a hatch as wide as it can be, in its frame with ten dogs; its number, and what one ties it down by.</summary>
    private static void HoldEnd(OutpostShell shell, float half, float high, float cut, float chance, string number)
    {
        var (wide, low, top) = (half - (0.75f * cut), 0.6f * cut, high - (0.6f * cut));
        shell.Worn = 1;
        shell.Frames(new(-wide, low, -0.02f), new(wide, top, 0.07f), 0.3f, 0.14f, OutpostStuff.Hull, 0.62f);
        shell.Rounded(new(-wide + 0.17f, low + 0.17f, -0.02f), new(wide - 0.17f, top - 0.17f, 0.04f), 0.22f, OutpostStuff.Hull, 0.02f, chance);
        shell.Worn = 0;
        if (shell.Level > 1)
        {
            return;
        }

        // It was pressed deeper between its ribs.
        foreach (var x in new[] { -0.52f, 0.52f })
        {
            shell.Box(new((x * wide) - 0.05f, low + 0.3f, 0.03f), new((x * wide) + 0.05f, top - 0.3f, 0.075f), OutpostStuff.Hull, 0.015f, 1, chance);
        }

        shell.Box(new(-wide + 0.3f, (0.42f * high) - 0.05f, 0.03f), new(wide - 0.3f, (0.42f * high) + 0.05f, 0.075f), OutpostStuff.Hull, 0.015f, 0, chance);
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var share in new[] { 0.18f, 0.4f, 0.62f, 0.84f })
            {
                var y = float.Lerp(low, top, share);
                shell.Box(new((side * (wide - 0.12f)) - 0.11f, y - 0.045f, 0.05f), new((side * (wide - 0.12f)) + 0.11f, y + 0.045f, 0.12f), OutpostStuff.Steel, 0.014f, 0);
            }
        }

        Hold(shell, new(-0.35f, 0.42f * high, 0.075f), new(0.35f, 0.42f * high, 0.075f), 0.1f);
        shell.Stencil(number, -0.38f * wide, 0.6f * high, 0.19f * high, chance > 0.84f ? 0.5f : 0.1f, 0.047f);
        Stripes(shell, -wide + 0.4f, wide - 0.3f, low + 0.2f, low + 0.3f, 0.047f);
        Eye(shell, new(wide + 0.02f, top + 0.02f, 0.02f), 20, 30);
    }

    /// <summary>
    /// A cradle for cargo: two runners with skids, a floor of ribs, and at its corners posts that end in cones, so that one can be set on another. So half wide and half long, on y = 0.
    /// </summary>
    public static void Cradle(OutpostShell shell, float half, float deep)
    {
        foreach (var x in new[] { -half + 0.05f, half - 0.05f })
        {
            shell.Box(new(x - 0.05f, -0.06f, -deep), new(x + 0.05f, 0.11f, deep), OutpostStuff.Hull, 0.012f, 2, 0.62f);
            shell.Rod(new(x, 0.46f, -deep + 0.05f), new(x, 0.46f, deep - 0.05f), 0.022f, OutpostStuff.Steel, 8);
        }

        for (var z = -deep + 0.03f; z < deep - 0.06f; z += shell.Level > 0 ? 0.5f : 0.16f)
        {
            shell.Box(new(-half + 0.06f, 0.07f, z), new(half - 0.06f, 0.125f, z + 0.045f), OutpostStuff.Composite, 0.005f, 0);
        }

        foreach (var (x, z) in new[] { (-half + 0.05f, -deep + 0.05f), (half - 0.05f, -deep + 0.05f), (-half + 0.05f, deep - 0.05f), (half - 0.05f, deep - 0.05f) })
        {
            shell.Box(new(x - 0.045f, 0.1f, z - 0.045f), new(x + 0.045f, 0.52f, z + 0.045f), OutpostStuff.Hull, 0.01f, 1, 0.62f);
            shell.Lathed([new(x, 0.52f, z), new(x, 0.56f, z), new(x, 0.63f, z)], [0.045f, 0.045f, 0.015f], OutpostStuff.Steel, 8);
        }
    }

    /// <summary>One plate of the outer skin on its four studs, or what is seen where one is gone: the quilt that keeps the warmth.</summary>
    private static void Plate(OutpostShell shell, float radius, float low, float tall, int side, Plating how)
    {
        var half = (radius * MathF.Tan(MathF.PI / CabinSides)) - 0.016f;
        var (from, to) = (new Vector3(-half, low + 0.055f, radius - 0.02f), new Vector3(half, low + tall - 0.055f, radius + 0.022f));
        if (how.Coat < 0)
        {
            shell.Rounded(new(-half, from.Y, radius - 0.1f), new(half, to.Y, radius - 0.03f), 0.12f, OutpostStuff.Cloth, 0.05f, 0.8f);
            foreach (var x in shell.IsFine ? new[] { -half + 0.08f, half - 0.08f } : [])
            {
                foreach (var y in new[] { from.Y + 0.09f, to.Y - 0.09f })
                {
                    shell.Rod(new(x, y, radius - 0.1f), new(x, y, radius + 0.01f), 0.014f, OutpostStuff.Steel, 6);
                }
            }

            return;
        }

        shell.Rounded(from, to, 0.07f, how.Stuff, 0.01f, how.Coat);
        foreach (var y in new[] { from.Y + 0.08f, to.Y - 0.08f })
        {
            Bolts(shell, new(-half + 0.08f, y, radius + 0.022f), new(half - 0.08f, y, radius + 0.022f), 2, 0.021f);
        }

        // Every other was pressed with two beads, so that it would not sing.
        if (shell.IsFine && side % 2 == 0 && how.Stuff == OutpostStuff.Hull)
        {
            foreach (var share in new[] { 0.3f, 0.7f })
            {
                var y = float.Lerp(from.Y, to.Y, share);
                shell.Box(new(-half + 0.14f, y - 0.022f, radius + 0.01f), new(half - 0.14f, y + 0.022f, radius + 0.036f), OutpostStuff.Hull, 0.012f, 0, how.Coat);
            }
        }
    }

    private static void Shoulder(OutpostShell shell, float radius, float at, float cone, int side)
    {
        var tan = MathF.Tan(MathF.PI / CabinSides);
        var (half, top) = ((radius * tan) - 0.004f, (PortRadius * tan) - 0.002f);
        var (low, high) = (new Vector3(0, at + 0.03f, radius - 0.01f), new Vector3(0, at + cone, PortRadius - 0.03f));
        var isTiled = side % 4 == 1;
        shell.Flat([low - new Vector3(half, 0, 0), low + new Vector3(half, 0, 0), high + new Vector3(top, 0, 0), high - new Vector3(top, 0, 0)], isTiled ? OutpostStuff.Tile : OutpostStuff.Hull, default, 0, isTiled ? 0.4f : side % 3 == 0 ? 0.75f : 0.3f);
        if (shell.IsFine)
        {
            var out_ = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, high - low)) * 0.012f;
            shell.Beam(low + new Vector3(half, 0, 0) + out_, high + new Vector3(top, 0, 0) + out_, 0.07f, 0.03f, OutpostStuff.Hull, 0.006f, out_);
        }
    }

    /// <summary>One of the hoops that a cabin is stiff by: a flat ring over the plates' ends; and where it is the last there are pins.</summary>
    private static void Hoop(OutpostShell shell, float radius, float at, bool isEnd)
    {
        var half = (radius + 0.05f) * MathF.Tan(MathF.PI / CabinSides);
        var deep = isEnd ? 0.1f : 0.05f;
        for (var side = 0; side < CabinSides; side++)
        {
            In(shell, Matrix4x4.CreateRotationY(MathF.Tau * side / CabinSides) * shell.Frame, () =>
            {
                shell.Box(new(-half, at - deep, radius - 0.04f), new(half, at + deep, radius + 0.055f), OutpostStuff.Hull, 0.012f, 0, 0.62f);
                if (isEnd && side % 3 == 0)
                {
                    shell.Rod(new(0, at, radius + 0.03f), new(0, at, radius + 0.3f), 0.06f, OutpostStuff.Bright, 12);
                    shell.Rod(new(0, at, radius + 0.03f), new(0, at, radius + 0.09f), 0.11f, OutpostStuff.Steel, 12);
                }
            });
        }
    }

    /// <summary>The hinge between two of a wing's plates: a rod along the fold with three knuckles.</summary>
    private static void Hinge(OutpostShell shell, Vector3 high, Vector3 low, bool isUp)
    {
        shell.Rod(high + new Vector3(0, 0.01f, 0), low + new Vector3(0, 0.01f, 0.02f), isUp ? 0.032f : 0.045f, isUp ? OutpostStuff.Steel : OutpostStuff.Composite, 8);
        foreach (var share in shell.Level < 2 ? new[] { 0.06f, 0.5f, 0.94f } : [])
        {
            shell.Rod(Vector3.Lerp(high, low, share - 0.022f) + new Vector3(0, 0.01f, 0), Vector3.Lerp(high, low, share + 0.022f) + new Vector3(0, 0.01f, 0), 0.065f, OutpostStuff.Steel, 10);
        }
    }

    // One piece of a hoop.
    private static void Slat(OutpostShell shell, Vector3 from, Vector3 to, Vector2 size, Vector3 up, float chance)
    {
        var before = shell.Frame;
        shell.Frame = OutpostShell.Between(from, to, up) * before;
        shell.Box(new(0, -size.Y / 2, -size.X / 2), new(Vector3.Distance(from, to), size.Y, size.X / 2), OutpostStuff.Hull, 0.012f, 0, chance);
        shell.Frame = before;
    }

    /// <summary>
    /// What breathes for a house: green water that goes slowly to and fro in clear tubes on a wall, from a pipe at one end to a pipe at the other. It takes what the sleepers have breathed out, and gives it back.
    /// </summary>
    /// <param name="shell">Where it is built, in a wall's frame.</param>
    /// <param name="at">Its lower left corner.</param>
    /// <param name="wide">How wide it is.</param>
    /// <param name="rows">How many tubes there are.</param>
    public static void Culture(OutpostShell shell, Vector3 at, float wide, int rows)
    {
        const float place = 0.17f;
        const float off = 0.15f;
        const float full = 0.99f;
        var high = rows * place;
        var coat = shell.Coat;
        shell.Coat = full;
        for (var i = 0; i < rows; i++)
        {
            // One of them has been let out, and is only glass.
            shell.Coat = i == rows - 3 ? 0.5f : full;
            var y = (i + 0.5f) * place;
            shell.Rod(at + new Vector3(0.06f, y, off), at + new Vector3(wide - 0.06f, y, off), 0.052f, OutpostStuff.Glass, shell.IsFine ? 14 : 8, true);
        }

        shell.Coat = coat;
        foreach (var x in new[] { 0, wide })
        {
            shell.Rod(at + new Vector3(x, -0.02f, off), at + new Vector3(x, high + 0.02f, off), 0.068f, OutpostStuff.Composite, shell.IsFine ? 14 : 8);
        }

        foreach (var x in shell.Level < 2 ? new[] { 0.32f * wide, 0.68f * wide } : [])
        {
            shell.Box(at + new Vector3(x - 0.025f, 0, 0), at + new Vector3(x + 0.025f, high, off - 0.05f), OutpostStuff.Steel, 0.006f, 1);
            for (var i = 0; i < rows && shell.IsFine; i++)
            {
                shell.Rod(at + new Vector3(x - 0.018f, (i + 0.5f) * place, off), at + new Vector3(x + 0.018f, (i + 0.5f) * place, off), 0.058f, OutpostStuff.Steel, 12, true);
            }
        }

        // The pump that moves it, at its foot, and where it goes in through the wall.
        shell.Rod(at + new Vector3(wide, high, off), at + new Vector3(wide, high, -0.05f), 0.045f, OutpostStuff.Steel, 10);
        shell.Rod(at + new Vector3(-0.02f, -0.14f, off), at + new Vector3(0.3f, -0.14f, off), 0.085f, OutpostStuff.Painted, 14);
        shell.Rod(at + new Vector3(0, -0.14f, off), at + new Vector3(0, 0, off), 0.045f, OutpostStuff.Steel, 10);
        shell.Rod(at + new Vector3(0.22f, -0.14f, off), at + new Vector3(0.22f, -0.14f, -0.05f), 0.04f, OutpostStuff.Steel, 10);
    }

    /// <summary>What somebody took off when they came in: the liner of a suit, hung up by its neck to dry, and its boots and a cup on the bench below.</summary>
    /// <param name="shell">Where it is built, in a wall's frame.</param>
    /// <param name="peg">The peg.</param>
    /// <param name="bench">Where the boots stand.</param>
    public static void Undressed(OutpostShell shell, Vector3 peg, Vector3 bench)
    {
        if (shell.Level > 1)
        {
            return;
        }

        shell.Rod(peg with { Z = -0.02f }, peg + new Vector3(0, 0.02f, 0.05f), 0.014f, OutpostStuff.Steel, 8);
        var top = peg - new Vector3(0, 0.05f, 0);
        // It has hung long enough to have gone slack: broad over the shoulders, and thin where there is nobody in it.
        shell.Rounded(top + new Vector3(-0.2f, -0.62f, -0.055f), top + new Vector3(0.2f, 0, 0.045f), 0.09f, OutpostStuff.Cloth, 0.03f, 0.8f);
        shell.Rounded(top + new Vector3(-0.09f, -0.06f, -0.045f), top + new Vector3(0.09f, 0.05f, 0.06f), 0.04f, OutpostStuff.Leather, 0.02f, 0.9f);
        foreach (var side in new[] { -1, 1 })
        {
            shell.Lathed([top + new Vector3(0.17f * side, -0.05f, 0), top + new Vector3(0.235f * side, -0.3f, 0.01f), top + new Vector3(0.225f * side, -0.58f, 0.03f)], [0.05f, 0.043f, 0.036f], OutpostStuff.Cloth, 9);
            shell.Lathed([top + new Vector3(0.1f * side, -0.55f, 0), top + new Vector3(0.105f * side, -0.85f, 0.015f), top + new Vector3(0.095f * side, -1.16f, 0)], [0.085f, 0.06f, 0.047f], OutpostStuff.Cloth, 9);
            var boot = bench + new Vector3(0.09f * side, 0, 0);
            shell.Box(boot + new Vector3(-0.05f, 0, -0.14f), boot + new Vector3(0.05f, 0.03f, 0.15f), OutpostStuff.Black, 0.01f, 0);
            shell.Box(boot + new Vector3(-0.046f, 0.03f, -0.13f), boot + new Vector3(0.046f, 0.11f, 0.14f), OutpostStuff.Leather, 0.03f, 0, 0.7f);
            shell.Lathed([boot + new Vector3(0, 0.06f, -0.07f), boot + new Vector3(0, 0.27f, -0.08f)], [0.055f, 0.062f], OutpostStuff.Leather, 12);
        }

        var cup = bench + new Vector3(-0.62f, 0, -0.02f);
        shell.Lathed([cup, cup + new Vector3(0, 0.1f, 0)], [0.034f, 0.042f], OutpostStuff.Bright, 14);
    }
}
