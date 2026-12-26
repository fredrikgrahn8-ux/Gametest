using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    // Where the lander's engines hang, outside each of its four corners: how far beyond its end, how high their mounts are and how far in from its side. The shader has soot round the same four places.
    private const float EngineOut = 1.12f;
    private const float EngineUp = 4.82f;
    private const float EngineIn = 1.7f;

    // An engine's bell, from its throat to its rim: how far down, and how wide.
    private static readonly Vector2[] Bell = [new(0, 0.19f), new(0.1f, 0.22f), new(0.28f, 0.42f), new(0.58f, 0.69f), new(0.96f, 0.92f), new(1.4f, 1.09f), new(1.86f, 1.2f)];
    private static readonly float[] BellHoops = [0.36f, 0.74f, 1.12f, 1.5f];
    private static readonly (float From, float To, float Low, float High, float Chance)[] ShoulderPatches = [(4.15f, 5.3f, 0.12f, 0.66f, 0.62f), (-0.9f, -0.15f, 0.35f, 1.3f, 0.5f)];

    // Each engine's place on the hull, which way is out there, whether it was sold, and to which side it leans. North of the middle and south of it they hang as far in.
    private static readonly (Vector3 At, float Out, bool IsSold, int Side)[] EnginePlaces =
    [
        (new(0, EngineUp, EngineIn), -1, true, 1), (new(16, EngineUp, EngineIn), 1, false, -1), (new(0, EngineUp, 8.4f - EngineIn), -1, false, -1), (new(16, EngineUp, 8.4f - EngineIn), 1, false, 1),
    ];

    /// <summary>The four engines, out on arms at the lander's corners so that their gas should go clear of it. The one in the south-west was sold: there the arm holds nothing.</summary>
    private static void Engines(OutpostShell s)
    {
        foreach (var (at, out_, isSold, side) in EnginePlaces)
        {
            // Its own frame: x out from the hull's end, z out from its side, or in.
            OutpostKit.In(s, new Matrix4x4(out_, 0, 0, 0, 0, 1, 0, 0, 0, 0, out_, 0, at.X, at.Y, at.Z, 1) * s.Frame, () => EngineArm(s, isSold, side));
        }
    }

    /// <summary>One arm with what hangs in it.</summary>
    private static void EngineArm(OutpostShell s, bool isSold, int side)
    {
        // Two plates with a box between them, on a foot that takes the push into the hull.
        s.Rounded(V(-0.5f, -0.62f, -0.02f), V(0.5f, 0.5f, 0.07f), 0.12f, OutpostStuff.Hull, 0.02f, 0.62f, false, new Matrix4x4(0, 0, -1, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 1));
        foreach (var z in new[] { -0.26f, 0.2f })
        {
            s.Prism([new(z, -0.5f), new(z, 0.34f), new(z + 0.06f, 0.34f), new(z + 0.06f, -0.5f)], -0.05f, 0.34f, OutpostStuff.Hull, 0.62f);
            s.Beam(V(0.3f, 0.02f, z + 0.03f), V(EngineOut + 0.3f, 0.12f, z + 0.03f), 0.06f, 0.42f, OutpostStuff.Hull, 0.012f, null, 0.62f);
        }

        s.Beam(V(0, -0.02f, 0), V(EngineOut + 0.24f, 0.1f, 0), 0.4f, 0.26f, OutpostStuff.Hull, 0.02f, null, LanderPaint);
        s.Rod(V(0.02f, -0.42f, 0), V(EngineOut - 0.12f, -0.1f, 0), 0.055f, OutpostStuff.Steel, 12);
        ArmLines(s);
        if (isSold)
        {
            Stumps(s);
            return;
        }

        var way = Vector3.Normalize(V(0.13f, -1, 0.1f * side));
        Engine(s, V(EngineOut, -0.12f, 0), way);
        Struts(s, V(EngineOut, -0.12f, 0), way);
        foreach (var (z, radius) in new[] { (-0.1f, 0.055f), (0.06f, 0.075f) })
        {
            s.Tube([V(EngineOut - 0.24f, 0.34f, z), V(EngineOut + 0.02f, 0.34f, z * 2), V(EngineOut + 0.12f, 0.2f, z * 3.4f), V(EngineOut + 0.13f, -0.2f, z * 3.2f)], radius, OutpostStuff.Zinc, 12, true);
        }
    }

    /// <summary>What feeds an engine, along its arm's upper side, in its clamps.</summary>
    private static void ArmLines(OutpostShell s)
    {
        foreach (var (z, radius) in new[] { (-0.1f, 0.055f), (0.06f, 0.075f) })
        {
            s.Tube([V(-0.05f, 0.3f, z), V(EngineOut - 0.4f, 0.34f, z), V(EngineOut - 0.24f, 0.34f, z)], radius, OutpostStuff.Zinc, 12, true);
            for (var x = 0.12f; x < 0.4f && s.IsFine; x += 0.22f)
            {
                s.Box(V(x, 0.18f, z - radius - 0.025f), V(x + 0.035f, 0.32f + radius, z + radius + 0.025f), OutpostStuff.Steel, 0.006f);
            }
        }
    }

    /// <summary>What is left where the engine was: the ring it hung in, four struts that were cut and never ground, and its lines, each with a cap that somebody turned on so that nothing should live in them.</summary>
    private static void Stumps(OutpostShell s)
    {
        s.Rod(V(EngineOut, 0.0f, 0), V(EngineOut, -0.2f, 0), 0.33f, OutpostStuff.Steel, 28);
        s.Rod(V(EngineOut, -0.18f, 0), V(EngineOut, -0.205f, 0), 0.22f, OutpostStuff.Black, 20);
        for (var i = 0; i < 10 && s.IsFine; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 10);
            s.Rod(V(EngineOut + (0.28f * cos), -0.19f, 0.28f * sin), V(EngineOut + (0.28f * cos), -0.235f, 0.28f * sin), 0.022f, i % 4 == 1 ? OutpostStuff.Black : OutpostStuff.Bright, 6);
        }

        for (var i = 0; i < 4; i++)
        {
            var (sin, cos) = MathF.SinCos((MathF.PI / 4) + (MathF.PI / 2 * i));
            var (from, far) = (V(EngineOut + (0.2f * cos), -0.1f, 0.2f * sin), 0.34f + (0.09f * (i % 3)));
            var to = from + V(0.42f * far * cos, -far, 0.42f * far * sin);
            s.Rod(from, to, 0.05f, OutpostStuff.Painted, 12);
            // The cut is bright still, and the torch has left soot over it.
            s.Rod(to - (0.09f * Vector3.Normalize(to - from)), to - (0.02f * Vector3.Normalize(to - from)), 0.053f, OutpostStuff.Black, 12);
            s.Rod(to - (0.03f * Vector3.Normalize(to - from)), to + (0.006f * Vector3.Normalize(to - from)), 0.05f, OutpostStuff.Bright, 12);
        }

        foreach (var (z, radius) in new[] { (-0.1f, 0.055f), (0.06f, 0.075f) })
        {
            var end = V(EngineOut + 0.36f, 0.3f, z * 1.6f);
            s.Tube([V(EngineOut - 0.24f, 0.34f, z), V(EngineOut + 0.2f, 0.34f, z * 1.6f), end], radius, OutpostStuff.Zinc, 12, true);
            s.Rod(end - V(0.03f, 0, 0), end + V(0.02f, 0, 0), radius + 0.035f, OutpostStuff.Steel, 14);
            s.Rod(end, end + V(0.1f, 0, 0), radius + 0.02f, OutpostStuff.Steel, 14);
        }

        // Its cables were left as long as they were, tied up in a bundle.
        s.Tube([V(EngineOut - 0.3f, 0.1f, 0.24f), V(EngineOut - 0.1f, -0.3f, 0.36f), V(EngineOut - 0.16f, -0.62f, 0.33f), V(EngineOut - 0.3f, -0.5f, 0.3f), V(EngineOut - 0.24f, -0.1f, 0.3f)], 0.03f, OutpostStuff.Black, 8);
        s.Rod(V(EngineOut - 0.2f, -0.36f, 0.32f), V(EngineOut - 0.2f, -0.31f, 0.32f), 0.09f, OutpostStuff.Cloth, 10);
    }

    /// <summary>What takes an engine's push up into its arm, and what keeps the bell from swinging now that nothing steers it: four struts down to its second hoop, and two props from the hull to its third.</summary>
    private static void Struts(OutpostShell s, Vector3 from, Vector3 way)
    {
        var throat = from + (way * 0.36f);
        var (hoop, wide) = (throat + (way * BellHoops[1]), BellAt(BellHoops[1]));
        for (var i = 0; i < 4; i++)
        {
            var (sin, cos) = MathF.SinCos((MathF.PI / 4) + (MathF.PI / 2 * i));
            var (up, down) = (from + V(0.3f * cos, 0.1f, 0.22f * sin), hoop + V(wide * cos, 0, wide * sin));
            s.Rod(up, down, 0.042f, OutpostStuff.Painted, 10);
            s.Rod(down - V(0, 0.05f, 0), down + V(0, 0.07f, 0), 0.07f, OutpostStuff.Steel, 10);
        }

        var (low, broad) = (throat + (way * BellHoops[2]), BellAt(BellHoops[2]));
        foreach (var side in new[] { -1, 1 })
        {
            var (sin, cos) = MathF.SinCos(0.85f);
            var (root, end) = (V(-0.02f, low.Y - 0.35f, side * 1.05f), low + V(-(broad + 0.03f) * cos, 0, side * (broad + 0.03f) * sin));
            s.Rod(root, end, 0.05f, OutpostStuff.Painted, 10);
            s.Box(root - V(0.03f, 0.14f, 0.12f), root + V(0.05f, 0.14f, 0.12f), OutpostStuff.Steel, 0.014f, 1);
        }
    }

    /// <summary>One engine: the joint it swings in, its two pumps, and the bell. It has burned: the metal has the colours of that.</summary>
    private static void Engine(OutpostShell s, Vector3 from, Vector3 way)
    {
        s.Rod(from + V(0, 0.16f, 0), from, 0.3f, OutpostStuff.Steel, 24);
        s.Lathed([from, from + (way * 0.1f), from + (way * 0.24f), from + (way * 0.36f)], [0.17f, 0.25f, 0.25f, 0.18f], OutpostStuff.Steel, 24);
        foreach (var z in new[] { -0.3f, 0.3f })
        {
            var pump = from + V(-0.05f, -0.02f, z);
            s.Lathed([pump, pump + (way * 0.05f), pump + (way * 0.3f), pump + (way * 0.34f), pump + (way * 0.46f)], [0.08f, 0.14f, 0.14f, 0.1f, 0.1f], OutpostStuff.Zinc, 16);
            s.Tube([pump + (way * 0.4f), pump + (way * 0.52f) - V(0, 0, 0.3f * z), from + (way * 0.56f) + V(0, 0, 0.5f * z)], 0.045f, OutpostStuff.Steel, 10, true);
        }

        var throat = from + (way * 0.36f);
        var worn = s.Worn;
        (s.Coat, s.Worn) = (0.77f, 1);
        s.Lathed([.. Bell.Select(p => throat + (way * p.X))], [.. Bell.Select(p => p.Y)], OutpostStuff.Hull, 36, true);
        foreach (var at in s.Level < 2 ? BellHoops : [])
        {
            var radius = BellAt(at);
            s.Lathed([throat + (way * (at - 0.03f)), throat + (way * (at - 0.02f)), throat + (way * (at + 0.02f)), throat + (way * (at + 0.03f))], [radius - 0.01f, radius + 0.035f, radius + 0.045f, radius - 0.01f], OutpostStuff.Hull, 36, true);
        }

        // The ring that the cold came in by, at the rim, and the pipe down to it.
        var rim = throat + (way * Bell[^1].X);
        s.Lathed([rim - (way * 0.1f), rim - (way * 0.07f), rim - (way * 0.01f), rim + (way * 0.012f), rim + (way * 0.018f)], [1.17f, 1.25f, 1.265f, 1.23f, 1.17f], OutpostStuff.Hull, 36, true);
        (s.Coat, s.Worn) = (-1, worn);
        s.Lathed([.. Bell.Reverse().Select(p => throat + (way * (p.X + 0.01f)))], [.. Bell.Reverse().Select(p => p.Y - 0.022f)], OutpostStuff.Black, 36, false, true);
        s.Tube([throat + V(0.32f, 0.05f, 0), throat + V(0.62f, -0.26f, 0), throat + V(1.03f, -0.76f, 0), throat + V(1.34f, -1.36f, 0), rim + V(1.23f, 0.06f, 0)], 0.035f, OutpostStuff.Steel, 8, true);
    }

    // How wide the bell is so far below its throat.
    private static float BellAt(float down)
    {
        var i = 0;
        while (i + 2 < Bell.Length && Bell[i + 1].X < down)
        {
            i++;
        }

        return float.Lerp(Bell[i].Y, Bell[i + 1].Y, (down - Bell[i].X) / (Bell[i + 1].X - Bell[i].X));
    }

    /// <summary>What there is on the lander's two ends, each piece where it is used: in the east who mends the engine climbs, in the west the house is fed.</summary>
    private static void EndParts(OutpostShell s, OutpostHouse house)
    {
        OutpostKit.In(s, house.On(OutpostSide.East, 4.2f), () =>
        {
            s.Stencil("3407", -0.78f, 5.2f, 0.56f, 0.1f, 0.006f);
            OutpostKit.Patch(s, V(1.2f, 0.5f, 0), V(2.15f, 1.15f, 0), 0.75f);
            OutpostKit.Breather(s, V(-2.75f, 0.55f, 0), 0.62f, 0.5f);
            // Where another ship's line was joined on: beside the ring, as on all of them.
            OutpostKit.Coupling(s, V(-1.45f, 2.55f, 0), 0.06f);
            OutpostKit.Hold(s, V(-1.32f, 3.0f, 0), V(-1.32f, 3.6f, 0));
            OutpostKit.Hold(s, V(1.32f, 3.0f, 0), V(1.32f, 3.6f, 0));
            OutpostKit.Weld(s, V(-3.3f, 0.42f, 0.004f), V(3.3f, 0.42f, 0.004f));
        });
        // Up to the arm in the north-east.
        OutpostKit.In(s, house.On(OutpostSide.East, 5.72f), () => OutpostKit.Ladder(s, 0.35f, 4.5f, 2.5f));
        OutpostKit.In(s, house.On(OutpostSide.West, 4.2f), () =>
        {
            // What comes from the power house goes in here: the case, and under it what shuts off the water and the warmth.
            OutpostKit.Case(s, V(-0.55f, 1.35f, 0), V(0.35f, 2.35f, 0.17f), 0.3f, true);
            foreach (var x in new[] { -0.35f, 0f })
            {
                OutpostKit.Pipe(s, [V(x, 2.35f, 0.1f), V(x, 3.62f, 0.1f)], 0.04f, OutpostStuff.Black);
            }

            foreach (var (x, radius) in new[] { (1.05f, 0.055f), (1.42f, 0.055f) })
            {
                OutpostKit.Pipe(s, [V(x, -0.4f, 0.09f), V(x, 1.1f, 0.09f), V(x, 3.6f, 0.09f)], radius);
                OutpostKit.Valve(s, V(x, 1.35f, 0.09f), radius, true);
            }

            OutpostKit.Breather(s, V(2.35f, 1.5f, 0), 0.8f, 0.7f);
            OutpostKit.Patch(s, V(-2.5f, 0.6f, 0), V(-1.35f, 1.35f, 0), 0.5f);
            OutpostKit.Weld(s, V(-3.3f, 0.42f, 0.004f), V(3.3f, 0.42f, 0.004f));
        });
    }

    /// <summary>What there is on the shoulder over the bay, in the frame of the number that stands there: small lids, and two plates that are not its own.</summary>
    private static void ShoulderParts(OutpostShell s)
    {
        foreach (var (from, to, low, high, chance) in ShoulderPatches)
        {
            OutpostKit.Patch(s, V(from, low, 0.004f), V(to, high, 0.004f), chance);
        }

        foreach (var at in s.Level < 2 ? new[] { V(1.0f, 0.42f, 0), V(3.2f, 0.42f, 0), V(5.0f, 2.38f, 0) } : [])
        {
            // The third was cut later, and nobody minded what stood there.
            s.Rounded(at + V(-0.21f, -0.14f, 0), at + V(0.21f, 0.14f, 0.014f), 0.05f, OutpostStuff.Hull, 0.005f, at.Y > 1 ? 0.62f : LanderPaint);
            if (s.IsFine)
            {
                OutpostKit.Bolts(s, at + V(-0.16f, 0.09f, 0.014f), at + V(0.16f, 0.09f, 0.014f), 4, 0.011f);
                OutpostKit.Bolts(s, at + V(-0.16f, -0.09f, 0.014f), at + V(0.16f, -0.09f, 0.014f), 4, 0.011f);
            }
        }

        OutpostKit.Weld(s, V(4.0f, 1.62f, 0.006f), V(6.7f, 1.62f, 0.006f));
    }

    /// <summary>
    /// What hangs on the wall under the door, each in the frame of its place: where the lamps are fed from, what one puts a fire out with, a plate over a crack, the eye that sees who sells, and where the room breathes.
    /// </summary>
    private static void BayParts(OutpostShell s, Func<float, Matrix4x4> seat)
    {
        OutpostKit.In(s, seat(CounterAt + 2.3f), () =>
        {
            OutpostKit.Case(s, V(-0.2f, 2.3f, 0), V(0.2f, 2.85f, 0.17f), 0.3f);
            OutpostKit.Pipe(s, [V(0, 2.84f, 0.07f), V(0, 3.7f, 0.07f)], 0.02f, OutpostStuff.Black, 0.4f);
            OutpostKit.Pipe(s, [V(-0.1f, 2.28f, 0.07f), V(-0.1f, 1.5f, 0.07f), V(-0.1f, 0.05f, 0.07f)], 0.02f, OutpostStuff.Black, 0.5f);
            OutpostKit.Eye(s, V(0.02f, 3.0f, 0.02f), -28, 24);
        });
        OutpostKit.In(s, seat(4.6f), () =>
        {
            OutpostKit.Patch(s, V(-0.62f, 0.32f, 0), V(0.2f, 0.95f, 0), 0.5f, 0.03f);
        });
        OutpostKit.In(s, seat(6.2f), () => OutpostKit.Bottles(s, V(-0.31f, 0.02f, 0), 1, 1.25f));
        OutpostKit.In(s, seat(1.95f), () => OutpostKit.Breather(s, V(0, 2.45f, 0), 0.66f, 0.55f));
    }
}
