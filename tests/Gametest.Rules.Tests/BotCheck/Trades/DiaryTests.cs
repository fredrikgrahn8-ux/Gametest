using Gametest.Logic.Work;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// The bots' diary: what is written is read back, and no evening goes missing in it.
public class DiaryTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 26, 19, 42, 7, 123, TimeSpan.Zero);
    private static readonly DiaryLine Begun = new(3, 2, 7, "the silo's ore", Part.Helper, WorkWay.Fast, T, null, null, null, string.Empty, 0, 0, 0, 0, 0, 0, 0);

    private static readonly DiaryLine Done = Begun with
    {
        Ended = T + TimeSpan.FromSeconds(605.5), End = EndReason.Paid, Leg = Leg.Sell, Detail = "100 delivered, \"377\" sold, 23 left",
        OreLifted = 500, OreDelivered = 100, OreSold = 377, WhBefore = 1, WhAfter = 19_965, Heard = 2, PutBacks = 1,
    };

    [Fact]
    public void ALineIsReadBackAsItWasWritten()
    {
        Assert.Equal([Begun], Diary.Read([Diary.Line(Begun)]).Lines);
        Assert.Equal([Done], Diary.Read([Diary.Line(Done)]).Lines);
        Assert.DoesNotContain('\n', Diary.Line(Done));
    }

    [Fact]
    public void ALineSaysItsEndingInWords()
    {
        Assert.StartsWith("{\"day\":3,\"bot\":2,\"player\":7,", Diary.Line(Done), StringComparison.Ordinal);
        Assert.Contains("\"end\":\"Paid\",\"leg\":\"Sell\",", Diary.Line(Done), StringComparison.Ordinal);
        Assert.Contains("\"part\":\"Helper\",\"way\":\"Fast\"", Diary.Line(Done), StringComparison.Ordinal);
        Assert.EndsWith("\"putBacks\":1}", Diary.Line(Done), StringComparison.Ordinal);
        Assert.Contains("\"end\":null", Diary.Line(Begun), StringComparison.Ordinal);
    }

    [Fact]
    public void TheLastLineOfABotsDayCounts()
    {
        var other = Begun with { Bot = 1 };
        var nextDay = Begun with { Day = 4 };

        var read = Diary.Read([Diary.Line(Begun), Diary.Line(other), string.Empty, Diary.Line(Done), Diary.Line(nextDay)]);

        Assert.Equal([Done, other, nextDay], read.Lines);
        Assert.Empty(read.Unreadable);
    }

    // The program died while it wrote: what it had begun is still there, without an end, and that a line is broken is told of.
    [Theory]
    [InlineData(1)]
    [InlineData(40)]
    [InlineData(200)]
    public void AHalfWrittenLastLineLeavesTheFirst(int written)
    {
        var read = Diary.Read([Diary.Line(Begun), Diary.Line(Done)[..written]]);

        Assert.Equal([Begun], read.Lines);
        Assert.Equal([2], read.Unreadable);
    }

    // Such a line may be an evening's only one, so it is not passed over in silence; the lines after it are read all the same.
    [Theory]
    [InlineData("{\"day\":1,\"bot\"")]
    [InlineData("{}")]
    [InlineData("null")]
    public void ALineThatCannotBeReadIsToldOfByItsNumberInTheFile(string broken)
    {
        var read = Diary.Read([Diary.Line(Begun), string.Empty, broken, Diary.Line(Done)]);

        Assert.Equal([Done], read.Lines);
        Assert.Equal([3], read.Unreadable);
    }

    // The next evening's program wrote on after the broken line, on the same one: both are lost, and that is told of.
    [Fact]
    public void ALineCutOffByACrashAndTheNextDaysAreOneThatCannotBeRead()
    {
        var read = Diary.Read([Diary.Line(Begun), Diary.Line(Done)[..60] + Diary.Line(Begun with { Day = 4 })]);

        Assert.Equal([Begun], read.Lines);
        Assert.Equal([2], read.Unreadable);
    }

    [Fact]
    public void AnEmptyDiaryHasNoEvenings()
    {
        Assert.Empty(Diary.Read([]).Lines);
        Assert.Empty(Diary.Read([]).Unreadable);
    }

    // The program ran twice for the same evening: what the first run came to is not hidden by the second.
    [Fact]
    public void AnEveningWrittenOfAgainAfterItsEndIsToldOf()
    {
        var lost = Done with { End = EndReason.Lost, Leg = Leg.Home };

        var read = Diary.Read([Diary.Line(Begun), Diary.Line(lost), Diary.Line(Begun), Diary.Line(Done)]);

        Assert.Equal([lost], read.Lines);
        Assert.Equal([3], read.Twice);
        Assert.Equal([3], Diary.Read([Diary.Line(lost), Diary.Line(Done)]).Twice);
    }

    // The first was broken off, and its line has no end: to begin again is as bad as to end again.
    [Fact]
    public void AnEveningBegunAgainIsToldOf()
    {
        var again = Begun with { Began = T + TimeSpan.FromHours(1) };

        var read = Diary.Read([Diary.Line(Begun), Diary.Line(again), Diary.Line(Done with { Began = again.Began })]);

        Assert.Equal([Begun], read.Lines);
        Assert.Equal([3], read.Twice);
    }

    [Fact]
    public void TheTwoOfAnEveningAreNotTheSameTwice()
    {
        DiaryLine[] both = [Begun, Begun with { Bot = 1 }, Done, Done with { Bot = 1 }];

        Assert.Empty(Diary.Read(both.Select(Diary.Line)).Twice);
        Assert.Equal([3], Diary.Read(both.Concat(both).Select(Diary.Line)).Twice);
    }
}
