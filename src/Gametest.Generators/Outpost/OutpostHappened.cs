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
    private static readonly (double X, double Z)[] Stood = [.. OutpostPlan.Stands.Select(p => (p.XCm / 100.0, p.ZCm / 100.0)), .. OutpostPlan.Doors.Select(d => ((d.XCm - (80 * d.InX)) / 100.0, (d.ZCm - (80 * d.InZ)) / 100.0)), (29.4, -12.5)];

    // Where people go from door to door, and nobody has laid anything.
    private static readonly (double X, double Z)[][] Trodden =
    [
        [(9.4, -9), (11.2, -1.5), (13.4, 6.8)], [(15.4, -17.6), (17.6, -21.4), (20.5, -26)], [(20.6, 0.4), (18.4, 3.6), (16.4, 7)], [(-9, -9), (-11.5, -2), (-13.6, 7)], [(-17, -9), (-17.6, -1), (-19.6, 4)], [(26, 2), (30, -4), (30.4, -12.6)],
        [(20.6, 5), (28.5, 6)], [(4, 18), (7, 27), (-4, 30), (-16, 27), (-17, 14)],
        // Round the bunk's back to the bank.
        [(19.6, 23), (18.2, 26.6), (14, 27.2), (10.8, 27.6)],
    ];

    // The evening's own ways, straight over whatever lies there: from the one place to the next.
    private static readonly (double X, double Z)[][] Walked =
    [
        [(23, -15), (30, -15), (20.4, -13.4), (-15, -20), (54, -24)], [(54, -24), (-5, 15), (30, -15)], [(36, -1), (21.1, 1), (-5, 15), (6, 9), (10, 28)],
    ];

    // Along what lies covered in the ground: there everybody goes, and beside the lids as often as on them.
    private static readonly (double X, double Z)[][] Covered = [[(9.2, -9.4), (13.6, 7.2)], [.. OutpostForm.BankWay.Select(p => ((double)p.X, (double)p.Y))]];

    // Where crawlers swung in to the counter's scale and out again, before the pad had grown so far; and a short cut to the bunk's back.
    private static readonly (double X, double Z)[] OldWay = [(19.5, -11.5), (15.2, -6.4), (12.2, -0.4), (8.2, 4.4), (3.6, 7.6)];
    private static readonly (double X, double Z)[] BackWay = [(20.6, -6), (23.4, 1.5), (22.6, 12), (19.4, 22)];

    // Where engines have burned against the ground, how far round, and how much: under the lander's four corners, where years of rain have washed it, and where others have come down since.
    internal static readonly (double X, double Z, double Far, double Much)[] Blasts =
    [
        (-15.2, 17.4, 4.4, 0.2), (4.2, 17.4, 4.2, 0.2), (-15.2, 24.4, 4.8, 0.2), (4.2, 24.4, 4.8, 0.2), (36, 7.2, 6.5, 0.7),
    ];
    private static readonly OutpostArea Plate = OutpostPlan.Plot("plate").On;

    /// <inheritdoc/>
    public HighlandMark At(double x, double z)
    {
        var small = chance.At(x / 5.7, z / 5.7);
        var uneven = (1.4 * (small.X - 0.5)) + (0.5 * (chance.At(z / 1.9, x / 1.9).Y - 0.5));
        var bare = 1.1 * (1 - HighlandGround.Smooth(0.1, 1.2, Yard(x, z) + (1.5 * uneven)));
        // Beside the pad it is trodden, but not everywhere: gravel shows, and between the ways something grows.
        var often = chance.At(x / 13, z / 13).Z + (0.7 * (small.Z - 0.5));
        bare = Math.Max(bare, (0.12 + (0.44 * HighlandGround.Smooth(0.35, 0.75, often))) * (1 - HighlandGround.Smooth(0.2, 2.4, (OutpostPlan.Yard.From(100 * x, 100 * z) / 100) + uneven)));
        bare = Math.Max(bare, 0.75 * (1 - HighlandGround.Smooth(1.2, 3.2, Math.Min(From(Way, x, z), From(PlateWay, x, z)) + uneven)));
        // Nothing grows through what was poured; but over its rim it comes in, where no feet go.
        bare = IsPoured(x, z, uneven) ? 1 : bare;
        bare = Math.Max(bare, Ruts(x, z));
        // What was driven before is pressed down still, and grows over from its middle.
        bare = Math.Max(bare, (0.62 + (0.45 * small.Y)) * Math.Max(Track(OldWay, x, z), Track(BackWay, x, z)));
        bare = Math.Max(bare, 1.1 * (1 - HighlandGround.Smooth(0.45, 1.15, Trodden.Min(t => From(t, x, z)) + (0.3 * uneven))));
        bare = Math.Max(bare, 1.05 * (1 - HighlandGround.Smooth(0.55, 1.9, Covered.Min(t => From(t, x, z)) + (0.9 * uneven))));
        // Where people stand and read, or wait, and before each door.
        var stood = 0.0;
        foreach (var (standX, standZ) in Stood)
        {
            var away = Math.Sqrt(((x - standX) * (x - standX)) + ((z - standZ) * (z - standZ)));
            stood = Math.Max(stood, 1.05 * (1 - HighlandGround.Smooth(0.9, 2.9, away + uneven)));
        }

        bare = Math.Max(bare, stood);

        // Out on the land the way is seldom driven, and is lost in the grass.
        bare *= 1 - HighlandGround.Smooth(56, 63, Math.Max(Math.Abs(x), Math.Abs(z)) + (2 * uneven));
        var near = Buildings(x, z);
        // Along each wall is a strip that was dug up when it was laid, and where water drips; nothing has grown there since. Outside that nobody treads but who goes in, and it grows tall.
        bare = Math.Max(bare, 1.05 * (1 - HighlandGround.Smooth(0.45, 1.0, near + (0.35 * uneven))));
        var lush = (1 - HighlandGround.Smooth(0.9, 2.0, near)) * HighlandGround.Smooth(0.55, 1.1, near) * HighlandGround.Smooth(0.15, 0.6, Yard(x, z)) * (0.4 + small.Z) * (1 - Math.Min(stood, 1));
        return new HighlandMark(Math.Min(bare * (1 - (0.7 * lush)), 1), Burnt(x, z), Math.Min(lush, 1), 0.75 * (1 - HighlandGround.Smooth(-0.1, 1.1, near)));
    }

    /// <summary>
    /// The same with what has happened on the rest of a ground where the outpost is one place among others: for whoever sows grass and lays stones in the match.
    /// </summary>
    /// <param name="rest">What has happened elsewhere.</param>
    /// <param name="middle">The town's middle on that ground, as it is drawn.</param>
    public IHighlandHappened Among(IHighlandHappened rest, (double X, double Z) middle) => new Both(this, rest, middle);

    /// <summary>How far it is to the nearest line that anybody walks or drives along, in metres.</summary>
    internal static double Feet(double x, double z) =>
        Math.Min(Math.Min(Walked.Min(t => From(t, x, z)), Trodden.Min(t => From(t, x, z))), Math.Min(Covered.Min(t => From(t, x, z)), Math.Min(From(Way, x, z), From(PlateWay, x, z)) - 1));

    private static bool IsPoured(double x, double z, double uneven)
    {
        var within = OutpostForm.WithinPad((float)x, (float)z);
        return within > -0.1f && (within > 0.3 + (0.3 * uneven) || Feet(x, z) < 0.6);
    }

    /// <summary>How burnt it is there: most in the middle, and out from that in streaks, the way the gas went.</summary>
    private double Burnt(double x, double z)
    {
        var most = 0.0;
        foreach (var (middleX, middleZ, far, much) in Blasts)
        {
            var (dx, dz) = (x - middleX, z - middleZ);
            var away = Math.Sqrt((dx * dx) + (dz * dz)) / far;
            if (away < 1.6)
            {
                var streaks = chance.At((Math.Atan2(dz, dx) * 0.8) + far, away * 0.12).X - 0.5;
                most = Math.Max(most, much * (1 - HighlandGround.Smooth(0.25, 1.05, away - (0.9 * streaks))));
            }
        }

        return most;
    }

    /// <summary>How deep a crawler's tracks are at a point, 0 to 1.</summary>
    public static double Ruts(double x, double z)
    {
        var way = Track(Way, x, z);
        var plate = Track(PlateWay, x, z);
        return Math.Max(way, plate);
    }

    /// <summary>The same for one line that crawlers have taken.</summary>
    private static double Track((double X, double Z)[] line, double x, double z) =>
        1 - HighlandGround.Smooth(TrackHalf - 0.1, TrackHalf + 0.18, Math.Abs(From(line, x, z) - Gauge));

    /// <summary>How far a point is from the yard's slabs, in metres; 0 on them.</summary>
    public static double Yard(double x, double z) => Math.Min(OutpostPlan.Laid.Min(a => a.From(100 * x, 100 * z)), Plate.From(100 * x, 100 * z)) / 100;

    /// <summary>How far a point is from the nearest house, in metres; 0 within it.</summary>
    public static double Buildings(double x, double z) => OutpostPlan.Solids.Where(s => s.HighCm > 200 && (s.Of == "wall" || Math.Max(s.On.WideCm, s.On.DeepCm) > 60)).Min(s => s.On.From(100 * x, 100 * z)) / 100;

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
