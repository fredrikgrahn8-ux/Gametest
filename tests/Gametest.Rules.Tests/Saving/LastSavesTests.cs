using Gametest.Rules.Saving;

namespace Gametest.Rules.Tests.Saving;

// One who goes is saved first: the save is sent again every second, and after ten seconds it goes without.
public class LastSavesTests
{
    private readonly LastSaves last = new(everyTurns: 10, atMostTurns: 100);

    [Fact]
    public void OneGoesWhenASaveThatHasItIsAnswered()
    {
        last.Keep([1, 2], 500);
        Assert.Equal([1, 2], last.Due(500));
        Assert.Empty(last.Ready(500));
        last.Sent(500, [1, 2, 9]);

        last.Answered(500);

        Assert.Equal([(1, true), (2, true)], last.Ready(501));
        last.Keep([1], 501);
        Assert.Empty(last.Ready(501));
    }

    // A save of others, or of itself before it was to go, is not its last.
    [Fact]
    public void AnAnswerToAnotherSaveDoesNotDo()
    {
        last.Sent(499, [1]);
        last.Keep([1], 500);
        last.Sent(500, [1]);
        last.Sent(503, [9]);

        last.Answered(499);
        last.Answered(503);

        Assert.Empty(last.Ready(504));
    }

    [Fact]
    public void ItIsSentAgainEveryTenTurnsAndAnyAnswerDoes()
    {
        last.Keep([1], 500);
        last.Sent(500, [1]);
        last.Keep([1], 509);
        Assert.Empty(last.Due(509));
        last.Keep([1], 510);
        Assert.Equal([1], last.Due(510));
        last.Sent(510, [1]);
        Assert.Empty(last.Due(511));

        last.Answered(500);

        Assert.Equal([(1, true)], last.Ready(511));
    }

    // One that could not be in the save, as its row is awaited, is due until it is.
    [Fact]
    public void OneThatWasLeftOutOfTheSaveIsDueInTheNextTurn()
    {
        last.Keep([1], 500);
        last.Sent(500, [9]);

        Assert.Equal([1], last.Due(501));
    }

    [Fact]
    public void AfterTenSecondsItGoesWithoutOne()
    {
        for (var turn = 500u; turn < 600; turn++)
        {
            last.Keep([1], turn);
            Assert.Empty(last.Ready(turn));
            last.Sent(turn, last.Due(turn));
        }

        last.Keep([1], 600);

        Assert.Equal([(1, false)], last.Ready(600));
    }

    // Its window was back, or it was shot down: when it is to go again, it begins anew.
    [Fact]
    public void OneThatStaysAfterAllIsForgotten()
    {
        last.Keep([1], 500);
        last.Sent(500, [1]);
        last.Keep([], 501);
        last.Answered(500);

        last.Keep([1], 590);
        Assert.Empty(last.Ready(590));
        Assert.Equal([1], last.Due(590));
        last.Keep([1], 689);
        Assert.Empty(last.Ready(689));
    }
}
