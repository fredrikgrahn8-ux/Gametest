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
/// <param name="Traits">Four bytes a vertex: how high over the ground it is (255 is 1.5 m), the rock's own number of chance, how much of the red rock it is, and how open it is to the sky.</param>
/// <param name="IsBig">Whether they are so big that their shadows are seen.</param>
public sealed record HighlandRockPatch(Mesh Mesh, byte[] Traits, bool IsBig);

/// <summary>
/// The rocks of the highland place. Granite that ice has left, in groups that each have their reason: under a slope that they have come down, in a hollow where the ice
/// melted, beside bedrock that they were torn from. Some groups are rounded and some have just broken. Slabs where the bedrock comes up through the turf, and
/// small ones where there is gravel. Most of them are more than half sunk. And the red edge (<see cref="HighlandCliff"/>). None on the path, in
/// the wheel tracks or near the silo.
/// </summary>
public sealed class HighlandRocks
{
    // Within this of the place's middle there are stones, and the smallest within that.
    private const double ReachMetres = 82;
    private const double SmallReachMetres = 46;

    private readonly HighlandCover cover;
    private readonly HighlandMesh drawn;
    private readonly HighlandRockCells cells;
    private readonly int seed;
    private readonly List<HighlandRock> rocks = [];
    private readonly Dictionary<(bool Broken, int Shape, int Finer), Mesh> forms = [];

