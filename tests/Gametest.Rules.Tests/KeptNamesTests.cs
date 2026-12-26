using System.Runtime.CompilerServices;

namespace Gametest.Rules.Tests;

/// <summary>What the client asks the engine for in every picture it asks for by a name that it keeps: a text given instead makes a StringName each time, which the finalizer has to let go of (godotengine/godot#125385).</summary>
public class KeptNamesTests
{
    [Fact]
    public void TheDrawnGroundIsAskedForWithoutATextOfItsOwn()
    {
        var text = File.ReadAllText(Path.Combine(Client(), "GroundView.cs"));
        var from = text.IndexOf("DrawnSurface(float xMetres, float zMetres)", StringComparison.Ordinal);
        Assert.True(from > 0);
        Assert.DoesNotContain("\"", text[from..text.IndexOf("\n    }", from, StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    [Fact]
    public void AnActionThatIsLookedUpIsAskedForByItsKeptName() =>
        Assert.DoesNotMatch(@"(IsActionPressed|GetActionStrength)\([a-z]\w*\)", File.ReadAllText(Path.Combine(Client(), "Match.cs")));

    [Fact]
    public void TheBonesOfABodyAreNamedOnceAndNotForEachPoint() =>
        Assert.DoesNotContain("GetBindName(bones[", File.ReadAllText(Path.Combine(Client(), "PlainDress.cs")), StringComparison.Ordinal);

    private static string Client([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client");
}
