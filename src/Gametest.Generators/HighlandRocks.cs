using System.Numerics;

namespace Gametest.Generators;

/// <summary>One stone that lies in the highland place.</summary>
/// <param name="X">Its middle.</param>
/// <param name="Z">Its middle.</param>
/// <param name="Reach">How far out it reaches along the ground.</param>
/// <param name="High">How far it stands up over the ground.</param>
/// <param name="IsRed">Whether it is of the red rock and not of granite.</param>
public readonly record struct HighlandRock(double X, double Z, double Reach, double High, bool IsRed);

/// <summary>Stones of one shape in one cell of the ground, to be drawn in bulk.</summary>
/// <param name="Shape">Which of <see cref="HighlandStone"/>'s shapes.</param>
/// <param name="Level">In how much detail, 0 the most.</param>
/// <param name="Class">How far away they are seen, and whether they throw shadows.</param>
/// <param name="Numbers">Sixteen numbers a stone: its turning, size and place as three rows of four; its number of chance, how much of the red rock it is, how open it is to the sky, and its size.</param>
public sealed record HighlandRockGroup(int Shape, int Level, HighlandRockClass Class, float[] Numbers)
{
    /// <summary>How many numbers there are for each stone.</summary>
    public const int NumbersEach = 16;
}

/// <summary>The sorts that stones are drawn as.</summary>
public enum HighlandRockClass
{
    /// <summary>So large that its shadow is seen, and it is seen from everywhere.</summary>
    Big,

    /// <summary>Without a shadow, and gone some way off.</summary>
    Small,
}

/// <summary>
/// The stones of the highland place. Granite that ice has left, in groups that each have their reason: under a slope that they have come down, in a hollow where the ice
/// melted, beside bedrock that they were torn from. Slabs where the bedrock comes up through the turf, and small ones where there is gravel. Most of them are more than half
/// sunk. What has come down from the red cliff, from the size of a hut near its foot to that of a fist far out in the grass; and piles that somebody has raised along the way over
/// the plain. None on the path, in the wheel tracks or near the silo.
/// </summary>
public sealed class HighlandRocks
{
    // Within this of the place's middle there are stones, and the smallest within that.
    private const double ReachMetres = 82;
    private const double SmallReachMetres = 46;
    private const double CellMetres = 34;

    private readonly HighlandCover cover;
    private readonly HighlandMesh drawn;
    private readonly int seed;
    private readonly List<HighlandRock> rocks = [];
    private readonly Dictionary<(int X, int Z, int Shape, int Level, HighlandRockClass Class), List<float>> groups = [];

    /// <summary>Lays them out.</summary>
    public HighlandRocks(HighlandMesh drawn, HighlandCover cover, int seed, CancellationToken given = default)
    {
        (this.drawn, this.cover, this.seed) = (drawn, cover, seed);
        LayGroups();
        LaySlabs();
        given.ThrowIfCancellationRequested();
        LayStones();
        given.ThrowIfCancellationRequested();
        LayFallen();
        LayPiles();
        Groups = [.. groups.OrderBy(g => g.Key).Select(g => new HighlandRockGroup(g.Key.Shape, g.Key.Level, g.Key.Class, [.. g.Value]))];
    }

    /// <summary>Each of them, but for the smallest.</summary>
    public IReadOnlyList<HighlandRock> All => rocks;

    /// <summary>The same for the graphics card, always in the same order.</summary>
    public IReadOnlyList<HighlandRockGroup> Groups { get; }

    /// <summary>Whether something of this size may lie there.</summary>
    private static bool IsFree(double x, double z, double reach) =>
        (x * x) + (z * z) > Math.Pow(4.6 + reach + (reach > 0.4 ? 3 : 0), 2)
        && HighlandPath.From(x, z) > reach + 0.55 && Math.Abs(HighlandTracks.From(x, z).Away - HighlandTracks.HalfGauge) > reach + 0.32
        && HighlandWay.From(x, z).Away > reach + (reach > 0.12 ? 1.3 : 0.1);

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

