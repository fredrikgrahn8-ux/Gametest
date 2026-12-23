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

    [GeneratedRegex("(?<=.)([A-Z])")]
    private static partial Regex Humps();

    private static string Folder([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client", "materials"));
}
