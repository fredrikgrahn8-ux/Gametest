namespace Gametest.Generators;

/// <summary>
/// A place that is built on the match's ground besides the silo, as the outpost: what grows and lies there of itself keeps out of what is built, and shows what has happened round it. Lengths are in metres on the ground
/// as it is drawn, x east and z north.
/// </summary>
/// <param name="Middle">Its middle.</param>
/// <param name="Reach">So far from the middle, along x and along z, there is anything of it.</param>
/// <param name="Away">How far a point is from the nearest that is built or laid there; 0 or less on it. It is asked only within reach, and by many threads at once.</param>
/// <param name="Happened">What has happened round it, from its own middle; null when nothing has.</param>
public sealed record LandPlace((double X, double Z) Middle, double Reach, Func<double, double, double> Away, IHighlandHappened? Happened = null)
{
    /// <summary>Whether one treads on something hard there that people have laid, and not on the ground itself; null when nothing is laid. In drawn coordinates, and asked only within reach.</summary>
    public Func<double, double, bool>? IsHard { get; init; }

    /// <summary>Whether something that is so large has room at a point, as far as this place goes.</summary>
    internal bool HasRoom(double x, double z, double reach) => !IsNear(x, z, reach) || Away(x, z) > reach;

    /// <summary>What has happened on a ground, with what has happened round this place too.</summary>
    /// <param name="rest">What has happened elsewhere.</param>
    public IHighlandHappened Among(IHighlandHappened rest) => Happened is null ? rest : new Both(this, Happened, rest);

    /// <summary>What has happened round it as the bytes of a texture, with the sides and the channels of <see cref="HighlandMarks"/>; null when nothing has.</summary>
    public byte[]? Bytes()
    {
        if (Happened is null)
        {
            return null;
        }

        const int size = HighlandMarks.Size;
        var bytes = new byte[4 * size * size];
        static double From(int i) => (((i + 0.5) / size) - 0.5) * 2 * HighlandMarks.HalfMetres;
        Parallel.For(0, size, row =>
        {
            for (var column = 0; column < size; column++)
            {
                var (x, z) = (From(column), From(row));
                if (Math.Max(Math.Abs(x), Math.Abs(z)) <= Reach)
                {
                    var (mark, at) = (Happened.At(x, z), 4 * ((row * size) + column));
                    (bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]) = (Byte(mark.Bare), Byte(mark.Burnt), Byte(mark.Lush), Byte(mark.Dark));
                }
            }
        });
        return bytes;
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);

    /// <summary>Whether a foot comes down on something hard that belongs to this place.</summary>
    internal bool IsLaidAt(double x, double z) => IsHard is not null && IsNear(x, z, 0) && IsHard(x, z);

    private bool IsNear(double x, double z, double reach) => Math.Max(Math.Abs(x - Middle.X), Math.Abs(z - Middle.Z)) <= Reach + reach;

    private sealed class Both(LandPlace place, IHighlandHappened own, IHighlandHappened rest) : IHighlandHappened
    {
        public HighlandMark At(double x, double z)
        {
            var there = rest.At(x, z);
            if (!place.IsNear(x, z, 0))
            {
                return there;
            }

            var here = own.At(x - place.Middle.X, z - place.Middle.Z);
            return new HighlandMark(Math.Max(there.Bare, here.Bare), Math.Max(there.Burnt, here.Burnt), Math.Max(there.Lush, here.Lush), Math.Max(there.Dark, here.Dark));
        }
    }
}
