using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Generators.Tests;

/// <summary>What stands twice, once in a shader and once here, is held together: the numbers of the two, in the order that they stand.</summary>
public partial class HighlandShaderTests
{
    private static string Read(string path, [CallerFilePath] string here = "") => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", path));

    private static string Shader(string name) => Read($"client/materials/{name}");

    private static string Generator(string name) => Read($"src/Gametest.Generators/{name}.cs");

    // What the two call by different names, and what only one of them needs.
    private static readonly (string Theirs, string Here)[] Names =
    [
        ("lump.x", "lx"), ("lump.y", "ly"), ("lump.z", "lz"), ("lump.w", "lw"), ("fine.x", "fx"), ("fine.y", "fy"), ("fine.z", "fz"), ("fine.w", "fw"), ("traits.b", "red"),
        ("mark.g", "mark.burnt"), ("mark.b", "mark.lush"), ("math.", ""),
    ];

    /// <summary>A line of arithmetic as the two would both write it: without brackets and spaces, in small letters, and with the same names. So a sign or a field is held as well as a number.</summary>
    private static string Same(string text)
    {
        var plain = text.ToLowerInvariant();
        foreach (var (theirs, here) in Names)
        {
            plain = plain.Replace(theirs, here, StringComparison.Ordinal);
        }

        return EmptyDecimals.Replace(Brackets.Replace(plain, ""), "$1");
    }

    [GeneratedRegex(@"(?<![\w.])\d+(\.\d+)?")]
    private static partial Regex Number { get; }

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex SignedNumber { get; }

    [GeneratedRegex(@"[\s();]")]
    private static partial Regex Brackets { get; }

    [GeneratedRegex(@"(\d)\.0(?!\d)")]
    private static partial Regex EmptyDecimals { get; }

    // A surface's weight in the ground's shader.
    [GeneratedRegex(@"(?:consider\(vec4\(|vec4 first = vec4\()(.*)\)(?:, first, second\))?;")]
    private static partial Regex Weight { get; }

    private static double[] Numbers(string text) => [.. Number.Matches(text).Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture))];

    /// <summary>The line that holds a piece of text, from there on.</summary>
    private static string From(string text, string start)
    {
        var at = text.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, $"'{start}' is not there");
        return text[(at + start.Length)..text.IndexOf('\n', at)];
    }

    [Fact]
    public void TheGroundIsCoveredAlikeInTheShaderAndHere()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        var weights = Weight.Matches(shader).Select(m => m.Groups[1].Value).Take(6).ToArray();
        string[] names = ["grass", "moss", "earth", "gravel", "granite", "rock"];
        Assert.Equal(names.Length, weights.Length);
        Assert.Equal(Same(From(shader, "float bare = ")), Same(From(here, "var bare = ")));
        foreach (var (name, weight) in names.Zip(weights))
        {
            // The shader's last three are the surface's number, its repeats in a metre and its bumps.
            Assert.Equal(Same(string.Join(',', weight.Split("), first")[0].Split(',')[..^3])), Same(From(here, $"var {name} = ")));
        }
    }

    [Fact]
    public void TheKnollsAreTheSameInTheShaderAndHere()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        Assert.Equal(Same(From(shader, "float knolls = ")), Same(From(here, "var knolls = ")));
        Assert.Equal(Same(From(shader, "knolls *= ")), Same(From(here, "knolls *= ")));
    }

    [Fact]
    public void TheFieldsOfChanceAreReadAtTheSamePlaces()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        Assert.Equal([211, 3], Numbers(From(shader, "broad_ = textureLod(chance, at.xz")));
        Assert.Equal([211, 211, 3], Numbers(From(here, "var broad = chance.At(x")));
        foreach (var name in new[] { "lump", "fine" })
        {
            var (theirs, ours) = (Numbers(From(shader, $"vec4 {name} = texture(chance, (mat2(vec2("))[..5], Numbers(From(here, $"var {name} = chance.At(")));
            // Theirs: two columns, and how large; ours: two rows, each with how large.
            Assert.Equal([ours[0], ours[3], ours[1], ours[4], ours[2]], theirs);
        }
    }

    [Fact]
    public void TheFinestOfTheFieldsIsLaidOverTheOtherAlike()
    {
        var (shader, here) = (Shader("highland_ground.gdshaderinc"), Generator("HighlandCover"));
        Assert.Equal([0.55, 1, 40, 60, 1.13, 0.5], Numbers(From(shader, "		fine += ")));
        Assert.Equal([0.5, 0.55, 0.5], Numbers(From(here, "double Fine(double coarse, double small) => ")));
        Assert.Contains("chance.At(z / 1.13, x / 1.13)", here, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRainStandsInTheSameHollowsInTheShaderAndHere()
    {
        var (shader, here) = (Shader("land_weather.gdshaderinc"), Generator("LandFeet"));
        // The shader is given the three as one: how much of a hollow it is, how high the picture is, and how worn.
        Assert.Equal(
            Same(From(shader, "float level = wet * (")).Replace("of.x", "hollow", StringComparison.Ordinal).Replace("of.z", "worn", StringComparison.Ordinal).Replace("facing.y", "facing", StringComparison.Ordinal),
            Same(From(here, "var level = wet * (")).Replace("highlandground.smooth", "smoothstep", StringComparison.Ordinal));
        Assert.Equal([0, 0.07, 0.34], Numbers(From(shader, "float water = "))[..3]);
        Assert.Contains("level - (0.34 * PictureHeight)", here, StringComparison.Ordinal);
        Assert.Equal([0.35, 0.02], Numbers(From(Shader("highland_ground.gdshaderinc"), "float worn = mark.r + ")));
    }

    [Fact]
    public void TheWayOverThePlainIsTheSameInTheShaderAndHere()
    {
        var shader = Shader("highland.gdshaderinc");
        Assert.Equal([HighlandWay.Start.X, HighlandWay.Start.Z], Signed(From(shader, "const vec2 WAY_FROM = vec2(")));
        Assert.Equal([HighlandWay.Silo.X, HighlandWay.Silo.Z], Signed(From(shader, "const vec2 WAY_TO = vec2(")));
        Assert.Equal([HighlandWay.Bend], Signed(From(shader, "const float WAY_BEND = ")));

        static double[] Signed(string text) => [.. SignedNumber.Matches(text).Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture))];
    }

    [Fact]
    public void TheCloudsShadowIsTheSameInTheShaderAndHere()
    {
        var (shader, here) = (From(Shader("highland.gdshaderinc"), "float cloud = smoothstep("), From(Generator("HighlandWeather"), "return 1 - (take * HighlandGround.Smooth("));
        Assert.Equal([0.56, 0.74, 540, 1], Numbers(shader));
        Assert.Equal([0.56, 0.74, 540, 540, 1], Numbers(here));
    }
}
