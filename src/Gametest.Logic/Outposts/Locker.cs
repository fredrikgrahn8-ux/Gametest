using Gametest.Logic.Things;

namespace Gametest.Logic.Outposts;

/// <summary>
/// A player's locker at the outpost: what lies in it at the start, and how much of it goes along (concept 2.1, 7.2). The
/// AI's first figures of 23 December 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>What lies in it</term><description>the breaching tool (answers the lock), the cutting torch (answers the casing and the vessel), a cell pack (lights the lamp), a suit</description></item>
/// <item><term>Things that go along</term><description>2: the silo needs an answer for the lock and one for the cut, and the way home is dark, so two is a choice</description></item>
/// </list>
/// The things are made once for each player who joins, each with an id of its own worked out from the player's, so every
/// cell server knows what it is without being told.
/// </summary>
public static class Locker
{
    /// <summary>The most things a player carries out of its locker: with this many on it, no more is given out.</summary>
    public const int MostAlong = 2;

    private const int FirstId = 100_000;
    private const int IdsPerPlayer = 10;

    // The highest player with ids of its own: the next one's would reach the silo's thing id, 1 000 000.
    private const int LastPlayer = 89_999;

    private static readonly CrateRecipe[] Recipes = [GearThings.TestTool, GearThings.CuttingTorch, CellThings.Pack, GearThings.TestSuit];

    /// <summary>What lies in a player's locker at the start, by the things' ids.</summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <returns>Each thing's id and recipe; none for a player past the last with ids of its own.</returns>
    public static IReadOnlyList<(int Id, CrateRecipe Recipe)> StockOf(int player)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        return player > LastPlayer ? [] : [.. Recipes.Select((recipe, i) => (FirstId + (player * IdsPerPlayer) + i + 1, recipe))];
    }

    /// <summary>The player whose locker a thing lay in at the start, told from its id alone; 0 for any other id.</summary>
    /// <param name="thingId">The thing's id.</param>
    /// <returns>The player, or 0.</returns>
    public static int PlayerOf(int thingId) => RecipeOf(thingId) is null ? 0 : (thingId - FirstId) / IdsPerPlayer;

    /// <summary>The recipe of a thing from a locker, told from its id alone; null for any other id.</summary>
    /// <param name="thingId">The thing's id.</param>
    /// <returns>The recipe, or null.</returns>
    public static CrateRecipe? RecipeOf(int thingId)
    {
        var offset = thingId - FirstId;
        var slot = offset % IdsPerPlayer;
        return offset >= IdsPerPlayer && offset / IdsPerPlayer <= LastPlayer && slot >= 1 && slot <= Recipes.Length
            ? Recipes[slot - 1]
            : null;
    }
}
