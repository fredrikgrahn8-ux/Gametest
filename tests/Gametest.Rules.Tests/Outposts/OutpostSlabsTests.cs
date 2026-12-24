using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests.Outposts;

/// <summary>
/// The slabs that the outpost stands on are dressed and lit in one place of the client, whose lines come from two sides. Their rim has holes in it, and a surface with holes costs the card several times as much as one without: with it on the whole yard a
/// picture took three times as long. So only the rim's own parts have it; and the slabs are lit as the land beside them. A join that loses either builds, and nothing but the picture and the clock says so.
/// </summary>
public partial class OutpostSlabsTests
{
    private static readonly string Town = File.ReadAllText(Path.Combine(Client(), "OutpostTown.cs"));

    [Fact]
    public void OnlyTheRimsOwnPartsHaveHoles()
    {
        Assert.Contains("AddPart(mesh, part, part.IsRim ? poured : piece.Level > 0 ? farther : surface)", Town, StringComparison.Ordinal);
        Assert.Contains("mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, material);", Town, StringComparison.Ordinal);
        // One material for all of a form wins over those of its parts.
        Assert.DoesNotContain("MaterialOverride", Instance(), StringComparison.Ordinal);
    }

    /// <summary>The rim's parts begin before the holes do, and nothing else in the shader makes holes.</summary>
    [Fact]
    public void TheRimsPartsHoldAllOfTheHoles()
    {
        var shader = File.ReadAllText(Path.Combine(Client(), "materials", "outpost.gdshaderinc"));
        var parts = Number(File.ReadAllText(Path.Combine(Client(), "OutpostWork.cs")), @"RimFrom = ([0-9.]+)f;");
        Assert.InRange(parts, 0.5, Number(shader, @"is_gone = rim > ([0-9.]+) &&"));
        Assert.Single(Discard().Matches(shader));
    }

    /// <summary>Only where the land has a light of its own is there anything to ask.</summary>
    [Fact]
    public void TheSlabsHaveTheLandsLight()
    {
        var light = Path.Combine(Client(), "LandLight.cs");
        if (File.Exists(light) && File.ReadAllText(light).Contains("uint LandLayer", StringComparison.Ordinal))
        {
            Assert.Contains("Layers = isYard ? LandLight.LandLayer : LandLight.ThingsLayer", Instance(), StringComparison.Ordinal);
        }
    }

    private static string Instance()
    {
        var found = Piece().Match(Town);
        Assert.True(found.Success, "client/OutpostTown.cs no longer makes a piece the way this test reads it: change the test with it");
        return found.Value;
    }

    private static double Number(string text, string pattern) => double.Parse(Regex.Match(text, pattern).Groups[1].Value, CultureInfo.InvariantCulture);

    private static string Client([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "..", "client"));

    [GeneratedRegex(@"var instance = new MeshInstance3D\s*\{.*?\};", RegexOptions.Singleline)]
    private static partial Regex Piece();

    [GeneratedRegex(@"\bdiscard;")]
    private static partial Regex Discard();
}
