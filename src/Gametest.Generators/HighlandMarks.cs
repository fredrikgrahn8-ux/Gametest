namespace Gametest.Generators;

/// <summary>What has happened at a point of the highland place, each 0 to 1.</summary>
/// <param name="Bare">How much wheels and feet have worn away of what grew there.</param>
/// <param name="Burnt">How much a torch's slag has burnt it.</param>
/// <param name="Lush">How much better it grows there than elsewhere, since nobody treads there and something stands against the wind.</param>
/// <param name="Dark">How much of the sky something low that lies there takes away.</param>
public readonly record struct HighlandMark(double Bare, double Burnt, double Lush, double Dark);

/// <summary>
/// A map of what has happened in the highland place, for the ground's own surface and for what grows on it: two old wheel tracks
/// (<see cref="HighlandTracks"/>), trodden earth at the hatch, along the silo and round the crates, burnt earth under the two holes, and grass that is left in peace round
/// the silo's feet. What lies on the ground is laid in afterwards, by <see cref="Lay"/>.
/// </summary>
public sealed class HighlandMarks : IHighlandHappened
{
    /// <summary>Points along each side.</summary>
    public const int Size = 1024;

    /// <summary>Half the side, in metres; beyond that nothing has happened.</summary>
    public const double HalfMetres = 64;

    private const double Metres = 2 * HalfMetres / Size;
    private const int Channels = 4;

    private readonly float[] marks = new float[Size * Size * Channels];
    private readonly HighlandField chance;
    private readonly HighlandYard yard;

    /// <summary>The marks of a place with these fields of chance.</summary>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="yard">The silo that it is round.</param>
    public HighlandMarks(HighlandField chance, HighlandYard yard)
    {
        ArgumentNullException.ThrowIfNull(yard);
        (this.chance, this.yard) = (chance, yard);
        if (yard.IsDrivenTo)
        {
            DrawTracks();
            DrawWay();
            DrawSteps();
        }

        DrawStead();
        DrawTrails();
    }

