using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests.Outposts;

/// <summary>
/// The slabs that the outpost stands on are dressed and lit in one place of the client, whose two lines come from two sides: what was poured near by has a rim that crumbles, and the slabs are lit as the land beside them. A
/// join that keeps one of them and loses the other builds, and nothing but the picture says so.
/// </summary>
public partial class OutpostSlabsTests
{
    [Fact]
    public void TheSlabsHaveTheirOwnRimAndTheLandsLight()
    {
        var piece = Piece().Match(File.ReadAllText(Town()));

        Assert.True(piece.Success, "client/OutpostTown.cs no longer makes a piece the way this test reads it: change the test with it");
        Assert.Contains("isYard ? poured", piece.Value, StringComparison.Ordinal);
        Assert.Contains("Layers = isYard ? LandLight.LandLayer : LandLight.ThingsLayer", piece.Value, StringComparison.Ordinal);
    }

    private static string Town([CallerFilePath] string here = "") =>
        Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "..", "client", "OutpostTown.cs");

    [GeneratedRegex(@"var instance = new MeshInstance3D\s*\{.*?\};", RegexOptions.Singleline)]
    private static partial Regex Piece();
}
