using System.Numerics;

namespace Gametest.Generators;

/// <summary>One stone or block that lies in the highland place.</summary>
/// <param name="X">Its middle.</param>
/// <param name="Z">Its middle.</param>
/// <param name="Reach">How far out it reaches along the ground.</param>
/// <param name="High">How far it stands up over the ground.</param>
/// <param name="IsRed">Whether it is of the red rock and not of granite.</param>
public readonly record struct HighlandRock(double X, double Z, double Reach, double High, bool IsRed);

/// <summary>Some of the rocks in one mesh.</summary>
/// <param name="Mesh">Their form, in the place's own coordinates.</param>
/// <param name="Traits">Four bytes a vertex: how high over the ground it is (255 is 1.5 m), the rock's own number of chance, whether it is red, and how open it is to the sky.</param>
/// <param name="X">The middle of the cell that they lie in.</param>
/// <param name="Z">The middle of the cell that they lie in.</param>
/// <param name="IsBig">Whether they are so big that their shadows are seen.</param>
public sealed record HighlandRockPatch(Mesh Mesh, byte[] Traits, double X, double Z, bool IsBig);

/// <summary>
/// The rocks of the highland place. Granite that ice has left: a few large stones with smaller ones by them, slabs where the bedrock comes up through the turf, and
/// single stones in the grass and on the gravel, all of them sunk. And the red edge, built of blocks that lie on each other in layers of many
/// thicknesses, with a broken upper edge and what has fallen from it in heaps at the foot. None on the path, in the wheel tracks or near the silo.
/// </summary>
public sealed class HighlandRocks
{
    private const double CellMetres = 24;

    // Within this of the place's middle there are stones, and the smallest within that.
    private const double ReachMetres = 82;
    private const double SmallReachMetres = 46;

    private readonly HighlandGround ground;
    private readonly HighlandCover cover;
    private readonly HighlandMesh drawn;
    private readonly int seed;
    private readonly List<HighlandRock> rocks = [];
    private readonly Dictionary<(int X, int Z, bool Big), Joined> cells = [];
    private readonly Dictionary<(int Shape, int Finer), Mesh> rounded = [];

    /// <summary>Lays them out.</summary>
    public HighlandRocks(HighlandGround ground, HighlandMesh drawn, HighlandCover cover, int seed, CancellationToken given = default)
    {
        (this.ground, this.drawn, this.cover, this.seed) = (ground, drawn, cover, seed);
        LayBoulders();
        LaySlabs();
        given.ThrowIfCancellationRequested();
        LayStones();
        BuildEdge();
        LayFallen();
        Patches = [.. cells.OrderBy(c => c.Key).Select(c => new HighlandRockPatch(
            c.Value.Builder.Build(), [.. c.Value.Traits], (c.Key.X + 0.5) * CellMetres, (c.Key.Z + 0.5) * CellMetres, c.Key.Big))];
    }

    /// <summary>Each of them, but for the smallest and the blocks that are still in the edge.</summary>
    public IReadOnlyList<HighlandRock> All => rocks;

    /// <summary>The same as meshes, cell by cell.</summary>
    public IReadOnlyList<HighlandRockPatch> Patches { get; }

    /// <summary>Whether something of this size may lie there.</summary>
    private static bool IsFree(double x, double z, double reach) =>
        (x * x) + (z * z) > Math.Pow(4.6 + reach + (reach > 0.4 ? 3 : 0), 2)
        && HighlandPath.From(x, z) > reach + 0.55 && Math.Abs(HighlandTracks.From(x, z).Away - HighlandTracks.HalfGauge) > reach + 0.32;

    private double Chance(int number, int row) => HighlandStone.Chance(number, seed + (row * 131));

    /// <summary>Goes through a square's cells, with a place of chance in each and its own number.</summary>
    private void Each(double step, double reach, int row, Action<double, double, int> lay)
    {
        var half = (int)Math.Ceiling(reach / step);
        for (var i = -half; i < half; i++)
        {
            for (var k = -half; k < half; k++)
            {
                var number = 16 * (((i + half) * 2 * half) + k + half);
                var (x, z) = ((i + Chance(number, row)) * step, (k + Chance(number + 1, row)) * step);
                if ((x * x) + (z * z) < reach * reach)
                {
                    lay(x, z, number + 2);
                }
            }
        }
    }

