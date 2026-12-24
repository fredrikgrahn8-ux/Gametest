using System.Runtime.CompilerServices;

namespace Gametest.Rules.Tests;

/// <summary>What the client's view of the land must be told in every frame, and builds without: read off its text, for no test here has an engine.</summary>
public class LandViewTests
{
    private static readonly string View = File.ReadAllText(Path.Combine(Folder(), "..", "..", "client", "LandView.cs"));

    private static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;

    /// <summary>Under a closed sky those who stand and walk darken the ground at their feet: as much as the sun's own shadow has gone.</summary>
    [Fact]
    public void ThoseWhoAreDrawnHaveTheShadeAtTheirFeet()
    {
        Assert.Matches(@"\bfeet[!?]?\.Follow\(people, 1 - light[!?]?\.Weather\.Shade\);", View);
        Assert.Matches(@"\bfeet[!?]?\.Hide\(\);", View);
        Assert.Matches(@"\bfeet \?\?= new LandFeet\(this\);", View);
    }
}
