namespace Gametest.Generators;

/// <summary>
/// Walls of hard rock that stand up out of the plain beyond the rules' ground. The giant pulls the ground open once each time that the world has gone round it, always the same way; what came up in the cracks was harder than
/// what it came up through, and stands where that has blown away. So they all run across the way to the giant, one behind the other, and are broken off where they were thin.
/// </summary>
/// <remarks>Nobody comes there: all of it lies outside the rules' ground, or more than a little under it.</remarks>
public sealed class LandDykes
{
    /// <summary>Nearer the rules' ground than this there is none.</summary>
    public const double Clear = 45;

    // A row of points at least so often along it.
    private const double Along = 9;
    private static readonly double[] Across = [-1, -0.7, -0.44, -0.27, -0.17, -0.11, -0.075, 0, 0.075, 0.11, 0.17, 0.27, 0.44, 0.7, 1];

    private readonly LandBeyond beyond;
    private readonly double edge;
    private readonly FastNoiseLite noise;

    /// <summary>The walls round a ground.</summary>
    /// <param name="beyond">What they stand on.</param>
    /// <param name="half">So far from the middle the rules' ground ends.</param>
    /// <param name="seed">Its seed.</param>
    public LandDykes(LandBeyond beyond, double half, int seed)
    {
        (this.beyond, edge) = (beyond, half);
        noise = new FastNoiseLite(seed + 611);
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFractalType(FastNoiseLite.FractalType.FBm);
        noise.SetFractalOctaves(3);
        noise.SetFrequency(1);
        var walls = Walls().Select(w => (Wall: w, Stands: Stands(w.Own, w.Half).ToArray())).ToArray();
        Patches = [.. walls.AsParallel().AsOrdered().Select(w => Wall(w.Wall, w.Stands))];
        // Where two walls' sheets meet, the higher of them is what is seen.
        var ends = walls.Select(w => (w.Wall.X, w.Wall.Z, Reach: w.Wall.Half + w.Wall.Wide)).ToArray();
        Blocks = LandRock.Pieces(walls.SelectMany(w => Fallen(w.Wall, w.Stands)), Seen, 0.45);

        double Seen(double x, double z) => Patches.Where((_, i) => Math.Max(Math.Abs(ends[i].X - x), Math.Abs(ends[i].Z - z)) < ends[i].Reach + 20).Select(p => LandRock.Top(p, x, z) ?? double.MinValue).Append(beyond.Drawn(x, z).Height).Max();
    }

    /// <summary>The pieces, which are drawn as the ground beyond is.</summary>
    public IReadOnlyList<HighlandPatch> Patches { get; }

    /// <summary>What has broken off them and lies at their feet.</summary>
    public HighlandPatch Blocks { get; }

    /// <summary>The way that they run, east and north.</summary>
    internal static (double X, double Z) Way { get; } = (LandBeyond.ToGiant.Z, -LandBeyond.ToGiant.X);

    /// <summary>Where each stands: its middle, half its length, how high it is at the most, half the breadth of all that has fallen from it, and its number.</summary>
    internal IEnumerable<(double X, double Z, double Half, double High, double Wide, int Own)> Walls()
    {
        // In lines, so far from each other, and each line broken into pieces.
        const double lines = 330;
        const double pieces = 760;
        for (var i = -13; i <= 13; i++)
        {
            for (var k = -8; k <= 8; k++)
            {
                double Chance(int row) => HighlandStone.Chance((((i + 20) * 64) + k + 20) * 8 + row, 431);
                var (off, on) = ((lines * (i + (0.5 * (Chance(0) - 0.5)))) - 400, pieces * (k + (0.5 * (Chance(1) - 0.5))));
                var (x, z) = ((off * -Way.Z) + (on * Way.X), (off * Way.X) + (on * Way.Z));
                var half = 150 + (260 * Chance(2));
                var high = 34 + (64 * Chance(3) * Chance(4)) + (half / 14);
                const double talus = 1.5;
                var out_ = Math.Max(Math.Abs(x), Math.Abs(z)) - edge;
                var free = out_ - (((half * 1.08) + (talus * high) + 16) * 0.8);
                if (Chance(5) < 0.36 || free < Clear || out_ > 1700 || !IsOnLand(x, z, half) || !IsClear(x, z, half))
                {
                    continue;
                }

                yield return (x, z, half, high, talus * high, ((i + 20) * 64) + k + 20);
            }
        }
    }

    private bool IsOnLand(double x, double z, double half) => new[] { -1.0, 0, 1 }.All(s => beyond.Height(x + (s * half * Way.X), z + (s * half * Way.Z)) is > 6 and < 150);

    // What has come down from above is to be seen for itself.
    // And between the wheel and the way that one walks home by there is nothing.
    private static bool IsClear(double x, double z, double half) =>
        Math.Sqrt(Math.Pow(x + 2300, 2) + Math.Pow(z - 330, 2)) > 210 + half && Math.Sqrt(Math.Pow(x + 2590, 2) + Math.Pow(z - 390, 2)) > 190 + half && Math.Sqrt(Math.Pow(x + 2400, 2) + Math.Pow(z - 1960, 2)) > 170 + half && Math.Sqrt(Math.Pow(x + 420, 2) + Math.Pow(z + 2360, 2)) > 120 + half;

    /// <summary>A wall is not one thing: it has cracked across, and each piece stands by itself, is as high as it is, leans a little, and some have fallen.</summary>
    private static IEnumerable<Stand> Stands(int own, double half)
    {
        var from = -half;
        for (var i = 0; from < half; i++)
        {
            double Chance(int row) => HighlandStone.Chance((((own * 64) + i) * 8) + row, 443);
            var to = Math.Min(from + 15 + (85 * Chance(0) * Chance(0)), half);
            to = half - to < 12 ? half : to;
            var hasFallen = Chance(2) < 0.19;
            yield return new Stand(from, to, hasFallen ? 0.1 + (0.2 * Chance(3)) : 0.6 + (0.44 * Chance(3)), 0.22 * (Chance(4) - 0.5), 0.7 + (0.75 * Chance(5)), hasFallen, (own * 64) + i);
            from = to;
        }
    }

