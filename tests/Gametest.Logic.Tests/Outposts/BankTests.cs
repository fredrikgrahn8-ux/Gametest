using Gametest.Logic.Outposts;
using Gametest.Logic.Things;

namespace Gametest.Logic.Tests.Outposts;

public class BankTests
{
    [Fact]
    public void TheVaultStartsWithTenCassettesAndThenFortyPacksWithRoomFor140Cells()
    {
        var kinds = Bank.Casings.Select(c => CellThings.KindOf(c.Recipe)).ToList();

        Assert.Equal([.. Enumerable.Repeat(ThingKind.Cassette, 10), .. Enumerable.Repeat(ThingKind.Pack, 40)], kinds);
        Assert.Equal(140 * CellThings.WhPerCell, kinds.Sum(CellThings.CapacityWh));
    }

    [Fact]
    public void EachCasingHasAnIdOfItsOwnThatTellsWhatItIs()
    {
        var ids = Bank.Casings.Select(c => c.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.True(Locker.RecipeOf(id) is null && !Backpacks.Is(id), $"{id}"));
        Assert.All(Bank.Casings, c => Assert.Equal(c.Recipe, Bank.RecipeOf(c.Id)));
    }

    [Theory]
    [InlineData(90_000)]
    [InlineData(90_051)]
    [InlineData(0)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void AnyOtherIdIsNoCasingOfTheVaults(int id) => Assert.Null(Bank.RecipeOf(id));

    [Fact]
    public void TheVaultHoldsMoreCasingsThanTheOutpostPaysOut()
    {
        var room = Bank.Casings.Sum(c => (long)CellThings.CapacityWh(CellThings.KindOf(c.Recipe)));

        Assert.True(room > 2 * (Buyer.TreasuryWh + FoundryOrder.PayWh));
        Assert.All(Bank.Casings, c => Assert.Equal(c.Recipe, Bank.RecipeOf(c.Id)));
        Assert.Null(Bank.RecipeOf(90_000));
        Assert.Null(Bank.RecipeOf(90_051));
        Assert.Null(Locker.RecipeOf(90_001));
    }
}
