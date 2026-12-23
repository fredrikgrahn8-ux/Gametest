using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    private const float NorthTop = 3.4f;
    private const float StandingRadius = 2.38f;
    private const float StandingTall = 1.42f;
    private const float LyingRadius = 2.5f;
    private static readonly (OutpostSide Side, float At)[] NorthSpouts = [(OutpostSide.South, 0.95f), (OutpostSide.South, 6.05f), (OutpostSide.East, 5.4f), (OutpostSide.East, 10.0f), (OutpostSide.West, 4.6f), (OutpostSide.West, 9.6f), (OutpostSide.North, 1.0f)];
    private static readonly int[] HoldSides = [1, 3, 11];
    private static readonly (float Angle, float Radius)[] StandingLines = [(195, 0.045f), (199, 0.03f), (135, 0.05f), (75, 0.04f)];
    private static readonly float[] LongPanes = [2.8f, 7.6f];
    private static readonly Vector3 StandingAt = new(2.52f, NorthTop + 0.12f, 2.78f);
    private static readonly Vector3 LyingAt = new(3.55f, NorthTop + 0.95f, 5.75f);

    /// <summary>
    /// The bunk house in the north: two cabins of a station that was taken out of its orbit, on walls that the machine laid for them. The one stands, as it could not lie: in it are the bunks, three over each other, and at the top the window
    /// whose light goes out. The other lies behind it, and there one eats. The wing that gave off the station's warmth has been drawn out over the water's tanks, and keeps the snow off them.
    /// </summary>
    private void BunkNorth() => Piece("bunk-north", s =>
    {
        var plot = OutpostPlan.Plot("bunk-north");
        var house = new OutpostHouse(s, plot, NorthTop, 0.62f, 0.85f);
        var door = OutpostPlan.Doors.First(o => o.Of == "bunk-north");
        var doorAt = (door.XCm - plot.On.WestCm) / 100f;
        house.Hole(OutpostSide.South, doorAt, 0, door.WideCm / 100f, door.HighCm / 100f);
        house.Hole(OutpostSide.South, 1.45f, 1.45f, 0.7f, 0.62f);
        foreach (var at in LongPanes)
        {
            house.Hole(OutpostSide.East, at, 1.45f, 0.7f, 0.62f);
            house.Hole(OutpostSide.West, at + 0.6f, 1.6f, 0.55f, 0.55f);
        }

        house.Printed(0.2f);
        Deck(s, house, NorthTop, 0.85f, NorthSpouts);
        NorthStanding(s);
        NorthLying(s);
        NorthWing(s, house);
        OutpostKit.In(s, house.On(OutpostSide.South, 1.45f), () => OutpostKit.Pane(s, 1.45f, 0.7f, 0.62f, -0.42f, 10));
        foreach (var at in LongPanes)
        {
            OutpostKit.In(s, house.On(OutpostSide.East, at), () => OutpostKit.Pane(s, 1.45f, 0.7f, 0.62f, -0.42f, (byte)(at < 5 ? 10 : 0)));
            OutpostKit.In(s, house.On(OutpostSide.West, at + 0.6f), () => OutpostKit.Pane(s, 1.6f, 0.55f, 0.55f, -0.42f, 0));
        }

        OutpostKit.In(s, house.On(OutpostSide.South, doorAt), () => NorthEntry(s, house, door.WideCm / 100f, door.HighCm / 100f));
        OutpostKit.In(s, house.On(OutpostSide.South, 0), () => NorthFront(s));
        OutpostKit.In(s, house.On(OutpostSide.East, 0), () => NorthEast(s));
        OutpostKit.In(s, house.On(OutpostSide.West, 0), () => NorthWest(s));
        OutpostKit.In(s, house.On(OutpostSide.North, house.Wide / 2), () => NorthBack(s));
    });

    /// <summary>The cabin that stands: its plates as they were, and those that have been changed since; the hatch that sacks are hoisted in by, the ladder, and high up the late window.</summary>
    private static void NorthStanding(OutpostShell s)
    {
        OutpostKit.In(s, Matrix4x4.CreateTranslation(StandingAt) * s.Frame, () =>
        {
            // What it stands in: a ring that was laid round its foot.
            s.Lathed([V(0, -0.1f, 0), V(0, 0.1f, 0), V(0, 0.16f, 0)], [StandingRadius + 0.26f, StandingRadius + 0.26f, StandingRadius + 0.14f], OutpostStuff.Printed, 40, true);
            OutpostKit.Cabin(s, StandingRadius, 3, StandingTall, 0.95f, (row, side) => (row, side) switch
            {
                (0, 6) or (0, 7) or (0, 5) or (0, 9) => new(0.4f, OutpostStuff.Tile),
                (1, 7) => new(-1),
                (1, 5) => new(0.95f),
                (2, 8) => new(0.75f),
                (1, 3) or (2, 4) => new(0.62f),
                (0, 8) => new(0.9f),
                _ => new(0.12f + (0.2f * (float)HighlandStone.Chance((row * 12) + side, 733))),
            });
            Side(6, () =>
            {
                s.Worn = 1;
                OutpostKit.Pane(s, 3.2f, 0.72f, 0.66f, StandingRadius + 0.1f, 11, StandingRadius + 0.42f);
                s.Worn = 0;
                // The snout's own drip, and a bar to hold on to for whoever cleans the pane.
                s.Beam(V(0, 4.02f, StandingRadius + 0.05f), V(0, 3.98f, StandingRadius + 0.58f), 1.1f, 0.03f, OutpostStuff.Hull, 0.006f);
                OutpostKit.Hold(s, V(-0.42f, 2.98f, StandingRadius + 0.05f), V(0.42f, 2.98f, StandingRadius + 0.05f));
            });
            Side(5, () => s.Stencil("17", -0.52f, 3.12f, 0.74f, 0.1f, StandingRadius + 0.04f));
            Side(7, () =>
            {
                OutpostKit.RoundLid(s, V(0, 3.55f, StandingRadius + 0.05f), 0.46f, 0.3f);
                OutpostKit.Stripes(s, -0.55f, 0.6f, 2.9f, 2.99f, StandingRadius + 0.03f);
                Davit(s, V(-0.15f, 4.3f, StandingRadius - 0.1f), 1.5f, 1.35f);
            });
            Side(9, () =>
            {
                OutpostKit.Hold(s, V(0.42f, 3.4f, StandingRadius + 0.03f), V(0.42f, 3.95f, StandingRadius + 0.03f));
                OutpostKit.Bracket(s, V(-0.5f, 4.18f, StandingRadius + 0.02f), 0.45f);
            });
            Side(4, () => OutpostKit.Case(s, V(-0.28f, 0.35f, StandingRadius + 0.02f), V(0.3f, 1.05f, StandingRadius + 0.26f), 0.3f));
            Side(10, () => OutpostKit.Case(s, V(-0.3f, 1.8f, StandingRadius + 0.02f), V(0.25f, 2.4f, StandingRadius + 0.22f), 0.9f));
            foreach (var side in HoldSides)
            {
                Side(side, () => OutpostKit.Hold(s, V(-0.2f, 3.1f, StandingRadius + 0.03f), V(-0.2f, 3.8f, StandingRadius + 0.03f)));
            }

            // What it feeds and is fed by comes down between two plates, as it did up there.
            foreach (var (angle, radius) in StandingLines)
            {
                OutpostKit.In(s, Matrix4x4.CreateRotationY(angle * MathF.PI / 180) * s.Frame, () =>
                    OutpostKit.Pipe(s, [V(0, 5.1f, 1.35f), V(0, 4.4f, 2.42f), V(0, 4.2f, 2.56f), V(0, -0.02f, 2.56f)], radius, OutpostStuff.Black));
            }

            var top = (3 * StandingTall) + 1.2f;
            OutpostKit.Whip(s, V(0.7f, top - 0.2f, 0.72f), 2.4f);
            OutpostKit.Whip(s, V(0.92f, top - 0.2f, 0.42f), 1.5f);

            void Side(int side, Action build) => OutpostKit.In(s, Matrix4x4.CreateRotationY(MathF.Tau * side / 12) * s.Frame, build);
        });
    }

    /// <summary>The small hoist over a hatch: an arm that folds in against the wall, with a stay, a winch at its foot, and the hook.</summary>
    private static void Davit(OutpostShell s, Vector3 at, float far, float falls)
    {
        var (elbow, end) = (at + V(0, 0.75f, 0.25f), at + V(0, 0.95f, far));
        s.Tube([at - V(0, 0.9f, -0.16f), at + V(0, 0.4f, 0.14f), elbow, end], 0.055f, OutpostStuff.Painted, 12);
        s.Rod(at + V(0, 0.1f, 0.14f), Vector3.Lerp(elbow, end, 0.6f), 0.022f, OutpostStuff.Steel, 7);
        s.Rod(at + V(-0.14f, -0.35f, 0.2f), at + V(0.14f, -0.35f, 0.2f), 0.11f, OutpostStuff.Painted, 14);
        s.Rod(at + V(0.14f, -0.35f, 0.2f), at + V(0.22f, -0.35f, 0.2f), 0.05f, OutpostStuff.Steel, 8);
        s.Rod(end + V(-0.05f, -0.02f, -0.06f), end + V(0.05f, -0.02f, -0.06f), 0.085f, OutpostStuff.Steel, 14);
        s.Rod(end - V(0, 0.02f, 0), end - V(0, falls, 0), 0.007f, OutpostStuff.Steel, 5, true);
        s.Lathed([end - V(0, falls - 0.12f, 0), end - V(0, falls, 0)], [0.05f, 0.03f], OutpostStuff.Painted, 10);
        s.Tube([.. Enumerable.Range(0, 7).Select(i => 0.7f * i).Select(a => end + V(0.055f * MathF.Sin(a), -falls - 0.055f + (0.055f * MathF.Cos(a)), 0))], 0.014f, OutpostStuff.Grip, 6);
    }

    /// <summary>The cabin that lies: the mess. Its port looks north over the slope, with its lid shut; on its back are what it breathes by and the duct to the other.</summary>
    private void NorthLying(OutpostShell s)
    {
        OutpostKit.In(s, Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(LyingAt) * s.Frame, () => OutpostKit.Cabin(s, LyingRadius, 3, 1.36f, 0.85f, (row, side) => (row, side) switch
        {
            (_, 0 or 1 or 11) => null,
            (1, 4) => new(-1),
            (0, 3) or (2, 8) => new(0.75f),
            (2, 4) or (0, 9) => new(0.9f),
            (2, 2 or 3) or (1, 10) => new(0.3f, OutpostStuff.Tile),
            _ => new(0.5f + (0.16f * (float)HighlandStone.Chance((row * 12) + side, 739))),
        }));
        // The saddles that it lies in.
        foreach (var z in new[] { 6.4f, 9.1f })
        {
            foreach (var side in new[] { -1, 1 })
            {
                s.Beam(V(LyingAt.X + (side * 3.15f), NorthTop + 0.1f, z), V(LyingAt.X + (side * 2.3f), NorthTop + 1.85f, z), 0.16f, 0.22f, OutpostStuff.Hull, 0.02f, V(side, 0.4f, 0));
            }
        }

        // The short way between the two, and the thick duct over it.
        s.Coat = 0.62f;
        s.Rod(V(3.2f, NorthTop + 1.5f, 4.9f), V(3.2f, NorthTop + 1.5f, 5.8f), 1.0f, OutpostStuff.Hull, 28, true);
        s.Coat = -1;
        var top = LyingAt.Y + LyingRadius;
        OutpostKit.Duct(s, [V(4.2f, top - 0.2f, 7.3f), V(4.2f, top + 0.35f, 7.2f), V(4.12f, top + 0.62f, 6.8f), V(3.85f, top + 0.66f, 5.8f), V(3.6f, top + 0.66f, 4.7f)], 0.25f, 0.3f);
        var at = Vector3.Zero;
        // On the ledge to the east: it gives off what the kitchen makes, behind its baffle.
        OutpostKit.In(s, new Matrix4x4(0, 0, -1, 0, 0, 1, 0, 0, 1, 0, 0, 0, 6.22f, NorthTop + 0.12f, 9.7f, 1) * s.Frame, () => at = OutpostKit.Exchanger(s, 2.7f, 1.05f, 0.72f));
        smokes.Add(new OutpostSmoke(at, 0.24f, 0.3f));
        OutpostKit.Duct(s, [V(5.3f, top - 0.75f, 8.4f), V(5.9f, top - 0.6f, 8.4f), V(6.4f, top - 1.0f, 8.4f), V(6.5f, NorthTop + 1.1f, 8.4f)], 0.16f, 0.12f);
        // A line to walk along up here, and two that listen.
        foreach (var z in new[] { 6.1f, 7.5f, 8.9f, 9.7f })
        {
            s.Rod(V(LyingAt.X - 0.9f, top - 0.25f, z), V(LyingAt.X - 0.9f, top + 0.75f, z), 0.018f, OutpostStuff.Steel, 6, true);
        }

        s.Rod(V(LyingAt.X - 0.9f, top + 0.73f, 6.1f), V(LyingAt.X - 0.9f, top + 0.73f, 9.7f), 0.014f, OutpostStuff.Grip, 6, true);
        OutpostKit.RoundLidUp(s, V(LyingAt.X, top + 0.02f, 8.9f), 0.42f, 0.9f);
    }

    /// <summary>The wing over the ledge in the south-east, and under it the water: two tanks with their pipes, that would freeze without it.</summary>
    private static void NorthWing(OutpostShell s, OutpostHouse house)
    {
        OutpostKit.In(s, house.On(OutpostSide.East, 2.35f), () =>
        {
            OutpostKit.In(s, Matrix4x4.CreateTranslation(0, 0, -2.3f) * s.Frame, () =>
            {
                OutpostKit.Wing(s, -2.6f, 6, 0.87f, 6.75f, NorthTop + 0.12f, 2.85f, 0.3f, i => i switch { 1 => 0.3f, 4 => 0.62f, _ => 0.85f + (0.02f * i) });
                // The spar it was drawn out along, and the struts that keep it out.
                s.Rod(V(-2.5f, 4.52f, 1.75f), V(2.55f, 4.52f, 1.75f), 0.07f, OutpostStuff.Steel, 12);
                foreach (var x in new[] { -2.4f, 2.45f })
                {
                    s.Rod(V(x, NorthTop + 0.1f, 1.05f), V(x, 4.52f, 1.75f), 0.05f, OutpostStuff.Hull, 10);
                    s.Rod(V(x, NorthTop + 0.1f, 2.05f), V(x, 4.52f, 1.75f), 0.05f, OutpostStuff.Hull, 10);
                }
            });
            OutpostKit.Tank(s, V(-2.35f, NorthTop + 0.78f, -1.28f), 4.6f, 0.5f, OutpostStuff.Composite, 0.7f);
            OutpostKit.Tank(s, V(-1.9f, NorthTop + 0.5f, -0.4f), 3.4f, 0.24f, OutpostStuff.Hull, 0.75f);
            for (var x = 1.6f; x < 2.2f; x += 0.5f)
            {
                s.Tube([V(x + 0.3f, NorthTop + 0.78f, -1.28f), V(x + 0.5f, NorthTop + 0.78f, -1.2f), V(x + 0.5f, NorthTop + 0.3f, -0.4f), V(x + 0.5f, NorthTop + 0.2f, 0.12f), V(x + 0.5f, NorthTop - 0.4f, 0.12f)], 0.035f, OutpostStuff.Zinc, 9, true);
            }
        });
    }

    /// <summary>The way in: the hatch, the lid over it with its lamp, what one holds on to, and what stands by it.</summary>
    private void NorthEntry(OutpostShell s, OutpostHouse house, float wide, float high)
    {
        OutpostKit.Hatch(s, wide, high, 0.5f, 0);
        Lid(s);
        foreach (var x in new[] { -0.82f, 0.82f })
        {
            OutpostKit.Hold(s, V(x, 0.75f, 0), V(x, 1.5f, 0), 0.09f);
        }

        // What one knocks the snow off on, and the plate that says who sleeps here.
        s.Box(V(-0.6f, -0.1f, 0.12f), V(0.6f, 0.02f, 0.75f), OutpostStuff.Steel, 0.01f, 0);
        for (var z = 0.17f; z < 0.74f && s.IsFine; z += 0.055f)
        {
            s.Box(V(-0.56f, 0.015f, z), V(0.56f, 0.045f, z + 0.012f), OutpostStuff.Bright, 0, 0);
        }

        OutpostKit.Eye(s, V(0.95f, 2.28f, 0), 25, 22);
        var at = Vector3.Transform(V(-1.12f, 0, 0.26f), s.Frame);
        var ground = s.GroundAt(at.X, at.Z) + SlabOver - house.Floor;
        OutpostKit.Cassette(s, V(-1.16f, ground, 0.26f), 0.08f, true);
        OutpostKit.Cassette(s, V(-1.45f, ground, 0.27f), 0.6f, true);
    }

    /// <summary>The wall toward the yard: x goes from its west end toward lower values. Where two pours met it cracked, and somebody has set a plate over that.</summary>
    private static void NorthFront(OutpostShell s)
    {
        // The case that the power comes to, with its cables down from the cabin; and below it, where one fills a cell from the wall.
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-5.55f, 0, 0) * s.Frame, () =>
        {
            OutpostKit.Case(s, V(-0.3f, 1.3f, -0.02f), V(0.3f, 2.1f, 0.2f), 0.3f, true);
            OutpostKit.Feed(s, [V(0.12f, 2.1f, 0.09f), V(0.12f, NorthTop + 0.3f, 0.09f)], 0.035f);
            OutpostKit.Feed(s, [V(-0.05f, 2.1f, 0.09f), V(-0.05f, NorthTop + 0.3f, 0.09f)], 0.035f);
            OutpostKit.Pipe(s, [V(-0.2f, 1.26f, 0.05f), V(-0.2f, 0.9f, 0.05f), V(0.32f, 0.86f, 0.05f), V(0.32f, 0.62f, 0.05f)], 0.02f, OutpostStuff.Black, 0.4f);
            OutpostKit.Coupling(s, V(0.32f, 0.6f, 0), 0.045f);
        });
        OutpostKit.Breather(s, V(-4.55f, 2.62f, 0), 0.62f, 0.4f);
        OutpostKit.Patch(s, V(-2.68f, 2.45f, 0), V(-2.02f, 2.95f, 0), 0.75f, 0.06f);
        OutpostKit.Patch(s, V(-0.98f, 0.5f, 0), V(-0.6f, 1.15f, 0), 0.62f, -0.03f);
        // A pipe along under the slab, with a wheel to shut it by.
        OutpostKit.Pipe(s, [V(-0.9f, 2.42f, 0.09f), V(-1.95f, 2.42f, 0.09f), V(-1.95f, NorthTop + 0.1f, 0.09f)], 0.04f);
        OutpostKit.Valve(s, V(-1.35f, 2.42f, 0.09f), 0.04f);
        OutpostKit.HoseCoil(s, V(-1.02f, 2.1f, 0), 0.2f, 4);
        OutpostKit.TieDown(s, V(-6.05f, 0.7f, 0));
        OutpostKit.TieDown(s, V(-4.7f, 0.7f, 0));
        s.Stencil("3", -4.72f, 1.62f, 0.42f, 0.95f, 0.006f);
        OutpostKit.In(s, Matrix4x4.CreateTranslation(-2.8f, 1.5f, 0) * s.Frame, () => WayToBank(s));
    }

    /// <summary>The plate that says which way round the bunk the bank is: a cell, and where it is to go. x goes from its left end, y from its lower edge.</summary>
    private static void WayToBank(OutpostShell s)
    {
        if (s.Level > 1)
        {
            return;
        }

        const float chance = 0.3f;
        s.Worn = 1;
        s.Rounded(V(0, 0, -0.02f), V(0.84f, 0.46f, 0.022f), 0.06f, OutpostStuff.Hull, 0.005f, chance);
        s.Worn = 0;
        // The case with its two poles, and the strip on it.
        foreach (var (west, low, east, top) in new[] { (0.09f, 0.08f, 0.27f, 0.105f), (0.09f, 0.325f, 0.27f, 0.35f), (0.09f, 0.115f, 0.115f, 0.315f), (0.245f, 0.115f, 0.27f, 0.315f), (0.155f, 0.14f, 0.205f, 0.28f), (0.115f, 0.36f, 0.145f, 0.385f), (0.215f, 0.36f, 0.245f, 0.385f) })
        {
            Painted([new(west, low), new(east, low), new(east, top), new(west, top)]);
        }

        Painted([new(0.36f, 0.19f), new(0.6f, 0.19f), new(0.6f, 0.25f), new(0.36f, 0.25f)]);
        Painted([new(0.6f, 0.09f), new(0.75f, 0.22f), new(0.6f, 0.35f)]);

        void Painted(Vector2[] corners) => s.Flat([.. corners.Select(c => V(c.X, c.Y, 0.0235f))], OutpostStuff.Mark, corners[0], 0, chance);
    }

    /// <summary>The wall toward the gate: here is most of what keeps the house alive. x goes from its south end toward lower values.</summary>
    private static void NorthEast(OutpostShell s)
    {
        OutpostKit.Pipe(s, [V(-0.9f, NorthTop - 0.45f, 0.12f), V(-10.1f, NorthTop - 0.45f, 0.12f)], 0.06f, OutpostStuff.Zinc, 1.15f);
        OutpostKit.Pipe(s, [V(-1.4f, NorthTop - 0.62f, 0.08f), V(-6.3f, NorthTop - 0.62f, 0.08f), V(-6.3f, 0.5f, 0.08f)], 0.03f, OutpostStuff.Painted, 0.9f);
        OutpostKit.Valve(s, V(-5.4f, NorthTop - 0.45f, 0.12f), 0.06f);
        OutpostKit.Valve(s, V(-6.3f, 1.25f, 0.08f), 0.034f, true);
        OutpostKit.Coupling(s, V(-6.3f, 0.46f, 0), 0.05f);
        OutpostKit.Bottles(s, V(-5.95f, -0.12f, 0), 4, 1.5f);
        OutpostKit.Case(s, V(-9.35f, 1.1f, -0.02f), V(-8.75f, 2.0f, 0.24f), 0.9f, true);
        OutpostKit.Pipe(s, [V(-9.05f, 2.0f, 0.1f), V(-9.05f, NorthTop + 0.2f, 0.1f)], 0.04f, OutpostStuff.Black);
        OutpostKit.Breather(s, V(-3.9f, 0.4f, 0), 0.5f, 0.5f);
        OutpostKit.Breather(s, V(-1.55f, 0.4f, 0), 0.5f, 0.5f);
        OutpostKit.Patch(s, V(-2.35f, 2.15f, 0), V(-1.5f, 2.62f, 0), 0.12f, -0.02f);
        OutpostKit.TieDown(s, V(-0.95f, 0.65f, 0));
        OutpostKit.TieDown(s, V(-10.0f, 0.65f, 0));
    }

    /// <summary>The wall toward the lander, with the ladder up to the slab and on up the cabin that stands. x goes with z.</summary>
    private static void NorthWest(OutpostShell s)
    {
        OutpostKit.In(s, Matrix4x4.CreateTranslation(StandingAt.Z, 0, 0) * s.Frame, () => OutpostKit.Ladder(s, 0.35f, 8.55f, 2.7f));
        OutpostKit.Pipe(s, [V(5.6f, NorthTop + 0.1f, 0.1f), V(5.6f, 2.4f, 0.1f), V(9.9f, 2.4f, 0.1f)], 0.055f);
        OutpostKit.Pipe(s, [V(5.8f, NorthTop + 0.1f, 0.07f), V(5.8f, 2.58f, 0.07f), V(9.7f, 2.58f, 0.07f)], 0.028f, OutpostStuff.Black);
        OutpostKit.Case(s, V(6.4f, 1.0f, -0.02f), V(7.1f, 1.8f, 0.22f), 0.3f);
        OutpostKit.Breather(s, V(9.6f, 1.2f, 0), 0.6f, 0.6f);
        OutpostKit.Patch(s, V(1.05f, 1.1f, 0), V(1.75f, 2.1f, 0), 0.9f, 0.02f);
        OutpostKit.TieDown(s, V(4.6f, 0.7f, 0));
        s.Stencil("3-0", 4.1f, 2.62f, 0.4f, 0.95f, 0.006f);
    }

    /// <summary>The wall toward the slope, that few see: what the kitchen lets out, and a line for snow and wind to break on.</summary>
    private static void NorthBack(OutpostShell s)
    {
        OutpostKit.Breather(s, V(-1.6f, 2.2f, 0), 0.8f, 0.5f);
        OutpostKit.Pipe(s, [V(1.9f, NorthTop - 0.3f, 0.09f), V(1.9f, 0.1f, 0.09f)], 0.055f);
        OutpostKit.Patch(s, V(0.4f, 1.2f, 0), V(1.3f, 1.9f, 0), 0.75f, 0.03f);
    }

    /// <summary>What a piece from the fallout is of: most of it is hull, some of it tile, and some is sheet that was beaten out later.</summary>
    private static OutpostStuff Found(int number, int seed) => HighlandStone.Chance(number, seed) switch { < 0.2 => OutpostStuff.Tile, < 0.28 => OutpostStuff.Sheet, _ => OutpostStuff.Hull };

    /// <summary>The roof over the hatch, with its lamp.</summary>
    private void Lid(OutpostShell s)
    {
        var at = OutpostKit.Lid(s, 10, V(0, 2.6f, 0.45f), 0.9f);
        Light(10, OutpostLampSort.Hanging, at, -Vector3.UnitY + (0.25f * Vector3.TransformNormal(Vector3.UnitZ, s.Frame)), 7, 0.7f);
    }
}
