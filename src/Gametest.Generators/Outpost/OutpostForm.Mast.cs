using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    private const float MastHigh = 19f;
    private static readonly int[] StreamerSteps = [18, 8, 3];

    /// <summary>
    /// The power house: printed walls round what all here lives on. On both sides of its hatch the racks with the charged cells stand open behind bars, so that anybody can read how full they are; its warmth goes out through
    /// exchangers on its roof, behind plates.
    /// </summary>
    private void Shed() => Piece("shed", s =>
    {
        var plot = OutpostPlan.Plot("shed");
        const float high = 2.95f;
        var house = new OutpostHouse(s, plot, high, 0.55f, 0.55f);
        var (w, d) = (house.Wide, house.Deep);
        var door = OutpostPlan.Doors.First(o => o.Of == "shed");
        var doorAt = (door.ZCm - plot.On.SouthCm) / 100f;
        house.Hole(OutpostSide.East, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        foreach (var at in RackBays)
        {
            house.Hole(OutpostSide.East, at, 0.3f, 1.75f, 2.0f);
        }

        house.Printed(0.24f);
        // A lid of plate from what has come down, with a rim that the snow stays on.
        s.Rounded(V(-0.3f, -d - 0.3f, 0), V(w + 0.5f, 0.3f, 0.3f), 0.5f, OutpostStuff.Hull, 0.03f, 0.62f, true, Lying(high));
        s.Rounded(V(0.2f, -d + 0.2f, 0.3f), V(w - 0.1f, -0.2f, 0.36f), 0.3f, OutpostStuff.Tile, 0.01f, 0.4f, false, Lying(high));
        OutpostKit.In(s, house.On(OutpostSide.East, doorAt), () => OutpostKit.Hatch(s, door.WideCm / 100f, door.HighCm / 100f, 0.4f, 0));
        foreach (var at in RackBays)
        {
            OutpostKit.In(s, house.On(OutpostSide.East, at), () => PowerBay(s, at < doorAt));
        }

        // How much there is in all of it, for who comes by.
        OutpostKit.In(s, house.On(OutpostSide.East, doorAt), () =>
        {
            OutpostKit.Display(s, V(0, 2.3f, 0.09f), 0.8f, 0.26f, -8, 0.6f);
            foreach (var x in new[] { -0.85f, 0.85f })
            {
                foreach (var off in new[] { -0.07f, 0.07f })
                {
                    OutpostKit.Feed(s, [V((x * 1.02f) + off, 2.2f, 0.06f), V((x * 1.02f) + off, 2.7f, 0.07f), V((x * 0.94f) + off, high + 0.1f, 0.58f), V((x * 0.9f) + off, high + 0.45f, 0.5f)], 0.04f);
                }
            }
        });
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 2.62f, 0.22f) * house.On(OutpostSide.East, doorAt + 1.05f), () => Light(15, OutpostLampSort.Hanging, OutpostKit.Bar(s, Vector3.Zero, 15, 0.7f), V(0.3f, -1, 0), 7, 0.6f));
        // The exchangers, their backs to the weather and their plates to the land.
        for (var i = 0; i < 3; i++)
        {
            var at = Vector3.Zero;
            OutpostKit.In(s, new Matrix4x4(0, 0, -1, 0, 0, 1, 0, 0, 1, 0, 0, 0, w - 1.6f - (1.5f * (i % 2)), high + 0.36f, 2.3f + (1.95f * i), 1) * s.Frame, () => at = OutpostKit.Exchanger(s, 1.7f, 0.95f, 0.7f));
            smokes.Add(new OutpostSmoke(at, 0.28f, 0.22f));
        }

        // Where the plan has its flue: the riser that takes the warmth up from the charger.
        s.Rounded(V(-0.3f + 1.6f, 0, -0.02f), V(0.3f + 1.6f, high + 0.2f, 0.3f), 0.08f, OutpostStuff.Composite, 0.02f, chance: 0.4f, false, Matrix4x4.CreateTranslation(0, 0, d));
        foreach (var (x, charge) in new[] { (2.3f, 0.12f), (2.62f, 0.05f) })
        {
            OutpostKit.In(s, house.On(OutpostSide.East, x), () => OutpostKit.Cassette(s, V(0, s.GroundAt((plot.On.EastCm / 100f) + 0.2f, (plot.On.SouthCm / 100f) + x) + SlabOver - house.Floor, 0.26f), charge, true));
        }
    });

    private static readonly float[] RackBays = [1.6f, 5.4f];

    /// <summary>The frame of what lies flat at a height: its x is x, its y goes south, and its front is up.</summary>
    private static Matrix4x4 Lying(float high) => new(1, 0, 0, 0, 0, 0, -1, 0, 0, 1, 0, 0, 0, high, 0, 1);

    /// <summary>One of the two racks, deep in the wall and behind three bars.</summary>
    private static void PowerBay(OutpostShell s, bool isFull)
    {
        const float half = 0.875f;
        s.Flat([V(-half, 0.3f, -0.54f), V(half, 0.3f, -0.54f), V(half, 2.3f, -0.54f), V(-half, 2.3f, -0.54f)], OutpostStuff.Black);
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-0.83f, 0.33f, -0.25f) * s.Frame, () => OutpostKit.Rack(s, 5, 4, isFull ? 0.05f : 0.45f, isFull ? 0.75f : 0.3f));
        for (var y = 0.7f; y < 2.2f; y += 0.45f)
        {
            s.Rod(V(-half - 0.06f, y, 0.05f), V(half + 0.06f, y, 0.05f), 0.02f, OutpostStuff.Steel, 8);
        }

        foreach (var x in new[] { -half - 0.06f, half + 0.06f })
        {
            s.Box(V(x - 0.04f, 0.5f, -0.02f), V(x + 0.04f, 2.2f, 0.07f), OutpostStuff.Steel, 0.01f, 1);
        }
    }

    /// <summary>
    /// The mast: a tube in three lengths that go into each other, so that it can be let down when somebody looks. It listens with flat panels, its lamps are hooded and light nothing but the ground, and only the light on its top
    /// is meant to be seen.
    /// </summary>
    private void Mast() => Piece("mast", s =>
    {
        var plot = OutpostPlan.Plot("mast");
        var (x, z) = ((plot.On.WestCm + plot.On.EastCm) / 200f, (plot.On.SouthCm + plot.On.NorthCm) / 200f);
        var foot = s.GroundAt(x, z);
        s.Frame = Matrix4x4.CreateTranslation(x, foot, z);
        MastFoot(s);
        MastTube(s);
        Floods(s);
        Listeners(s);
        // The light on the top.
        s.Rod(V(0, MastHigh - 0.1f, 0), V(0, MastHigh + 1.5f, 0), 0.035f, OutpostStuff.Steel, 8);
        var top = V(0, MastHigh + 1.62f, 0);
        s.Rod(top - V(0, 0.12f, 0), top - V(0, 0.04f, 0), 0.12f, OutpostStuff.Steel, 12);
        s.Lamp = 8;
        s.Lathed([top - V(0, 0.04f, 0), top + V(0, 0.08f, 0), top + V(0, 0.17f, 0), top + V(0, 0.2f, 0)], [0.09f, 0.1f, 0.07f, 0.01f], OutpostStuff.Lamp, 12);
        s.Lamp = 0;
        Light(8, OutpostLampSort.Beacon, Vector3.Transform(top + V(0, 0.08f, 0), s.Frame), Vector3.UnitX, 0, 1);
        // The pilots read the wind by it.
        Streamer(s, V(0, MastHigh + 1.1f, 0), 2.6f, 0.34f);
    });

    // The mast's lengths: from where, how far up, and how thick.
    private static readonly (float From, float To, float Radius)[] MastLengths = [(0.4f, 7.4f, 0.32f), (7.2f, 13.2f, 0.25f), (13f, MastHigh, 0.185f)];

    /// <summary>What it stands in: a drum of layers, four stays, the winch that lets it down, and the case where all that it hears comes in.</summary>
    private static void MastFoot(OutpostShell s)
    {
        s.Lathed([V(0, -0.9f, 0), V(0, 0.42f, 0), V(0, 0.52f, 0)], [1.06f, 1.06f, 0.94f], OutpostStuff.Printed, 36);
        for (var i = 0; i < 4; i++)
        {
            var (sin, cos) = MathF.SinCos((MathF.PI / 4) + (MathF.PI / 2 * i));
            var (low, high) = (V(0.86f * cos, 0.5f, 0.86f * sin), V(0.3f * cos, 3.1f, 0.3f * sin));
            s.Beam(low, high, 0.1f, 0.16f, OutpostStuff.Hull, 0.02f, V(cos, 0.2f, sin));
            s.Rod(low - V(0, 0.02f, 0), low + V(0, 0.08f, 0), 0.15f, OutpostStuff.Steel, 14);
        }

        // On the side to the yard.
        s.Frame = Matrix4x4.CreateRotationY(MathF.PI / 2) * s.Frame;
        s.Rounded(V(-0.34f, 0.75f, 0.3f), V(0.34f, 1.75f, 0.62f), 0.07f, OutpostStuff.Composite, 0.025f, hasBack: true);
        OutpostKit.Display(s, V(0.08f, 1.36f, 0.63f), 0.3f, 0.2f, 0, 0.15f);
        s.Rod(V(-0.42f, 2.1f, 0.42f), V(0.42f, 2.1f, 0.42f), 0.15f, OutpostStuff.Steel, 18);
        foreach (var x in new[] { -0.44f, 0.4f })
        {
            s.Rod(V(x, 2.1f, 0.42f), V(x + 0.04f, 2.1f, 0.42f), 0.24f, OutpostStuff.Painted, 20);
        }

        s.Tube([V(0.44f, 2.1f, 0.42f), V(0.54f, 2.1f, 0.42f), V(0.54f, 1.84f, 0.5f), V(0.66f, 1.84f, 0.5f)], 0.016f, OutpostStuff.Grip, 8);
        s.Rod(V(0.1f, 2.2f, 0.4f), V(0.05f, 7.5f, 0.38f), 0.012f, OutpostStuff.Steel, 6, true);
        s.Frame = Matrix4x4.CreateRotationY(-MathF.PI / 2) * s.Frame;
    }

    /// <summary>The three lengths, with the collar that locks each of them, pegs for who has to go up, and the cables along it.</summary>
    private static void MastTube(OutpostShell s)
    {
        foreach (var (from, to, radius) in MastLengths)
        {
            s.Rod(V(0, from, 0), V(0, to, 0), radius, OutpostStuff.Composite, 24);
            if (to < MastHigh)
            {
                s.Lathed([V(0, to - 0.5f, 0), V(0, to - 0.45f, 0), V(0, to - 0.02f, 0), V(0, to + 0.04f, 0)], [radius + 0.02f, radius + 0.09f, radius + 0.09f, radius + 0.02f], OutpostStuff.Hull, 24);
                for (var i = 0; i < 6 && s.IsFine; i++)
                {
                    var (sin, cos) = MathF.SinCos(MathF.Tau * i / 6);
                    s.Box(V(((radius + 0.1f) * cos) - 0.05f, to - 0.38f, ((radius + 0.1f) * sin) - 0.05f), V(((radius + 0.1f) * cos) + 0.05f, to - 0.12f, ((radius + 0.1f) * sin) + 0.05f), OutpostStuff.Steel, 0.012f, 1);
                }
            }

            for (var y = Math.Max(from, 2.9f); y < to - 0.6f && to < MastHigh && s.Level < 2; y += 0.42f)
            {
                s.Rod(V(-0.02f, y, radius - 0.02f), V(-0.02f, y, radius + 0.2f), 0.014f, OutpostStuff.Steel, 6);
                s.Rod(V(-0.02f, y + 0.21f, -radius + 0.02f), V(-0.02f, y + 0.21f, -radius - 0.2f), 0.014f, OutpostStuff.Steel, 6);
            }
        }

        foreach (var off in new[] { -0.07f, 0f, 0.07f })
        {
            s.Tube([V(-0.3f, 0.5f, off), V(-0.36f, 1.2f, off), V(-0.36f, 6.7f, off), V(-0.42f, 7.2f, off), V(-0.29f, 7.8f, off), V(-0.29f, 12.6f, off), V(-0.36f, 13f, off), V(-0.21f, 13.6f, off), V(-0.21f, 14.9f, off)], 0.026f, OutpostStuff.Black, 7, true);
        }
    }

    /// <summary>Two arms with the lamps that light the yard and the way to the gate, hooded above and at their sides.</summary>
    private void Floods(OutpostShell s)
    {
        foreach (var (number, at, to) in new (byte, Vector3, Vector3)[] { (7, V(1.11f, 14.35f, -0.45f), V(21, -1, -17)), (18, V(1.11f, 13.95f, 0.35f), V(46, -2.5f, -19)) })
        {
            var way = Vector3.Normalize(to - at);
            s.Beam(V(0.1f, at.Y - 0.32f, at.Z * 0.2f), at - V(0.06f, 0.32f, 0), 0.07f, 0.1f, OutpostStuff.Hull, 0.012f);
            var before = s.Frame;
            s.Frame = OutpostShell.Between(at, at + way, Vector3.UnitY) * before;
            s.Box(V(-0.16f, -0.17f, -0.24f), V(0.09f, 0.17f, 0.24f), OutpostStuff.Composite, 0.03f);
            for (var z = -0.21f; z < 0.22f && s.IsFine; z += 0.05f)
            {
                s.Box(V(-0.24f, -0.14f, z), V(-0.15f, 0.14f, z + 0.012f), OutpostStuff.Zinc, 0, 1);
            }

            s.Beam(V(0.0f, 0.18f, 0), V(0.42f, 0.18f, 0), 0.52f, 0.025f, OutpostStuff.Hull, 0.006f);
            foreach (var z in new[] { -0.25f, 0.25f })
            {
                s.Flat([V(0, -0.1f, z), V(0.3f, 0.02f, z), V(0.42f, 0.18f, z), V(0, 0.18f, z)], OutpostStuff.Hull);
                s.Flat([V(0, 0.18f, z), V(0.42f, 0.18f, z), V(0.3f, 0.02f, z), V(0, -0.1f, z)], OutpostStuff.Hull);
            }

            s.Lamp = number;
            s.Flat([V(0.102f, -0.14f, 0.2f), V(0.102f, -0.14f, -0.2f), V(0.102f, 0.14f, -0.2f), V(0.102f, 0.14f, 0.2f)], OutpostStuff.Lamp);
            s.Lamp = 0;
            s.Beam(V(-0.05f, -0.17f, 0), V(-0.05f, -0.34f, 0), 0.05f, 0.05f, OutpostStuff.Steel, 0.006f, Vector3.UnitX);
            s.Frame = before;
            Light(number, OutpostLampSort.Flood, Vector3.Transform(at + (0.14f * way), before), way, number == 7 ? 52 : 70, number == 7 ? 1 : 0.8f, number == 7);
        }
    }

    /// <summary>
    /// What listens: a lantern of six sides, wide in its middle, so that what is sent at it goes off to the sky or into the ground and never back. In its lower sides, that lean toward the land, sit the flat panels; one of them
    /// has been taken out. Over it a ring of short blades, and under it a ball with an eye that turns.
    /// </summary>
    private static void Listeners(OutpostShell s)
    {
        (float Up, float Radius)[] rings = [(14.85f, 0.3f), (15.1f, 0.46f), (17.05f, 1.02f), (18.1f, 0.4f), (18.25f, 0.24f)];
        for (var ring = 0; ring + 1 < rings.Length; ring++)
        {
            for (var i = 0; i < 6; i++)
            {
                var (a, b, c, d) = (On(ring, i), On(ring, i + 1), On(ring + 1, i + 1), On(ring + 1, i));
                var (wide, up) = (Vector3.Distance(a, b) / 2, Vector3.Distance(a, d));
                s.Facet([a, b, c, d], [new(-wide, 0), new(wide, 0), new(wide, up), new(-wide, up)], V(0, a.Y, 0), b - a, OutpostStuff.Composite, 0.15f + (0.1f * ring));
            }
        }

        for (var i = 0; i < 6; i++)
        {
            var (low, high) = ((On(1, i) + On(1, i + 1)) / 2, (On(2, i) + On(2, i + 1)) / 2);
            var up = Vector3.Normalize(high - low);
            var along = Vector3.Normalize(On(1, i) - On(1, i + 1));
            var out_ = Vector3.Cross(along, up);
            var frame = new Matrix4x4(along.X, along.Y, along.Z, 0, up.X, up.Y, up.Z, 0, out_.X, out_.Y, out_.Z, 0, low.X, low.Y, low.Z, 1);
            var isGone = i == 4;
            OutpostKit.In(s, frame * s.Frame, () => Panel(s, isGone));
        }

        Vector3 On(int ring, int i)
        {
            var (sin, cos) = MathF.SinCos((MathF.Tau * i / 6) + 0.3f);
            return V(rings[ring].Radius * cos, rings[ring].Up, rings[ring].Radius * sin);
        }

        for (var i = 0; i < 5; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 5);
            s.Beam(V(0.16f * cos, 18.45f, 0.16f * sin), V(0.34f * cos, 18.45f, 0.34f * sin), 0.03f, 0.03f, OutpostStuff.Steel, 0.004f);
            s.Box(V((0.34f * cos) - 0.02f, 18.3f, (0.34f * sin) - 0.02f), V((0.34f * cos) + 0.02f, 18.85f, (0.34f * sin) + 0.02f), OutpostStuff.Black, 0.006f, 1);
        }

        // The eye hangs under an arm toward the land.
        s.Beam(V(0, 14.75f, 0), V(0.75f, 14.75f, -0.55f), 0.08f, 0.08f, OutpostStuff.Hull, 0.01f);
        var eye = V(0.75f, 14.42f, -0.55f);
        s.Rod(eye + V(0, 0.2f, 0), eye + V(0, 0.34f, 0), 0.09f, OutpostStuff.Steel, 14);
        s.Lathed([eye + V(0, 0.22f, 0), eye + V(0, 0.16f, 0), eye, eye - V(0, 0.16f, 0), eye - V(0, 0.22f, 0)], [0.08f, 0.17f, 0.225f, 0.16f, 0.04f], OutpostStuff.Composite, 20);
        s.Rod(eye + V(0.12f, -0.05f, -0.1f), eye + V(0.19f, -0.08f, -0.15f), 0.09f, OutpostStuff.Glass, 14);
    }

    /// <summary>One of the flat panels, narrow below and wide above, with the rows that it hears by; or the hole that one has left, with its plugs.</summary>
    private static void Panel(OutpostShell s, bool isGone)
    {
        const float from = 0.24f;
        const float to = 1.86f;
        Vector3[] outline = [V(-0.22f, from, 0.03f), V(0.22f, from, 0.03f), V(0.42f, to, 0.03f), V(-0.42f, to, 0.03f)];
        s.Plate(outline, 0.05f, isGone ? OutpostStuff.Black : OutpostStuff.Hull, null, 0.9f);
        for (var i = 0; i < 40 && s.IsFine; i++)
        {
            var (row, place) = (i / 5, (i % 5) - 2);
            var y = from + 0.12f + (0.195f * row);
            var x = place * (0.075f + (0.0085f * row));
            if (!isGone)
            {
                s.Box(V(x - 0.026f, y - 0.045f, 0.028f), V(x + 0.026f, y + 0.045f, 0.042f), OutpostStuff.Lining, 0.004f, 0);
            }
            else if (i % 9 == 2)
            {
                s.Rod(V(x, y, 0.02f), V(x, y - 0.05f, 0.09f), 0.02f, OutpostStuff.Steel, 7);
            }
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
