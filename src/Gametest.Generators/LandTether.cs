namespace Gametest.Generators;

/// <summary>
/// The lift's line. A freighter was moored to it when the lift was given up, and took it along down: now it hangs between the leg that is left in the south and the hull in the north, over all of the land that one walks on.
/// It was made to carry its own weight from orbit, and so it bears hanging free over four kilometres, which nothing made on Earth does.
/// What the wind carries of wet gathers on it, runs along to its lowest places and down its torn strands; and on the ground under it grows what lives on that, in a belt across the plain.
/// </summary>
/// <remarks>
/// The rules know nothing of it. It hangs higher than <see cref="FreeMetres"/> over all ground that one can walk on, and only strands thinner than <see cref="StrandMetres"/> come lower: nobody is hidden by it.
/// </remarks>
public static class LandTether
{
    /// <summary>It hangs at least so high over the ground, with what is left of its skin.</summary>
    public const double FreeMetres = 32;

    /// <summary>A strand that comes down to the ground is at the most this broad, bends and all.</summary>
    public const double StrandMetres = 0.1;

    /// <summary>The belt under it is so broad to each side.</summary>
    public const double BeltMetres = 15;

    // It lies between these on the land: over the broken top of the leg, and over the freighter's back.
    private static readonly (double X, double Z, double Over) From = (-477, -2337, 184);
    private static readonly (double X, double Z, double Over) To = (-2440, 1927, 56);
    private const double LowestMetres = 58;
    private const double RungMetres = 11;
    private const double HalfWide = 1.7;
    private const double Thick = 0.55;

    // Strands hang from it so far from each other, more or less.
    private const double StrandEvery = 83;

    /// <summary>How far it is over the ground from one end to the other.</summary>
    public static double Length { get; } = Math.Sqrt(Math.Pow(To.X - From.X, 2) + Math.Pow(To.Z - From.Z, 2));

    /// <summary>The place under it at a share of its length.</summary>
    public static (double X, double Z) Under(double share) => (From.X + ((To.X - From.X) * share), From.Z + ((To.Z - From.Z) * share));

    /// <summary>How far to the side of it a place is, and at which share of its length.</summary>
    public static (double Aside, double Share) Off(double x, double z)
    {
        var (wayX, wayZ) = ((To.X - From.X) / Length, (To.Z - From.Z) / Length);
        var (dx, dz) = (x - From.X, z - From.Z);
        return (Math.Abs((dx * wayZ) - (dz * wayX)), ((dx * wayX) + (dz * wayZ)) / Length);
    }

    /// <summary>How surely a place lies in the belt under it, 0 to 1: it winds a little, as the wind has blown the drops, and thins out to both sides.</summary>
    public static double Belt(HighlandField chance, double x, double z)
    {
        ArgumentNullException.ThrowIfNull(chance);
        var (aside, share) = Off(x, z);
        if (aside > 2 * BeltMetres || share is < 0 or > 1)
        {
            return 0;
        }

        var field = chance.At(x / 71, z / 71);
        return 1 - HighlandGround.Smooth(0.15, 1.5, (aside / BeltMetres) + (0.9 * (field.X - 0.5)));
    }

    /// <summary>The line itself, two cables with rungs between them, twisted, with some of its skin left; and the strands that hang from it, which the wind moves.</summary>
    /// <param name="height">How high the ground is at a place.</param>
    public static (LandWreck Line, LandWreck Strands) Build(Func<double, double, double> height)
    {
        ArgumentNullException.ThrowIfNull(height);
        var (maker, thin) = (new WreckMaker(), new WreckMaker());
        var (first, last) = (height(From.X, From.Z) + From.Over, height(To.X, To.Z) + To.Over);
        var sag = Sag(height, first, last);
        Vec Middle(double share)
        {
            var (x, z) = Under(share);
            return new Vec(x, first + ((last - first) * share) - (4 * sag * share * (1 - share)), z);
        }

        var aside = new Vec(To.Z - From.Z, 0, From.X - To.X).Unit();
        Vec Cable(double share, double side)
        {
            // It has turned round itself a few times on the way.
            var (sin, cos) = Math.SinCos((share * 23) + (1.1 * Math.Sin(share * 41)));
            return Middle(share) + (((aside * cos) + (new Vec(0, 1, 0) * sin)) * (side * HalfWide));
        }

        var bays = (int)(Length / RungMetres);
        for (var i = 0; i < bays; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 16) + row, 401);
            var (a, b) = (i / (double)bays, (i + 1) / (double)bays);
            foreach (var side in new[] { -1, 1 })
            {
                maker.Beam(Cable(a, side), Cable(b, side), Thick, LandWrecks.Bright(LandWrecks.Hull, 0.5 + (0.3 * Chance(0))));
            }