    /// <summary>Four bytes a point, row by row from the south-west: bare, burnt, lush and dark.</summary>
    public byte[] Bytes()
    {
        var bytes = new byte[marks.Length];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)Math.Round(Math.Clamp(marks[i], 0, 1) * 255);
        }

        return bytes;
    }

    /// <summary>What has happened at a point, read between the map's points as the shader reads it.</summary>
    public HighlandMark At(double x, double z)
    {
        var (column, row) = (((x + HalfMetres) / Metres) - 0.5, ((z + HalfMetres) / Metres) - 0.5);
        if (column < 0 || row < 0 || column >= Size - 1 || row >= Size - 1)
        {
            return default;
        }

        var (i, j) = ((int)column, (int)row);
        var (s, t) = (column - i, row - j);
        double Of(int channel) =>
            (((marks[Index(i, j) + channel] * (1 - s)) + (marks[Index(i + 1, j) + channel] * s)) * (1 - t))
            + (((marks[Index(i, j + 1) + channel] * (1 - s)) + (marks[Index(i + 1, j + 1) + channel] * s)) * t);
        return new HighlandMark(Of(0), Of(1), Of(2), Of(3));
    }

    /// <summary>Lays something on the ground: it is dark under it and close round it, and grass is left in peace at its foot.</summary>
    /// <param name="x">Its middle.</param>
    /// <param name="z">Its middle.</param>
    /// <param name="reach">How far out it reaches, in metres.</param>
    /// <param name="dark">How much of the sky it takes away.</param>
    public void Lay(double x, double z, double reach, double dark) => Each(x, z, reach * 1.9 + 0.1, (px, pz, at) =>
    {
        var away = Math.Sqrt(((px - x) * (px - x)) + ((pz - z) * (pz - z))) / reach;
        Raise(at + 3, dark * (1 - HighlandGround.Smooth(0.6, 1.8, away)));
        Raise(at + 2, 0.8 * (1 - HighlandGround.Smooth(1.1, 1.8, away)));
    });

    private static int Index(int column, int row) => Channels * ((row * Size) + column);

    private void Raise(int at, double to) => marks[at] = Math.Max(marks[at], (float)to);

    /// <summary>Goes through the map's points within a square round a point.</summary>
    private static void Each(double x, double z, double reach, Action<double, double, int> draw)
    {
        int Clamped(double metres) => Math.Clamp((int)((metres + HalfMetres) / Metres), 0, Size - 1);
        for (var row = Clamped(z - reach); row <= Clamped(z + reach); row++)
        {
            for (var column = Clamped(x - reach); column <= Clamped(x + reach); column++)
            {
                draw(((column + 0.5) * Metres) - HalfMetres, ((row + 0.5) * Metres) - HalfMetres, Index(column, row));
            }
        }
    }

    private void DrawTracks()
    {
        var nearest = new Dictionary<int, (double X, double Z)>();
        foreach (var (x, z) in HighlandTracks.Along)
        {
            Each(x, z, 1.7, (px, pz, at) => nearest[at] = (px, pz));
        }

        Parallel.ForEach(nearest, one =>
        {
            var (at, (x, z)) = one;
            var (away, share) = HighlandTracks.From(x, z);
            // Nobody has driven here for a while: whole stretches are half grown over, and the ends run out in the steppe.
            var broad = chance.At(x / 19, z / 19);
            var small = chance.At(z / 3.1, x / 3.1);
            var left = HighlandGround.Smooth(0, 0.12, share) * (1 - HighlandGround.Smooth(0.86, 1, share));
            var worn = left * Math.Clamp(0.66 + (2.1 * (broad.X - 0.5)) + (0.9 * (small.Y - 0.5)), 0.12, 1);
            var edge = 0.09 * (small.Z - 0.5);
            var wheel = 1 - HighlandGround.Smooth(HighlandTracks.HalfWheel - 0.09, HighlandTracks.HalfWheel + 0.13, Math.Abs(away - HighlandTracks.HalfGauge) + edge);
            Raise(at, worn * wheel);
            // Between the wheels it is spared, and gets what the wheels press aside.
            Raise(at + 2, 0.7 * left * (1 - HighlandGround.Smooth(0.35, 0.7, away)));
        });
    }

    /// <summary>The old way over the plain, as far as the map goes; the ground's shader draws the rest of it. Fewer have gone there, and most of it is grown over.</summary>
    private void DrawWay()
    {
        for (var share = 0.0; HighlandWay.At(share, 0) is var (x, z) && x > -HalfMetres; share += 0.0015)
        {
            Each(x, z, 1.6, (px, pz, at) =>
            {
                var (away, along) = HighlandWay.From(px, pz);
                if (away > 1.6)
                {
                    return;
                }

                var small = chance.At(pz / 3.1, px / 3.1);
                var left = HighlandGround.Smooth(0, 0.03, along) * Math.Clamp(0.36 + (1.3 * (chance.At(px / 19, pz / 19).X - 0.5)) + (0.8 * (small.Y - 0.5)), 0.1, 0.7);
                Raise(at, left * (1 - HighlandGround.Smooth(HighlandTracks.HalfWheel - 0.09, HighlandTracks.HalfWheel + 0.15, Math.Abs(away - HighlandTracks.HalfGauge) + (0.1 * (small.Z - 0.5)))));
                Raise(at + 2, 0.5 * left * (1 - HighlandGround.Smooth(0.35, 0.7, away)));
            });
        }
    }

    /// <summary>The last of the way that people walk to the hatch.</summary>
    private void DrawSteps()
    {
        for (var i = 0; i <= 240; i++)
        {
            var share = i / 240.0;
            var (x, z) = HighlandPath.At(share);
            Each(x, z, 0.7, (px, pz, at) =>
            {
                var away = Math.Sqrt(((px - x) * (px - x)) + ((pz - z) * (pz - z)));
                var small = chance.At(px / 4.3, pz / 4.3);
                Raise(at, HighlandGround.Smooth(0.35, 0.95, share) * 0.75 * (1 - HighlandGround.Smooth(0.1, 0.5, away + (0.3 * (small.X - 0.5)))));
            });
        }
    }

    /// <summary>Where this week's visitors have gone to and fro, beyond what was trodden before.</summary>
    private void DrawTrails()
    {
        foreach (var (from, to, _) in yard.Ways)
        {
            for (var i = 0; i <= 60; i++)
            {
                var share = i / 60.0;
                var (x, z) = (from.X + (share * (to.X - from.X)), from.Z + (share * (to.Z - from.Z)));
                Each(x, z, 0.8, (px, pz, at) =>
                {
                    var small = chance.At(px / 3.3, pz / 3.3);
                    var away = Math.Sqrt(((px - x) * (px - x)) + ((pz - z) * (pz - z))) + (0.5 * (small.X - 0.5));
                    Raise(at, (0.3 + (0.45 * small.Y)) * (1 - HighlandGround.Smooth(0.08, 0.5, away)));
                });
            }
        }
    }

    private void DrawStead() => Each(0, 0, 8, (x, z, at) =>
    {
        var (forth, across) = yard.Own(x, z);
        var small = chance.At(x / 5.7, z / 5.7);
        var uneven = (1.5 * (small.X - 0.5)) + (0.5 * (chance.At(z / 1.9, x / 1.9).Y - 0.5));
        // Most before the hatch that is to the path, less behind, and a little all round the frame.
        double Trodden(double middle, double along, double wide) =>
            1 - HighlandGround.Smooth(0.45, 1.1, Math.Sqrt(Math.Pow((forth - middle) / along, 2) + Math.Pow(across / wide, 2)) + (0.42 * uneven));
        var round = Math.Max(Math.Max(Math.Abs(forth), Math.Abs(across)) - 1.5, 0);
        var bare = Math.Max(Trodden(2.9, 2.7, 2.4), 0.8 * Trodden(-2.5, 1.7, 1.8));
        bare = Math.Max(bare, 0.85 * (1 - HighlandGround.Smooth(0.1, 0.9, round + (0.5 * uneven))));
        foreach (var crate in yard.Crates)
        {
            var away = Math.Sqrt(((x - crate.X) * (x - crate.X)) + ((z - crate.Z) * (z - crate.Z)));
            bare = Math.Max(bare, 0.75 * (1 - HighlandGround.Smooth(0.4, 1.15, away + (0.5 * uneven))));
        }

        // Nobody treads close to a leg, and the wind is less there.
        var leg = Math.Sqrt(Math.Pow(Math.Abs(forth) - HighlandStead.LegMetres, 2) + Math.Pow(Math.Abs(across) - HighlandStead.LegMetres, 2));
        var spared = 1 - HighlandGround.Smooth(0.16, 0.5, leg + (0.2 * uneven));
        Raise(at, bare * (1 - (0.85 * spared)));
        Raise(at + 2, spared);
        foreach (var crate in yard.Crates)
        {
            // And a few blades still stand against a crate's sides, where it did not come down on them.
            var away = Math.Sqrt(((x - crate.X) * (x - crate.X)) + ((z - crate.Z) * (z - crate.Z)));
            Raise(at + 2, 0.75 * HighlandGround.Smooth(0.28, 0.36, away) * (1 - HighlandGround.Smooth(0.42, 0.62, away)) * HighlandGround.Smooth(0.45, 0.62, chance.At(x / 1.7, z / 1.7).Y));
        }

        // Under the hole on either side, where most of what the torch threw came down on the beam and ran off it.
        var fell = Math.Sqrt(Math.Pow((Math.Abs(forth) - 1.75) / 0.75, 2) + Math.Pow(across / 1.1, 2));
        Raise(at + 1, 1 - HighlandGround.Smooth(0.25, 1.15, fell + (0.8 * uneven)));
    });
}
