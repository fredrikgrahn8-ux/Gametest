using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// A mark that names whom it is for, as a click sends it, in a world with a fight: it asks all that Tab's asks there, begins the lock as
/// Tab's does, and is the fighter's at once. The figures are the tests' own, with a suit of 200 and a pause of a second.
/// </summary>
public class CellFightNamedMarkTests
{
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const int One = 1;
    private const int Two = 2;
    private const int Three = 3;

    private static readonly FightFigures Ours = FightFile.Parse(OurFight.Json);

    // On one who stands still and has not fired a lock grows so much in a turn, and is full after so many.
    private static readonly int Slow = Ours.LockGrowsSlow;
    private static readonly uint Full = (uint)((FightLock.Full + Slow - 1) / Slow);

    private const int TooFar = 10_001;
    private const int ARun = 60; // centimetres a turn

    // Player 1 stands 20 m outside the town's edge.
    private static readonly State AtOne = new(Outpost.XCm + Outpost.RadiusCm + 2_000, Outpost.ZCm, 0);

    [Fact]
    public void TheNamedOneIsMarkedAndTheLockGrowsAsTabs()
    {
        var (named, tab) = (New(), New());
        named.Join(Three, East(2_000), "abc");
        tab.Leave(Two);
        tab.Join(Three, East(2_000), "abc");

        Assert.Equal((Three, Three), (named.Mark(One, named.Turn, Three), tab.Mark(One, tab.Turn)));

        // At once, for the screens and the neighbours too, and not first in the next turn.
        Assert.Equal((Three, 0), Held(named));
        for (uint turn = 1; turn <= Full + 3; turn++)
        {
            Assert.Equal((Three, (int)Math.Min(FightLock.Full, turn * Slow)), HeldAfter(named, turn));
            Assert.Equal(HeldAfter(tab, turn), Held(named));
        }

        Assert.Equal((Three, 100), ShownMarked(named, Full + 4));
    }

    [Fact]
    public void AnotherNamedTakesTheMarkOverAndBeginsAtNought()
    {
        var (cell, turn) = Locked();
        cell.Join(Three, East(2_000), "abc");
        Assert.Equal((Two, FightLock.Full), Held(cell));

        Assert.Equal(Three, cell.Mark(One, turn + 1, Three));

        Assert.Equal((Three, 0), Held(cell));
        Assert.Equal((Three, 0), HeldAfter(cell, ++turn));
        Assert.Equal((Three, Slow), HeldAfter(cell, ++turn));

        // What is fired from now on goes at the new one, and nothing of it at the old.
        cell.Press(One, Burst, 1, ++turn);
        var went = Assert.Single(cell.RunFight(turn), e => e.Kind == FightEventKind.Went);
        Assert.Equal(Three, went.At);
        Assert.True(cell.FighterOf(Three)!.SuitTenths < Ours.SuitTenths);
        Assert.Equal(Ours.SuitTenths, cell.FighterOf(Two)!.SuitTenths);

        // And back again: the lock of before is not found.
        Assert.Equal(Two, cell.Mark(One, turn, Two));
        Assert.Equal((Two, 0), Held(cell));
    }

    [Fact]
    public void TheSameOneNamedKeepsTheLock()
    {
        var (cell, turn) = Locked();
        Assert.Null(cell.Mark(One, turn + 1, Two));
        Assert.Equal((Two, FightLock.Full), Held(cell));
        Assert.Equal((Two, FightLock.Full), HeldAfter(cell, turn + 1));
    }

    // Each is out of it for one reason alone: with that gone the same one is marked. Player 1 has marked nobody, or player 2.
    [Theory]
    [InlineData("down", false)]
    [InlineData("down", true)]
    [InlineData("in town", false)]
    [InlineData("in town", true)]
    [InlineData("too far", false)]
    [InlineData("too far", true)]
    [InlineData("not perceived", false)]
    [InlineData("not perceived", true)]
    public void WhoMayNotBeMarkedIsRefusedAndWhatWasMarkedStays(string why, bool hasMarked)
    {
        var cell = New();
        cell.Join(Three, why switch { "in town" => West(2_050), "too far" => East(TooFar - ((int)Full * ARun)), "not perceived" => East(9_000), _ => East(800) }, "abc", condition: why == "down" ? new(0, BodyState.Downed) : null);
        if (hasMarked)
        {
            Assert.Equal(Two, cell.Mark(One, 0, Two));
        }

        uint turn = 0;
        while (turn < Full)
        {
            // He runs away and is noticed all the way, and in the last turn he is a centimetre too far off.
            turn++;
            Moves(cell, turn, why == "too far" ? East(TooFar - ((int)(Full - turn) * ARun)) : null);
            HeldAfter(cell, turn);
        }

        var isSeen = cell.Tick(turn).Single(s => s.PlayerId == One).Message.Others.Any(o => o.PlayerId == Three);
        Assert.Equal(why != "not perceived", isSeen);
        (int?, int) before = hasMarked ? (Two, FightLock.Full) : (null, 0);
        Assert.Equal(before, Held(cell));

        Assert.Null(cell.Mark(One, turn + 1, Three));

        Assert.Equal(before, Held(cell));
        Assert.Equal(before, HeldAfter(cell, ++turn));

        switch (why)
        {
            case "down":
                cell.FighterOf(Three)!.Mend(Ours);
                break;
            case "in town":
                Moves(cell, turn + 1, West(1_950));
                break;
            case "too far":
                Moves(cell, turn + 1, East(TooFar - 1));
                break;
            default:
                // He runs, and is noticed.
                for (var step = 1; step <= 20; step++)
                {
                    Moves(cell, turn + 1, East(9_000 - (step * ARun)));
                    HeldAfter(cell, ++turn);
                }

                break;
        }

        HeldAfter(cell, ++turn);
        Assert.Equal(Three, cell.Mark(One, turn, Three));
        Assert.Equal((Three, 0), Held(cell));
    }

