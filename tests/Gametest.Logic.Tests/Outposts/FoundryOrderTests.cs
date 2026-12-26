using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Logic.Tests.Outposts;

public class FoundryOrderTests
{
    [Theory]
    [InlineData(450, 0, 100, 8_000)]
    [InlineData(450, 350, 50, 4_000)]
    [InlineData(30, 0, 30, 2_400)]
    [InlineData(450, 400, 0, 0)]
    [InlineData(0, 0, 0, 0)]
    public void OneWeighingTakesWhatIsCarriedAndStillShort(int carried, int delivered, int ore, int wh) =>
        Assert.Equal((ore, wh), FoundryOrder.Takes(carried, delivered));

    [Theory]
    [InlineData(32_000, 0)]
    [InlineData(24_000, 100)]
    [InlineData(0, 400)]
    public void WhatIsDeliveredIsWhatHasBeenPaid(long left, int delivered) => Assert.Equal(delivered, FoundryOrder.Delivered(left));

    [Fact]
    public void OneShareOfTheSiloFillsItEvenAfterAFastRelease() =>
        Assert.True(Silo.Split(Silo.Ore - Silo.OreLost(WorkWay.Fast), 2)[1] >= FoundryOrder.WantsOre);

    [Fact]
    public void TheFoundryPaysMoreThanTheBuyer() => Assert.True(FoundryOrder.PriceWh > Buyer.HighestPriceWh);

    [Fact]
    public void WhatCannotBeIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Delivered(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Delivered(32_001));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Takes(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Takes(0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FoundryOrder.Takes(0, 401));
    }
}
