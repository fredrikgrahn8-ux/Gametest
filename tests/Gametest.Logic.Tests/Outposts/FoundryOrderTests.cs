using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Logic.Tests.Outposts;

public class FoundryOrderTests
{
    [Theory]
    [InlineData(450, 0, 100, 8_000)]
    [InlineData(450, 550, 50, 4_000)]
    [InlineData(30, 0, 30, 2_400)]
    [InlineData(450, 600, 0, 0)]
    [InlineData(0, 0, 0, 0)]
    public void OneWeighingTakesWhatIsCarriedAndStillShort(int carried, int delivered, int ore, int wh) =>
        Assert.Equal((ore, wh), FoundryOrder.Takes(carried, delivered));

    [Theory]
    [InlineData(48_000, 0)]
    [InlineData(40_000, 100)]
    [InlineData(0, 600)]
    public void WhatIsDeliveredIsWhatHasBeenPaid(long left, int delivered) => Assert.Equal(delivered, FoundryOrder.Delivered(left));

    [Theory]
    [InlineData(WorkWay.Safe, 23)]
    [InlineData(WorkWay.Fast, 0)]
    public void WhatTwoCarryHomeIsPaidForAllButALittle(WorkWay way, int left)
    {
        var (home, treasury, store) = (Silo.Ore - Silo.OreLost(way) - FoundryOrder.WantsOre, (long)Buyer.TreasuryWh, 0L);
        while (Buyer.Buys(home, treasury, store) is { Ore: > 0 } deal)
        {
            (home, treasury, store) = (home - deal.Ore, treasury - deal.Wh, store + deal.Ore);
        }

        Assert.Equal(left, home);
        Assert.True(Silo.Split(Silo.Ore, 2)[0] < FoundryOrder.WantsOre);
    }

    [Fact]
    public void TheFoundryPaysMoreThanTheBuyer() => Assert.True(FoundryOrder.PriceWh > Buyer.HighestPriceWh);

    [Fact]
    public void WhatCannotBeIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Delivered(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Delivered(48_001));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Takes(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Takes(0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Takes(0, 601));
    }
}
