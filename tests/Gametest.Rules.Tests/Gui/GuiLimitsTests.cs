using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// The owner's numbers for the screen.
public class GuiLimitsTests
{
    private const string Whole = """
        {
          "thingsAtMost": 1, "cardWordsFirstTimesAtMost": 2, "cardWordsKnownAtMost": 3,
          "coveredFirstTimesAtMostPercent": 4.5, "coveredKnownAtMostPercent": 5.5, "restingMarksAtMostPercent": 6.5,
          "coveredWithAltAtMostPercent": 7.5, "textAtLeastPixels": 8, "contrastAtLeast": 9.5,
          "comeAndGoAtMostSeconds": 10.5, "firstTimes": 11
        }
        """;

    [Fact]
    public void EveryNumberIsRead()
    {
        var limits = GuiLimits.Read(Whole);
        Assert.Equal(
            (1, 2, 3, 8, 11),
            (limits.ThingsAtMost, limits.CardWordsFirstTimesAtMost, limits.CardWordsKnownAtMost, limits.TextAtLeastPixels, limits.FirstTimes));
        Assert.Equal(4.5, limits.CoveredFirstTimesAtMostPercent, 6);
        Assert.Equal(5.5, limits.CoveredKnownAtMostPercent, 6);
        Assert.Equal(6.5, limits.RestingMarksAtMostPercent, 6);
        Assert.Equal(7.5, limits.CoveredWithAltAtMostPercent, 6);
        Assert.Equal(9.5, limits.ContrastAtLeast, 6);
        Assert.Equal(10.5, limits.ComeAndGoAtMostSeconds, 6);
    }

    // A number left out or misspelt would otherwise read as 0 and stop nothing, or everything.
    [Fact]
    public void AMissingAStrangeOrABrokenNumberIsRefused()
    {
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read(Whole.Replace("\"thingsAtMost\": 1, ", "", StringComparison.Ordinal)));
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read(Whole.Replace("{", "{ \"things\": 4,", StringComparison.Ordinal)));
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read("null"));
        Assert.Throws<InvalidDataException>(() => GuiLimits.Read("not json"));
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