    [Theory]
    [InlineData(One)]
    [InlineData(99)]
    [InlineData(-1)]
    public void NeitherOneselfNorNobodyIsMarked(int whom)
    {
        var (cell, turn) = Locked();
        Assert.Null(cell.Mark(One, turn, whom));
        Assert.Equal((Two, FightLock.Full), Held(cell));
    }

    [Fact]
    public void WhoLiesThereMarksNobodyByNameEither()
    {
        var cell = New();
        cell.Join(Three, East(500), "abc", condition: new(0, BodyState.Downed));
        Assert.Null(cell.Mark(Three, 1, Two));
        Assert.Null(cell.FighterOf(Three)!.Marked);
    }

    // The window sends ClearMark for a second Tab, and Esc sends the very same; then Tab is for the nearest again.
    [Fact]
    public void TabRightAfterANamedMarkIsTheNearestsOnceTheNamedIsLetGo()
    {
        var cell = New();
        cell.Join(Three, East(2_000), "abc");
        Assert.Equal(Three, cell.Mark(One, 1, Three));

        Assert.Null(cell.Mark(One, 1));
        Assert.Equal((Three, 0), Held(cell));

        Assert.True(cell.ClearMark(One));
        Assert.Equal((null, 0), Held(cell));
        Assert.False(cell.ClearMark(One));
        Assert.Equal(Two, cell.Mark(One, 1));
        Assert.Equal((Two, 0), Held(cell));
        Assert.Equal((Two, 0), HeldAfter(cell, 1));
        Assert.Equal((Two, Slow), HeldAfter(cell, 2));
    }

    // Esc lets go of a named mark for good, with the lock and what waits to be fired at it, as Tab does.
    [Fact]
    public void ANamedMarkThatIsLetGoTakesTheWaitingShotWithIt()
    {
        var (cell, turn) = Locked();
        cell.Press(One, Burst, 1, ++turn);
        HeldAfter(cell, turn);
        cell.Press(One, Burst, 2, turn += (uint)Ours.PauseTurns - 2);
        Assert.Equal(Two, HeldAfter(cell, turn).Marked);
        Assert.Empty(cell.AnswersToTell());

        Assert.True(cell.ClearMark(One));
        Assert.Equal((null, 0), Held(cell));
        Assert.Equal((null, 0), HeldAfter(cell, ++turn));
        Assert.Equal((2, (byte)FightRefusal.NobodyMarked), Assert.Single(cell.AnswersToTell()).Answer is var answer ? (answer.Number, answer.Why) : default);
    }

    // The turns of a stall are no time for the lock on the new one, though the old one's was reckoned before it.
    [Fact]
    public void AnotherNamedAfterAStallBeginsAtNought()
    {
        var (cell, turn) = Locked();
        cell.Join(Three, East(2_000), "abc");
        turn += 12;
        Assert.Equal(Three, cell.Mark(One, turn, Three));
        Assert.Equal((Three, 0), HeldAfter(cell, turn));
        Assert.Equal((Three, Slow), HeldAfter(cell, turn + 1));
    }

    // Player 2 stands 10 m from player 1, both still.
    private static Cell New()
    {
        var cell = new Cell { Fight = new(Ours, 0x9E37_79B9_7F4A_7C15, OurFight.Json), Outpost = true };
        cell.Join(One, AtOne, "abc");
        cell.Join(Two, East(1_000), "abc");
        return cell;
    }

    // The mark is a click's.
    private static (Cell Cell, uint Turn) Locked()
    {
        var cell = New();
        Assert.Equal(Two, cell.Mark(One, 0, Two));
        for (uint turn = 1; turn <= Full; turn++)
        {
            HeldAfter(cell, turn);
        }

        return (cell, Full);
    }

    // From player 1: away from the town, and towards it.
    private static State East(int cm) => AtOne with { XCm = AtOne.XCm + cm };

    private static State West(int cm) => AtOne with { XCm = AtOne.XCm - cm };

    // Player 3 alone moves.
    private static void Moves(Cell cell, uint turn, State? to)
    {
        if (to is { } at)
        {
            Assert.Equal(UpdateResult.Updated, cell.Update(Three, new PlayerState(turn * 2, at)));
        }
    }

    // Whom player 1 has marked and how full the lock is, in hundredths of a percent. The rest of the cell reads the same.
    private static (int? Marked, int Lock) Held(Cell cell)
    {
        var he = cell.FighterOf(One)!;
        var copy = cell.Copies.Single(c => c.PlayerId == One);
        Assert.Equal((he.Marked ?? 0, he.Lock / 10), (copy.LockTarget, copy.LockQuality));
        return (he.Marked, he.Lock);
    }

    // The same after the fight and the tick of a turn.
    private static (int? Marked, int Lock) HeldAfter(Cell cell, uint turn)
    {
        cell.RunFight(turn);
        cell.Tick(turn);
        return Held(cell);
    }

    private static (int Whom, int Percent) ShownMarked(Cell cell, uint turn)
    {
        cell.RunFight(turn);
        return cell.Tick(turn).Single(s => s.PlayerId == One).Message.Others.Where(o => o.Marked).Select(o => (o.PlayerId, (int)o.YourLock)).SingleOrDefault();
    }
}
