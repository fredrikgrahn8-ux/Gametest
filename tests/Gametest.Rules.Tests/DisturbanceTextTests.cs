using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Tests;

// The words for the disturbances.
public class DisturbanceTextTests
{
    private const int LongestLine = 84;

    [Fact]
    public void TheLineSaysWhereTheToolIs()
    {
        const string head = "the casing binds on the cut: 7 s";
        var casing = DisturbanceKind.CasingBinds;
        var counting = DisturbancePhase.Counting;
        Assert.Equal(head + " · answer: Cool the Cut", DisturbanceText.Line(casing, counting, 7, false, ToolWhere.InHand));
        Assert.Equal(head + " · H for the cutting torch", DisturbanceText.Line(casing, counting, 7, false, ToolWhere.Packed));
        Assert.Equal(head + " · swapping to the cutting torch", DisturbanceText.Line(casing, counting, 7, false, ToolWhere.ComingToHand));
        Assert.Equal(head + " · the cutting torch is not packed", DisturbanceText.Line(casing, counting, 7, false, ToolWhere.NotPacked));

        var lock1 = DisturbanceKind.LockCountdown;
        const string lockHead = "the lock counts toward an alarm: 7 s";
        Assert.StartsWith(lockHead + " · answer: ", DisturbanceText.Line(lock1, counting, 7, false, ToolWhere.InHand), StringComparison.Ordinal);
        Assert.Equal(lockHead + " · H for the breaching tool", DisturbanceText.Line(lock1, counting, 7, false, ToolWhere.Packed));
        Assert.Equal(lockHead + " · swapping to the breaching tool", DisturbanceText.Line(lock1, counting, 7, false, ToolWhere.ComingToHand));
        Assert.Equal(lockHead + " · the breaching tool is not packed", DisturbanceText.Line(lock1, counting, 7, false, ToolWhere.NotPacked));

        Assert.Equal(
            "the casing binds on the cut · the cutting torch is not packed",
            DisturbanceText.Line(casing, counting, null, false, ToolWhere.NotPacked));
        Assert.Equal(
            "the lock counts toward an alarm · H for the breaching tool",
            DisturbanceText.Line(lock1, counting, null, false, ToolWhere.Packed));
    }

    [Fact]
    public void WhereDoesNotChangeASettledLine()
    {
        foreach (var kind in new[] { DisturbanceKind.LockCountdown, DisturbanceKind.CasingBinds })
        {
            foreach (var where in new[] { ToolWhere.NotPacked, ToolWhere.Packed, ToolWhere.ComingToHand, ToolWhere.InHand })
            {
                foreach (var phase in new[] { DisturbancePhase.Answered, DisturbancePhase.WentOff })
                {
                    foreach (var alarm in new[] { false, true })
                    {
                        Assert.Equal(
                            DisturbanceText.Line(kind, phase, null, alarm),
                            DisturbanceText.Line(kind, phase, null, alarm, where));
                    }
                }
            }
        }
    }

    [Fact]
    public void EveryCountingLineFitsAboveTheButtons()
    {
        var longest = 0;
        foreach (var kind in new[] { DisturbanceKind.LockCountdown, DisturbanceKind.CasingBinds })
        {
            foreach (var where in new[] { ToolWhere.NotPacked, ToolWhere.Packed, ToolWhere.ComingToHand, ToolWhere.InHand })
            {
                var line = DisturbanceText.Line(kind, DisturbancePhase.Counting, 10, false, where);
                Assert.True(line.Length <= 72, line);
                longest = Math.Max(longest, line.Length);
            }
        }

        Assert.Equal(72, longest);
    }

