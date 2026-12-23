using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class FallLogTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset At(int ms) => T0 + TimeSpan.FromMilliseconds(ms);

    // World states every 100 ms from one time to another, both included.
    private static void States(FallLog log, int fromMs, int toMs)
    {
        for (var ms = fromMs; ms <= toMs; ms += 100)
        {
            log.WorldState(At(ms));
        }
    }

    // The scenario of the first test: states to 2 s, none until 5.1 s, then to 10 s.
    private static FallLog OneFall(bool told, int[]? after = null, int backpackMs = 6000)
    {
        var log = new FallLog();
        log.Server(2);
        States(log, 0, 1000);
        log.Backpack([3], At(1000));
        States(log, 1100, 2000);
        States(log, 5100, backpackMs - 100);
        if (told)
        {
            log.Backpack(after ?? [3], At(backpackMs));
        }

        States(log, backpackMs, 10000);
        return log;
    }

    [Fact]
    public void AGapOfMoreThanASecondIsAFall()
    {
        var log = OneFall(true);

        var fall = Assert.Single(log.Falls(At(10000)));
        Assert.Equal(new Fall(At(2000), 3100, 2, [3], [3], true), fall);
    }

    [Fact]
    public void ASecondExactlyIsNoFall()
    {
        var log = new FallLog();
        log.WorldState(At(0));
        log.WorldState(At(900));
        log.WorldState(At(1900));
        Assert.Empty(log.Falls(At(1900)));

        log.WorldState(At(3001));
        var fall = Assert.Single(log.Falls(At(3001)));
        Assert.Equal(1101, fall.Ms);

        var other = new FallLog();
        other.WorldState(At(0));
        other.WorldState(At(1001));
        Assert.Equal(1001, Assert.Single(other.Falls(At(1001))).Ms);
    }

    [Fact]
    public void NoBackpackAfterIsNotTold()
    {
        var fall = Assert.Single(OneFall(false).Falls(At(10000)));

        Assert.Equal([3], fall.After);
        Assert.False(fall.Told);
    }

    [Fact]
    public void AnEmptyBackpackAfterIsWhatIsCarried()
    {
        var fall = Assert.Single(OneFall(true, []).Falls(At(10000)));

        Assert.Empty(fall.After);
        Assert.True(fall.Told);
    }

    [Fact]
    public void TheBackpackBeforeIsTheOneAtTheLastState()
    {
        var log = new FallLog();
        log.Server(2);
        States(log, 0, 1000);
        log.Backpack([3], At(1000));
        States(log, 1100, 2000);
        log.Backpack([3, 5], At(4000));
        States(log, 5100, 10000);

        var fall = Assert.Single(log.Falls(At(10000)));
        Assert.Equal([3], fall.Before);
        Assert.Equal([3, 5], fall.After);
        Assert.False(fall.Told);
    }

    // States to 2 s, a gap, a backpack at the given time inside it, then states from 5.1 s.
    private static Fall FallWithBackpackInTheGap(int backpackMs)
    {
        var log = new FallLog();
        log.Server(2);
        States(log, 0, 1000);
        log.Backpack([3], At(1000));
        States(log, 1100, 2000);
        log.Backpack([3], At(backpackMs));
        States(log, 5100, 10000);
        return Assert.Single(log.Falls(At(10000)));
    }

    [Fact]
    public void ABackpackJustBeforeTheFirstStateAfterAGapIsTold()
    {
        var fall = FallWithBackpackInTheGap(5050);

        Assert.True(fall.Told);
        Assert.Equal([3], fall.After);
    }

    [Fact]
    public void ABackpackExactlyTheSlackBeforeTheGapEndsIsTold() =>
        Assert.True(FallWithBackpackInTheGap(5100 - (int)FallLog.TellSlack.TotalMilliseconds).Told);

    [Fact]
    public void ABackpackLongerThanTheSlackBeforeTheGapEndsIsNotTold() =>
        Assert.False(FallWithBackpackInTheGap(5100 - (int)FallLog.TellSlack.TotalMilliseconds - 1).Told);

    [Fact]
    public void ABackpackInTheGapDoesNotTellALaterFall()
    {
        var log = new FallLog();
        log.Server(2);
        States(log, 0, 2000);
        log.Backpack([3], At(5050));
        States(log, 5100, 6000);
        States(log, 9000, 10000);

        var falls = log.Falls(At(10000));
        Assert.True(falls[0].Told);
        Assert.False(falls[1].Told);
    }

    [Fact]
    public void ABackpackLaterThanThreeSecondsDoesNotCount()
    {
        var log = OneFall(false);
        log.Backpack([], At(8200));

        var fall = Assert.Single(log.Falls(At(10000)));
        Assert.Equal([3], fall.After);
        Assert.False(fall.Told);
    }

    [Fact]
    public void AnOpenFallRunsToTheEnd()
    {
        var log = new FallLog();
        log.Server(1);
        States(log, 0, 2000);

        var fall = Assert.Single(log.Falls(At(10000)));
        Assert.Equal(8000, fall.Ms);
        Assert.False(fall.Told);
        Assert.Equal(At(2000), fall.From);
    }

    [Fact]
    public void TheServerIsTheOneBeforeTheFall()
    {
        var log = new FallLog();
        log.Server(2);
        States(log, 0, 2000);
        log.Server(1);
        States(log, 5100, 6000);

        Assert.Equal(2, Assert.Single(log.Falls(At(6000))).Server);
    }

    [Fact]
    public void TwoFallsAreListedInOrder()
    {
        var log = new FallLog();
        log.Server(2);
        States(log, 0, 1000);
        States(log, 3000, 4000);
        States(log, 7000, 8000);

        var falls = log.Falls(At(8000));
        Assert.Equal(2, falls.Count);
        Assert.Equal(At(1000), falls[0].From);
        Assert.Equal(2000, falls[0].Ms);
        Assert.Equal(At(4000), falls[1].From);
        Assert.Equal(3000, falls[1].Ms);
    }

    [Fact]
    public void ATickSettlesAFallAfterItsTime()
    {
        var log = new FallLog();
        States(log, 0, 1000);
        States(log, 3000, 3000);
        log.Backpack([7], At(4000));
        log.Tick(At(6000));
        log.Backpack([], At(6500));
        States(log, 3100, 6600);

        var fall = Assert.Single(log.Falls(At(6600)));
        Assert.Equal([7], fall.After);
        Assert.True(fall.Told);
    }

    [Fact]
    public void FallsWithEqualListsAreEqualAndOthersAreNot()
    {
        var fall = new Fall(At(0), 5, 1, [1, 2], [3], true);

        Assert.Equal(fall, new Fall(At(0), 5, 1, [1, 2], [3], true));
        Assert.Equal(fall.GetHashCode(), new Fall(At(0), 5, 1, [1, 2], [3], true).GetHashCode());
        Assert.NotEqual(fall, new Fall(At(0), 5, 1, [2, 1], [3], true));
        Assert.NotEqual(fall, new Fall(At(0), 5, 1, [1, 2], [3], false));
        Assert.NotEqual(fall, new Fall(At(0), 5, 1, [1, 2], [], true));
    }
}
