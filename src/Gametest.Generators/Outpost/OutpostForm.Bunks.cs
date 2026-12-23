using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // Where the houses' windows are, from the plot's south or west end.
    private static readonly float[] BackWindows = [4, 8];
    private static readonly float[] LongWindows = [2.5f, 5.5f, 8.5f];

    /// <summary>The house in the south: the Landing's own modules below, and the loft in timber that was put on it when there were more to sleep; so there is a stair outside to it.</summary>
    private void BunkSouth() => Piece("bunk-south", s =>
    {
        var plot = OutpostPlan.Plot("bunk-south");
        const float eaves = 3.0f;
        const float ridge = 8.3f;
        var house = new OutpostHouse(s, plot, eaves, 0.34f);
        var (w, d) = (house.Wide, house.Deep);
        var door = OutpostPlan.Doors.First(o => o.Of == "bunk-south");
        var doorAt = (door.XCm - plot.On.WestCm) / 100f;
        (float At, byte Lamp)[] windows = [(1.6f, 0), (3.9f, 12), (5.6f, 12), (10.3f, 0)];
        house.Hole(OutpostSide.North, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        foreach (var (at, _) in windows)
        {
            house.Hole(OutpostSide.North, at, 1.2f, 0.62f, 0.8f);
        }

        house.Hole(OutpostSide.East, 3.5f, 1.2f, 0.62f, 0.8f);
        house.Hole(OutpostSide.South, 4.0f, 1.35f, 0.62f, 0.62f);
        house.Hole(OutpostSide.South, 8.0f, 1.35f, 0.62f, 0.62f);
        house.Walls(OutpostStuff.Moulded, null, 0.12f, 0.1f);
        house.Gable(OutpostSide.East, ridge, OutpostStuff.Timber, hole: (3.5f, 4.3f, 0.62f, 0.8f));
        house.Gable(OutpostSide.West, ridge, OutpostStuff.Timber, hole: (3.5f, eaves + 0.02f, 0.95f, 2.0f));
        TwoSlopes(s, house, eaves, ridge, 0.62f);
        foreach (var (at, lamp) in windows)
        {
            OutpostKit.In(s, house.On(OutpostSide.North, at), () => OutpostKit.Window(s, 1.2f, 0.62f, 0.8f, 0.24f, lamp, at < 2));
        }

        OutpostKit.In(s, house.On(OutpostSide.East, 3.5f), () => OutpostKit.Window(s, 1.2f, 0.62f, 0.8f, 0.24f, 12));
        OutpostKit.In(s, house.On(OutpostSide.East, 3.5f), () => OutpostKit.Window(s, 4.3f, 0.62f, 0.8f, 0.24f, 0));
        foreach (var at in BackWindows)
        {
            OutpostKit.In(s, house.On(OutpostSide.South, at), () => OutpostKit.Window(s, 1.35f, 0.62f, 0.62f, 0.24f, 0));
        }

        OutpostKit.In(s, house.On(OutpostSide.North, doorAt), () =>
        {
            OutpostKit.Door(s, door.WideCm / 100f, door.HighCm / 100f, 0.34f, 0);
            Hood(s, 9, 1.9f);
        });
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0, eaves, 0) * house.On(OutpostSide.West, 3.5f), () => OutpostKit.Door(s, 0.95f, 2.0f, 0.3f, 0));
        // The stair begins south of the house, and its landing is before the loft's door.
        OutpostKit.In(s, house.On(OutpostSide.West, -0.55f), () => OutpostKit.Stair(s, eaves, 3.3f, 1.05f, 1.45f));
        // The chimney: cast, with a flue of steel in it.
        s.Box(V(8.4f, 5.6f, 2.0f), V(9.2f, 8.75f, 2.75f), OutpostStuff.Cast, 0.03f, 0);
        s.Box(V(8.34f, 8.75f, 1.94f), V(9.26f, 8.84f, 2.81f), OutpostStuff.Moulded, 0.02f);
        smokes.Add(new OutpostSmoke(OutpostKit.Flue(s, V(8.8f, 8.8f, 2.37f), 0.55f, 0.13f), 0.13f, 1));
        OutpostKit.In(s, house.On(OutpostSide.North, 11.7f), () => OutpostKit.DownPipe(s, eaves - 0.5f, -0.35f));
        // The joints of the modules stand out: each was lifted here whole.
        for (var x = 3f; x < w && s.Level < 2; x += 3)
        {
            s.Box(V(x - 0.05f, 0.1f, d - 0.01f), V(x + 0.05f, eaves - 0.02f, d + 0.035f), OutpostStuff.Moulded, 0.012f, 1);
            s.Box(V(x - 0.05f, 0.1f, -0.035f), V(x + 0.05f, eaves - 0.02f, 0.01f), OutpostStuff.Moulded, 0.012f, 1);
        }

        LiftingEyes(s, w, d, eaves);
    });

    /// <summary>The house in the north, the newest: concrete cast low down, all the rest timber. Its gable faces the yard, and in it is the window whose light goes out.</summary>
    private void BunkNorth() => Piece("bunk-north", s =>
    {
        var plot = OutpostPlan.Plot("bunk-north");
        const float eaves = 2.9f;
        const float ridge = 8.0f;
        var house = new OutpostHouse(s, plot, eaves, 0.34f);
        var (w, d) = (house.Wide, house.Deep);
        var door = OutpostPlan.Doors.First(o => o.Of == "bunk-north");
        var doorAt = (door.XCm - plot.On.WestCm) / 100f;
        house.Hole(OutpostSide.South, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        house.Hole(OutpostSide.South, 1.25f, 1.2f, 0.62f, 0.8f);
        house.Hole(OutpostSide.South, 5.75f, 1.2f, 0.62f, 0.8f);
        foreach (var at in LongWindows)
        {
            house.Hole(OutpostSide.East, at, 1.25f, 0.62f, 0.7f);
            house.Hole(OutpostSide.West, at, 1.55f, 0.5f, 0.5f);
        }

        house.Walls(OutpostStuff.Cast, null, 0.25f, 0.06f);
        house.Gable(OutpostSide.South, ridge, OutpostStuff.Timber, hole: (3.5f, 4.35f, 0.75f, 0.95f));
        house.Gable(OutpostSide.North, ridge, OutpostStuff.Timber);
        const float over = 0.62f;
        var rise = (ridge - eaves) / (w / 2);
        var low = eaves + 0.2f - (over * rise);
        s.Roof(V(w + over, low, d + over), V(w + over, low, -over), V(w / 2, ridge + 0.2f, -over), V(w / 2, ridge + 0.2f, d + over), 0.13f, OutpostStuff.Timber);
        s.Roof(V(-over, low, -over), V(-over, low, d + over), V(w / 2, ridge + 0.2f, d + over), V(w / 2, ridge + 0.2f, -over), 0.13f, OutpostStuff.Timber);
        s.Beam(V(w / 2, ridge + 0.23f, -over - 0.02f), V(w / 2, ridge + 0.23f, d + over + 0.02f), 0.3f, 0.05f, OutpostStuff.Zinc, 0.01f);
        OutpostKit.In(s, house.On(OutpostSide.South, 1.25f), () => OutpostKit.Window(s, 1.2f, 0.62f, 0.8f, 0.24f, 10));
        OutpostKit.In(s, house.On(OutpostSide.South, 5.75f), () => OutpostKit.Window(s, 1.2f, 0.62f, 0.8f, 0.24f, 0, true));
        OutpostKit.In(s, house.On(OutpostSide.South, 3.5f), () => OutpostKit.Window(s, 4.35f, 0.75f, 0.95f, 0.24f, 11));
        foreach (var at in LongWindows)
        {
            OutpostKit.In(s, house.On(OutpostSide.East, at), () => OutpostKit.Window(s, 1.25f, 0.62f, 0.7f, 0.24f, (byte)(at < 5 ? 10 : 0)));
            OutpostKit.In(s, house.On(OutpostSide.West, at), () => OutpostKit.Window(s, 1.55f, 0.5f, 0.5f, 0.24f, 0));
        }

        OutpostKit.In(s, house.On(OutpostSide.South, doorAt), () =>
        {
            OutpostKit.Door(s, door.WideCm / 100f, door.HighCm / 100f, 0.34f, 0);
            Hood(s, 10, 2.7f);
            // Boots stand under the hood.
            foreach (var (x, turn, z) in new[] { (0.86f, 8f, 0.2f), (1.02f, -4f, 0.22f), (1.27f, 15f, 0.21f), (1.42f, 3f, 0.19f), (-0.86f, -20f, 0.24f), (-1.02f, -64f, 0.3f) })
            {
                Boot(s, V(x, 0, z), turn);
            }
        });
        smokes.Add(new OutpostSmoke(OutpostKit.Flue(s, V(4.9f, 5.7f, 6.8f), 3.1f, 0.12f), 0.12f, 0.55f));
    });

    /// <summary>A roof whose ridge runs from west to east over a house, as far out to all sides as it is said.</summary>
    private static void TwoSlopes(OutpostShell s, OutpostHouse house, float eaves, float ridge, float over)
    {
        var (w, d) = (house.Wide, house.Deep);
        var rise = (ridge - eaves) / (d / 2);
        var low = eaves + 0.2f - (over * rise);
        s.Roof(V(w + over, low, -over), V(-over, low, -over), V(-over, ridge + 0.2f, d / 2), V(w + over, ridge + 0.2f, d / 2), 0.13f, OutpostStuff.Timber);
        s.Roof(V(-over, low, d + over), V(w + over, low, d + over), V(w + over, ridge + 0.2f, d / 2), V(-over, ridge + 0.2f, d / 2), 0.13f, OutpostStuff.Timber);
        s.Beam(V(-over - 0.02f, ridge + 0.23f, d / 2), V(w + over + 0.02f, ridge + 0.23f, d / 2), 0.3f, 0.05f, OutpostStuff.Zinc, 0.01f);
        OutpostKit.Gutter(s, V(-over, low - 0.14f, d + over + 0.07f), V(w + over, low - 0.14f, d + over + 0.07f));
    }

    /// <summary>A small roof over a door, on two brackets, with a lamp under it.</summary>
    private void Hood(OutpostShell s, byte number, float wide)
    {
        var half = wide / 2;
        const float up = 2.42f;
        s.Roof(V(-half, up, 1.05f), V(half, up, 1.05f), V(half, up + 0.34f, 0.03f), V(-half, up + 0.34f, 0.03f), 0.05f, OutpostStuff.Timber);
        foreach (var x in new[] { -half + 0.12f, half - 0.12f })
        {
            s.Beam(V(x, up + 0.2f, 0.02f), V(x, up - 0.06f, 0.98f), 0.07f, 0.09f, OutpostStuff.Beam, 0.01f);
            s.Beam(V(x, up - 0.62f, 0.02f), V(x, up - 0.08f, 0.85f), 0.07f, 0.07f, OutpostStuff.Beam, 0.01f);
        }

        var at = Vector3.Zero;
        OutpostKit.In(s, Matrix4x4.CreateTranslation(0.0f, up - 0.02f, 0.05f) * s.Frame, () => at = OutpostKit.WallLamp(s, number, 0.32f));
        Light(number, OutpostLampSort.Hanging, at, -Vector3.UnitY + (0.25f * Vector3.TransformNormal(Vector3.UnitZ, s.Frame)), 7, 0.7f);
    }

    /// <summary>The eyes that the modules were lifted in, still there after a lifetime.</summary>
    private static void LiftingEyes(OutpostShell s, float w, float d, float high)
    {
        for (var x = 0.5f; x < w && s.IsFine; x += 1.0f)
        {
            if ((int)(x - 0.5f) % 3 == 1)
            {
                continue;
            }

            var at = V(x, high - 0.35f, d + 0.005f);
            s.Box(at - V(0.07f, 0.07f, 0), at + V(0.07f, 0.07f, 0.012f), OutpostStuff.Zinc, 0.004f);
            s.Tube([at + V(0.035f, 0, 0.01f), at + V(0.035f, -0.03f, 0.05f), at + V(-0.035f, -0.03f, 0.05f), at + V(-0.035f, 0, 0.01f)], 0.009f, OutpostStuff.Zinc, 6, true);
        }
    }

    /// <summary>A boot that stands with its heel to the wall, its toe turned so many degrees aside.</summary>
    private static void Boot(OutpostShell s, Vector3 at, float turnDegrees)
    {
        if (s.Level > 1)
        {
            return;
        }

        OutpostKit.In(s, Matrix4x4.CreateRotationY(turnDegrees * MathF.PI / 180) * Matrix4x4.CreateTranslation(at) * s.Frame, () =>
        {
            s.Lathed([V(0, 0.03f, -0.02f), V(0, 0.1f, -0.01f), V(0, 0.2f, -0.01f), V(0, 0.33f, 0)], [0.052f, 0.05f, 0.052f, 0.062f], OutpostStuff.Leather, 10);
            s.Lathed([V(0, 0.05f, -0.03f), V(0, 0.055f, 0.06f), V(0, 0.05f, 0.14f), V(0, 0.042f, 0.2f), V(0, 0.035f, 0.225f)], [0.048f, 0.05f, 0.048f, 0.04f, 0.015f], OutpostStuff.Leather, 10);
            s.Box(V(-0.05f, 0, -0.08f), V(0.05f, 0.028f, 0.22f), OutpostStuff.Black, 0.012f);
            s.Rod(V(0, 0.325f, 0), V(0, 0.334f, 0), 0.05f, OutpostStuff.Black, 10);
        });
    }
}
