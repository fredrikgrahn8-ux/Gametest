using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    private static readonly float[] DepotWindows = [3.5f, 9.5f, 15.5f];
    private const int LockerColumns = 10;
    private const float LockerWide = 0.92f;
    private const float LockerHigh = 2.06f;
    private const float LockerFoot = 0.1f;

    /// <summary>The one that stands open, for whoever is about to go.</summary>
    private const int OpenLocker = 5;

    /// <summary>The depot: the largest and the heaviest, with its back to the weather. Its roof comes far out over the lockers, on fins of concrete.</summary>
    private void Depot() => Piece("depot", s =>
    {
        var plot = OutpostPlan.Plot("depot");
        var roof = OutpostPlan.Roofs.First(r => r.Of == "depot");
        const float wall = 3.3f;
        const float ridgeAt = 7.0f;
        var ridge = roof.RidgeCm / 100f;
        var house = new OutpostHouse(s, plot, wall, 0.4f);
        var (w, d) = (house.Wide, house.Deep);
        var (west, east) = ((roof.Over.WestCm / 100f) - house.Corner.X, (roof.Over.EastCm / 100f) - house.Corner.X);
        var (south, north) = ((roof.Over.SouthCm / 100f) - house.Corner.Z, (roof.Over.NorthCm / 100f) - house.Corner.Z);
        var eaves = roof.EavesCm / 100f;
        var rise = (ridge - eaves) / (east - ridgeAt);
        var lockers = (OutpostPlan.Stands.First(p => p.Name == "locker").ZCm - plot.On.SouthCm) / 100f;
        var door = OutpostPlan.Doors.First(o => o.Of == "depot");
        var doorAt = (door.ZCm - plot.On.SouthCm) / 100f;
        house.Hole(OutpostSide.East, lockers, LockerFoot, LockerColumns * LockerWide, 2.95f);
        house.Hole(OutpostSide.East, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        foreach (var at in DepotWindows)
        {
            house.Hole(OutpostSide.West, at, 2.1f, 1.1f, 0.5f);
        }

        house.Walls(OutpostStuff.Cast, null, 0.3f, 0.08f);
        float Under(float x) => (x < ridgeAt ? eaves + ((x - west) * (ridge - eaves) / (ridgeAt - west)) : eaves + ((east - x) * rise)) - 0.16f;
        var ends = (Under(0) - wall, Under(w) - wall);
        house.Gable(OutpostSide.South, Under(ridgeAt), OutpostStuff.Cast, ridgeAt, (ridgeAt, 6.6f, 0.9f, 0.9f), ends);
        house.Gable(OutpostSide.North, Under(ridgeAt), OutpostStuff.Cast, ridgeAt, (ridgeAt, 6.6f, 0.9f, 0.9f), ends);
        // Over the lockers the wall goes on up to the roof, in boards.
        s.Flat([V(w, wall, d), V(w, wall, 0), V(w, Under(w), 0), V(w, Under(w), d)], OutpostStuff.Timber, default, 0, 0.4f, Vector3.UnitY);
        for (var z = 0.18f; z < d && s.IsFine; z += 0.36f)
        {
            s.Beam(V(w + 0.011f, wall, z), V(w + 0.011f, Under(w), z), 0.055f, 0.022f, OutpostStuff.Beam, 0.004f, Vector3.UnitX);
        }

        s.Beam(V(w + 0.04f, wall, 0), V(w + 0.04f, wall, d), 0.12f, 0.1f, OutpostStuff.Zinc, 0.01f);
        s.Roof(V(east, eaves, north), V(east, eaves, south), V(ridgeAt, ridge, south), V(ridgeAt, ridge, north), 0.13f, OutpostStuff.Timber);
        s.Roof(V(west, eaves, south), V(west, eaves, north), V(ridgeAt, ridge, north), V(ridgeAt, ridge, south), 0.13f, OutpostStuff.Timber);
        s.Beam(V(ridgeAt, ridge + 0.03f, south - 0.02f), V(ridgeAt, ridge + 0.03f, north + 0.02f), 0.32f, 0.05f, OutpostStuff.Zinc, 0.01f);
        OutpostKit.Gutter(s, V(east + 0.07f, eaves - 0.12f, south), V(east + 0.07f, eaves - 0.12f, north));
        // Each gable is one frame of concrete, over the roof and down to the ground before the lockers.
        foreach (var z in new[] { south + 0.36f, north - 0.36f })
        {
            OutpostKit.Coping(s, [V(west, eaves, z), V(ridgeAt, ridge, z), V(east, eaves, z)], 0.62f, 0.62f);
        }

        Tower(s);
        Fins(s, house, Under);
        foreach (var at in DepotWindows)
        {
            OutpostKit.In(s, house.On(OutpostSide.West, at), () => OutpostKit.Window(s, 2.1f, 1.1f, 0.5f, 0.3f, 0));
        }

        foreach (var side in new[] { OutpostSide.South, OutpostSide.North })
        {
            OutpostKit.In(s, house.On(side, ridgeAt), () => Hatch(s));
        }

        OutpostKit.In(s, house.On(OutpostSide.East, lockers), () => Lockers(s));
        OutpostKit.In(s, house.On(OutpostSide.East, doorAt), () => SlidingDoor(s, door.WideCm / 100f, door.HighCm / 100f));
        // What waits to be taken in, or out.
        StandOut(s, "crate", V(10.72f, 0f, 14.6f), 92);
        StandOut(s, "crate", V(10.7f, 0.3f, 14.62f), 84);
        StandOut(s, "heavy", V(10.68f, 0f, 18.62f), 90);
        StandOut(s, "heavy", V(10.66f, 0.18f, 18.6f), 93);
        StandOut(s, "crate", V(10.68f, 0.36f, 18.5f), 101);
        StandOut(s, "sack", V(10.72f, 0.0f, 3.9f), 4);
        StandOut(s, "sack", V(10.7f, 0.17f, 3.94f), -7);
        StandOut(s, "sack", V(10.74f, 0.0f, 3.1f), 9);
        foreach (var (number, z) in new (byte, float)[] { (4, lockers - 2.3f), (5, lockers + 2.3f) })
        {
            var hook = V(12.55f, 3.75f, z);
            s.Rod(V(hook.X, Under(hook.X) - 0.1f, z), hook, 0.008f, OutpostStuff.Black, 5, true);
            Light(number, OutpostLampSort.Hanging, OutpostKit.Dish(s, hook, number), -Vector3.UnitY, 11, 1.1f, number == 4);
        }
    });

    /// <summary>The tower that the depot breathes through: a slab of concrete up through the roof, with slats at its top.</summary>
    private static void Tower(OutpostShell s)
    {
        s.Box(V(2.3f, 3.5f, 3.0f), V(3.5f, 11.9f, 6.2f), OutpostStuff.Cast, 0.04f, 2);
        s.Box(V(2.2f, 11.9f, 2.9f), V(3.6f, 12.05f, 6.3f), OutpostStuff.Moulded, 0.03f, 2);
        for (var z = 3.3f; z < 5.8f && s.Level < 2; z += 0.9f)
        {
            s.Box(V(3.49f, 10.2f, z), V(3.515f, 11.5f, z + 0.72f), OutpostStuff.Black, 0);
            for (var y = 10.3f; y < 11.5f; y += 0.16f)
            {
                s.Beam(V(3.53f, y, z), V(3.53f, y, z + 0.72f), 0.12f, 0.012f, OutpostStuff.Zinc, 0.003f, Vector3.Normalize(V(0.8f, 1, 0)));
            }
        }
    }

    /// <summary>What carries the depot's roof over the lockers: fins of concrete, a beam on them, and the rafters.</summary>
    private static void Fins(OutpostShell s, OutpostHouse house, Func<float, float> under)
    {
        var x = (OutpostPlan.Solids.First(o => o.Of == "depot" && o.On.WideCm < 100).On.WestCm / 100f) - house.Corner.X;
        const float thick = 0.5f;
        foreach (var at in OutpostPlan.DepotPosts)
        {
            var z = (at / 100f) - house.Corner.Z;
            var foot = s.GroundAt(house.Corner.X + x + 0.2f, at / 100.0) - house.Floor - 0.4f;
            var top = under(x + 0.25f) - 0.24f;
            s.Box(V(x, foot, z - 0.22f), V(x + thick, top, z + 0.22f), OutpostStuff.Cast, 0.03f, 2);
        }

        var beam = under(x + 0.25f) - 0.12f;
        s.Beam(V(x + 0.25f, beam, 0.1f), V(x + 0.25f, beam, house.Deep - 0.1f), 0.2f, 0.24f, OutpostStuff.Beam, 0.015f);
        for (var z = 0.4f; z < house.Deep && s.Level < 2; z += 0.98f)
        {
            s.Beam(V(house.Wide + 4.0f, under(house.Wide + 4.0f) - 0.08f, z), V(house.Wide, under(house.Wide) - 0.08f, z), 0.08f, 0.17f, OutpostStuff.Beam, 0.008f);
        }
    }

    /// <summary>The loft's hatch under the gable's peak, with the beam that things are hoisted by.</summary>
    private static void Hatch(OutpostShell s)
    {
        s.Box(V(-0.45f, 6.6f, -0.12f), V(0.45f, 7.5f, -0.04f), OutpostStuff.Timber, 0.01f, 1);
        s.Box(V(-0.55f, 7.5f, -0.02f), V(0.55f, 7.56f, 0.12f), OutpostStuff.Zinc, 0.008f);
        s.Beam(V(0, 7.95f, -0.1f), V(0, 7.95f, 1.25f), 0.12f, 0.16f, OutpostStuff.Beam, 0.012f);
        s.Rod(V(-0.05f, 7.78f, 1.1f), V(0.05f, 7.78f, 1.1f), 0.1f, OutpostStuff.Steel, 14);
    }

    /// <summary>The wall of doors: ten lockers wide, a high one and a low one over it. One stands open.</summary>
    private void Lockers(OutpostShell s)
    {
        const float left = -LockerColumns * LockerWide / 2;
        // Behind them all.
        s.Box(V(left, LockerFoot, -0.42f), V(-left, LockerFoot + 2.95f, -0.36f), OutpostStuff.Painted, 0);
        for (var i = 0; i <= LockerColumns; i++)
        {
            var x = left + (i * LockerWide);
            s.Box(V(x - 0.03f, LockerFoot, -0.4f), V(x + 0.03f, LockerFoot + 2.95f, 0.012f), OutpostStuff.Zinc, 0.006f, 1);
        }

        foreach (var y in new[] { LockerFoot, LockerFoot + LockerHigh + 0.04f, LockerFoot + 2.9f })
        {
            s.Box(V(left, y - 0.02f, -0.4f), V(-left, y + 0.04f, 0.008f), OutpostStuff.Zinc, 0.006f, 0);
        }

        for (var i = 0; i < LockerColumns; i++)
        {
            var x = left + (i * LockerWide) + 0.035f;
            const float wide = LockerWide - 0.07f;
            if (i != OpenLocker)
            {
                OutpostKit.In(s, Matrix4x4.CreateTranslation(x, LockerFoot + 0.05f, -0.012f) * s.Frame, () => LockerDoor(s, wide, LockerHigh - 0.05f, i));
            }
            else
            {
                OutpostKit.In(s, Matrix4x4.CreateRotationY(-118 * MathF.PI / 180) * Matrix4x4.CreateTranslation(x, LockerFoot + 0.05f, 0.03f) * s.Frame, () => LockerDoor(s, wide, LockerHigh - 0.05f, i));
                InLocker(s, x, wide);
            }

            OutpostKit.In(s, Matrix4x4.CreateTranslation(x, LockerFoot + LockerHigh + 0.09f, -0.012f) * s.Frame, () => LockerDoor(s, wide, 2.85f - LockerHigh - 0.05f, i + 20));
        }
    }

    /// <summary>A locker's door: a steel plate with a folded edge, slits for the air, a mark that is counted and not read, and a handle.</summary>
    private static void LockerDoor(OutpostShell s, float wide, float high, int number)
    {
        s.Worn = (float)HighlandStone.Chance(number, 77);
        s.Box(V(0, 0, -0.03f), V(wide, high, 0), number % 7 == 3 ? OutpostStuff.Zinc : OutpostStuff.Painted, 0.008f, 1, (float)HighlandStone.Chance(number, 71));
        s.Worn = 0;
        if (s.Level > 0)
        {
            return;
        }

        var isTall = high > 1;
        for (var i = 0; i < (isTall ? 5 : 2); i++)
        {
            var y = isTall ? high - 0.2f - (0.045f * i) : high - 0.12f - (0.045f * i);
            s.Box(V(0.2f, y, -0.002f), V(wide - 0.2f, y + 0.014f, 0.007f), OutpostStuff.Black, 0.002f);
        }

        // Its number as strokes: a long one is five.
        var count = (number % 20) + 1;
        s.Box(V(0.12f, high - 0.52f, 0), V(0.4f, high - 0.41f, 0.005f), OutpostStuff.Zinc, 0.002f);
        for (var i = 0; i < (count / 5) + (count % 5) && isTall; i++)
        {
            var isFive = i < count / 5;
            s.Box(V(0.145f + (0.035f * i), high - (isFive ? 0.505f : 0.485f), 0.004f), V(0.155f + (0.035f * i), high - 0.43f, 0.007f), OutpostStuff.Black, 0);
        }

        var grip = isTall ? 0.95f : high / 2;
        s.Box(V(wide - 0.15f, grip - 0.09f, 0), V(wide - 0.05f, grip + 0.09f, 0.008f), OutpostStuff.Steel, 0.003f);
        s.Tube([V(wide - 0.1f, grip - 0.06f, 0.008f), V(wide - 0.1f, grip - 0.06f, 0.045f), V(wide - 0.1f, grip + 0.06f, 0.045f), V(wide - 0.1f, grip + 0.06f, 0.008f)], 0.009f, OutpostStuff.Grip, 6);
        foreach (var y in new[] { 0.12f * high, 0.88f * high })
        {
            s.Rod(V(0.004f, y - 0.05f, 0.006f), V(0.004f, y + 0.05f, 0.006f), 0.011f, OutpostStuff.Steel, 7);
        }
    }

    /// <summary>What hangs and lies in the open one: a shelf, a coat, a pair of boots, a coil of line.</summary>
    private void InLocker(OutpostShell s, float x, float wide)
    {
        s.Box(V(x, LockerFoot + 1.72f, -0.36f), V(x + wide, LockerFoot + 1.75f, -0.02f), OutpostStuff.Zinc, 0.004f);
        s.Box(V(x + 0.08f, LockerFoot + 1.75f, -0.32f), V(x + 0.44f, LockerFoot + 1.92f, -0.08f), OutpostStuff.Painted, 0.02f);
        s.Rod(V(x + 0.62f, LockerFoot + 1.75f, -0.2f), V(x + 0.62f, LockerFoot + 1.98f, -0.2f), 0.06f, OutpostStuff.Steel, 12);
        s.Rod(V(x, LockerFoot + 1.62f, -0.2f), V(x + wide, LockerFoot + 1.62f, -0.2f), 0.012f, OutpostStuff.Steel, 7, true);
        // A coat, hung by its neck.
        s.Lathed([V(x + 0.3f, LockerFoot + 1.6f, -0.2f), V(x + 0.3f, LockerFoot + 1.5f, -0.2f), V(x + 0.3f, LockerFoot + 1.38f, -0.2f), V(x + 0.3f, LockerFoot + 0.95f, -0.2f), V(x + 0.3f, LockerFoot + 0.55f, -0.2f)], [0.04f, 0.09f, 0.155f, 0.14f, 0.16f], OutpostStuff.Leather, 12);
        s.Tube([V(x + 0.17f, LockerFoot + 1.42f, -0.18f), V(x + 0.13f, LockerFoot + 1.15f, -0.15f), V(x + 0.15f, LockerFoot + 0.85f, -0.12f)], 0.05f, OutpostStuff.Leather, 8);
        Stand(s, "boots", V(x + 0.58f, LockerFoot + 0.01f, -0.2f), 178);
        for (var i = 0; i < 4; i++)
        {
            Coil(s, V(x + 0.66f, LockerFoot + 1.3f - (0.02f * i), -0.3f + (0.022f * i)), 0.15f);
        }
    }

    /// <summary>A coil of line, hung up: a ring that lies against the wall.</summary>
    private static void Coil(OutpostShell s, Vector3 at, float radius) =>
        s.Tube([.. Enumerable.Range(0, 17).Select(i => at + (radius * V(MathF.Sin(MathF.Tau * i / 16), MathF.Cos(MathF.Tau * i / 16) * 1.25f, 0)))], 0.011f, OutpostStuff.Black, 5, true);

    /// <summary>The great door, of ribbed steel, that slides along a rail.</summary>
    private static void SlidingDoor(OutpostShell s, float wide, float high)
    {
        var half = wide / 2;
        s.Box(V(-half - 0.08f, 0.03f, -0.1f), V(half + 0.08f, high + 0.02f, -0.02f), OutpostStuff.Painted, 0.008f, 1, 0.62f);
        for (var x = -half + 0.12f; x < half && s.Level < 2; x += 0.24f)
        {
            s.Box(V(x - 0.04f, 0.1f, -0.03f), V(x + 0.04f, high - 0.06f, 0.012f), OutpostStuff.Painted, 0.012f, 1, 0.62f);
        }

        s.Box(V(-half - 0.6f, high + 0.1f, 0), V(half + 0.6f, high + 0.2f, 0.09f), OutpostStuff.Steel, 0.01f, 0);
        foreach (var x in new[] { -half + 0.4f, half - 0.4f })
        {
            s.Rod(V(x, high + 0.08f, 0.0f), V(x, high + 0.08f, 0.05f), 0.07f, OutpostStuff.Steel, 14);
            s.Box(V(x - 0.03f, high - 0.25f, 0.0f), V(x + 0.03f, high + 0.08f, 0.03f), OutpostStuff.Steel, 0.005f, 1);
        }

        s.Tube([V(half - 0.25f, 0.9f, 0.01f), V(half - 0.25f, 0.9f, 0.08f), V(half - 0.25f, 1.35f, 0.08f), V(half - 0.25f, 1.35f, 0.01f)], 0.017f, OutpostStuff.Grip, 8);
        s.Box(V(-half - 0.2f, -0.05f, -0.2f), V(half + 0.2f, 0.035f, 0.12f), OutpostStuff.Bright, 0.01f, 0);
        // What keeps it from being run into.
        foreach (var x in new[] { -half - 0.32f, half + 0.32f })
        {
            s.Rod(V(x, -0.5f, 0.2f), V(x, 0.85f, 0.2f), 0.075f, OutpostStuff.Painted, 12);
        }
    }
}
