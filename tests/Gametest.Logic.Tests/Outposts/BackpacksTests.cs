using Gametest.Logic.Outposts;
using Gametest.Logic.Work;

namespace Gametest.Logic.Tests.Outposts;

public class BackpacksTests
{
    private const int Torch = 100_012;

    private static readonly int First = Backpacks.IdOf(1, 1);

    [Fact]
    public void ABackpackTellsItsOwner()
    {
        Assert.Equal((1, 1, 89_999), (Backpacks.OwnerOf(First), Backpacks.OwnerOf(Backpacks.IdOf(1, 9_999)), Backpacks.OwnerOf(Backpacks.IdOf(89_999, 9_999))));
        Assert.All(new[] { 0, 1, -1, Torch, Silo.ThingId, First - 1, int.MaxValue, int.MinValue }, id => Assert.False(Backpacks.Is(id)));
        Assert.Null(Locker.RecipeOf(First));
    }

    [Fact]
    public void TheIdsAfterAPlayersLastAndBeforeTheNextOnesFirstAreNobodys()
    {
        foreach (var player in new[] { 1, 2, 500, 89_999 })
        {
            var (first, last) = (Backpacks.IdOf(player, 1), Backpacks.IdOf(player, Backpacks.PerPlayer));
            Assert.Equal((player, player), (Backpacks.OwnerOf(first), Backpacks.OwnerOf(last)));
            Assert.Equal((0, 0), (Backpacks.OwnerOf(first - 1), Backpacks.OwnerOf(last + 1)));
        }

        // Past the last player with ids of its own.
        Assert.Equal(0, Backpacks.OwnerOf(Backpacks.IdOf(89_999, Backpacks.PerPlayer) + 2));
    }

    [Theory]
    [InlineData(0, 1, "player")]
    [InlineData(90_000, 1, "player")]
    [InlineData(1, 0, "number")]
    [InlineData(1, Backpacks.PerPlayer + 1, "number")]
    public void NoIdIsGivenForAPlayerOrANumberThatThereIsNoneFor(int player, int number, string named) =>
        ThrowAssert.Named(named, Assert.Throws<ArgumentOutOfRangeException>(() => Backpacks.IdOf(player, number)));

    [Theory]
    [InlineData(int.MinValue, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(89_999, true)]
    [InlineData(90_000, false)]
    [InlineData(int.MaxValue, false)]
    public void APlayerPastTheLastHasNoBackpackAndNoLockersStock(int player, bool has)
    {
        Assert.Equal(has, Backpacks.HasOne(player));
        if (player >= 1)
        {
            Assert.Equal(has, Locker.StockOf(player).Count > 0);
        }
    }
}
