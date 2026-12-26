using Gametest.Logic.Outposts;
using Gametest.Logic.Things;

namespace Gametest.Logic.Tests.Outposts;

public class BuyerTests
{
    [Theory]
    [InlineData(0, 60)]
    [InlineData(99, 60)]
    [InlineData(100, 55)]
    [InlineData(599, 35)]
    [InlineData(600, 30)]
    [InlineData(100_000, 30)]
    public void ThePriceFallsAsTheStoreFills(long store, int price) => Assert.Equal(price, Buyer.PriceWh(store));

    [Theory]
    [InlineData(500, 20_000, 0, 100, 6_000)]
    [InlineData(40, 20_000, 0, 40, 2_400)]
    [InlineData(500, 3_500, 300, 77, 3_465)]
    [InlineData(500, 44, 300, 0, 0)]
    [InlineData(500, 45, 300, 1, 45)]
    [InlineData(0, 20_000, 0, 0, 0)]
    public void SheBuysWhatOneWeighingTakesAndSheCanPayFor(int carried, long treasury, long store, int ore, int wh) =>
        Assert.Equal((ore, wh), Buyer.Buys(carried, treasury, store));

    [Fact]
    public void HerCellsLastForAGoodPartOfAShare()
    {
        var (treasury, store, sold) = ((long)Buyer.TreasuryWh, 0L, 0);
        while (Buyer.Buys(1000, treasury, store) is { Ore: > 0 } deal)
        {
            (treasury, store, sold) = (treasury - deal.Wh, store + deal.Ore, sold + deal.Ore);
        }

        Assert.Equal(377, sold);
        Assert.Equal(35, treasury);
    }

    [Fact]
    public void AnEmptyHandAndAnEmptyTreasuryAreNotNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Buyer.Buys(-1, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Buyer.Buys(0, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Buyer.PriceWh(-1));
    }

    [Fact]
    public void BesideOneToolAShareOfTheSiloFitsAndBesideTwo475()
    {
        var (tool, torch, pack) = (Packed.Of(GearThings.TestTool), Packed.Of(GearThings.CuttingTorch), Packed.Of(CellThings.Pack));
        Assert.Equal((624, 600, 475), (Backpack.RoomForOre([tool], 0), Backpack.RoomForOre([torch], 0), Backpack.RoomForOre([tool, torch], 0)));
        Assert.Equal(575, Backpack.RoomForOre([torch, pack], 0));
        Assert.Equal((12, BackpackFit.TooHeavy), (Backpack.SlotsUsed([tool, torch], 475), Backpack.WhyNoMoreOre([tool, torch], 475)));
        Assert.Equal(20_000, Ore.WeightG(500));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ore.WeightG(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ore.WeightG(Ore.MostCarried + 1));
        Assert.Equal(40_000_000, Ore.WeightG(Ore.MostCarried));
    }
}
