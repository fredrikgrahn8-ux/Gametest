using Gametest.Logic.Things;

namespace Gametest.Logic.Outposts;

/// <summary>
/// The backpacks that players leave where they fell, as things of their own. Each has an id worked out from its owner's, so
/// every cell server knows whose it is without being told. A player's first comes with its starting kit; the next is made
/// only when it falls while every one it has still lies out there, and each is its owner's again once it is emptied. So
/// there are never more of them than have lain out at once, and since none is left empty, never more than there are things
/// and ore in the world.
/// </summary>
public static class Backpacks
{
    /// <summary>The most of them one player has ids for: far past what there is to put in them.</summary>
    public const int PerPlayer = 9_999;

    /// <summary>What one looks like on the ground: 550 by 350 by 250 mm. Nobody carries it, so it weighs on no one.</summary>
    public static CrateRecipe Recipe { get; } = new(550, 350, 250, 10, 600, 8);

    private const int FirstId = 200_000_000;
    private const int IdsPerPlayer = PerPlayer + 1;

    // The highest player with ids of its own, as in Locker.
    private const int LastPlayer = 89_999;

    /// <summary>The id of one of a player's backpacks.</summary>
    /// <param name="player">The player, 1 to 89 999.</param>
    /// <param name="number">Which, 1 to <see cref="PerPlayer"/>.</param>
    /// <returns>The thing's id.</returns>
    public static int IdOf(int player, int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(player, LastPlayer);
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, PerPlayer);
        return FirstId + (player * IdsPerPlayer) + number;
    }

    /// <summary>Whether a player has ids for backpacks; one past the last has none, nor a locker's stock (<see cref="Locker.StockOf"/>).</summary>
    /// <param name="player">The player.</param>
    /// <returns>True when it has.</returns>
    public static bool HasOne(int player) => player is >= 1 and <= LastPlayer;

    /// <summary>The player whose backpack a thing is, told from its id alone; 0 for any other thing.</summary>
    /// <param name="thingId">The thing's id.</param>
    /// <returns>The player, or 0.</returns>
    public static int OwnerOf(int thingId)
    {
        var offset = thingId - (long)FirstId;
        return offset % IdsPerPlayer >= 1 && offset / IdsPerPlayer is >= 1 and <= LastPlayer ? (int)(offset / IdsPerPlayer) : 0;
    }

    /// <summary>Whether a thing is one of these backpacks.</summary>
    /// <param name="thingId">The thing's id.</param>
    /// <returns>True when it is.</returns>
    public static bool Is(int thingId) => OwnerOf(thingId) != 0;
}
