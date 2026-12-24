using System.Runtime.CompilerServices;

namespace Gametest.Rules.Tests;

/// <summary>What the client's view of the land must be told in every frame, and builds without: read off its text, for no test here has an engine.</summary>
public class LandViewTests
{
    private static readonly string View = File.ReadAllText(Path.Combine(Folder(), "..", "..", "client", "LandView.cs"));

    private static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;

    /// <summary>Those who stand and walk darken the ground at their feet, and the wet ground there is as wet as beside them: a lamp is mirrored in it as sharply.</summary>
    [Fact]
    public void ThoseWhoAreDrawnHaveTheShadeAtTheirFeet()
    {
        Assert.Matches(@"\bfeet[!?]?\.Follow\(people, .*, light[!?]?\.Weather\.Underfoot\(light[!?]?\.Night\), light[!?]?\.Weather\.FogDensity\);", View);
        Assert.Matches(@"\bfeet[!?]?\.Hide\(\);", View);
        Assert.Matches(@"\bfeet \?\?= new LandFeet\(this\);", View);
        var shader = File.ReadAllText(Path.Combine(Folder(), "..", "..", "client", "materials", "land_feet.gdshader"));
        Assert.Contains("blend_mul", shader, StringComparison.Ordinal);
        Assert.DoesNotContain("ROUGHNESS", shader, StringComparison.Ordinal);
    }
}
