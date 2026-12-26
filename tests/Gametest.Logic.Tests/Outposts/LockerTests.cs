using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Logic.Tests.Outposts;

public class LockerTests
{
    [Fact]
    public void EachPlayersThingsHaveIdsOfTheirOwnThatTellWhatTheyAre()
    {
        Assert.Equal([100_011, 100_012, 100_013, 100_014], Locker.StockOf(1).Select(s => s.Id));
        Assert.Equal([ThingKind.Tool, ThingKind.Torch, ThingKind.Pack, ThingKind.Suit], Locker.StockOf(1).Select(s => CellThings.KindOf(s.Recipe)));
        Assert.Empty(Locker.StockOf(1).Select(s => s.Id).Intersect(Locker.StockOf(2).Select(s => s.Id)));
        foreach (var player in new[] { 1, 2, 89_999 })
        {
            Assert.All(Locker.StockOf(player), s => Assert.Equal(s.Recipe, Locker.RecipeOf(s.Id)));
            Assert.All(Locker.StockOf(player), s => Assert.True(s.Id < Silo.ThingId));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(100_001)]
    [InlineData(100_010)]
    [InlineData(100_015)]
    [InlineData(1_000_000)]
    [InlineData(1_000_001)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void AnyOtherIdIsNoThingOfALocker(int id) => Assert.Null(Locker.RecipeOf(id));

    [Fact]
    public void APlayerPastTheLastHasAnEmptyLocker()
    {
        Assert.Empty(Locker.StockOf(90_000));
        Assert.Throws<ArgumentOutOfRangeException>(() => Locker.StockOf(0));
    }

    [Fact]
    public void OneToolWithAPackFitsBesideAShareOfTheSiloButTwoToolsDoNot()
    {
        var things = Locker.StockOf(1).Select(s => Packed.Of(s.Recipe)).ToList();
        var (tool, torch, pack) = (things[0], things[1], things[2]);
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([tool], pack, 500));
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([torch], pack, 500));
        Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits([tool], torch, 500));
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([tool], torch, 475));
    }
}
