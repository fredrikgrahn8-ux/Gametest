using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

/// <summary>What the client and the suits' surface must agree on, and that nothing else would tell of before the game is run: the engine is silent about a name that a shader does not have.</summary>
public partial class SuitSurfaceTests
{
    // Kept at its own value until a suit can be made dark.
    private static readonly string[] NotSet = ["lit"];

    [Fact]
    public void TheClientSetsWhatTheSurfaceAsksForAndNothingElse()
    {
        var asked = Uniform().Matches(Client("materials/suit.gdshader")).Select(m => m.Groups[1].Value).ToArray();
        var set = Setting().Matches(Spelt(Client("WornSuit.cs")) + Client("SuitColours.cs")).Select(m => m.Groups[1].Value).ToArray();

        Assert.NotEmpty(asked);
        Assert.Equal(asked.Except(NotSet).Order(StringComparer.Ordinal), set.Order(StringComparer.Ordinal));
    }

    // What the weigh house's keeper wears is cut for her size and for no other.
    private const string ForHerAlone = "counter";

    [Fact]
    public void EveryFileOfEverySuitIsThere()
    {
        // The names are put together in client/Suit.cs and client/SuitFiles.cs.
        var ends = Quoted().Matches(FilesEnds().Match(Client("SuitFiles.cs")).Value).Select(m => m.Groups[1].Value).Append(".json").ToArray();
        var suits = Named().Matches(Client("Suit.cs")).Select(m => m.Groups[1].Value).ToArray();
        string[] files = ["weaves.webp", .. from suit in suits from who in suit == ForHerAlone ? ["woman"] : (string[])["man", "woman"] from end in ends select $"{who}_{suit}{end}"];

        Assert.Equal(4, ends.Length);
        Assert.Contains("coat", suits);
        Assert.Contains(ForHerAlone, suits);
        Assert.All(files, name => Assert.True(File.Exists(Path.Combine(Folder(), "suits", name)), $"client/suits/{name} is not there"));
        // Without this beside it the engine does not pack it.
        Assert.All(files.Where(f => !f.EndsWith(".json", StringComparison.Ordinal)), name => Assert.True(File.Exists(Path.Combine(Folder(), "suits", name + ".import")), $"client/suits/{name}.import is not there"));
    }

    [Fact]
    public void ThePaceOfWhatMovesDoesNotChangeWithTheWeather()
    {
        // A pace is multiplied by the time since the start: an hour into an evening the least change of it is a great leap. So it is a number, and one that goes evenly up in the hour after which TIME starts again.
        var lines = Client("materials/suit.gdshader").Split('\n').Select(l => l.Split("//")[0]).Where(l => l.Contains("TIME", StringComparison.Ordinal)).ToArray();

        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.Matches(EvenPace(), line));
        Assert.All(lines.SelectMany(l => EvenPace().Matches(l)).Where(m => m.Groups[1].Success), m =>
        {
            var turns = double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) * 3600;
            Assert.Equal(Math.Round(turns), turns, 6);
        });
        Assert.Equal(lines.Sum(l => l.Split("TIME").Length - 1), lines.Sum(l => EvenPace().Count(l)));
    }

    [GeneratedRegex(@"^uniform\s+\w+\s+(\w+)", RegexOptions.Multiline)]
    private static partial Regex Uniform();

    // A name that the client keeps (KeptNamesTests), written out again where it is told.
    private static string Spelt(string source) =>
        KeptName().Matches(source).Aggregate(source, (text, kept) => text.Replace($"({kept.Groups[1].Value},", $"(\"{kept.Groups[2].Value}\",", StringComparison.Ordinal));

    [GeneratedRegex(@"StringName (\w+) = ""(\w+)"";")]
    private static partial Regex KeptName();

    [GeneratedRegex(@"SetShaderParameter\(""(\w+)""")]
    private static partial Regex Setting();

    [GeneratedRegex(@"string\[\] Ends = \[.*?\];")]
    private static partial Regex FilesEnds();

    [GeneratedRegex(@"""([^""]+)""")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"static Suit \w+ \{ get; \} = new\(""(\w+)""")]
    private static partial Regex Named();

    // Turns a second as a number, or whole turns in the hour.
    [GeneratedRegex(@"TAU \* (\d+\.\d+) \* TIME|TIME / 3600\.0 \* turns")]
    private static partial Regex EvenPace();

    private static string Client(string path) => File.ReadAllText(Path.Combine(Folder(), path));

    private static string Folder([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client");
}
