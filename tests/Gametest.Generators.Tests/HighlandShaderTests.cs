using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Generators.Tests;

/// <summary>What stands twice, once in a shader and once here, is held together: the numbers of the two, in the order that they stand.</summary>
public partial class HighlandShaderTests
{
    private static string Read(string path, [CallerFilePath] string here = "") => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", path));

    private static string Shader(string name) => Read($"client/materials/{name}");

    private static string Generator(string name) => Read($"src/Gametest.Generators/{name}.cs");

    [GeneratedRegex(@"(?<![\w.])\d+(\.\d+)?")]
    private static partial Regex Number { get; }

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
        var (shader, here) = (Shader("highland_ground.gdshader"), Generator("HighlandCover"));
        var weights = Regex.Matches(shader, @"(?:consider\(vec4\(|vec4 first = vec4\()(.*)\)(?:, first, second\))?;").Select(m => m.Groups[1].Value).Take(6).ToArray();
        string[] names = ["grass", "moss", "earth", "gravel", "granite", "rock"];
        Assert.Equal(names.Length, weights.Length);
        Assert.Equal(Numbers(From(shader, "float bare = ")), Numbers(From(here, "var bare = ")));
        foreach (var (name, weight) in names.Zip(weights))
        {
            // The shader's last three are the surface's number, its repeats in a metre and its bumps.
            Assert.Equal(Numbers(weight)[..^3], Numbers(From(here, $"var {name} = ")));
        }
    }

    [Fact]
    public void TheFieldsOfChanceAreReadAtTheSamePlaces()
    {
        var (shader, here) = (Shader("highland_ground.gdshader"), Generator("HighlandCover"));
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
    public void TheCloudsShadowIsTheSameInTheShaderAndHere()
    {
        var (shader, here) = (From(Shader("highland.gdshaderinc"), "float cloud = smoothstep("), From(Generator("HighlandWeather"), "return 1 - (take * HighlandGround.Smooth("));
        Assert.Equal([0.56, 0.74, 540, 1], Numbers(shader));
        Assert.Equal([0.56, 0.74, 540, 540, 1], Numbers(here));
    }
}
