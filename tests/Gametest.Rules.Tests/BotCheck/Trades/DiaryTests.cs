using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// The bots' diary: what is written is read back, and no evening goes missing in it.
public class DiaryTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 26, 19, 42, 7, 123, TimeSpan.Zero);
    private static readonly DiaryLine Begun = new(3, 2, 7, "the silo's ore", Part.Helper, T, null, null, null, string.Empty, 0, 0, 0, 0, 0, 0, 0);

    private static readonly DiaryLine Done = Begun with
    {
        Ended = T + TimeSpan.FromSeconds(605.5), End = EndReason.Paid, Leg = Leg.Sell, Detail = "100 delivered, \"377\" sold, 23 left",
        OreLifted = 500, OreDelivered = 100, OreSold = 377, WhBefore = 1, WhAfter = 19_965, Heard = 2, PutBacks = 1,
    };

    [Fact]
    public void ALineIsReadBackAsItWasWritten()
    {
        Assert.Equal([Begun], Diary.Read([Diary.Line(Begun)]));
        Assert.Equal([Done], Diary.Read([Diary.Line(Done)]));
        Assert.DoesNotContain('\n', Diary.Line(Done));
    }

    [Fact]
    public void ALineSaysItsEndingInWords()
    {
        Assert.StartsWith("{\"day\":3,\"bot\":2,\"player\":7,", Diary.Line(Done), StringComparison.Ordinal);
        Assert.Contains("\"end\":\"Paid\",\"leg\":\"Sell\",", Diary.Line(Done), StringComparison.Ordinal);
        Assert.Contains("\"part\":\"Helper\"", Diary.Line(Done), StringComparison.Ordinal);
        Assert.EndsWith("\"putBacks\":1}", Diary.Line(Done), StringComparison.Ordinal);
        Assert.Contains("\"end\":null", Diary.Line(Begun), StringComparison.Ordinal);
    }

    [Fact]
    public void TheLastLineOfABotsDayCounts()
    {
        var other = Begun with { Bot = 1 };
        var nextDay = Begun with { Day = 4 };

        var read = Diary.Read([Diary.Line(Begun), Diary.Line(other), string.Empty, Diary.Line(Done), Diary.Line(nextDay)]);

        Assert.Equal([Done, other, nextDay], read);
    }

    // The program died while it wrote: what it had begun is still there, without an end.
    [Theory]
    [InlineData(1)]
    [InlineData(40)]
    [InlineData(200)]
    public void AHalfWrittenLastLineIsPassedOver(int written) =>
        Assert.Equal([Begun], Diary.Read([Diary.Line(Begun), Diary.Line(Done)[..written]]));

    // Such a line may be an evening's only one, so it is not passed over in silence.
    [Theory]
    [InlineData("{\"day\":1,\"bot\"")]
    [InlineData("{}")]
    [InlineData("null")]
    public void ALineBeforeTheLastThatCannotBeReadIsToldOf(string broken)
    {
        var told = Assert.Throws<FormatException>(() => Diary.Read([Diary.Line(Begun), broken, Diary.Line(Done)]));

        Assert.Contains("line 2", told.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyDiaryHasNoEvenings() => Assert.Empty(Diary.Read([]));
}
