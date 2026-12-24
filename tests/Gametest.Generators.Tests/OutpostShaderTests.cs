using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Generators.Tests;

/// <summary>What the outpost's shader and the library both know: the numbers of what things are made of, which lamp goes out, and where the crawlers go.</summary>
public partial class OutpostShaderTests
{
    private static readonly string Text = File.ReadAllText(Path.Combine(Folder(), "outpost.gdshaderinc"));

    public static TheoryData<OutpostStuff> Stuffs => [.. Enum.GetValues<OutpostStuff>()];

    [Theory]
    [MemberData(nameof(Stuffs))]
    public void AStuffHasTheSameNumberInTheShader(OutpostStuff stuff)
    {
        var name = Humps().Replace(stuff.ToString(), "_$1").ToUpperInvariant();
        var found = Regex.Match(Text, $@"\b{name} = (\d+)[,;]");
        // Leather is what is left when nothing else is meant, and the shader asks for no other.
        Assert.True(found.Success, name);
        Assert.Equal((int)stuff, int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void TheLightThatGoesOutIsBehindTheWindowInTheNorthernGable()
    {
        var late = (byte)float.Parse(Regex.Match(Text, @"LATE = ([0-9.]+);").Groups[1].Value, CultureInfo.InvariantCulture);
        var north = OutpostForm.Build(OutpostSlope.Height, 2).Pieces.First(p => p.Key == "bunk-north").Mesh;
        var lit = Enumerable.Range(0, north.Traits.Length / 4).Where(i => north.Traits[4 * i] == (byte)OutpostStuff.LitGlass && north.Traits[(4 * i) + 3] == late).ToArray();
        Assert.Equal(4, lit.Length);
        Assert.DoesNotContain(OutpostForm.Build(OutpostSlope.Height, 2).Lamps, l => l.Number == late);
    }

    [Fact]
    public void TheMudOnTheSlabsGoesOnWhereTheWayFromTheGateEnds()
    {
        var found = Regex.Match(Text, @"GATEWARD = vec2\(([-0-9.]+), ([-0-9.]+)\);");
        var (x, z) = (double.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(found.Groups[2].Value, CultureInfo.InvariantCulture));
        var start = OutpostPlan.Way[0];
        Assert.Equal(start.XCm / 100.0, x, 0.05);
        Assert.Equal(start.ZCm / 100.0, z, 0.05);
    }

    /// <summary>
    /// A smoothstep whose first edge is the higher gives whatever the driver likes: one that is to fall is written as 1.0 - smoothstep(low, high, x). In the outpost's own shaders each edge begins with its number, so that this can be read here.
    /// </summary>
    [Fact]
    public void NoStepIsWrittenBackward()
    {
        var folder = Folder();
        List<string> wrong = [];
        var seen = 0;
        foreach (var file in Directory.EnumerateFiles(folder, "*.gdshader*").Where(f => !f.EndsWith(".uid", StringComparison.Ordinal)))
        {
            var isOurs = Path.GetFileName(file).StartsWith("outpost", StringComparison.Ordinal);
            foreach (Match step in Steps().Matches(File.ReadAllText(file)))
            {
                seen++;
                double? low = Number(step.Groups[1].Value), high = Number(step.Groups[2].Value);
                if (low > high || (isOurs && (low is null || high is null)))
                {
                    wrong.Add($"{Path.GetFileName(file)}: {step.Value}");
                }
            }
        }

        Assert.True(seen > 40, $"only {seen} were found");
        Assert.True(wrong.Count == 0, string.Join('\n', wrong));

        static double? Number(string edge) => Regex.Match(edge, @"^-?[0-9]+\.[0-9]*") is { Success: true } found ? double.Parse(found.Value, CultureInfo.InvariantCulture) : null;
    }

    [Fact]
    public void EnginesHaveBurnedTheSlabsWhereTheyBurnedTheGround()
    {
        var found = Regex.Matches(Regex.Match(Text, @"BLASTS\[3\] = vec4\[3\]\((.+)\);").Groups[1].Value, @"vec4\(([^)]+)\)").Select(m => m.Groups[1].Value.Split(',').Select(n => double.Parse(n, CultureInfo.InvariantCulture)).ToArray()).ToArray();
        Assert.Equal(3, found.Length);
        Assert.All(found, b => Assert.Contains((b[0], b[1], b[2], b[3]), OutpostHappened.Blasts));
    }

    // The two edges, that have no commas of their own.
    [GeneratedRegex(@"smoothstep\(([^,]+), ([^,]+),")]
    private static partial Regex Steps();

    [GeneratedRegex("(?<=.)([A-Z])")]
    private static partial Regex Humps();

    private static string Folder([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client", "materials"));
}
