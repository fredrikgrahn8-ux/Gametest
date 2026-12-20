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
    public void NoOtherStepIsDisturbedYet()
    {
        foreach (var step in new[] { 0, 2, 3, -1, 4 })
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
        Assert.NotNull(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(49)));
        Assert.Null(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(50)));
        Assert.Null(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(100)));
        Assert.NotNull(Disturbances.In(1, WorkWay.Fast, new SiloNumbers(0)));
        Assert.Empty(Disturbances.Of(new SiloNumbers(50)));
        Assert.Single(Disturbances.Of(new SiloNumbers(49)));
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
        var d = Assert.Single(Disturbances.Of(Silo.Numbers));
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
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloNumbers(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloNumbers(101));
        Assert.Equal(0, new SiloNumbers(0).LockWearPercent);
        Assert.Equal(100, new SiloNumbers(100).LockWearPercent);
    }
}
