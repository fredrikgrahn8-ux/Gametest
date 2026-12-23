using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // The gate's hoop, as z and y from the ground: one of the frames that a hold was built on, cut off where it was to stand.
    private static readonly Vector2[] GateHoop = [new(-27.1f, -0.5f), new(-27.35f, 2.9f), new(-26.75f, 4.35f), new(-25.6f, 5.3f), new(-22.3f, 5.3f), new(-21.15f, 4.35f), new(-20.45f, 2.9f), new(-20.6f, -0.5f)];

    /// <summary>
    /// The gate: whoever comes in goes over a plate that weighs him, through a hoop that hears what he sends, and before two eyes that see how warm he is. Nothing is shut here; it is known who came, and with what.
    /// </summary>
    private void Gate() => Piece("gate", s =>
    {
        var on = OutpostPlan.Plot("gate").On;
        var pylons = OutpostPlan.Solids.Where(o => o.Of == "gate").ToArray();
        var (west, east) = (on.WestCm / 100f, on.EastCm / 100f);
        var x = (west + east) / 2;
        var middle = s.GroundAt(x, (on.SouthCm + on.NorthCm) / 200.0);
        foreach (var pylon in pylons)
        {
            // What the hoop stands in: laid round its feet.
            var (south, north, high) = (pylon.On.SouthCm / 100f, pylon.On.NorthCm / 100f, pylon.On.DeepCm > 100 ? 2.35f : 1.25f);
            OutpostKit.In(s, new Matrix4x4(1, 0, 0, 0, 0, 0, 1, 0, 0, -1, 0, 0, 0, middle, 0, 1), () => s.Rounded(V(west, south, -high), V(east, north, 1.2f), 0.3f, OutpostStuff.Printed, 0.03f, 0.5f, true));
            s.Box(V(west + 0.12f, middle + high, south + 0.1f), V(east - 0.12f, middle + high + 0.05f, north - 0.1f), OutpostStuff.Composite, 0.015f, 2);
        }

        s.Frame = Matrix4x4.CreateTranslation(x, middle, 0);
        Hoop(s);
        foreach (var (number, z) in new (byte, float)[] { (13, -25.1f), (14, -22.3f) })
        {
            OutpostFace face = default;
            OutpostKit.In(s, new Matrix4x4(0, 0, 1, 0, 0, 1, 0, 0, -1, 0, 0, 0, 0, 4.59f, z, 1) * s.Frame, () =>
            {
                foreach (var side in new[] { -0.35f, 0.35f })
                {
                    s.Rod(V(side, 0, 0), V(side, 0.62f, 0), 0.014f, OutpostStuff.Steel, 6, true);
                }

                face = OutpostKit.Bar(s, Vector3.Zero, number, 1.1f);
            });
            Light(number, OutpostLampSort.Hanging, face, -Vector3.UnitY, 13, 1.3f, number == 13);
        }

        s.Frame = Matrix4x4.Identity;
        WeighWay(s, x);
        s.Frame = Matrix4x4.CreateTranslation(x, middle, 0);
        GateSenses(s, pylons.First(p => p.On.DeepCm > 100).On);
        s.Frame = Matrix4x4.Identity;
    });

    /// <summary>The hoop: a web with a flange on each side of it, stiffened where it bends; along its inner side goes the comb that listens.</summary>
    private static void Hoop(OutpostShell s)
    {
        for (var i = 0; i + 1 < GateHoop.Length; i++)
        {
            var (a, b) = (V(0, GateHoop[i].Y, GateHoop[i].X), V(0, GateHoop[i + 1].Y, GateHoop[i + 1].X));
            var way = Vector3.Normalize(b - a);
            var out_ = Vector3.Cross(way, Vector3.UnitX);
            var (from, to) = (a - (0.05f * way), b + (0.05f * way));
            s.Beam(from, to, 0.86f, 0.05f, OutpostStuff.Hull, 0.01f, out_, 0.2f);
            foreach (var side in new[] { -0.41f, 0.41f })
            {
                s.Beam(from + V(side, 0, 0), to + V(side, 0, 0), 0.07f, 0.36f, OutpostStuff.Hull, 0.015f, out_, 0.62f);
            }

            var length = Vector3.Distance(a, b);
            for (var at = 0.3f; at < length && s.Level < 2; at += 0.62f)
            {
                var p = a + (at * way);
                s.Beam(p + V(-0.39f, 0, 0), p + V(0.39f, 0, 0), 0.05f, 0.24f, OutpostStuff.Hull, 0.008f, out_, 0.62f);
                if (s.IsFine)
                {
                    s.Rod(p + (0.31f * way) - (0.03f * out_), p + (0.31f * way) + (0.03f * out_), 0.13f, OutpostStuff.Black, 16);
                }
            }

            // Where it was cut from the hold there are only the edges of a skin.
            s.Beam(from + V(0.5f, 0, 0) + (0.16f * out_), to + V(0.5f, 0, 0) + (0.16f * out_), 0.22f, 0.02f, OutpostStuff.Hull, 0.004f, out_, 0.95f);
        }

        // The comb: short blades, each as long as what it hears is short.
        for (var i = 0; i < 9; i++)
        {
            var z = -25.3f + (0.32f * i);
            s.Rod(V(-0.2f, 5.25f, z), V(-0.2f, 5.9f + (0.09f * (i % 4)) + (0.05f * i), z), 0.016f, OutpostStuff.Steel, 6);
        }

        s.Box(V(-0.26f, 5.3f, -25.45f), V(-0.14f, 5.42f, -22.6f), OutpostStuff.Composite, 0.015f, 2);
        s.Tube([V(-0.2f, 5.34f, -25.4f), V(-0.42f, 5.2f, -25.9f), V(-0.46f, 4.3f, -26.85f), V(-0.46f, 2.9f, -27.2f), V(-0.46f, 2.3f, -27.15f)], 0.03f, OutpostStuff.Black, 8, true);
    }

    /// <summary>The plate in the way: five lengths of it, each on its own feelers, as the ground lies under them; up on to it goes a low ramp from both sides.</summary>
    private static void WeighWay(OutpostShell s, float x)
    {
        const float south = -26.3f;
        const float north = -21.1f;
        for (var i = 0; i < 4; i++)
        {
            var at = x - 1.21f + (0.8f * i);
            foreach (var (from, to) in Lengths(s, at, 0.39f, south, north))
            {
                s.Frame = OutpostShell.Between(from, to, Vector3.UnitY);
                var length = Vector3.Distance(from, to);
                s.Box(V(0, -0.15f, -0.39f), V(length, 0.05f, 0.39f), OutpostStuff.Hull, 0.012f, 0, 0.75f);
                s.Box(V(0.06f, 0.045f, -0.33f), V(length - 0.06f, 0.056f, 0.33f), OutpostStuff.Bright, 0.004f, 0);
            }
        }

        foreach (var side in new[] { -1, 1 })
        {
            var at = x + (side * 1.86f);
            foreach (var (from, to) in Lengths(s, at, 0.2f, south, north))
            {
                s.Frame = OutpostShell.Between(from - V(0, 0.01f, 0), to - V(0, 0.01f, 0), Vector3.Normalize(V(side * 0.16f, 1, 0)));
                s.Box(V(0, -0.1f, -0.27f), V(Vector3.Distance(from, to), 0.03f, 0.27f), OutpostStuff.Steel, 0.01f, 0);
            }
        }

        s.Frame = Matrix4x4.Identity;
    }

    // What lies on the way is laid in lengths, each so high that the ground under it comes over it nowhere: open ground is not as flat as a drawing board.
    private static IEnumerable<(Vector3 From, Vector3 To)> Lengths(OutpostShell s, float x, float half, float south, float north)
    {
        const int lengths = 4;
        const int looks = 4;
        for (var i = 0; i < lengths; i++)
        {
            var (from, to) = (float.Lerp(south, north, i / (float)lengths), float.Lerp(south, north, (i + 1f) / lengths));
            var (first, last) = (s.GroundAt(x, from), s.GroundAt(x, to));
            var over = 0f;
            for (var k = 0; k <= looks; k++)
            {
                var share = k / (float)looks;
                foreach (var aside in new[] { -half, 0, half })
                {
                    over = Math.Max(over, s.GroundAt(x + aside, float.Lerp(from, to, share)) - float.Lerp(first, last, share));
                }
            }

            yield return (V(x, first + over, from), V(x, last + over, to - 0.02f));
        }
    }

    /// <summary>On the wide foot sits what sees and says: two eyes for warmth on a mast of their own, a case with what is known, and a plate for a hand.</summary>
    private static void GateSenses(OutpostShell s, OutpostArea foot)
    {
        var (south, north) = (foot.SouthCm / 100f, foot.NorthCm / 100f);
        // Toward the way: x to the right as one sees it who stands on the plate.
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 0, north) * s.Frame, () =>
        {
            OutpostKit.Case(s, V(-0.62f, 1.05f, -0.03f), V(0.05f, 1.9f, 0.16f), 0.3f, true);
            OutpostKit.Display(s, V(0.42f, 1.42f, 0.03f), 0.3f, 0.36f, 8, 0.8f);
            s.Rounded(V(0.24f, 1.02f, -0.02f), V(0.6f, 1.28f, 0.05f), 0.05f, OutpostStuff.Hull, 0.01f, 0.75f);
            OutpostKit.Breather(s, V(-0.3f, 0.35f, 0), 0.6f, 0.4f);
            OutpostKit.Stripes(s, -0.7f, 0.75f, 2.12f, 2.22f, 0.005f);
            OutpostKit.TieDown(s, V(0.6f, 0.6f, 0));
        });
        var top = V(0.45f, 2.38f, (south + north) / 2);
        s.Rod(top, top + V(0, 1.1f, 0), 0.055f, OutpostStuff.Composite, 12);
        foreach (var (up, turns) in new[] { (0.62f, 60f), (0.92f, -20f) })
        {
            OutpostKit.Eye(s, top + V(0, up, 0.04f), turns, 14);
        }

        OutpostKit.Whip(s, V(-0.5f, 2.38f, south + 0.35f), 2.9f);
        // Toward the land the pylon is mended, where something heavy went against it.
        OutpostKit.In(s, new Matrix4x4(0, 0, -1, 0, 0, 1, 0, 0, 1, 0, 0, 0, foot.WideCm / 200f, 0, (south + north) / 2, 1) * s.Frame, () =>
        {
            OutpostKit.Patch(s, V(-0.45f, 0.35f, 0), V(0.35f, 1.1f, 0), 0.75f, 0.04f);
            s.Stencil("17", -0.32f, 1.35f, 0.52f, 0.95f, 0.006f);
        });
    }

    /// <summary>
    /// What stands against the wind: each length is of what there was that day, and set up by whoever had it. In some places the machine laid a wall; then come plates of hull on cut struts, the net of ribs that was milled out of a deck, tiles on
    /// what they once kept cool, the side of a hold.
    /// </summary>
    private void WindWalls() => Piece("walls", s =>
    {
        var number = 0;
        foreach (var (fromX, fromZ, toX, toZ, high) in OutpostPlan.WindWalls)
        {
            var (from, to) = (new Vector2(fromX, fromZ) / 100, new Vector2(toX, toZ) / 100);
            var length = Vector2.Distance(from, to);
            var count = (int)Math.Round(length / 2);
            var way = (to - from) / length;
            for (var i = 0; i < count; i++, number++)
            {
                double Chance(int row) => HighlandStone.Chance((number * 8) + row, 907);
                // Two or three of a kind stand beside each other.
                var kind = (int)(HighlandStone.Chance((number + (number / 5)) / 3, 911) * 5.99);
                var (a, b) = (from + (way * (length * i / count)), from + (way * (length * (i + 1) / count)));
                var before = s.Frame;
                s.Frame = Matrix4x4.CreateRotationX(kind == 0 ? 0 : 0.09f * (float)(Chance(2) - 0.5)) * OutpostShell.Between(V(a.X, s.GroundAt(a.X, a.Y), a.Y), V(b.X, s.GroundAt(b.X, b.Y), b.Y), Vector3.UnitY) * before;
                WindLength(s, kind, Vector2.Distance(a, b), (high / 100f) + (kind == 0 ? 0 : 0.16f * (float)(Chance(1) - 0.6)), (float)Chance(3));
                s.Frame = before;
            }
        }
    });

    /// <summary>A length of it, of this kind.</summary>
    private static void WindLength(OutpostShell s, int kind, float length, float high, float chance)
    {
        if (kind == 0)
        {
            s.Box(V(-0.01f, -0.6f, -0.17f), V(length + 0.01f, high - 0.1f, 0.17f), OutpostStuff.Printed, 0.06f, 0, 0.5f);
            s.Box(V(0.02f, high - 0.1f, -0.2f), V(length - 0.02f, high - 0.03f, 0.2f), OutpostStuff.Composite, 0.02f, 0, chance);
            return;
        }

        // Two struts in the ground, their pads still on.
        foreach (var x in new[] { 0.14f, length - 0.14f })
        {
            s.Rod(V(x, -0.4f, 0.09f), V(x, high + 0.1f, 0.09f), 0.045f, OutpostStuff.Composite, 10);
            s.Lathed([V(x, -0.05f, 0.09f), V(x, 0.05f, 0.09f), V(x, 0.13f, 0.09f)], [0.21f, 0.18f, 0.06f], OutpostStuff.Painted, 14);
            s.Rod(V(x, 0.62f * high, 0.09f), V(x, 0.02f, 0.42f), 0.022f, OutpostStuff.Steel, 7);
        }

        s.Worn = 1;
        var (from, to) = (V(0.02f, 0.12f + (0.1f * chance), -0.03f), V(length - 0.02f, high, 0.03f));
        switch (kind)
        {
            case 1:
                // One plate, with the bead it was pressed with.
                s.Rounded(from, to, 0.12f, OutpostStuff.Hull, 0.01f, chance, true);
                s.Box(V(0.2f, 0.5f * high, 0.02f), V(length - 0.2f, (0.5f * high) + 0.07f, 0.055f), OutpostStuff.Hull, 0.015f, 0, chance);
                break;
            case 2:
                WindNet(s, from, to);
                break;
            case 3:
                s.Rounded(from, to with { Z = 0.0f }, 0.05f, OutpostStuff.Hull, 0.008f, 0.62f, true);
                s.Rounded(from + V(0.04f, 0.04f, 0.03f), to - V(0.04f, 0.04f, -0.02f), 0.03f, OutpostStuff.Tile, 0.01f, chance);
                break;
            case 4:
                // Two or three pieces that were each too small.
                var cut = length * (0.36f + (0.3f * chance));
                s.Rounded(from, V(cut - 0.01f, high - 0.12f, 0.02f), 0.04f, OutpostStuff.Hull, 0.008f, chance, true);
                s.Rounded(V(cut + 0.01f, from.Y, -0.02f), V(length - 0.02f, 0.55f * high, 0.03f), 0.04f, OutpostStuff.Hull, 0.008f, 1 - chance, true);
                s.Rounded(V(cut - 0.06f, 0.52f * high, 0.0f), V(length - 0.02f, high, 0.045f), 0.04f, OutpostStuff.Hull, 0.008f, 0.75f, true);
                OutpostKit.Bolts(s, V(cut, from.Y + 0.15f, 0.045f), V(cut, high - 0.1f, 0.045f), 6, 0.014f);
                break;
            default:
                // The side of a hold: ribs as deep as a hand.
                s.Rounded(from, to, 0.05f, OutpostStuff.Hull, 0.008f, 0.3f, true);
                for (var x = 0.3f; x < length - 0.2f; x += 0.42f)
                {
                    s.Box(V(x - 0.05f, from.Y + 0.06f, 0.02f), V(x + 0.05f, high - 0.06f, 0.1f), OutpostStuff.Hull, 0.02f, 1, 0.3f);
                }

                break;
        }

        s.Worn = 0;
    }

    /// <summary>The net of ribs out of a deck: a frame, and in it ribs in triangles; the wind goes through half of it.</summary>
    private static void WindNet(OutpostShell s, Vector3 from, Vector3 to)
    {
        s.Frames(from, to, 0.05f, 0.07f, OutpostStuff.Hull, 0.75f);
        if (s.Level > 1)
        {
            return;
        }

        var (tall, step) = ((to.Y - from.Y - 0.1f) / 2, (to.X - from.X - 0.1f) / 4);
        for (var row = 0; row < 2; row++)
        {
            for (var i = 0; i < 8; i++)
            {
                var x = from.X + 0.05f + (step * i / 2);
                var isUp = (i + row) % 2 == 0;
                var y = from.Y + 0.05f + (row * tall);
                s.Beam(V(x, isUp ? y : y + tall, 0), V(x + (step / 2), isUp ? y + tall : y, 0), 0.05f, 0.03f, OutpostStuff.Hull, 0.004f, Vector3.Normalize(V(isUp ? -tall : tall, step / 2, 0)), 0.75f);
            }

            s.Box(V(from.X + 0.05f, from.Y + 0.035f + (row * tall), -0.025f), V(to.X - 0.05f, from.Y + 0.065f + (row * tall), 0.025f), OutpostStuff.Hull, 0.004f, 0, 0.75f);
        }
    }
}