    private HighlandPatch Wall((double X, double Z, double Half, double High, double Wide, int Own) one, Stand[] stands)
    {
        // Two rows close to each other where one piece ends and the next begins, for the step between them is upright.
        var rows = stands.SelectMany(s =>
        {
            var count = 1 + (int)Math.Ceiling((s.To - s.From) / Along);
            return Enumerable.Range(0, count + 1).Select(i => (Stand: s, On: s.From + 0.5 + ((s.To - s.From - 1) * i / count)));
        }).ToArray();
        return LandRock.Sheet(rows.Length - 1, Across.Length, (row, column) => At(one, stands, rows[row].Stand, rows[row].On, Across[column]), 0.45, 0.75);
    }

    /// <summary>A place on a wall: so far along it, and aside from its middle in shares of its breadth.</summary>
    private Vec At((double X, double Z, double Half, double High, double Wide, int Own) one, Stand[] stands, Stand stand, double on, double side)
    {
        var (own, s, off) = (one.X + (3 * one.Z), on / one.Half, Math.Abs(side));
        // It winds a little, its two sides are not alike, and no piece is as thick as the next.
        var winds = 14 * noise.GetNoise((float)(on / 160), (float)(own / 97));
        var thick = 1 + ((stand.Thick - 1) * (1 - HighlandGround.Smooth(0.11, 0.27, off)));
        var across = (side * one.Wide * thick) + (winds * (1 - (side * side))) + (0.04 * one.Wide * noise.GetNoise((float)(on / 23), (float)(own + side)) * (1 - off));
        var (x, z) = (one.X + (on * Way.X) - (across * Way.Z), one.Z + (on * Way.Z) + (across * Way.X));
        var ends = HighlandGround.Smooth(1, 0.82, Math.Abs(s));
        var leans = 1 + (stand.Leans * ((2 * (on - stand.From) / (stand.To - stand.From)) - 1));
        var top = one.High * ends * stand.High * (leans + (0.07 * noise.GetNoise((float)(on / 7), (float)own)));
        var wall = 1 - HighlandGround.Smooth(0.07, 0.13, off);
        // More has come down where a piece has fallen.
        var fallen = stands.Where(f => f.HasFallen).Select(f => 1 - HighlandGround.Smooth(0, 16, Math.Max(f.From - on, on - f.To))).DefaultIfEmpty(0).Max();
        var talus = (0.24 + (0.12 * fallen)) * Math.Pow(1 - Math.Min(off, 1), 1.6) * ends * one.High * (0.75 + (0.5 * noise.GetNoise((float)(on / 34), (float)(own - (side * 2)))));
        var lift = Math.Max(top * wall, talus * (1 - wall));
        // Its border lies a little under the ground, whose own cells are large there.
        return new Vec(x, beyond.Drawn(x, z).Height + lift - (9 * HighlandGround.Smooth(0.75, 1, Math.Max(off, Math.Abs(s)))), z);
    }

    /// <summary>The blocks at a wall's foot: many where a piece of it has fallen, the largest nearest, and one here and there else.</summary>
    private IEnumerable<(Vec Middle, Vec A, Vec B, Vec C, int Own)> Fallen((double X, double Z, double Half, double High, double Wide, int Own) one, Stand[] stands)
    {
        foreach (var stand in stands.Where(s => Math.Max(Math.Abs(s.From), Math.Abs(s.To)) < 0.93 * one.Half))
        {
            double Of(int row) => HighlandStone.Chance((stand.Own * 8) + row, 449);
            var count = stand.HasFallen ? 3 + (int)(6 * Of(0)) : (int)(1.5 * Of(0));
            for (var i = 0; i < count; i++)
            {
                double Chance(int row) => HighlandStone.Chance((((stand.Own * 16) + i) * 16) + row, 449);
                var out_ = Chance(0) * Chance(1);
                var side = (Chance(2) < 0.5 ? -1 : 1) * (0.17 + (0.62 * out_));
                var size = Math.Clamp(one.High * (0.04 + (0.1 * Chance(3))) * (1.2 - out_), 1.6, 8);
                var foot = At(one, stands, stand, stand.From + ((stand.To - stand.From) * Chance(4)), side);
                var (sin, cos) = Math.SinCos(2 * Math.PI * Chance(5));
                var up = new Vec(0.9 * (Chance(6) - 0.5), 1, 0.9 * (Chance(7) - 0.5)).Unit();
                var a = new Vec(cos, 0, sin).Cross(up).Unit();
                yield return (foot + (up * (0.25 * size)), a * (size * (0.5 + (0.45 * Chance(8)))), up * (size * (0.35 + (0.35 * Chance(9)))), a.Cross(up) * (size * (0.4 + (0.3 * Chance(10)))), (stand.Own * 16) + i);
            }
        }
    }

    /// <summary>A piece of a wall between two cracks.</summary>
    /// <param name="From">Where along the wall it begins.</param>
    /// <param name="To">Where it ends.</param>
    /// <param name="High">How high it is, of the wall's own height.</param>
    /// <param name="Leans">How much higher its one end is than its other.</param>
    /// <param name="Thick">How thick it is, where 1 is as the wall.</param>
    /// <param name="HasFallen">Whether it is only a stump.</param>
    /// <param name="Own">Its number.</param>
    private sealed record Stand(double From, double To, double High, double Leans, double Thick, bool HasFallen, int Own);
}