        var size = 0.6 + (1.35 * Math.Pow(Chance(n + 2, 1), 1.5));
        // With the ice, which came with the wind, unless the ground is so steep that they rolled.
        var way = slope > 0.16 ? Math.Atan2(-riseZ, -riseX) : 0.4 + (0.5 * (Chance(n + 3, 1) - 0.5));
        LayGranite(x, z, size, 0.42 + (0.14 * Chance(n + 4, 1)), n);
        var others = 4 + (int)(11 * Chance(n + 5, 1));
        for (var i = 0; i < others; i++)
        {
            var away = size * (0.95 + (0.75 * i * (0.4 + (0.9 * Chance(n + 6, 20 + i)))));
            var turn = way + ((1.5 - (1.1 * i / others)) * (Chance(n + 7, 20 + i) - 0.5) * 2);
            var smaller = size * (0.12 + (0.42 * Math.Pow(Chance(n + 8, 20 + i), 2) * (1 - (0.6 * i / others))));
            LayGranite(x + (away * Math.Cos(turn)), z + (away * Math.Sin(turn)), smaller, 0.36 + (0.25 * Chance(n + 9, 20 + i)), n + (31 * (i + 1)));
        }
    });

    /// <summary>Where the ground's shader shows bare granite the rock comes up in low slabs, one against the next.</summary>
    private void LaySlabs() => Each(1.35, ReachMetres, 2, (x, z, n) =>
    {
        var bare = cover.At(x, z).Granite;
        var size = (0.6 + (0.75 * Chance(n, 2))) * (0.55 + (0.45 * bare));
        if (bare > 0.35 && drawn.Lie(x, z).Red < 0.02 && IsFree(x, z, size))
        {
            // They lie as the bedrock does under all of the place, flat and one way.
            Put(x, z, new Vector3((float)size, (float)(size * (0.5 + (0.3 * Chance(n + 1, 2)))), (float)(size * 0.85)), 0.5, n, n % 2 == 0 ? 0 : 1, 0.7 + (0.5 * (Chance(n, 6) - 0.5)), 0.12, 0);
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
                LayGranite(x, z, 0.09 + (0.22 * Math.Pow(Chance(n + 1, 3), 2.4)), 0.42, n);
            }
        });
        Each(0.72, SmallReachMetres, 4, (x, z, n) =>
        {
            var seen = cover.At(x, z);
            if (Chance(n, 4) < ((0.11 * (1 - seen.Grown)) + Border(seen, 0.15)) * (1 - (0.8 * seen.Mark.Bare)))
            {
                LayGranite(x, z, 0.04 + (0.085 * Chance(n + 1, 4)), 0.36, n);
            }
        });
    }

    /// <summary>More of them where the turf gives way: the frost lifts them there, and no line is left between the one and the other.</summary>
    private static double Border(HighlandCovering seen, double most) => most * 4 * seen.Grown * (1 - seen.Grown);

    private void LayGranite(double x, double z, double size, double sunk, int number)
    {
        if (IsFree(x, z, size) && drawn.Lie(x, z).Red < 0.05)
        {
            Put(x, z, Sides(size, number), sunk, number, ShapeFor(size, number, x, z), 2 * Math.PI * Chance(number, 6), 0.4, 0);
        }
    }

    /// <summary>What has come down from the cliff: in fans, most of it close under the face, and the farther out, the less and the smaller.</summary>
    private void LayFallen()
    {
        for (var i = 0; i < 2600; i++)
        {
            var n = 90_000 + (i * 16);
            var along = HighlandGround.EdgeFirst - 5 + ((HighlandGround.EdgeLast - HighlandGround.EdgeFirst + 10) * Chance(n, 7));
            var fan = HighlandGround.Smooth(0.25, 0.75, (0.6 * Between(along / 7.5, 8)) + (0.4 * Between(along / 2.7, 9)));
            if (Chance(n + 1, 7) > (0.12 + (0.88 * fan)) * HighlandGround.EdgeShare(along))
            {
                continue;
            }

            var size = Math.Min(0.07 * Math.Pow(1 - (0.99 * Chance(n + 2, 7)), -0.72), 1.7);
            // A large one rolls farthest, but few are large.
            var front = -1.2 - (0.5 * size) - (Math.Log(1 - (0.985 * Chance(n + 3, 7))) * (0.9 + (2.3 * fan)) * (0.8 + (0.6 * size)));
            var (x, z) = HighlandGround.BeforeEdge(along, front);
            if (IsFree(x, z, size))
            {
                Put(x, z, Sides(size, n + 4), 0.34 + (0.22 * Chance(n + 5, 7)), n + 6, ShapeFor(size, n + 6, x, z), 2 * Math.PI * Chance(n + 7, 7), 0.7, Chance(n + 8, 7) < 0.06 ? 0.15 : 0.85 + (0.15 * Chance(n + 9, 7)));
            }
        }
    }

    /// <summary>Three or four stones on each other, breast-high, at the side of the way over the plain: so that one finds it in snow and fog.</summary>
    private void LayPiles()
    {
        foreach (var (x, z, i) in HighlandWay.Piles.Select((p, i) => (p.X, p.Z, i)))
        {
            var over = -0.08;
            foreach (var (size, step) in new[] { (0.62, 0), (0.5, 1), (0.4, 2), (0.27, 3) })
            {
                var shape = step == 0 ? HighlandStone.Heap : step == 1 ? 6 : step == 2 ? 11 : 9;
                var half = size * HighlandStone.HalfHeight(shape);
                Put(x + (0.12 * (Chance(i, 40 + step) - 0.5)), z + (0.12 * (Chance(i, 50 + step) - 0.5)), new Vector3((float)size), 0, (97 * i) + step, shape, 2.4 * (i + step), 0.1, 0, over + half);
                over += 1.72 * half;
            }
        }
    }

    /// <summary>A number of chance at whole places along a line, and smooth between them.</summary>
    private double Between(double at, int row)
    {
        var whole = (int)Math.Floor(at);
        return Chance(whole + 500, row) + ((Chance(whole + 501, row) - Chance(whole + 500, row)) * HighlandGround.Smooth(0, 1, at - whole));
    }

    private Vector3 Sides(double size, int number) => new((float)size, (float)(size * (0.8 + (0.5 * Chance(number, 5)))), (float)(size * (0.75 + (0.4 * Chance(number + 1, 5)))));

    private int ShapeFor(double size, int number, double x, double z)
    {
        var pick = Chance(number + 2, 5);
        // The heap is of pieces a third as large as itself, and is seen as that. The small ones are few kinds in each place, which costs less to draw.
        return size > 0.55 ? (int)(pick * HighlandStone.FirstSmall)
            : size > 0.3 ? (int)(pick * 2)
            : HighlandStone.FirstSmall + (((5 * (int)Math.Floor((x / CellMetres) + 9)) + (3 * (int)Math.Floor((z / CellMetres) + 9)) + (int)(3 * pick)) % (HighlandStone.Shapes - HighlandStone.FirstSmall));
    }

    /// <summary>Puts a stone down, so much of its height in the ground, or with its middle so high over it.</summary>
    private void Put(double x, double z, Vector3 size, double sunk, int number, int shape, double turn, double lean, double red, double? middle = null)
    {
        var (height, riseX, riseZ) = drawn.Drawn(x, z);
        var (forth, aside) = (lean * (Chance(number + 1, 6) - 0.5), lean * (Chance(number + 2, 6) - 0.5));
        var turned = Quaternion.CreateFromYawPitchRoll((float)turn, (float)forth, (float)aside);
        // Along the ground's slope, for so it has settled.
        var up = Vector3.Normalize(new Vector3(-riseX, 1, -riseZ));
        var tilt = Vector3.Cross(Vector3.UnitY, up);
        turned = Quaternion.CreateFromAxisAngle(tilt.LengthSquared() > 1e-9f ? Vector3.Normalize(tilt) : Vector3.UnitX, MathF.Asin(Math.Min(tilt.Length(), 1))) * turned;
        var half = size.Y * HighlandStone.HalfHeight(shape);
        // The more it leans, the deeper: else its underside is seen where it is lifted.
        var y = height + (middle ?? (half * (1 - (2 * sunk))) - (0.45 * size.X * (Math.Abs(forth) + Math.Abs(aside))));
        var isBig = size.X > 0.5f;
        var key = ((int)Math.Floor(x / CellMetres), (int)Math.Floor(z / CellMetres), shape, size.X > 1.4f ? 0 : size.X > 0.5f ? 1 : 2, isBig ? HighlandRockClass.Big : HighlandRockClass.Small);
        if (!groups.TryGetValue(key, out var numbers))
        {
            groups[key] = numbers = [];
        }

        var turning = Matrix4x4.CreateFromQuaternion(turned);
        numbers.AddRange(
        [
            turning.M11 * size.X, turning.M21 * size.Y, turning.M31 * size.Z, (float)x,
            turning.M12 * size.X, turning.M22 * size.Y, turning.M32 * size.Z, (float)y,
            turning.M13 * size.X, turning.M23 * size.Y, turning.M33 * size.Z, (float)z,
            (float)Chance(number + 3, 6), (float)red, 1, size.X,
        ]);
        if (size.X > 0.12f)
        {
            rocks.Add(new HighlandRock(x, z, 0.85 * size.X, y + half - height, red > 0.5));
        }
    }
}
