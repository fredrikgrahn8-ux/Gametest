using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A hand-over sent to a cell server that may fall before it adopts: kept, sent again to the server that gets the
// fallen one's cells, taken back when they are the giver's, and dropped once the player's states stop coming.
public class KeptHandOversTests
{
    // Server 3 west of x = 0, server 2 east of it.
    private static readonly Partition Before = Partition.SplitAtX(0, 3, 2);

    // A hand-over of player 26 standing at x, carrying a cell with its charge and draw.
    private static HandOver At(int xCm) =>
        new(26, new State(xCm, 0, 0), 40, Carried: [9], ChargesWh: [12], DrawnWh: [3]);

    private static KeptHandOvers Keeping(int xCm, uint turn = 100)
    {
        var kept = new KeptHandOvers(keepTurns: 100, quietTurns: 10);
        kept.Keep(2, At(xCm), turn);
        return kept;
    }

    [Fact]
    public void AHandOverIsKeptAfterItIsSent()
    {
        var kept = Keeping(500);

        Assert.True(kept.Holds(26));
        Assert.Empty(kept.Expire(105));
        Assert.True(kept.Holds(26));
    }

    [Fact]
    public void WhenTheTargetFallsItGoesAgainToTheServerThatGetsTheLeaf()
    {
        var kept = Keeping(500);

        var again = Assert.Single(kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h));

