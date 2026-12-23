using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    /// <summary>A slab's side, in metres, and what is left open between two.</summary>
    private const float SlabSide = 2.4f;
    private const float SlabGap = 0.022f;

    /// <summary>A slab leans so much of what the ground does under it: so each row is a low step to the next, down the slope, and nobody who walks on the ground is far above it or sunk in it.</summary>
    private const float SlabLeans = 0.82f;

    /// <summary>The yard: slabs from the Landing's plate, laid down the slope in low steps, some sunk, some gone; sleepers across the way to the gate, and low walls where the yard ends toward the valley.</summary>
    private void Yard() => Piece("yard", s =>
    {
        var number = 0;
        for (var z = -29.9f; z < 17; z += SlabSide)
        {
            for (var x = -18.6f; x < 44; x += SlabSide, number++)
            {
                double Chance(int row) => HighlandStone.Chance((number * 8) + row, 5_501);
                var (middleX, middleZ) = (x + (SlabSide / 2), z + (SlabSide / 2));
                if (IsLaid(middleX, middleZ, Chance(0)))
                {
                    Slab(s, middleX, middleZ, Chance);
                }
            }
        }

        Sleepers(s);
        Terraces(s);
    });

    /// <summary>Whether a slab lies there still. Out at the edge more of them are gone.</summary>
    private static bool IsLaid(float x, float z, double chance)
    {
        if (OutpostHappened.Yard(x, z) > 0.01 || OutpostHappened.Buildings(x, z) < 0.1)
        {
            return false;
        }

        var isWithin = new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }.All(o => OutpostHappened.Yard(x + (o.Item1 * SlabSide), z + (o.Item2 * SlabSide)) < 0.01);
        return chance >= (isWithin ? 0.03 : 0.13);
    }

    private static void Slab(OutpostShell s, float x, float z, Func<int, double> chance)
    {
        const float half = (SlabSide - SlabGap) / 2;
        var (east, north) = ((s.GroundAt(x + half, z) - s.GroundAt(x - half, z)) / (2 * half), (s.GroundAt(x, z + half) - s.GroundAt(x, z - half)) / (2 * half));
        var (leanX, leanZ) = ((SlabLeans * east) + (0.012f * (float)(chance(1) - 0.5)), (SlabLeans * north) + (0.012f * (float)(chance(2) - 0.5)));
        // It lies a finger's breadth over the ground's highest point under it: the ground is drawn in triangles, and none of them is to come through.
        var top = float.NegativeInfinity;
        for (var i = 0; i < 25; i++)
        {
            var (dx, dz) = (half * (((i % 5) / 2f) - 1), half * (((i / 5) / 2f) - 1));
            top = Math.Max(top, s.GroundAt(x + dx, z + dz) - (leanX * dx) - (leanZ * dz));
        }

        top += 0.022f + (0.009f * (float)chance(3));
        var before = s.Frame;
        var right = Vector3.Normalize(V(1, leanX, 0));
        var up = Vector3.Normalize(Vector3.Cross(V(0, leanZ, 1), right));
        var ahead = Vector3.Cross(right, up);
        s.Frame = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, ahead.X, ahead.Y, ahead.Z, 0, x, top, z, 1);
        s.Worn = (float)chance(4);
        s.Box(V(-half, -0.2f, -half), V(half, 0, half), OutpostStuff.Slab, 0.014f, 0, (float)chance(5));
        s.Worn = 0;
        s.Frame = before;
    }

    /// <summary>Sleepers of timber across the way up from the gate, one for each low step of the slope, with trodden gravel between them.</summary>
    private static void Sleepers(OutpostShell s)
    {
        var way = OutpostPlan.Way;
        for (var i = 1; i < 3; i++)
        {
            var (from, to) = (new Vector2(way[i].XCm, way[i].ZCm) / 100, new Vector2(way[i + 1].XCm, way[i + 1].ZCm) / 100);
            var along = Vector2.Normalize(to - from);
            var aside = new Vector2(-along.Y, along.X);
            for (var at = i == 1 ? 0.4f : 0.3f; at < Vector2.Distance(from, to) - 4; at += 1.55f)
            {
                var middle = from + (along * at);
                var (left, right) = (middle - (aside * 1.75f), middle + (aside * 1.75f));
                s.Beam(V(left.X, s.GroundAt(left.X, left.Y) - 0.06f, left.Y), V(right.X, s.GroundAt(right.X, right.Y) - 0.06f, right.Y), 0.22f, 0.2f, OutpostStuff.Beam, 0.02f);
            }
        }
    }

    /// <summary>The low walls along the yard's edges, stepped down with the ground, with a stair of three broad steps between two of them.</summary>
    private static void Terraces(OutpostShell s)
    {
        foreach (var wall in OutpostPlan.Terraces)
        {
            var isAlongX = wall.WideCm > wall.DeepCm;
            var length = Math.Max(wall.WideCm, wall.DeepCm) / 100f;
            var count = Math.Max(1, (int)MathF.Round(length / 1.8f));
            for (var i = 0; i < count; i++)
            {
                var (from, to) = (length * i / count, (length * (i + 1) / count) - 0.02f);
                var (west, south) = (wall.WestCm / 100f, wall.SouthCm / 100f);
                var least = isAlongX ? V(west + from, 0, south) : V(west, 0, south + from);
                var most = isAlongX ? V(west + to, 0, wall.NorthCm / 100f) : V(wall.EastCm / 100f, 0, south + to);
                var ground = Math.Max(s.GroundAt(least.X, least.Z), s.GroundAt(most.X, most.Z));
                s.Box(least with { Y = ground - 0.9f }, most with { Y = ground + (OutpostPlan.TerraceCm / 100f) }, OutpostStuff.Cast, 0.03f, isAlongX ? 0 : 2);
                s.Box(least + V(-0.03f, ground + (OutpostPlan.TerraceCm / 100f), -0.03f), most + V(0.03f, ground + (OutpostPlan.TerraceCm / 100f) + 0.06f, 0.03f), OutpostStuff.Moulded, 0.015f, isAlongX ? 0 : 2);
            }
        }
    }
}
