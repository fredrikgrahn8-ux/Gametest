using Gametest.Logic.Fights;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FightShareTests
{
    [Fact]
    public void ARoundHalfGoesUp()
    {
        Assert.Equal(13, FightShare.Whole.Times(1, 2).Of(25));
        Assert.Equal(33, FightShare.Whole.Times(1, 3).Of(100));
        Assert.Equal(67, FightShare.Whole.Times(2, 3).Of(100));
    }

    [Fact]
    public void NothingIsRoundedOnTheWay() => Assert.Equal(100, FightShare.Whole.Times(1, 3).Times(3, 1).Of(100));

    [Fact]
    public void ThousandthsUnlessSaidOtherwise() => Assert.Equal(37, FightShare.Whole.Times(370).Of(100));

    [Fact]
    public void TheWholeIsAllOfIt()
    {
        Assert.Equal(0, FightShare.Whole.Of(0));
        Assert.Equal(int.MaxValue, FightShare.Whole.Of(int.MaxValue));
    }

    [Fact]
    public void NothingStaysNothing()
    {
        Assert.Equal(0, default(FightShare).Of(100));
        Assert.Equal(0, default(FightShare).Times(5, 4).Of(100));
        Assert.Equal(0, default(FightShare).Times(FightShare.Whole).Of(100));
        Assert.Equal(0, FightShare.Whole.Times(default(FightShare)).Of(100));
        Assert.Equal(0, FightShare.Whole.Times(0).Times(5, 4).Of(100));
    }

    [Fact]
    public void AShareOfAShare() => Assert.Equal(15, FightShare.Whole.Times(1, 5).Times(FightShare.Whole.Times(3, 4)).Of(100));

    // Rounded at each step the answers would differ: exactly it is 62.5485.
    [Fact]
    public void TheOrderNeverMatters()
    {
        (long Parts, long Of)[] factors = [(370, 1000), (9000, 10_000), (800, 1000), (700, 1000), (1, 3), (5, 4)];
        var orders = Orders(factors).ToList();
        Assert.Equal(720, orders.Count);
        Assert.All(orders, order => Assert.Equal(63, order.Aggregate(FightShare.Whole, (share, factor) => share.Times(factor.Parts, factor.Of)).Of(805)));
    }

    [Fact]
    public void TenFactorsHaveRoom()
    {
        Assert.Equal(99_004, Often(FightShare.Whole, 10, 999, 1000).Of(100_000));

        // A lock, a heat, an overheated one and eight more in whole percent: 69 210.46.
        var all = FightShare.Whole.Times(9999, 10_000).Times(3_600_600, 6_000_000).Times(5, 4);
        Assert.Equal(69_210, Often(all, 8, 990, 1000).Of(100_000));
    }

    [Fact]
    public void ManyMoreAreRefused() =>
        Assert.Throws<OverflowException>(() => Often(FightShare.Whole, 40, 999_999, 1_000_000));

    // Either number of the fraction can be the one that has no room, and it can be the amount that takes the last of it.
    [Fact]
    public void WhatHasNoRoomIsRefusedWhereverItIs()
    {
        Assert.Throws<OverflowException>(() => Often(FightShare.Whole, 3, long.MaxValue, 1));
        Assert.Throws<OverflowException>(() => Often(FightShare.Whole, 3, 1, long.MaxValue));
        var nearlyAll = FightShare.Whole.Times(long.MaxValue, long.MaxValue - 1).Times(long.MaxValue, long.MaxValue - 2);
        Assert.Equal(1, nearlyAll.Of(1));
        Assert.Throws<OverflowException>(() => nearlyAll.Of(1000));
    }

    [Fact]
    public void WhatIsMoreThanANumberHoldsIsRefused() =>
        Assert.Throws<OverflowException>(() => FightShare.Whole.Times(2, 1).Of(int.MaxValue));

    [Fact]
    public void WhatMakesNoShareIsRefused()
    {
        Named("parts", Assert.Throws<ArgumentOutOfRangeException>(() => FightShare.Whole.Times(-1)));
        Named("of", Assert.Throws<ArgumentOutOfRangeException>(() => FightShare.Whole.Times(1, 0)));
        Named("of", Assert.Throws<ArgumentOutOfRangeException>(() => FightShare.Whole.Times(1, -1)));
        Named("amount", Assert.Throws<ArgumentOutOfRangeException>(() => FightShare.Whole.Of(-1)));
        Named("amount", Assert.Throws<ArgumentOutOfRangeException>(() => default(FightShare).Of(-1)));
    }

    private static FightShare Often(FightShare share, int times, long parts, long of)
    {
        for (var i = 0; i < times; i++)
        {
            share = share.Times(parts, of);
        }

        return share;
    }

    private static IEnumerable<T[]> Orders<T>(T[] things) => things.Length == 0
        ? [[]]
        : things.SelectMany((first, at) => Orders([.. things[..at], .. things[(at + 1)..]]).Select(rest => (T[])[first, .. rest]));
}
