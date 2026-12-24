namespace Gametest.Generators;

/// <summary>What one treads on in the highland, as it is seen there.</summary>
public enum LandTread
{
    /// <summary>Grass or moss.</summary>
    Grass,

    /// <summary>Bare or trodden earth.</summary>
    Earth,

    /// <summary>Gravel, or earth with much of it.</summary>
    Gravel,

    /// <summary>Bedrock, the grey or the red; or what people have poured, which is as hard.</summary>
    Rock,

    /// <summary>Rain that stands on the ground.</summary>
    Water,
}

/// <summary>
/// What is under a foot on the ground that the match draws, so that the ear hears what the eye sees. It is <see cref="HighlandCover"/>'s own answer, and for the rain that stands in the hollows the arithmetic of
/// <c>client/materials/land_weather.gdshaderinc</c>. The rules know nothing of it: how far off a step is heard is theirs to say, by their own kinds of ground.
/// </summary>
/// <param name="ground">The ground as it is drawn.</param>
/// <param name="cover">What is seen of it.</param>
/// <param name="chance">The fields of chance that the shader has too.</param>
/// <param name="places">What is built on it besides the silo.</param>
public sealed class LandFeet(IHighlandLie ground, HighlandCover cover, HighlandField chance, IReadOnlyList<LandPlace>? places = null)
{
    // How high the surfaces' own pictures are in the mean: the shader has each point's own, and a foot is broader than one.
    private const double PictureHeight = 0.5;

    // Earth with so much gravel in it crunches as gravel does.
    private const double Crunches = 0.6;

    /// <summary>What is under a foot.</summary>
    /// <param name="x">Where, as it is drawn.</param>
    /// <param name="z">Where, as it is drawn.</param>
    /// <param name="wet">How wet all that is out of doors is, 0 to 1.</param>
    public LandTread At(double x, double z, double wet)
    {
        // What was poured runs dry, and is as hard as rock.
        if (places?.Any(p => p.IsLaidAt(x, z)) == true)
        {
            return LandTread.Rock;
        }

        var seen = cover.At(x, z);
        if (Level(x, z, seen.Mark.Bare, wet) > 0)
        {
            return LandTread.Water;
        }

        if (seen.Grown >= 0.5)
        {
            return LandTread.Grass;
        }

        if (seen.Granite >= 0.5 || seen.Red >= 0.5)
        {
            return LandTread.Rock;
        }

        return seen.Stony >= Crunches ? LandTread.Gravel : LandTread.Earth;
    }

    /// <summary>How high the water stands there over the ground's own unevenness, in the shader's measure; it is dry at 0 and below.</summary>
    private double Level(double x, double z, double bare, double wet)
    {
        if (wet <= 0)
        {
            return -1;
        }

        var hollow = ground.Lie(x, z).Hollow;
        var (_, riseX, riseZ) = ground.Drawn(x, z);
        var facing = 1 / Math.Sqrt(1 + (riseX * riseX) + (riseZ * riseZ));
        var lump = chance.At(((0.8 * x) - (0.6 * z)) / 23, ((0.6 * x) + (0.8 * z)) / 23);
        var worn = bare + (bare > 0.02 ? 0.35 * (lump.Z - 0.5) : 0);
        var ly = lump.Y - 0.5;
        var level = wet * ((0.3 * hollow) + (0.55 * ly) + (0.3 * HighlandGround.Smooth(0.55, 0.95, worn)) - 0.02 - (14.0 * (1.0 - facing)));
        return level - (0.34 * PictureHeight);
    }
}