    /// <summary>Lays them out.</summary>
    public HighlandRocks(HighlandGround ground, HighlandMesh drawn, HighlandCover cover, int seed, CancellationToken given = default)
    {
        (this.drawn, this.cover, this.seed, cells) = (drawn, cover, seed, new HighlandRockCells(drawn));
        LayGroups();
        LaySlabs();
        given.ThrowIfCancellationRequested();
        LayStones();
        given.ThrowIfCancellationRequested();
        var cliff = new HighlandCliff(ground, drawn, cells, seed);
        cliff.Build(IsFree);
        rocks.AddRange(cliff.Fallen);
        Patches = cells.Patches;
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

    /// <summary>A large one, and others that came with it: they grow fewer and smaller the way that they were carried, or the way that the slope goes.</summary>
    private void LayGroups() => Each(15, ReachMetres, 1, (x, z, n) =>
    {
        var (_, riseX, riseZ) = drawn.Drawn(x, z);
        var (hollow, steep, red, _) = drawn.Lie(x, z);
        var slope = Math.Sqrt((riseX * riseX) + (riseZ * riseZ));
        // A reason to lie there: under a slope, in a hollow, or by bedrock.
        var (up, down) = (slope > 1e-6 ? (riseX / slope, riseZ / slope) : (0, 0), 7.0);
        var (_, upperX, upperZ) = drawn.Drawn(x + (down * up.Item1), z + (down * up.Item2));
        var under = Math.Sqrt((upperX * upperX) + (upperZ * upperZ)) - slope;
        var bedrock = Enumerable.Range(0, 6).Max(i => cover.At(x + (3 * Math.Cos(i)), z + (3 * Math.Sin(i))).Granite);
        var reason = (2.2 * under) + (1.4 * hollow) + (0.5 * bedrock);
        if (Chance(n, 1) > 0.12 + (1.7 * reason) || red > 0.02 || steep > 0.12)
        {
            return;
        }

        var isBroken = Chance(n + 1, 1) < 0.42;
        var size = 0.6 + (1.35 * Math.Pow(Chance(n + 2, 1), 1.5));
        // With the ice, which came with the wind, unless the ground is so steep that they rolled.
        var way = slope > 0.16 ? Math.Atan2(-riseZ, -riseX) : 0.4 + (0.5 * (Chance(n + 3, 1) - 0.5));
        LayOne(x, z, size, isBroken, 0.46 + (0.12 * Chance(n + 4, 1)), n);
        var others = 4 + (int)(11 * Chance(n + 5, 1));
        for (var i = 0; i < others; i++)
        {
            var away = size * (0.95 + (0.75 * i * (0.4 + (0.9 * Chance(n + 6, 20 + i)))));
            var turn = way + ((1.5 - (1.1 * i / others)) * (Chance(n + 7, 20 + i) - 0.5) * 2);
            var smaller = size * (0.12 + (0.42 * Math.Pow(Chance(n + 8, 20 + i), 2) * (1 - (0.6 * i / others))));
            LayOne(x + (away * Math.Cos(turn)), z + (away * Math.Sin(turn)), smaller, isBroken, 0.4 + (0.25 * Chance(n + 9, 20 + i)), n + (31 * (i + 1)));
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
            Lay(x, z, new Vector3((float)size, (float)(size * (0.26 + (0.2 * Chance(n + 1, 2)))), (float)(size * 0.8)), 0.44, n, isBroken: Chance(n + 2, 2) < 0.5, lean: 0.16);
        }
    });

    /// <summary>Small ones, where there is gravel for them to have come out of, and hardly one alone in the grass.</summary>
    private void LayStones()
    {
        Each(1.7, ReachMetres, 3, (x, z, n) =>
        {
            var seen = cover.At(x, z);
            if (Chance(n, 3) < 0.008 + (0.11 * (1 - seen.Grown)) + Border(seen, 0.1))
            {
                LayOne(x, z, 0.09 + (0.22 * Math.Pow(Chance(n + 1, 3), 2.4)), Chance(n + 2, 3) < 0.6, 0.5, n);
            }
        });
        Each(0.72, SmallReachMetres, 4, (x, z, n) =>
        {
            var seen = cover.At(x, z);
            if (Chance(n, 4) < ((0.17 * (1 - seen.Grown)) + Border(seen, 0.22)) * (1 - (0.8 * seen.Mark.Bare)))
            {
                LayOne(x, z, 0.035 + (0.075 * Chance(n + 1, 4)), Chance(n + 2, 4) < 0.7, 0.36, n);
            }
        });
    }

    /// <summary>More of them where the turf gives way: the frost lifts them there, and no line is left between the one and the other.</summary>
    private static double Border(HighlandCovering seen, double most) => most * 4 * seen.Grown * (1 - seen.Grown);

    private void LayOne(double x, double z, double size, bool isBroken, double sunk, int number)
    {
        if (IsFree(x, z, size) && drawn.Lie(x, z).Red < 0.05)
        {
            Lay(x, z, new Vector3((float)size, (float)(size * (0.6 + (0.3 * Chance(number, 5)))), (float)(size * (0.7 + (0.4 * Chance(number + 1, 5))))), sunk, number, isBroken);
        }
    }

    /// <summary>Lays a granite stone down, so much of its height in the ground.</summary>
    private void Lay(double x, double z, Vector3 size, double sunk, int number, bool isBroken, double lean = 0.5)
    {
        var (height, riseX, riseZ) = drawn.Drawn(x, z);
        var isSlab = lean < 0.3;
        var turn = isSlab ? 0.7f + (0.5f * (float)(Chance(number, 6) - 0.5)) : 2 * MathF.PI * (float)Chance(number, 6);
        var turned = Quaternion.CreateFromYawPitchRoll(turn, (float)(lean * (Chance(number + 1, 6) - 0.5)), (float)(lean * (Chance(number + 2, 6) - 0.5)));
        // Along the ground's slope, for so it has settled.
        var up = Vector3.Normalize(new Vector3(-riseX, 1, -riseZ));
        var tilt = Vector3.Cross(Vector3.UnitY, up);
        turned = Quaternion.CreateFromAxisAngle(tilt.LengthSquared() > 1e-9f ? Vector3.Normalize(tilt) : Vector3.UnitX, MathF.Asin(Math.Min(tilt.Length(), 1))) * turned;
        var at = new Vector3((float)x, height + (size.Y * 0.8f * (float)(1 - (2 * sunk))), (float)z);
        cells.Put(FormOf(isBroken, number, size.X > 0.95f && !isSlab ? 3 : size.X > 0.36f ? 2 : size.X > 0.085f ? 1 : 0), size, turned, at, Chance(number + 3, 6), 0, 1, size.X > 0.3f);
        if (size.X > 0.12f)
        {
            rocks.Add(new HighlandRock(x, z, 0.85 * size.X, 1.6 * size.Y * (1 - sunk), false));
        }
    }

    private Mesh FormOf(bool isBroken, int shape, int finer)
    {
        var key = (isBroken, shape % HighlandStone.Shapes, isBroken ? 0 : finer);
        if (!forms.TryGetValue(key, out var mesh))
        {
            forms[key] = mesh = isBroken ? HighlandStone.Broken(shape) : HighlandStone.Rounded(shape, finer);
        }

        return mesh;
    }
}