            maker.Beam(Cable(a, -1), Cable(a, 1), 0.34, LandWrecks.Frame);
            if (HighlandStone.Chance(i / 9, 409) > 0.45 && Chance(1) > 0.25)
            {
                var tone = LandWrecks.Mixed(LandWrecks.Hull, LandWrecks.Primer, 0.8 * Chance(2));
                maker.Sheet(Cable(a, -1), Cable(b, -1), Cable(b, 1), Cable(a, 1), tone);
            }
        }

        for (var i = 1; i * StrandEvery < Length - 60; i++)
        {
            Strand(thin, i, Cable, height);
        }

        var middle = Middle(0.5);
        var at = (middle.X, middle.Y, middle.Z);
        return (maker.Done("tether", at) with { IsGreat = true }, thin.Done("strands", at) with { IsGreat = true, Sways = true });
    }

    /// <summary>So much it hangs that it is just free of the ground everywhere.</summary>
    private static double Sag(Func<double, double, double> height, double first, double last)
    {
        var sag = double.PositiveInfinity;
        for (var i = 1; i < 400; i++)
        {
            var share = i / 400.0;
            var (x, z) = Under(share);
            if (Math.Max(Math.Abs(x), Math.Abs(z)) < 2_040)
            {
                sag = Math.Min(sag, (first + ((last - first) * share) - Math.Max(height(x, z), 0) - LowestMetres) / (4 * share * (1 - share)));
            }
        }

        return sag;
    }

    /// <summary>One strand: some reach the ground, thin as they are, and others are torn off high up.</summary>
    private static void Strand(WreckMaker maker, int number, Func<double, double, Vec> cable, Func<double, double, double> height)
    {
        double Chance(int row) => HighlandStone.Chance((number * 16) + row, 419);
        var share = ((number * StrandEvery) + (50 * (Chance(0) - 0.5))) / Length;
        var top = cable(share, Chance(1) > 0.5 ? 1 : -1);
        var ground = height(top.X, top.Z);
        var isLong = Chance(2) > 0.5;
        var falls = isLong ? top.Y - ground + 0.3 : (top.Y - ground - FreeMetres) * (0.2 + (0.6 * Chance(3)));
        // The wind holds it a little to the side, most in its middle.
        var (blownX, blownZ) = (LandCombs.Wind.X * 0.035 * falls, LandCombs.Wind.Z * 0.035 * falls);
        Vec At(double s) => new(top.X + (blownX * Math.Sin(Math.PI * s)), top.Y - (falls * s), top.Z + (blownZ * Math.Sin(Math.PI * s)));
        const int parts = 8;
        // The wind moves it as much as it can: one that lies on the ground the most in its middle, and one that is torn off the most at its end.
        double Moves(double s) => Math.Min(falls / 90, 1) * (isLong ? Math.Sin(Math.PI * s) : 0.8 * s * s);
        for (var i = 0; i < parts; i++)
        {
            var (a, b) = (i / (double)parts, (i + 1) / (double)parts);
            maker.Beam(At(a), At(b), isLong ? 0.07 : 0.12, LandWrecks.Bright(LandWrecks.Frame, 0.6), (Moves(a), Moves(b)), isRound: true);
        }
    }
}
