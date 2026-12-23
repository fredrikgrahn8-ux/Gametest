using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    private const float MastHigh = 19f;
    private static readonly int[] StreamerSteps = [18, 8, 3];

    /// <summary>The generator's shed: moulded walls, a roof that falls toward the weather, slats for the air, a flue, and the cables that all the rest lives on.</summary>
    private void Shed() => Piece("shed", s =>
    {
        var plot = OutpostPlan.Plot("shed");
        const float low = 2.6f;
        const float high = 3.55f;
        var house = new OutpostHouse(s, plot, low, 0.3f);
        var (w, d) = (house.Wide, house.Deep);
        var door = OutpostPlan.Doors.First(o => o.Of == "shed");
        var doorAt = (door.ZCm - plot.On.SouthCm) / 100f;
        house.Hole(OutpostSide.East, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        house.Hole(OutpostSide.South, 3.0f, 0.7f, 2.4f, 1.3f);
        house.Hole(OutpostSide.East, 1.3f, 0.9f, 1.4f, 1.0f);
        house.Walls(OutpostStuff.Moulded, null, 0.2f, 0.06f);
        // Its roof is one sheet: the ends are higher toward the yard.
        house.Gable(OutpostSide.South, high, OutpostStuff.Moulded, w);
        house.Gable(OutpostSide.North, high, OutpostStuff.Moulded, w);
        s.Flat([V(w, low, d), V(w, low, 0), V(w, high, 0), V(w, high, d)], OutpostStuff.Moulded, new Vector2(0, low));
        var fall = (high - low) / w;
        s.Roof(V(-0.6f, low + 0.06f - (0.6f * fall), -0.6f), V(-0.6f, low + 0.06f - (0.6f * fall), d + 0.6f), V(w + 0.9f, high + 0.06f + (0.9f * fall), d + 0.6f), V(w + 0.9f, high + 0.06f + (0.9f * fall), -0.6f), 0.1f, OutpostStuff.Zinc);
        // A flashing over the seams' ends, along the side that one sees.
        s.Beam(V(w + 0.89f, high + 0.09f + (0.9f * fall), -0.6f), V(w + 0.89f, high + 0.09f + (0.9f * fall), d + 0.6f), 0.09f, 0.13f, OutpostStuff.Zinc, 0.01f);
        OutpostKit.In(s, house.On(OutpostSide.South, 3.0f), () => Slats(s, 0.7f, 2.4f, 1.3f));
        OutpostKit.In(s, house.On(OutpostSide.East, 1.3f), () => Slats(s, 0.9f, 1.4f, 1.0f));
        OutpostKit.In(s, house.On(OutpostSide.East, doorAt), () => OutpostKit.Door(s, door.WideCm / 100f, door.HighCm / 100f, 0.3f, 0, OutpostStuff.Painted));
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 2.55f, 0) * house.On(OutpostSide.East, doorAt + 1.05f), () => Light(15, OutpostLampSort.Hanging, OutpostKit.WallLamp(s, 15), V(0.3f, -1, 0), 7, 0.6f));
        // The flue comes out of the north side with its silencer, and goes up past the eaves.
        s.Rod(V(1.6f, 1.35f, d - 0.05f), V(1.6f, 1.35f, d + 0.42f), 0.11f, OutpostStuff.Zinc, 12);
        s.Rod(V(1.6f, 1.1f, d + 0.42f), V(1.6f, 2.3f, d + 0.42f), 0.2f, OutpostStuff.Zinc, 16);
        smokes.Add(new OutpostSmoke(OutpostKit.Flue(s, V(1.6f, 2.3f, d + 0.42f), 2.3f, 0.09f), 0.09f, 0.35f));
        // Boxes with switches, and what goes from them up the wall and out.
        s.Box(V(w - 0.02f, 0.9f, d - 1.15f), V(w + 0.24f, 2.0f, d - 0.4f), OutpostStuff.Painted, 0.02f, 1);
        s.Box(V(w - 0.02f, 1.2f, d - 1.75f), V(w + 0.16f, 1.75f, d - 1.3f), OutpostStuff.Zinc, 0.015f, 1);
        s.Tube([V(w + 0.24f, 1.35f, d - 0.55f), V(w + 0.28f, 1.35f, d - 0.55f), V(w + 0.28f, 1.47f, d - 0.55f)], 0.012f, OutpostStuff.Grip, 7);
        StandOut(s, "can", V(w + 0.22f, 0f, 2.35f), 86);
        StandOut(s, "can", V(w + 0.24f, 0f, 2.6f), 97);
        StandOut(s, "can", V(w + 0.55f, 0f, 2.48f), 60);
        StandOut(s, "compressor", V(1.0f, 0f, -0.75f), 84);
        foreach (var z in new[] { d - 1.0f, d - 0.88f, d - 0.76f })
        {
            s.Tube([V(w + 0.1f, 2.0f, z), V(w + 0.1f, high - 0.1f, z)], 0.022f, OutpostStuff.Black, 7, true);
        }
    });

    /// <summary>Slats in a hole, one over the other, that the air goes in through and the rain does not.</summary>
    private static void Slats(OutpostShell s, float up, float wide, float high)
    {
        s.Flat([V(-wide / 2, up, -0.28f), V(wide / 2, up, -0.28f), V(wide / 2, up + high, -0.28f), V(-wide / 2, up + high, -0.28f)], OutpostStuff.Black);
        for (var y = up + 0.06f; y < up + high && s.Level < 2; y += 0.125f)
        {
            s.Beam(V(-wide / 2, y, -0.1f), V(wide / 2, y, -0.1f), 0.15f, 0.012f, OutpostStuff.Zinc, 0.003f, Vector3.Normalize(V(0, 1, 0.8f)));
        }

        s.Box(V(-wide / 2, up - 0.04f, -0.1f), V(wide / 2, up + 0.02f, 0.05f), OutpostStuff.Zinc, 0.006f);
    }

    /// <summary>The mast: four legs that lean together, braced across, with lamps for the yard, a light on its top, and all that listens and speaks.</summary>
    private void Mast() => Piece("mast", s =>
    {
        var plot = OutpostPlan.Plot("mast");
        var (x, z) = ((plot.On.WestCm + plot.On.EastCm) / 200f, (plot.On.SouthCm + plot.On.NorthCm) / 200f);
        var foot = s.GroundAt(x, z);
        s.Frame = Matrix4x4.CreateTranslation(x, foot, z);
        Legs(s);
        // A ladder on the side to the yard, with rungs where feet have been.
        foreach (var side in new[] { -0.2f, 0.2f })
        {
            s.Beam(V(MastHalf(0.3f) + 0.12f, 0.3f, side), V(MastHalf(13.6f) + 0.12f, 13.6f, side), 0.05f, 0.02f, OutpostStuff.Zinc, 0.004f);
        }

        for (var up = 0.55f; up < 13.5f && s.IsFine; up += 0.3f)
        {
            s.Rod(V(MastHalf(up) + 0.12f, up, -0.2f), V(MastHalf(up) + 0.12f, up, 0.2f), 0.012f, OutpostStuff.Bright, 6, true);
        }

        Crow(s, MastHalf(13.6f));
        // What listens: two long whips, a dish toward the valley, and a comb.
        s.Rod(V(0, MastHigh - 0.6f, 0), V(0, MastHigh + 1.5f, 0), 0.045f, OutpostStuff.Zinc, 8);
        s.Lathed([V(-0.24f, MastHigh - 0.2f, 0.24f), V(-0.26f, MastHigh + 1.4f, 0.26f), V(-0.31f, MastHigh + 3.2f, 0.29f)], [0.018f, 0.012f, 0.004f], OutpostStuff.Black, 6);
        s.Lathed([V(0.24f, MastHigh - 0.4f, -0.24f), V(0.25f, MastHigh + 1.0f, -0.25f), V(0.27f, MastHigh + 2.3f, -0.28f)], [0.016f, 0.01f, 0.004f], OutpostStuff.Black, 6);
        s.Lathed([V(0.52f, 16.6f, 0.1f), V(0.6f, 16.6f, 0.08f), V(0.8f, 16.6f, 0.03f)], [0.06f, 0.42f, 0.52f], OutpostStuff.Painted, 20);
        s.Beam(V(0.3f, 16.6f, 0.15f), V(0.55f, 16.6f, 0.1f), 0.07f, 0.07f, OutpostStuff.Zinc);
        s.Beam(V(0, 17.7f, 0.3f), V(0, 17.7f, 1.9f), 0.03f, 0.03f, OutpostStuff.Zinc, 0.004f);
        for (var i = 0; i < 7 && s.Level < 2; i++)
        {
            s.Rod(V(0, 17.7f - 0.42f + (0.025f * i), 0.55f + (0.21f * i)), V(0, 17.7f + 0.42f - (0.025f * i), 0.55f + (0.21f * i)), 0.007f, OutpostStuff.Zinc, 5, true);
        }

        // The light on the top.
        var top = V(0, MastHigh + 1.62f, 0);
        s.Rod(top - V(0, 0.12f, 0), top - V(0, 0.04f, 0), 0.12f, OutpostStuff.Zinc, 12);
        s.Lamp = 8;
        s.Lathed([top - V(0, 0.04f, 0), top + V(0, 0.08f, 0), top + V(0, 0.17f, 0), top + V(0, 0.2f, 0)], [0.09f, 0.1f, 0.07f, 0.01f], OutpostStuff.Lamp, 12);
        s.Lamp = 0;
        Light(8, OutpostLampSort.Beacon, Vector3.Transform(top + V(0, 0.08f, 0), s.Frame), Vector3.UnitX, 0, 1);
        Streamer(s, V(0, MastHigh + 1.1f, 0), 2.6f, 0.34f);
    });

    /// <summary>Half of how broad the mast is, so high up.</summary>
    private static float MastHalf(float y) => 1.0f - (0.76f * y / MastHigh);

    /// <summary>One of its four legs, so high up.</summary>
    private static Vector3 MastLeg(int i, float y) => V((i is 0 or 3 ? -1 : 1) * MastHalf(y), y, (i < 2 ? -1 : 1) * MastHalf(y));

    /// <summary>The four legs on their feet, and what braces them: each bay is about as high as it is wide.</summary>
    private static void Legs(OutpostShell s)
    {
        for (var i = 0; i < 4; i++)
        {
            var at = MastLeg(i, 0);
            s.Box(at - V(0.26f, 0.9f, 0.26f), at + V(0.26f, 0.22f, 0.26f), OutpostStuff.Cast, 0.03f);
            s.Box(at + V(-0.16f, 0.22f, -0.16f), at + V(0.16f, 0.25f, 0.16f), OutpostStuff.Zinc, 0.006f);
            s.Beam(MastLeg(i, 0.22f), MastLeg(i, MastHigh), 0.095f, 0.095f, OutpostStuff.Zinc, 0.008f, Vector3.UnitZ);
        }

        var y = 0.5f;
        while (y < MastHigh - 0.5f && s.Level < 2)
        {
            var next = Math.Min(y + Math.Max(1.7f * MastHalf(y), 0.75f), MastHigh - 0.1f);
            for (var i = 0; i < 4; i++)
            {
                var k = (i + 1) % 4;
                s.Beam(MastLeg(i, y), MastLeg(k, next), 0.045f, 0.012f, OutpostStuff.Zinc, 0.002f);
                s.Beam(MastLeg(k, y), MastLeg(i, next), 0.045f, 0.012f, OutpostStuff.Zinc, 0.002f);
                s.Beam(MastLeg(i, next), MastLeg(k, next), 0.05f, 0.05f, OutpostStuff.Zinc, 0.004f);
            }

            y = next;
        }
    }

    /// <summary>A grating to stand on high up in the mast, with a rail, and the two lamps that light the yard and the way to the gate.</summary>
    private void Crow(OutpostShell s, float half)
    {
        const float y = 13.6f;
        var wide = half + 0.55f;
        s.Box(V(-wide, y - 0.05f, -wide), V(wide, y, wide), OutpostStuff.Zinc, 0.01f);
        Vector3[] corners = [V(-wide, y, -wide), V(wide, y, -wide), V(wide, y, wide), V(-wide, y, wide)];
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % 4]);
            s.Rod(a, a + V(0, 1.05f, 0), 0.02f, OutpostStuff.Painted, 6, true);
            s.Rod(a + V(0, 1.05f, 0), b + V(0, 1.05f, 0), 0.02f, OutpostStuff.Painted, 6, true);
            s.Rod(a + V(0, 0.55f, 0), b + V(0, 0.55f, 0), 0.012f, OutpostStuff.Painted, 5, true);
        }

        foreach (var (number, at, to) in new (byte, Vector3, Vector3)[] { (7, V(wide + 0.1f, y + 0.75f, -0.45f), V(21, -1, -17)), (18, V(wide + 0.1f, y + 0.75f, 0.35f), V(46, -2.5f, -19)) })
        {
            var way = Vector3.Normalize(to - at);
            var before = s.Frame;
            s.Frame = OutpostShell.Between(at, at + way, Vector3.UnitY) * before;
            s.Box(V(-0.16f, -0.17f, -0.2f), V(0.1f, 0.17f, 0.2f), OutpostStuff.Painted, 0.03f);
            s.Lamp = number;
            s.Flat([V(0.102f, -0.14f, 0.17f), V(0.102f, -0.14f, -0.17f), V(0.102f, 0.14f, -0.17f), V(0.102f, 0.14f, 0.17f)], OutpostStuff.Lamp);
            s.Lamp = 0;
            s.Beam(V(-0.05f, -0.17f, 0), V(-0.05f, -0.4f, 0), 0.05f, 0.05f, OutpostStuff.Zinc, 0.006f, Vector3.UnitX);
            s.Frame = before;
            Light(number, OutpostLampSort.Flood, Vector3.Transform(at + (0.14f * way), before), way, number == 7 ? 52 : 70, number == 7 ? 1 : 0.8f, number == 7);
        }
    }

    /// <summary>A long flag of thin cloth, tied at one end: V is how far out it is, and the shader lets the wind carry it.</summary>
    private static void Streamer(OutpostShell s, Vector3 at, float length, float high)
    {
        var steps = StreamerSteps[s.Level];
        for (var side = 0; side < 2; side++)
        {
            var normal = V(0, 0, side == 0 ? 1 : -1);
            var first = -1;
            for (var i = 0; i <= steps; i++)
            {
                var out_ = length * i / steps;
                var half = high / 2 * (1 - (0.75f * i / steps));
                var low = s.Point(at + V(out_, -half, 0), normal, Vector3.UnitX, new Vector2(-half, out_), OutpostStuff.Flag, 0.5f, out_ / length);
                s.Point(at + V(out_, half, 0), normal, Vector3.UnitX, new Vector2(half, out_), OutpostStuff.Flag, 0.5f, out_ / length);
                if (first >= 0)
                {
                    s.Four(first, low, low + 1, first + 1, side == 1);
                }

                first = low;
            }
        }
    }
}
