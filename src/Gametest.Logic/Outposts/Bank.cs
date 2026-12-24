using Gametest.Logic.Things;

namespace Gametest.Logic.Outposts;

/// <summary>
/// The bank's desk at the outpost (concept 8.2): a sealed cell handed in is an account credit, and a credit is handed out
/// as a sealed cell whenever it is asked for. The credit is the cells on the player's account in the ledger; the cells are
/// never in two places, for on a deposit the charge moves from the cell to the account and the casing goes to the vault,
/// and a withdrawal does the same backwards. So all that is on accounts can always be handed out, as long as there are
/// casings. The AI's first figures of 23 December 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Casings in the vault at the start</term><description>10 cassettes and 40 packs: room for 140 cells, over twice what the outpost pays out</description></item>
/// <item><term>What counts as sealed</term><description>a pack or a cassette with its full charge: one that has lit a lamp is not taken</description></item>
/// </list>
/// </summary>
public static class Bank
{
    private const int FirstId = 90_000;
    private const int Cassettes = 10;
    private const int Packs = 40;

    /// <summary>The casings the vault holds at the start, cassettes first, each with its id.</summary>
    public static IReadOnlyList<(int Id, CrateRecipe Recipe)> Casings { get; } =
        [.. Enumerable.Range(1, Cassettes + Packs).Select(n => (FirstId + n, n <= Cassettes ? CellThings.Cassette : CellThings.Pack))];

    /// <summary>The recipe of one of the vault's first casings, told from its id alone; null for any other id.</summary>
    /// <param name="thingId">The thing's id.</param>
    /// <returns>The recipe, or null.</returns>
    public static CrateRecipe? RecipeOf(int thingId) =>
        thingId > FirstId && thingId <= FirstId + Casings.Count ? Casings[thingId - FirstId - 1].Recipe : null;
}
