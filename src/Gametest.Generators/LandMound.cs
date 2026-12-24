namespace Gametest.Generators;

/// <summary>
/// The earth round the great ring (<see cref="LandWrecks"/>). It came down on its edge, from the west: the ground was cut open along it and thrown out to both sides, the most to the east. So the bank is steep where the
/// ring tore it off and falls slowly on the other side, it is higher in one place than in the next, and what lay deepest came up last: slabs of the rock below stand on edge along its crest.
/// </summary>
/// <remarks>Nobody comes there: it lies outside the rules' ground.</remarks>
public static class LandMound
{
    // Where the ring stands; half the length and half the breadth of the sheet that the bank is part of; and how far from the ring it was torn off, and is highest.
    private const double X = -2590;
    private const double Z = 390;
    private const double HalfLong = 230;
    private const double HalfWide = 140;
    private const double Torn = 17;
    private const double Crest = 25;
    private static readonly Vec Way = new Vec(-0.18, 0, 1).Unit();

    /// <summary>The bank, and the slabs in it.</summary>
    /// <param name="beyond">What it lies on.</param>
    /// <param name="seed">Its seed.</param>
    public static IReadOnlyList<HighlandPatch> Build(LandBeyond beyond, int seed)
    {
        ArgumentNullException.ThrowIfNull(beyond);
        var noise = new FastNoiseLite(seed + 617);
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFractalType(FastNoiseLite.FractalType.FBm);
        noise.SetFractalOctaves(4);
        noise.SetFrequency(1);
        const int along = 108;
        const int across = 72;
        Vec At(double on, double off, double lift) => new(X + (on * Way.X) - (off * Way.Z), beyond.Drawn(X + (on * Way.X) - (off * Way.Z), Z + (on * Way.Z) + (off * Way.X)).Height + lift, Z + (on * Way.Z) + (off * Way.X));
        var bank = LandRock.Sheet(along, across + 1, (row, column) =>
        {
            var (on, off) = (HalfLong * ((2.0 * row / along) - 1), HalfWide * ((2.0 * column / across) - 1));
            var brim = Math.Max(Math.Abs(on) / HalfLong, Math.Abs(off) / HalfWide);
            return At(on, off, Lift(noise, on, off) - (8 * HighlandGround.Smooth(0.7, 1, brim)));
        }, 0.12, 0.6);
        return [bank, LandRock.Pieces(Slabs().Select(s => (At(s.On, s.Off, Lift(noise, s.On, s.Off) + s.Lift), s.A, s.B, s.C, s.Own)), (x, z) => Math.Max(LandRock.Top(bank, x, z) ?? double.MinValue, beyond.Drawn(x, z).Height), 0.16)];
    }

    /// <summary>How high the bank is over the ground, at so much along the ring and so far aside from it; to the east that is less than nothing.</summary>
    private static double Lift(FastNoiseLite noise, double on, double off)
    {
        var rough = noise.GetNoise((float)(on / 38), (float)(off / 38));
        var fine = noise.GetNoise((float)(on / 11), (float)((off / 11) + 90));
        var lies = 1 - HighlandGround.Smooth(95, 205, Math.Abs(on) + (45 * rough));
        // In heaps, one after the other, with rifts between them.
        var heaps = 0.5 + (0.6 * HighlandGround.Smooth(-0.35, 0.35, noise.GetNoise((float)(on / 64), off < 0 ? 7 : 19)));
        var aside = Math.Abs(off) + (9 * noise.GetNoise((float)(on / 75), (float)((off / 75) + 40)));
        var form = HighlandGround.Smooth(Torn, Crest, aside) * Math.Pow(1 - HighlandGround.Smooth(Crest, 105, aside), 1.4);
        var high = off < 0 ? 27 : 15;
        return (lies * form * heaps * high * (1 + (0.22 * fine))) - (lies * 5 * (1 - HighlandGround.Smooth(6, Torn, aside)));
    }

    /// <summary>Slabs that stand on edge along the crest, leaning out from the ring, and some that have slid down on the outer side.</summary>
    private static IEnumerable<(double On, double Off, double Lift, Vec A, Vec B, Vec C, int Own)> Slabs()
    {
        for (var i = 0; i < 44; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 16) + row, 461);
            var side = Chance(0) < 0.66 ? -1 : 1;
            var on = 290 * (Chance(1) - 0.5);
            var hasSlid = Chance(2) < 0.35;
            var off = side * (hasSlid ? 42 + (38 * Chance(3)) : Crest + (8 * (Chance(3) - 0.3)));
            var (tall, wide, thick) = (3 + (6 * Chance(4) * Chance(4)), 4 + (7 * Chance(5)), 0.7 + Chance(6));
            var turn = 0.9 * (Chance(7) - 0.5);
            var run = new Vec((Way.X * Math.Cos(turn)) - (Way.Z * Math.Sin(turn)), 0.3 * (Chance(8) - 0.5), (Way.Z * Math.Cos(turn)) + (Way.X * Math.Sin(turn))).Unit();
            var away = new Vec(-Way.Z * side, 0, Way.X * side);
            var leans = hasSlid ? 1.6 + Chance(9) : 0.25 + (0.7 * Chance(9));
            var up = (new Vec(0, 1, 0) + (away * leans)).Unit();
            var flat = run.Cross(up).Unit();
            yield return (on, off, hasSlid ? 0.6 * thick : 0.55 * tall, up * tall, run * (wide / 2), flat * thick, i);
        }
    }
}
