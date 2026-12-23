namespace Gametest.Generators;

/// <summary>
/// What has happened on the ground round the outpost: worn bare where people and wheels go, dark and damp under what stands there, and lush in the lee. Grass and stones keep away from what is worn, as they do everywhere (<see cref="HighlandCover"/>).
/// </summary>
/// <param name="chance">The fields of chance.</param>
public sealed class OutpostHappened(HighlandField chance) : IHighlandHappened
{
    // Half of how far apart a crawler's tracks are, and half of how broad each is.
    private const double Gauge = 1.05;
    private const double TrackHalf = 0.34;

    private static readonly (double X, double Z)[] Way = [.. OutpostPlan.Way.Select(p => (p.XCm / 100.0, p.ZCm / 100.0))];
    private static readonly (double X, double Z)[] PlateWay = [.. OutpostPlan.PlateWay.Select(p => (p.XCm / 100.0, p.ZCm / 100.0))];
    private static readonly (double X, double Z)[] Stood = [.. OutpostPlan.Stands.Select(p => (p.XCm / 100.0, p.ZCm / 100.0)), .. OutpostPlan.Doors.Select(d => ((d.XCm - (80 * d.InX)) / 100.0, (d.ZCm - (80 * d.InZ)) / 100.0)), (33.8, -14.6)];
    private static readonly OutpostArea Plate = OutpostPlan.Plot("plate").On;

    /// <inheritdoc/>
    public HighlandMark At(double x, double z)
    {
        var small = chance.At(x / 5.7, z / 5.7);
        var uneven = (1.4 * (small.X - 0.5)) + (0.5 * (chance.At(z / 1.9, x / 1.9).Y - 0.5));
        var bare = 1.1 * (1 - HighlandGround.Smooth(0.1, 1.9, Yard(x, z) + uneven));
        // Between the slabs it is trodden, but gravel shows and here and there something grows.
        bare = Math.Max(bare, 0.66 * (1 - HighlandGround.Smooth(0.2, 2.4, (OutpostPlan.Yard.From(100 * x, 100 * z) / 100) + uneven)));
        bare = Math.Max(bare, 0.75 * (1 - HighlandGround.Smooth(1.2, 3.2, Math.Min(From(Way, x, z), From(PlateWay, x, z)) + uneven)));
        bare = Math.Max(bare, Ruts(x, z));
        // Where people stand and read, or wait, and before each door.
        foreach (var (standX, standZ) in Stood)
        {
            var away = Math.Sqrt(((x - standX) * (x - standX)) + ((z - standZ) * (z - standZ)));
            bare = Math.Max(bare, 1.05 * (1 - HighlandGround.Smooth(0.9, 2.9, away + uneven)));
        }

        // Out on the land the way is seldom driven, and is lost in the grass.
        bare *= 1 - HighlandGround.Smooth(56, 63, Math.Max(Math.Abs(x), Math.Abs(z)) + (2 * uneven));
        var near = Buildings(x, z);
        // A narrow strip along each house is trodden by nobody; there it grows tall.
        var lush = (1 - HighlandGround.Smooth(0.5, 1.6, near)) * HighlandGround.Smooth(0.15, 0.6, Yard(x, z)) * (0.4 + small.Z);
        return new HighlandMark(Math.Min(bare * (1 - (0.7 * lush)), 1), 0, Math.Min(lush, 1), 0.75 * (1 - HighlandGround.Smooth(-0.1, 1.1, near)));
    }

    /// <summary>
    /// The same with what has happened on the rest of a ground where the outpost is one place among others: for whoever sows grass and lays stones in the match.
    /// </summary>
    /// <param name="rest">What has happened elsewhere.</param>
    /// <param name="middle">The town's middle on that ground, as it is drawn.</param>
    public IHighlandHappened Among(IHighlandHappened rest, (double X, double Z) middle) => new Both(this, rest, middle);

    /// <summary>How deep a crawler's tracks are at a point, 0 to 1.</summary>
    public static double Ruts(double x, double z)
    {
        var way = Track(Way, x, z);
        var plate = Track(PlateWay, x, z);
        return Math.Max(way, plate);

        static double Track((double X, double Z)[] line, double x, double z) =>
            1 - HighlandGround.Smooth(TrackHalf - 0.1, TrackHalf + 0.18, Math.Abs(From(line, x, z) - Gauge));
    }

    /// <summary>How far a point is from the yard's slabs, in metres; 0 on them.</summary>
    public static double Yard(double x, double z) => Math.Min(OutpostPlan.Laid.Min(a => a.From(100 * x, 100 * z)), Plate.From(100 * x, 100 * z)) / 100;

    /// <summary>How far a point is from the nearest house, in metres; 0 within it.</summary>
    public static double Buildings(double x, double z) => OutpostPlan.Solids.Where(s => s.HighCm > 200 && s.On.WideCm > 60).Min(s => s.On.From(100 * x, 100 * z)) / 100;

    /// <summary>The marks as the bytes of a texture, for the ground's shader: see <see cref="HighlandMarks"/>, whose sides and channels these have.</summary>
    public byte[] Bytes()
    {
        const int size = HighlandMarks.Size;
        var bytes = new byte[4 * size * size];
        Parallel.For(0, size, row =>
        {
            for (var column = 0; column < size; column++)
            {
                var mark = At((((column + 0.5) / size) - 0.5) * 2 * HighlandMarks.HalfMetres, (((row + 0.5) / size) - 0.5) * 2 * HighlandMarks.HalfMetres);
                var at = 4 * ((row * size) + column);
                (bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]) = (Byte(mark.Bare), Byte(mark.Burnt), Byte(mark.Lush), Byte(mark.Dark));
            }
        });
        return bytes;
    }

    /// <summary>How far a point is from a line of points.</summary>
    internal static double From((double X, double Z)[] line, double x, double z)
    {
        var least = double.PositiveInfinity;
        for (var i = 0; i + 1 < line.Length; i++)
        {
            var (ax, az, bx, bz) = (line[i].X, line[i].Z, line[i + 1].X, line[i + 1].Z);
            var share = Math.Clamp((((x - ax) * (bx - ax)) + ((z - az) * (bz - az))) / (((bx - ax) * (bx - ax)) + ((bz - az) * (bz - az))), 0, 1);
            var (dx, dz) = (x - ax - (share * (bx - ax)), z - az - (share * (bz - az)));
            least = Math.Min(least, Math.Sqrt((dx * dx) + (dz * dz)));
        }

        return least;
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);

    private sealed class Both(OutpostHappened outpost, IHighlandHappened rest, (double X, double Z) middle) : IHighlandHappened
    {
        public HighlandMark At(double x, double z)
        {
            var there = rest.At(x, z);
            var (dx, dz) = (x - middle.X, z - middle.Z);
            // Out there nothing of the outpost's is left.
            if (Math.Max(Math.Abs(dx), Math.Abs(dz)) > HighlandMarks.HalfMetres)
            {
                return there;
            }

            var here = outpost.At(dx, dz);
            return new HighlandMark(Math.Max(there.Bare, here.Bare), Math.Max(there.Burnt, here.Burnt), Math.Max(there.Lush, here.Lush), Math.Max(there.Dark, here.Dark));
        }
    }
}
