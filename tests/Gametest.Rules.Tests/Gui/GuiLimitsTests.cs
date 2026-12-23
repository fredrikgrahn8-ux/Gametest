using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// The owner's numbers for the screen.
public class GuiLimitsTests
{
    private const string Whole = """
        {
          "thingsAtMost": 2, "cardWordsFirstTimesAtMost": 22, "cardWordsKnownAtMost": 11,
          "coveredFirstTimesAtMostPercent": 4.5, "coveredKnownAtMostPercent": 5.5, "restingMarksAtMostPercent": 0.5,
          "coveredWithAltAtMostPercent": 7.5, "coveredCountsFromPercent": 20, "coveredIsMeasuredOver": ["a"],
          "coveredLeavesOut": ["b"], "textAtLeastPixels": 18, "contrastAtLeast": 9.5, "contrastIsMeasuredOver": ["c", "d"],
          "comeAndGoAtMostSeconds": 0.75, "firstTimes": 7, "windows": ["10x20"], "moments": ["e"]
        }
        """;

    [Fact]
    public void EveryNumberIsRead()
    {
        var limits = GuiLimits.Read(Whole);
        Assert.Equal(
            (2, 22, 11, 18, 7),
            (limits.ThingsAtMost, limits.CardWordsFirstTimesAtMost, limits.CardWordsKnownAtMost, limits.TextAtLeastPixels, limits.FirstTimes));
        Assert.Equal(4.5, limits.CoveredFirstTimesAtMostPercent, 6);
        Assert.Equal(5.5, limits.CoveredKnownAtMostPercent, 6);
        Assert.Equal(0.5, limits.RestingMarksAtMostPercent, 6);
        Assert.Equal(7.5, limits.CoveredWithAltAtMostPercent, 6);
        Assert.Equal(9.5, limits.ContrastAtLeast, 6);
        Assert.Equal(0.75, limits.ComeAndGoAtMostSeconds, 6);
        Assert.Equal(20, limits.CoveredCountsFromPercent, 6);
        Assert.Equal(["a", "b", "c", "d", "10x20", "e"], [.. limits.CoveredIsMeasuredOver, .. limits.CoveredLeavesOut, .. limits.ContrastIsMeasuredOver, .. limits.Windows, .. limits.Moments]);
    }

    // A number left out or misspelt would otherwise read as 0 and stop nothing, or everything.
    [Fact]
    public void AMissingAStrangeOrABrokenNumberIsRefused()
    {
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read(Whole.Replace("\"thingsAtMost\": 2, ", "", StringComparison.Ordinal)));
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read(Whole.Replace("{", "{ \"things\": 4,", StringComparison.Ordinal)));
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read("null"));
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read("not json"));
    }

    // A number that lets everything through is worse than none, since it looks like a lock.
    [Theory]
    [InlineData("\"contrastAtLeast\": 9.5", "\"contrastAtLeast\": 2.9")]
    [InlineData("\"coveredKnownAtMostPercent\": 5.5", "\"coveredKnownAtMostPercent\": 400")]
    [InlineData("\"coveredFirstTimesAtMostPercent\": 4.5", "\"coveredFirstTimesAtMostPercent\": 31")]
    [InlineData("\"coveredWithAltAtMostPercent\": 7.5", "\"coveredWithAltAtMostPercent\": 0")]
    [InlineData("\"coveredCountsFromPercent\": 20", "\"coveredCountsFromPercent\": 40")]
    [InlineData("\"restingMarksAtMostPercent\": 0.5", "\"restingMarksAtMostPercent\": 5")]
    [InlineData("\"textAtLeastPixels\": 18", "\"textAtLeastPixels\": 13")]
    [InlineData("\"comeAndGoAtMostSeconds\": 0.75", "\"comeAndGoAtMostSeconds\": 3")]
    [InlineData("\"thingsAtMost\": 2", "\"thingsAtMost\": 9")]
    [InlineData("\"cardWordsKnownAtMost\": 11", "\"cardWordsKnownAtMost\": 23")]
    [InlineData("\"firstTimes\": 7", "\"firstTimes\": 0")]
    [InlineData("\"windows\": [\"10x20\"]", "\"windows\": []")]
    [InlineData("\"coveredIsMeasuredOver\": [\"a\"]", "\"coveredIsMeasuredOver\": []")]
    public void ANumberThatStopsNothingIsRefused(string sensible, string senseless)
    {
        Assert.Contains(sensible, Whole, StringComparison.Ordinal);
        var told = Assert.Throws<InvalidDataException>(() => GuiLimits.Read(Whole.Replace(sensible, senseless, StringComparison.Ordinal))).Message;
        Assert.Contains(senseless.Split('"')[1], told, StringComparison.Ordinal);
    }

    // What is measured may grow, but none of the twelve moments, the plain grounds or the four windows may be left out.
    [Fact]
    public void NothingIsLeftOutOfTheMeasuring()
    {
        var limits = GuiLimitsFile.Read();
        Assert.Equal(GuiStates.All.Select(s => s.Name), limits.Moments);
        Assert.Superset(new HashSet<string> { "the moment's own still", "sand at noon", "sky at noon", "sand at dusk" }, limits.CoveredIsMeasuredOver.ToHashSet());
        Assert.Superset(limits.CoveredIsMeasuredOver.ToHashSet(), limits.ContrastIsMeasuredOver.ToHashSet());
        Assert.Equal(["the open bag"], limits.CoveredLeavesOut);
        Assert.Superset(new HashSet<string> { "1920x1080", "1280x800", "1280x720", "1152x648" }, limits.Windows.ToHashSet());
    }

    // The game has no file to read, so its two numbers stand in the code; when the owner changes the file, this is red.
    [Fact]
    public void TheCodeFollowsTheOwnersNumbers()
    {
        var limits = GuiLimitsFile.Read();
        Assert.Equal(GuiNow.ThingsAtMost, limits.ThingsAtMost);
        Assert.Equal(Learned.FirstTimes, limits.FirstTimes);
    }
}
