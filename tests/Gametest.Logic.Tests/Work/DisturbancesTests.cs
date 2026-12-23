using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class DisturbancesTests
{
    private static readonly WorkWay[] Ways = [WorkWay.Fast, WorkWay.Quiet, WorkWay.Safe];

    private static Disturbance Valid(
        DisturbanceKind kind = DisturbanceKind.LockCountdown,
        int step = 1,
        IReadOnlyList<WorkWay>? ways = null,
        int start = 50,
        int seconds = 10,
        ToolAbility answer = ToolAbility.FreezeTheCounter) =>
        new(kind, step, ways ?? [WorkWay.Fast], start, seconds, answer);

    [Fact]
    public void TheLockCountsInFastAndSafe()
    {
        foreach (var way in new[] { WorkWay.Fast, WorkWay.Safe })
        {
            var d = Disturbances.ForSilo(1, way);
            Assert.NotNull(d);
            Assert.Equal(DisturbanceKind.LockCountdown, d.Kind);
            Assert.Equal(ToolAbility.FreezeTheCounter, d.Answer);
        }

        Assert.Null(Disturbances.ForSilo(1, WorkWay.Quiet));
    }

    [Fact]
    public void TheVesselAndTheLiftAreNotDisturbed()
    {
        foreach (var step in new[] { 2, 3, -1, 4 })
        {
            foreach (var way in Ways)
            {
                Assert.Null(Disturbances.ForSilo(step, way));
            }
        }
    }

    [Fact]
    public void AWornLockHasADeadAlarm()
    {
        Assert.NotNull(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(49, 1)));
        Assert.Null(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(50, 1)));
        Assert.Null(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(100, 1)));
        Assert.NotNull(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(0, 1)));
        Assert.Empty(Disturbances.Of(new SiloNumbers(50, 1)));
        Assert.Single(Disturbances.Of(new SiloNumbers(49, 1)));
    }

    [Fact]
    public void TheLockStartsAtHalfTheStep()
    {
        var fast = Disturbances.ForSilo(1, WorkWay.Fast)!;
        Assert.Equal(150, fast.StartTurn(30, 10));
        Assert.Equal(250, fast.EndTurn(30, 10));
        var safe = Disturbances.ForSilo(1, WorkWay.Safe)!;
        Assert.Equal(450, safe.StartTurn(90, 10));
        Assert.Equal(550, safe.EndTurn(90, 10));
    }

    [Fact]
    public void TheFiguresAreTheBriefs()
    {
        Assert.Equal(10, Disturbances.CountdownSeconds);
        Assert.Equal(60, Disturbances.AlarmSeconds);
        Assert.Equal(1000, Disturbances.AlarmSound);
        Assert.Equal(50, Disturbances.LockAlarmDeadFromWearPercent);
        var d = Disturbances.Of(Silo.Numbers).Single(r => r.Kind == DisturbanceKind.LockCountdown);
        Assert.Equal(1, d.Step);
        Assert.Equal([WorkWay.Fast, WorkWay.Safe], d.Ways);
        Assert.Equal(50, d.StartPercent);
        Assert.Equal(10, d.CountdownSeconds);
    }

    [Fact]
    public void EveryCountdownEndsBeforeItsStep()
    {
        foreach (var d in Disturbances.Of(Silo.Numbers))
        {
            foreach (var way in d.Ways)
            {
                var seconds = Silo.Steps[d.Step].In(way).Seconds;
                Assert.True(d.EndTurn(seconds, 10) < Silo.Steps[d.Step].In(way).Turns(10));
            }
        }
    }

    [Fact]
    public void TheCasingBindsInFastAndSafe()
    {
        foreach (var way in new[] { WorkWay.Fast, WorkWay.Safe })
        {
            var d = Disturbances.ForSilo(0, way);
            Assert.NotNull(d);
            Assert.Equal(DisturbanceKind.CasingBinds, d.Kind);
            Assert.Equal(ToolAbility.CoolTheCut, d.Answer);
            Assert.Equal(0, d.Step);
            Assert.Equal([WorkWay.Fast, WorkWay.Safe], d.Ways);
            Assert.Equal(25, d.StartPercent);
            Assert.Equal(10, d.CountdownSeconds);
        }

        Assert.Null(Disturbances.ForSilo(0, WorkWay.Quiet));
    }

    [Fact]
    public void AThinWallDoesNotBind()
    {
        Assert.Equal(10, Disturbances.CasingBindsFromWallMm);
        Assert.Null(Disturbances.In(0, WorkWay.Fast, new SiloNumbers(30, 9)));
        Assert.Null(Disturbances.In(0, WorkWay.Fast, new SiloNumbers(30, 1)));
        Assert.Equal(DisturbanceKind.CasingBinds, Disturbances.In(0, WorkWay.Fast, new SiloNumbers(30, 10))?.Kind);
        Assert.Equal(DisturbanceKind.CasingBinds, Disturbances.In(0, WorkWay.Fast, new SiloNumbers(60, 10))?.Kind);
        Assert.Equal(
            [DisturbanceKind.CasingBinds, DisturbanceKind.LockCountdown],
            Disturbances.Of(new SiloNumbers(30, 10)).Select(d => d.Kind));
        Assert.Equal([DisturbanceKind.CasingBinds], Disturbances.Of(new SiloNumbers(50, 12)).Select(d => d.Kind));
    }

    [Fact]
    public void TheRowsAreInStepOrder() =>
        Assert.Equal([0, 1], Disturbances.Of(Silo.Numbers).Select(d => d.Step));

    [Fact]
    public void TheCasingStartsAtAQuarter()
    {
        var fast = Disturbances.ForSilo(0, WorkWay.Fast)!;
        Assert.Equal(100, fast.StartTurn(40, 10));
        Assert.Equal(200, fast.EndTurn(40, 10));
        Assert.Equal(400, Silo.Steps[0].Fast.Turns(10));
        var safe = Disturbances.ForSilo(0, WorkWay.Safe)!;
        Assert.Equal(300, safe.StartTurn(120, 10));
        Assert.Equal(400, safe.EndTurn(120, 10));
        Assert.Equal(1200, Silo.Steps[0].Safe.Turns(10));
    }

    [Fact]
    public void EachToolAnswersOne()
    {
        Assert.Equal(ThingKind.Tool, ToolAbilities.ToolOf(Disturbances.ForSilo(1, WorkWay.Fast)!.Answer));
        Assert.Equal(ThingKind.Torch, ToolAbilities.ToolOf(Disturbances.ForSilo(0, WorkWay.Fast)!.Answer));
    }

    [Fact]
    public void TheSameTurnsGiveTheSameDisturbance() =>
        Assert.Equal(Disturbances.ForSilo(1, WorkWay.Fast), Disturbances.ForSilo(1, WorkWay.Fast));

    [Fact]
    public void ADisturbanceIsChecked()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(kind: DisturbanceKind.None));
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(step: -1));
        Assert.Throws<ArgumentException>(() => Valid(ways: []));
        Assert.Throws<ArgumentNullException>(() => new Disturbance(
            DisturbanceKind.LockCountdown, 1, null!, 50, 10, ToolAbility.FreezeTheCounter));
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(start: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(start: 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(seconds: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(answer: ToolAbility.None));
        Assert.Equal(0, Valid(step: 0).Step);
        Assert.Equal(1, Valid(start: 1).StartPercent);
        Assert.Equal(99, Valid(start: 99).StartPercent);
        Assert.Equal(1, Valid(seconds: 1).CountdownSeconds);
        var d = Valid();
        Assert.Throws<ArgumentOutOfRangeException>(() => d.StartTurn(30, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => d.StartTurn(0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => d.EndTurn(30, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => d.EndTurn(0, 10));
        Assert.Equal(15, d.StartTurn(1, 30));
    }

    [Fact]
    public void SiloNumbersAreChecked()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloNumbers(-1, 12));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloNumbers(101, 12));
        Assert.Equal(0, new SiloNumbers(0, 12).LockWearPercent);
        Assert.Equal(100, new SiloNumbers(100, 12).LockWearPercent);
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloNumbers(30, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloNumbers(30, -1));
        Assert.Equal(1, new SiloNumbers(30, 1).CasingWallMm);
        Assert.Equal(12, new SiloNumbers(30, 12).CasingWallMm);
    }

    [Fact]
    public void TheRepairsCountdownIsInItsLastStep()
    {
        var rows = Disturbances.OfLockRepair(Silo.Numbers);
        var row = Assert.Single(rows);
        Assert.Equal(DisturbanceKind.LockCountdown, row.Kind);
        Assert.Equal(2, row.Step);
        Assert.Equal([WorkWay.Fast, WorkWay.Safe], row.Ways);
        Assert.Equal(50, row.StartPercent);
        Assert.Equal(Disturbances.CountdownSeconds, row.CountdownSeconds);
        Assert.Equal(ToolAbility.FreezeTheCounter, row.Answer);

        Assert.Equal(row, Disturbances.InLockRepair(2, WorkWay.Fast, Silo.Numbers));
        Assert.Equal(row, Disturbances.InLockRepair(2, WorkWay.Safe, Silo.Numbers));
        Assert.Null(Disturbances.InLockRepair(2, WorkWay.Quiet, Silo.Numbers));
        Assert.Null(Disturbances.InLockRepair(0, WorkWay.Fast, Silo.Numbers));
        Assert.Null(Disturbances.InLockRepair(1, WorkWay.Safe, Silo.Numbers));
        Assert.Empty(Disturbances.OfLockRepair(new SiloNumbers(50, 12)));
        Assert.Single(Disturbances.OfLockRepair(new SiloNumbers(49, 12)));
        Assert.Throws<ArgumentNullException>(() => Disturbances.OfLockRepair(null!));

        var safe = Disturbances.ForLockRepair(2, WorkWay.Safe);
        Assert.Equal(row, safe);
        Assert.Equal(200, safe!.StartTurn(40, 10));
        Assert.Equal(300, safe.EndTurn(40, 10));
        var fast = Disturbances.ForLockRepair(2, WorkWay.Fast);
        Assert.Equal(125, fast!.StartTurn(25, 10));
        Assert.Equal(225, fast.EndTurn(25, 10));
        Assert.True(fast.EndTurn(25, 10) < LockRepair.Steps[2].Fast.Turns(10));
        Assert.True(safe.EndTurn(40, 10) < LockRepair.Steps[2].Safe.Turns(10));
    }
}
