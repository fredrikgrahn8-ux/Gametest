using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    /// <summary>The gate: two heavy pylons that lean a little inward, a lintel of concrete across them with two lamps under it, and a bar that stands open.</summary>
    private void Gate() => Piece("gate", s =>
    {
        var on = OutpostPlan.Plot("gate").On;
        var pylons = OutpostPlan.Solids.Where(o => o.Of == "gate").ToArray();
        var (west, east) = (on.WestCm / 100f, on.EastCm / 100f);
        var middle = s.GroundAt((west + east) / 2, (on.SouthCm + on.NorthCm) / 200.0);
        const float high = 4.7f;
        foreach (var pylon in pylons)
        {
            var (south, north) = (pylon.On.SouthCm / 100f, pylon.On.NorthCm / 100f);
            Leaning(s, V(west, middle - 1.2f, south), V(east, middle + high, north), 0.13f, OutpostStuff.Cast);
            s.Box(V(west - 0.02f, middle + high - 0.02f, south + 0.02f), V(east + 0.02f, middle + high + 0.14f, north - 0.02f), OutpostStuff.Moulded, 0.03f);
            // Steel round its foot, where wheels have been against it.
            s.Box(V(west - 0.025f, middle - 0.3f, south - 0.025f), V(east + 0.025f, middle + 0.42f, north + 0.025f), OutpostStuff.Painted, 0.02f, 0);
        }

        var (from, to) = (pylons.Min(p => p.On.SouthCm) / 100f, pylons.Max(p => p.On.NorthCm) / 100f);
        var x = (west + east) / 2;
        // The lintel: one piece, let down on the pylons, with steel under it.
        s.Box(V(x - 0.5f, middle + high + 0.12f, from - 0.35f), V(x + 0.5f, middle + high + 1.06f, to + 0.35f), OutpostStuff.Cast, 0.04f, 2);
        s.Box(V(x - 0.52f, middle + high + 1.05f, from - 0.38f), V(x + 0.52f, middle + high + 1.11f, to + 0.38f), OutpostStuff.Zinc, 0.01f, 2);
        s.Box(V(x - 0.3f, middle + high + 0.02f, pylons.Min(p => p.On.NorthCm) / 100f), V(x + 0.3f, middle + high + 0.13f, pylons.Max(p => p.On.SouthCm) / 100f), OutpostStuff.Painted, 0.012f, 2);
        foreach (var (number, z) in new (byte, float)[] { (13, -25.1f), (14, -22.3f) })
        {
            s.Rod(V(x, middle + high + 0.05f, z), V(x, middle + high - 0.2f, z), 0.02f, OutpostStuff.Zinc, 6, true);
            Light(number, OutpostLampSort.Hanging, OutpostKit.Dish(s, V(x, middle + high - 0.23f, z), number), -Vector3.UnitY, 13, 1.3f, number == 13);
        }

        Bar(s, V(west - 0.22f, middle, pylons.First(p => p.On.DeepCm > 100).On.NorthCm / 100f));
    });

    /// <summary>The bar, up: a steel pole with a block of concrete as its counterweight, on a post beside the pylon.</summary>
    private static void Bar(OutpostShell s, Vector3 at)
    {
        var pivot = at + V(0, 1.12f, -0.35f);
        s.Box(at + V(-0.13f, -0.5f, -0.5f), at + V(0.13f, 1.0f, -0.2f), OutpostStuff.Painted, 0.02f, 1);
        s.Rod(pivot - V(0.2f, 0, 0), pivot + V(0.2f, 0, 0), 0.05f, OutpostStuff.Steel, 12);
        var way = Vector3.Normalize(V(0, 1, 0.26f));
        s.Lathed([pivot - (0.7f * way), pivot + (2.5f * way), pivot + (5.3f * way)], [0.06f, 0.055f, 0.035f], OutpostStuff.Zinc, 10);
        var before = s.Frame;
        s.Frame = OutpostShell.Between(pivot - (0.75f * way), pivot, Vector3.UnitX) * before;
        s.Box(V(-0.35f, -0.18f, -0.2f), V(0.25f, 0.18f, 0.2f), OutpostStuff.Moulded, 0.03f);
        s.Frame = before;
        // One takes hold here to let it down.
        s.Rod(pivot + (0.75f * way), pivot + (1.15f * way), 0.066f, OutpostStuff.Grip, 10);
    }

    /// <summary>A block whose upper end is so much smaller to each side than its foot.</summary>
    private static void Leaning(OutpostShell s, Vector3 from, Vector3 to, float less, OutpostStuff stuff)
    {
        const float edge = 0.04f;
        Vector3 At(int corner, bool isUp, float along, float across)
        {
            var (east, north) = (corner is 1 or 2, corner is 2 or 3);
            var off = isUp ? less : 0;
            return V((east ? to.X - off : from.X + off) + (along * (east ? -1 : 1)), isUp ? to.Y : from.Y, (north ? to.Z - off : from.Z + off) + (across * (north ? -1 : 1)));
        }

        var own = s.Chance(3);
        // South, east, north and west; each side ends a little before the corner, and a strip goes over to the next.
        for (var i = 0; i < 4; i++)
        {
            var k = (i + 1) % 4;
            var isAlong = i % 2 == 0;
            Vector3 Of(int corner, bool isUp, bool isAlongX) => At(corner, isUp, isAlongX ? edge : 0, isAlongX ? 0 : edge);
            s.Flat([Of(k, false, isAlong), Of(i, false, isAlong), Of(i, true, isAlong), Of(k, true, isAlong)], stuff, new Vector2(3 * i, 0), 0, own);
            s.Flat([Of(k, false, !isAlong), Of(k, false, isAlong), Of(k, true, isAlong), Of(k, true, !isAlong)], stuff, new Vector2((3 * i) + 1, 0), 0, own);
        }

        s.Flat([At(3, true, 0, 0), At(2, true, 0, 0), At(1, true, 0, 0), At(0, true, 0, 0)], stuff);
    }

    /// <summary>The low walls against the wind: moulded pieces two metres long, set down one after the other along the ground. A few have been hit, and mended with planks.</summary>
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
                var (a, b) = (from + (way * (length * i / count)), from + (way * (length * (i + 1) / count)));
                var (low, next) = (s.GroundAt(a.X, a.Y), s.GroundAt(b.X, b.Y));
                var top = (high / 100f) + (0.05f * (float)(Chance(1) - 0.5));
                var leans = 0.05f * (float)(Chance(2) - 0.5);
                var before = s.Frame;
                s.Frame = Matrix4x4.CreateRotationX(leans) * OutpostShell.Between(V(a.X, low, a.Y), V(b.X, next, b.Y), Vector3.UnitY) * before;
                Segment(s, Vector2.Distance(a, b) - 0.02f, top, Chance(3) > 0.88);
                s.Frame = before;
            }
        }
    });

    private static void Segment(OutpostShell s, float length, float high, bool isMended)
    {
        s.Box(V(0, -0.5f, -0.3f), V(length, 0.07f, 0.3f), OutpostStuff.Moulded, 0.03f, 0);
        if (!isMended)
        {
            s.Box(V(0, 0.05f, -0.08f), V(length, high, 0.08f), OutpostStuff.Moulded, 0.025f, 0);
            s.Tube([V(0.45f, high - 0.02f, 0), V(0.45f, high + 0.06f, 0), V(0.57f, high + 0.06f, 0), V(0.57f, high - 0.02f, 0)], 0.01f, OutpostStuff.Zinc, 6, true);
            s.Tube([V(length - 0.57f, high - 0.02f, 0), V(length - 0.57f, high + 0.06f, 0), V(length - 0.45f, high + 0.06f, 0), V(length - 0.45f, high - 0.02f, 0)], 0.01f, OutpostStuff.Zinc, 6, true);
            return;
        }

        foreach (var x in new[] { 0.12f, length - 0.12f })
        {
            s.Box(V(x - 0.05f, -0.3f, -0.05f), V(x + 0.05f, high + 0.05f, 0.05f), OutpostStuff.Painted, 0.008f, 1);
        }

        for (var (y, i) = (0.12f, 0); y < high - 0.1f; y += 0.21f, i++)
        {
            s.Box(V(0.0f, y, 0.05f), V(length - (0.05f * (i % 3)), y + 0.19f, 0.09f), OutpostStuff.Beam, 0.008f, 0);
        }
    }
}