        Assert.Equal(26, again.PlayerId);
        Assert.Equal(2, again.Fallen);
        Assert.Equal(1, again.To);
        Assert.False(again.TakenBack);
        Assert.Equal(At(500), again.HandOver);
        Assert.True(kept.Holds(26));
    }

    [Fact]
    public void TheHandOverGoesAgainWithTheLatestStateAndTheSameThings()
    {
        var kept = Keeping(500);

        var again = Assert.Single(kept.TargetsFell(
            [new Move(2, 1)],
            Before.Reassign(2, 1),
            3,
            h => h with { State = new State(800, 0, 0), LastTurn = 55 }));

        Assert.Equal(new State(800, 0, 0), again.HandOver.State);
        Assert.Equal(55u, again.HandOver.LastTurn);
        Assert.Equal([9], again.HandOver.Carried);
        Assert.Equal([12], again.HandOver.ChargesWh);
        Assert.Equal([3], again.HandOver.DrawnWh);
    }

    [Fact]
    public void TheLeafIsJudgedByTheLatestState()
    {
        var kept = Keeping(500);

        // Back over the border at -500: the leaf is the giver's own.
        var again = Assert.Single(kept.TargetsFell(
            [new Move(2, 1)],
            Before.Reassign(2, 1),
            3,
            h => h with { State = new State(-500, 0, 0) }));

        Assert.True(again.TakenBack);
    }

    [Fact]
    public void AKeptHandOverSentAgainIsKeptForItsNewTarget()
    {
        var kept = Keeping(500);
        kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h);

        Assert.Empty(kept.TargetsFell([new Move(2, 4)], Before.Reassign(2, 1).Reassign(2, 4), 3, h => h));
        var again = Assert.Single(kept.TargetsFell([new Move(1, 4)], Before.Reassign(2, 4), 3, h => h));
        Assert.Equal(1, again.Fallen);
        Assert.Equal(4, again.To);
    }

    [Fact]
    public void WhenTheLeafIsTheGiversOwnThePlayerIsTakenBack()
    {
        var kept = Keeping(500);

        var again = Assert.Single(kept.TargetsFell([new Move(2, 3)], Before.Reassign(2, 3), 3, h => h));

        Assert.True(again.TakenBack);
        Assert.Equal(3, again.To);
        Assert.False(kept.Holds(26));
    }

    [Fact]
    public void AnotherServersFallChangesNothing()
    {
        var kept = Keeping(500);

        Assert.Empty(kept.TargetsFell([new Move(5, 1)], Before.Reassign(5, 1), 3, h => h));
        Assert.True(kept.Holds(26));
    }

    [Fact]
    public void ItIsDroppedWhenTheStatesStopComingForTheRouteSwitched()
    {
        var kept = Keeping(500);
        kept.Heard(26, 104);

        Assert.Empty(kept.Expire(114));
        Assert.Equal([26], kept.Expire(115));
        Assert.False(kept.Holds(26));
        Assert.Empty(kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h));
    }

    [Fact]
    public void ItIsDroppedAfterAHundredTurnsThoughTheStatesStillCome()
    {
        var kept = Keeping(500);
        for (var turn = 101u; turn < 200; turn++)
        {
            kept.Heard(26, turn);
        }

        Assert.Empty(kept.Expire(199));
        kept.Heard(26, 200);
        Assert.Equal([26], kept.Expire(200));
        Assert.False(kept.Holds(26));
    }

    [Fact]
    public void AnOlderStateDoesNotMoveTheLastHeardBack()
    {
        var kept = Keeping(500);
        kept.Heard(26, 108);
        kept.Heard(26, 102);

        Assert.Empty(kept.Expire(118));
    }

    [Fact]
    public void AStateOfAnotherPlayerKeepsNothing()
    {
        var kept = Keeping(500);
        kept.Heard(27, 109);

        Assert.False(kept.Holds(27));
        Assert.Equal([26], kept.Expire(111));
    }

    [Fact]
    public void APlayerThatLeftIsForgotten()
    {
        var kept = Keeping(500);

        Assert.True(kept.Forget(26));
        Assert.False(kept.Holds(26));
        Assert.False(kept.Forget(26));
    }

    [Fact]
    public void ASecondKeepReplacesTheFirst()
    {
        var kept = Keeping(500);
        kept.Keep(4, At(600), 150);

        Assert.Empty(kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h));
        Assert.Empty(kept.Expire(159));
        Assert.Single(kept.TargetsFell([new Move(4, 1)], Partition.SplitAtX(0, 3, 1), 3, h => h));
    }

    [Fact]
    public void APlayerThatIsAMemberHereAgainIsNeitherSentAgainNorTakenBack()
    {
        var kept = Keeping(500);

        Assert.Empty(kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h, id => id == 26));
        Assert.False(kept.Holds(26));
    }

    [Fact]
    public void AnotherPlayersMembershipKeepsTheHandOver()
    {
        var kept = Keeping(500);

        Assert.Single(kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h, id => id == 27));
    }

    [Fact]
    public void InTransitListsEachKeptPlayerWithItsTarget()
    {
        var kept = new KeptHandOvers(keepTurns: 100, quietTurns: 10);
        kept.Keep(2, At(500) with { PlayerId = 30 }, 100);
        kept.Keep(2, At(500), 100);

        Assert.Equal([new InTransit(26, 2), new InTransit(30, 2)], kept.InTransit());

        kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h);

        Assert.Equal([new InTransit(26, 1), new InTransit(30, 1)], kept.InTransit());
    }

    [Fact]
    public void ATakenPlayerWhoseTargetIsUnchangedIsForgotten()
    {
        var kept = Keeping(500);

        Assert.Equal([26], kept.ForgetTaken([26], [new InTransit(26, 2)]));
        Assert.False(kept.Holds(26));
    }

    [Fact]
    public void ATakenPlayerWhoseTargetChangedSinceThatReportIsNotForgotten()
    {
        var kept = Keeping(500);
        kept.TargetsFell([new Move(2, 1)], Before.Reassign(2, 1), 3, h => h);

        Assert.Empty(kept.ForgetTaken([26], [new InTransit(26, 2)]));
        Assert.Equal([new InTransit(26, 1)], kept.InTransit());
    }

    [Fact]
    public void ATakenPlayerTheReportDidNotListIsNotForgotten()
    {
        var kept = Keeping(500);

        Assert.Empty(kept.ForgetTaken([26], []));
        Assert.True(kept.Holds(26));
    }

    // Nobody sits at its window, so no state comes: that it is quiet says nothing. It is handed over so, or the window closes after.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneWithoutAWindowIsNotDroppedForBeingQuiet(bool closedBefore)
    {
        var kept = new KeptHandOvers(keepTurns: 100, quietTurns: 10);
        kept.Keep(2, At(500) with { Away = closedBefore }, 100);
        if (!closedBefore)
        {
            kept.IsAlone(26, 105);
        }

        kept.IsAlone(27, 105);

        Assert.Empty(kept.Expire(199));
        Assert.True(kept.Holds(26));
        Assert.False(kept.Holds(27));
        Assert.Equal([26], kept.Expire(200));
    }

    // Its window closes while the hand-over waits for the world module's word, and is not sent yet.
    [Fact]
    public void ThatNobodySitsThereIsRememberedUntilTheHandOverIsSent()
    {
        var kept = new KeptHandOvers(keepTurns: 100, quietTurns: 10);
        kept.IsAlone(26, 95);
        kept.Keep(2, At(500), 100);

        Assert.Empty(kept.Expire(150));

        // Of the next hand-over it says nothing.
        Assert.True(kept.Forget(26));
        kept.Keep(2, At(500), 150);
        Assert.Equal([26], kept.Expire(161));
    }

    // It came here again, or it was said of one that is on another server altogether.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThatNobodySatThereIsForgottenAgain(bool cameHere)
    {
        var kept = new KeptHandOvers(keepTurns: 100, quietTurns: 10);
        kept.IsAlone(26, 95);
        if (cameHere)
        {
            Assert.False(kept.Forget(26));
        }
        else
        {
            Assert.Empty(kept.Expire(195));
        }

        kept.Keep(2, At(500), 195);

        Assert.Equal([26], kept.Expire(206));
    }
}