    /// <summary>A few so large that a person can stand behind them, with what frost has split off them close by.</summary>
    private void LayBoulders() => Each(13.5, ReachMetres, 1, (x, z, n) =>
    {
        var size = 0.42 + (0.95 * Math.Pow(Chance(n, 1), 1.6));
        if (Chance(n + 1, 1) > 0.42 || !IsFree(x, z, size * 1.15) || drawn.Lie(x, z).Red > 0.02)
        {
            return;
        }

        Lay(x, z, new Vector3((float)size, (float)(size * (0.62 + (0.3 * Chance(n + 2, 1)))), (float)(size * (0.7 + (0.35 * Chance(n + 3, 1))))), 0.36, n);
        var beside = 2 + (int)(5 * Chance(n + 4, 1));
        for (var i = 0; i < beside; i++)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * Chance(n + 5, 7 + i));
            var away = size * (1.05 + (1.1 * Chance(n + 6, 7 + i)));
            var small = size * (0.13 + (0.25 * Chance(n + 7, 7 + i)));
            LayRound(x + (away * sin), z + (away * cos), small, 0.4, n + (17 * i));
        }
    });

    /// <summary>Where the ground's shader shows bare granite the rock comes up in low slabs, one against the next.</summary>
    private void LaySlabs() => Each(1.25, ReachMetres, 2, (x, z, n) =>
    {
        var bare = cover.At(x, z).Granite;
        if (bare < 0.35 || drawn.Lie(x, z).Red > 0.02)
        {
            return;
        }

        var size = (0.6 + (0.75 * Chance(n, 2))) * (0.55 + (0.45 * bare));
        if (IsFree(x, z, size))
        {
            // They lean as the bedrock does under all of the place, and stand up on the side that the ice came from.
            Lay(x, z, new Vector3((float)size, (float)(size * (0.26 + (0.2 * Chance(n + 1, 2)))), (float)(size * 0.8)), 0.3, n, lean: 0.16);
        }
    });

    private void LayStones()
    {
        Each(1.7, ReachMetres, 3, (x, z, n) =>
        {
            var seen = cover.At(x, z);
            if (Chance(n, 3) < 0.055 + (0.1 * (1 - seen.Grown)))
            {
                LayRound(x, z, 0.09 + (0.24 * Math.Pow(Chance(n + 1, 3), 2.2)), 0.42, n);
            }
        });
        Each(0.72, SmallReachMetres, 4, (x, z, n) =>
        {
            var seen = cover.At(x, z);
            if (Chance(n, 4) < 0.2 * (1 - seen.Grown) * (1 - (0.8 * seen.Mark.Bare)))
            {
                LayRound(x, z, 0.035 + (0.075 * Chance(n + 1, 4)), 0.3, n);
            }
        });
    }

    private void LayRound(double x, double z, double size, double sunk, int number)
    {
        if (IsFree(x, z, size) && drawn.Lie(x, z).Red < 0.05)
        {
            Lay(x, z, new Vector3((float)size, (float)(size * (0.6 + (0.3 * Chance(number, 5)))), (float)(size * (0.7 + (0.4 * Chance(number + 1, 5))))), sunk, number);
        }
    }

    /// <summary>Lays a granite stone down, so much of its height in the ground.</summary>
    private void Lay(double x, double z, Vector3 size, double sunk, int number, double lean = 0.5)
    {
        var (height, riseX, riseZ) = drawn.Drawn(x, z);
        var big = size.X > 0.4;
        var turn = big && lean < 0.3 ? 0.7f + (0.5f * (float)(Chance(number, 6) - 0.5)) : 2 * MathF.PI * (float)Chance(number, 6);
        var turned = Quaternion.CreateFromYawPitchRoll(turn, (float)(lean * (Chance(number + 1, 6) - 0.5)), (float)(lean * (Chance(number + 2, 6) - 0.5)));
        // Along the ground's slope, for so it has settled.
        var up = Vector3.Normalize(new Vector3(-riseX, 1, -riseZ));
        var tilt = Vector3.Cross(Vector3.UnitY, up);
        turned = Quaternion.CreateFromAxisAngle(tilt.LengthSquared() > 1e-9f ? Vector3.Normalize(tilt) : Vector3.UnitX, MathF.Asin(Math.Min(tilt.Length(), 1))) * turned;
        var at = new Vector3((float)x, height + (size.Y * 0.8f * (float)(1 - (2 * sunk))), (float)z);
        Put(Rounded(number % HighlandStone.Shapes, size.X > 0.95f && lean > 0.3 ? 3 : size.X > 0.36f ? 2 : size.X > 0.085f ? 1 : 0), size, turned, at, Chance(number + 3, 6), false, 1, size.X > 0.3f);
        if (size.X > 0.12f)
        {
            rocks.Add(new HighlandRock(x, z, 0.85 * size.X, 1.6 * size.Y * (1 - sunk), false));
        }
    }

    /// <summary>
    /// The red edge: thick beds with thin ones between, from its foot to its top. It stands in buttresses and hollows, which go through all the beds, and each bed
    /// is besides a little out or in of the one under it.
    /// </summary>
    private void BuildEdge()
    {
        var beds = new List<(double Low, double High, bool IsThick)>();
        for (var low = -0.8; low < HighlandGround.EdgeHigh; low = beds[^1].High)
        {
            var thick = beds.Count % 2 == 0;
            beds.Add((low, low + (thick ? 1.35 + (1.5 * Chance(beds.Count, 8)) : 0.22 + (0.42 * Chance(beds.Count, 8))), thick));
        }

        // Where the rock is cracked from top to bottom, and how far each stretch between stands out.
        var cracks = new List<double> { -HighlandGround.EdgeHalfLength - 4 };
        while (cracks[^1] < HighlandGround.EdgeHalfLength)
        {
            cracks.Add(cracks[^1] + 1.9 + (4.2 * Math.Pow(Chance(cracks.Count, 9), 1.4)));
        }

        for (var i = 0; i + 1 < cracks.Count; i++)
        {
            var stands = 1.5 * (Chance(i, 10) - 0.5);
            for (var k = 0; k < beds.Count; k++)
            {
                var n = 16 * ((i * beds.Count) + k);
                var (low, high, isThick) = beds[k];
                var isTop = k + 2 >= beds.Count;
                if (isTop && Chance(n, 11) < (k + 1 == beds.Count ? 0.6 : 0.25))
                {
                    continue;
                }

                // A crack is seldom quite upright, and now and then a bed has another in its middle.
                double Off(int at) => 0.55 * (Chance((at * beds.Count) + k, 12) - 0.5);
                var (from, to) = (cracks[i] + Off(i), cracks[i + 1] + Off(i + 1));
                var pieces = isThick && to - from > 3.4 && Chance(n + 1, 11) < 0.6 ? 2 : 1;
                for (var piece = 0; piece < pieces; piece++)
                {
                    var cut = from + ((to - from) * (0.35 + (0.3 * Chance(n + 2, 11))));
                    var (left, right) = pieces == 1 ? (from, to) : piece == 0 ? (from, cut) : (cut, to);
                    var off = stands + (0.5 * (Chance(n + 3 + piece, 11) - 0.5)) - (isThick ? 0 : 0.28);
                    LayBed(left, right, low, high, off, isThick, n + piece);
                }
            }
        }
    }

    private void LayBed(double left, double right, double low, double high, double off, bool isThick, int number)
    {
        var (middle, length) = ((left + right) / 2, right - left);
        var share = HighlandGround.EdgeShare(middle);
        if (share < 0.06)
        {
            return;
        }

        // The beds dip a little along the edge, and are thinner where it runs out.
        (low, high) = ((low + (0.03 * middle)) * share, (high + (0.03 * middle)) * share);
        var deep = 2.3 + (0.7 * Chance(number + 5, 11));
        var line = HighlandGround.EdgeLine((low + high) / 2 / share / HighlandGround.EdgeHigh) - 0.55 - (off * (0.25 + (0.75 * share))) + (deep / 2);
        var (x, z) = ground.OnEdge(middle, line);
        var foot = ground.OnEdge(middle, -0.6);
        var ((ax, az), (bx, bz)) = (ground.OnEdge(middle - 0.8, line), ground.OnEdge(middle + 0.8, line));
        var turn = (float)Math.Atan2(-(bz - az), bx - ax) + (0.16f * (float)(Chance(number + 6, 11) - 0.5));
        var turned = Quaternion.CreateFromYawPitchRoll(turn, 0.07f * (float)(Chance(number + 7, 11) - 0.5), 0.03f + (0.05f * (float)(Chance(number + 8, 11) - 0.5)));
        var size = new Vector3((float)(length * 1.12), (float)((high - low) * (isThick ? 1.16 : 1.5)), (float)deep);
        var at = new Vector3((float)x, drawn.Drawn(foot.X, foot.Z).Height + (float)((low + high) / 2), (float)z);
        var open = (isThick ? 0.72 : 0.5) + (0.28 * Math.Clamp((low / HighlandGround.EdgeHigh) + 0.15, 0, 1)) - (0.12 * Math.Clamp(-off, 0, 1));
        Put(HighlandStone.Crag(number, size, isThick ? 5 : 3), Vector3.One, turned, at, Chance(number + 9, 11), true, open, true);
    }

    /// <summary>What has come down: in heaps under where the edge is most broken, the largest farthest out.</summary>
    private void LayFallen()
    {
        for (var i = 0; i < 210; i++)
        {
            var n = 16 * i;
            var heap = (int)(6 * Chance(n, 11));
            var along = ((heap + 0.5 + (0.5 * (Chance(heap, 12) - 0.5))) * 12.4) - 38 + (3.4 * (Chance(n + 1, 11) - Chance(n + 2, 11)) * 1.6);
            var share = HighlandGround.EdgeShare(along);
            var size = (0.1 + (1.05 * Math.Pow(Chance(n + 3, 11), 2.6))) * (0.4 + (0.6 * share));
            var line = -0.3 - (4.6 * Math.Pow(Chance(n + 4, 11), 1.5) * (0.55 + (0.6 * size)));
            var (x, z) = ground.OnEdge(along, line);
            if (share < 0.1 || !IsFree(x, z, size))
            {
                continue;
            }

            var height = drawn.Drawn(x, z).Height;
            var wide = new Vector3((float)size, (float)(size * (0.45 + (0.4 * Chance(n + 5, 11)))), (float)(size * (0.6 + (0.4 * Chance(n + 6, 11)))));
            var turned = Quaternion.CreateFromYawPitchRoll(
                2 * MathF.PI * (float)Chance(n + 7, 11), 0.75f * (float)(Chance(n + 8, 11) - 0.5), 0.75f * (float)(Chance(n + 9, 11) - 0.5));
            Put(HighlandStone.Block(5000 + i, new Vector3(0.07f, 0.1f, 0.09f)), wide, turned, new Vector3((float)x, height + (0.24f * wide.Y), (float)z), Chance(n + 10, 11), true, 0.85, size > 0.3);
            rocks.Add(new HighlandRock(x, z, 0.62 * size, 0.7 * wide.Y, true));
        }
    }

    private Mesh Rounded(int shape, int finer)
    {
        if (!rounded.TryGetValue((shape, finer), out var mesh))
        {
            rounded[(shape, finer)] = mesh = HighlandStone.Rounded(shape, finer);
        }

        return mesh;
    }

    /// <summary>Puts a form in the mesh of the cell that it lies in.</summary>
    private void Put(Mesh form, Vector3 size, Quaternion turned, Vector3 at, double tone, bool isRed, double open, bool isBig)
    {
        var key = ((int)Math.Floor(at.X / CellMetres), (int)Math.Floor(at.Z / CellMetres), isBig);
        if (!cells.TryGetValue(key, out var cell))
        {
            cells[key] = cell = new Joined(new MeshBuilder(), []);
        }

        var first = cell.Traits.Count / 4;
        for (var i = 0; i < form.Positions.Length; i += 3)
        {
            var place = Vector3.Transform(new Vector3(form.Positions[i], form.Positions[i + 1], form.Positions[i + 2]) * size, turned) + at;
            var normal = Vector3.Normalize(Vector3.Transform(new Vector3(form.Normals[i], form.Normals[i + 1], form.Normals[i + 2]) / size, turned));
            cell.Builder.Vertex(place.X, place.Y, place.Z, normal.X, normal.Y, normal.Z);
            var over = place.Y - drawn.Drawn(place.X, place.Z).Height;
            cell.Traits.AddRange([Byte(over / 1.5), Byte(tone), isRed ? (byte)255 : (byte)0, Byte(open)]);
        }

        for (var t = 0; t < form.Indices.Length; t += 3)
        {
            cell.Builder.Triangle(first + form.Indices[t], first + form.Indices[t + 1], first + form.Indices[t + 2]);
        }
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);

    private sealed record Joined(MeshBuilder Builder, List<byte> Traits);
}