    [Fact]
    public void MissingSaysWhereItWas()
    {
        Assert.Equal("; the cutting torch was not packed", DisturbanceText.Missing(ToolWhere.NotPacked, ThingKind.Torch));
        Assert.Equal("; the cutting torch was in the backpack", DisturbanceText.Missing(ToolWhere.Packed, ThingKind.Torch));
        Assert.Equal("; the cutting torch was still coming to hand", DisturbanceText.Missing(ToolWhere.ComingToHand, ThingKind.Torch));
        Assert.Equal("", DisturbanceText.Missing(ToolWhere.InHand, ThingKind.Torch));
        Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Missing((ToolWhere)9, ThingKind.Torch));
    }

    [Fact]
    public void TheLocksWords()
    {
        Assert.Equal("the lock's countdown", DisturbanceText.Name(DisturbanceKind.LockCountdown));
        Assert.Equal("the lock counts toward an alarm", DisturbanceText.Comes(DisturbanceKind.LockCountdown));
        Assert.Equal("the lock is worn 30 %", DisturbanceText.Cause(DisturbanceKind.LockCountdown));
        Assert.Equal("the alarm goes off", DisturbanceText.Price(DisturbanceKind.LockCountdown, 1));
        Assert.Equal(
            "the alarm goes off, heard to 1000 m for 60 s",
            DisturbanceText.Consequence(DisturbanceKind.LockCountdown, 1));
    }

    [Fact]
    public void TheComesLineTellsTheRowsSeconds()
    {
        Assert.Equal(
            "the lock counts toward an alarm, 10 s to answer",
            DisturbanceText.Came(Disturbances.ForSilo(1, WorkWay.Fast)!));
        Assert.Equal(
            "the lock counts toward an alarm, 7 s to answer",
            DisturbanceText.Came(new Disturbance(DisturbanceKind.LockCountdown, 1, [WorkWay.Fast], 50, 7, ToolAbility.FreezeTheCounter)));
    }

    [Fact]
    public void NoneHasNoWords()
    {
        foreach (var kind in new[] { DisturbanceKind.None, (DisturbanceKind)200 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Name(kind));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Comes(kind));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Cause(kind));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Price(kind, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Consequence(kind, 1));
        }
    }

    [Fact]
    public void TheLockIsShownAheadInFastAndSafe()
    {
        Assert.Equal(
            [
                "step 2, fast: the lock counts toward an alarm at 15 s (the lock is worn 30 %)",
                "10 s to answer: Freeze the Counter (breaching tool), or the alarm goes off",
            ],
            DisturbanceText.Ahead(1, WorkWay.Fast));
        Assert.Equal(
            [
                "step 2, safe: the lock counts toward an alarm at 45 s (the lock is worn 30 %)",
                "10 s to answer: Freeze the Counter (breaching tool), or the alarm goes off",
            ],
            DisturbanceText.Ahead(1, WorkWay.Safe));
    }

    [Fact]
    public void QuietIsQuiet() =>
        Assert.Equal(["step 2, quiet: nothing disturbs it"], DisturbanceText.Ahead(1, WorkWay.Quiet));

    [Fact]
    public void TheCasingsWords()
    {
        Assert.Equal("the binding casing", DisturbanceText.Name(DisturbanceKind.CasingBinds));
        Assert.Equal("the casing binds on the cut", DisturbanceText.Comes(DisturbanceKind.CasingBinds));
        Assert.Equal("the casing's wall is 12 mm", DisturbanceText.Cause(DisturbanceKind.CasingBinds));
        Assert.Equal("step 1 is done over", DisturbanceText.Price(DisturbanceKind.CasingBinds, 1));
        Assert.Equal("step 3 is done over", DisturbanceText.Price(DisturbanceKind.CasingBinds, 3));
        Assert.Equal("step 1 is done over", DisturbanceText.Consequence(DisturbanceKind.CasingBinds, 1));
        Assert.Equal(
            "the casing binds on the cut, 10 s to answer",
            DisturbanceText.Came(Disturbances.ForSilo(0, WorkWay.Fast)!));
    }

    [Fact]
    public void TheCasingIsShownAheadInFastAndSafe()
    {
        Assert.Equal(
            [
                "step 1, fast: the casing binds on the cut at 10 s (the casing's wall is 12 mm)",
                "10 s to answer: Cool the Cut (cutting torch), or step 1 is done over",
            ],
            DisturbanceText.Ahead(0, WorkWay.Fast));
        Assert.Equal(
            [
                "step 1, safe: the casing binds on the cut at 30 s (the casing's wall is 12 mm)",
                "10 s to answer: Cool the Cut (cutting torch), or step 1 is done over",
            ],
            DisturbanceText.Ahead(0, WorkWay.Safe));
    }

    [Fact]
    public void QuietCasingIsQuiet() =>
        Assert.Equal(["step 1, quiet: nothing disturbs it"], DisturbanceText.Ahead(0, WorkWay.Quiet));

    [Fact]
    public void AnOpenSiloHasNothingAhead()
    {
        Assert.Empty(DisturbanceText.Ahead(4, WorkWay.Fast));
        Assert.Empty(DisturbanceText.Ahead(7, WorkWay.Safe));
    }

    [Theory]
    [InlineData(250, 150, false, 0L, 10)]
    [InlineData(250, 241, false, 0L, 1)]
    [InlineData(250, 249, true, 50L, 1)]
    [InlineData(250, 250, false, 0L, 0)]
    [InlineData(250, 240, false, 5000L, 1)]
    [InlineData(250, 100, false, 0L, 10)]
    [InlineData(250, 260, false, 0L, 0)]
    [InlineData(250, 150, true, 2000L, 8)]
    public void SecondsLeftCountDown(int endTurn, int turnsIntoStep, bool working, long msSince, int expected) =>
        Assert.Equal(expected, DisturbanceText.SecondsLeft(endTurn, turnsIntoStep, working, msSince));

    [Fact]
    public void TheMillisecondsSinceCountOnlyWhileWorking()
    {
        Assert.Equal(1, DisturbanceText.SecondsLeft(250, 240, false, 5000));
        Assert.Equal(0, DisturbanceText.SecondsLeft(250, 240, true, 5000));
    }

    [Fact]
    public void TheLineFollowsThePhase()
    {
        const DisturbanceKind kind = DisturbanceKind.LockCountdown;
        Assert.Equal(
            "the lock counts toward an alarm: 7 s · answer: Freeze the Counter",
            DisturbanceText.Line(kind, DisturbancePhase.Counting, 7, false));
        Assert.Equal(
            "the lock counts toward an alarm · answer: Freeze the Counter",
            DisturbanceText.Line(kind, DisturbancePhase.Counting, null, false));
        Assert.Equal(
            "the lock's countdown answered with Freeze the Counter",
            DisturbanceText.Line(kind, DisturbancePhase.Answered, null, false));
        Assert.Equal(
            "the alarm sounds, heard to 1000 m",
            DisturbanceText.Line(kind, DisturbancePhase.WentOff, null, true));
        Assert.Equal("the alarm went off", DisturbanceText.Line(kind, DisturbancePhase.WentOff, null, false));
        Assert.Equal(
            "the alarm sounds, heard to 1000 m",
            DisturbanceText.Line(kind, DisturbancePhase.Ahead, null, true));
        Assert.Equal(string.Empty, DisturbanceText.Line(kind, DisturbancePhase.Ahead, null, false));
        Assert.Equal(string.Empty, DisturbanceText.Line(DisturbanceKind.None, DisturbancePhase.Ahead, null, false));

        const DisturbanceKind casing = DisturbanceKind.CasingBinds;
        Assert.Equal(
            "the casing binds on the cut: 5 s · answer: Cool the Cut",
            DisturbanceText.Line(casing, DisturbancePhase.Counting, 5, false));
        Assert.Equal(
            "the casing binds on the cut · answer: Cool the Cut",
            DisturbanceText.Line(casing, DisturbancePhase.Counting, null, false));
        Assert.Equal(
            "the binding casing answered with Cool the Cut",
            DisturbanceText.Line(casing, DisturbancePhase.Answered, null, false));
        Assert.Equal(
            "the casing bound: the step is done over",
            DisturbanceText.Line(casing, DisturbancePhase.WentOff, null, false));
        Assert.Equal(string.Empty, DisturbanceText.Line(casing, DisturbancePhase.Ahead, null, false));
    }

    [Fact]
    public void ASettledStepIsNotPromisedAhead()
    {
        Assert.Equal(
            ["step 1: the binding casing was answered"],
            DisturbanceText.Ahead(0, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbancePhase.Answered));
        Assert.Equal(
            ["step 1: the casing bound; nothing more binds it"],
            DisturbanceText.Ahead(0, WorkWay.Safe, DisturbanceKind.CasingBinds, DisturbancePhase.WentOff));
        Assert.Equal(
            ["step 2: the lock's countdown was answered"],
            DisturbanceText.Ahead(1, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbancePhase.Answered));
        Assert.Equal(
            ["step 2: the alarm went off; nothing more counts"],
            DisturbanceText.Ahead(1, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbancePhase.WentOff));
    }

    [Fact]
    public void AStepNotSettledIsShownAheadAsBefore()
    {
        foreach (var way in WorkWays.Shown)
        {
            for (var done = 0; done <= 5; done++)
            {
                Assert.Equal(
                    DisturbanceText.Ahead(done, way),
                    DisturbanceText.Ahead(done, way, DisturbanceKind.None, DisturbancePhase.Ahead));
                Assert.Equal(
                    DisturbanceText.Ahead(done, way),
                    DisturbanceText.Ahead(done, way, DisturbanceKind.CasingBinds, DisturbancePhase.Counting));
                Assert.Equal(
                    DisturbanceText.Ahead(done, way),
                    DisturbanceText.Ahead(done, way, (DisturbanceKind)200, DisturbancePhase.WentOff));
                Assert.Equal(
                    DisturbanceText.Ahead(done, way),
                    DisturbanceText.Ahead(done, way, DisturbanceKind.None, DisturbancePhase.Answered));
            }
        }
    }

    [Fact]
    public void AnOpenSiloHasNothingSettledAhead() =>
        Assert.Empty(DisturbanceText.Ahead(5, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbancePhase.WentOff));

    [Fact]
    public void TheAnswerDoesNotNeedTheSilosRow()
    {
        var wornAndThin = new SiloNumbers(60, 1);
        Assert.Empty(Disturbances.Of(wornAndThin));
        Assert.Equal(ToolAbility.FreezeTheCounter, DisturbanceText.Answer(DisturbanceKind.LockCountdown, wornAndThin));
        Assert.Equal(ToolAbility.CoolTheCut, DisturbanceText.Answer(DisturbanceKind.CasingBinds, wornAndThin));
        Assert.Equal(ToolAbility.FreezeTheCounter, DisturbanceText.Answer(DisturbanceKind.LockCountdown, Silo.Numbers));
        Assert.Equal(ToolAbility.CoolTheCut, DisturbanceText.Answer(DisturbanceKind.CasingBinds, Silo.Numbers));
        Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Answer(DisturbanceKind.None, wornAndThin));
        Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Answer((DisturbanceKind)200, Silo.Numbers));
        Assert.Equal(
            "the lock counts toward an alarm: 3 s · answer: Freeze the Counter",
            DisturbanceText.Line(DisturbanceKind.LockCountdown, DisturbancePhase.Counting, 3, false, wornAndThin));
        Assert.Equal(
            "the binding casing answered with Cool the Cut",
            DisturbanceText.Line(DisturbanceKind.CasingBinds, DisturbancePhase.Answered, null, false, wornAndThin));
    }

    [Fact]
    public void EveryAheadLineFitsThePanel()
    {
        var longest = 0;
        for (var done = 0; done <= 5; done++)
        {
            foreach (var way in WorkWays.Shown)
            {
                foreach (var line in DisturbanceText.Ahead(done, way))
                {
                    longest = Math.Max(longest, line.Length);
                    Assert.True(line.Length <= LongestLine, line);
                }
            }
        }

        foreach (var kind in new[] { DisturbanceKind.LockCountdown, DisturbanceKind.CasingBinds })
        {
            foreach (var phase in new[] { DisturbancePhase.Answered, DisturbancePhase.WentOff })
            {
                foreach (var line in DisturbanceText.Ahead(1, WorkWay.Fast, kind, phase))
                {
                    Assert.True(line.Length <= LongestLine, line);
                }
            }
        }

        Assert.Equal(78, longest);
    }

    [Fact]
    public void TheRepairsCountdownIsAheadInItsLastStep()
    {
        Assert.Equal(
            [
                "repair step 3, safe: the lock counts toward an alarm at 20 s (the lock is worn 30 %)",
                "10 s to answer: Freeze the Counter (breaching tool), or the alarm goes off",
            ],
            DisturbanceText.RepairAhead(2, WorkWay.Safe));
        Assert.Equal(["repair step 3, quiet: nothing disturbs it"], DisturbanceText.RepairAhead(2, WorkWay.Quiet));
        Assert.Equal(["repair step 1, fast: nothing disturbs it"], DisturbanceText.RepairAhead(0, WorkWay.Fast));
        Assert.Empty(DisturbanceText.RepairAhead(3, WorkWay.Safe));
        Assert.Equal(
            ["repair step 3: the lock's countdown was answered"],
            DisturbanceText.RepairAhead(2, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbancePhase.Answered));
        Assert.Equal(
            ["repair step 3: the alarm went off; nothing more counts"],
            DisturbanceText.RepairAhead(2, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbancePhase.WentOff));
        Assert.Equal(
            DisturbanceText.RepairAhead(2, WorkWay.Safe),
            DisturbanceText.RepairAhead(2, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbancePhase.Counting));
    }

    [Fact]
    public void TheRepairsDisturbanceLinesFit()
    {
        var came = DisturbanceText.RepairLine(99, 3, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.Came);
        Assert.Equal("disturbance: player 99, repair 3, fast: the lock counts toward an alarm", came);
        Assert.Equal(71, came.Length);
        var gone = DisturbanceText.RepairLine(99, 3, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.Gone);
        Assert.Equal("disturbance: player 99, repair 3, safe: the lock's countdown is gone", gone);
        Assert.True(came.Length <= 72 && gone.Length <= 72);
        Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.RepairLine(99, 3, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff));
    }
}
