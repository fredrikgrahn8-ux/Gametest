namespace Gametest.Logic.Outposts;

/// <summary>
/// The buyer at the outpost's counter: an actor with a treasury and a store of its own in the ledger (concept 8.3, 8.5).
/// The AI's first figures of 23 December 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Treasury at the world's start</term><description>20 cells, 20 000 Wh: enough for a good half of one share of a silo, so that it is seen to run out</description></item>
/// <item><term>Price with an empty store</term><description>60 Wh an ore: she sells on to the foundry, which pays 80</description></item>
/// <item><term>Less for each full hundred in store</term><description>5 Wh: the more she has lying, the less she needs yours</description></item>
/// <item><term>Never less than</term><description>30 Wh</description></item>
/// </list>
/// </summary>
public static class Buyer
{
    /// <summary>The name of her account, <c>actor:buyer</c>.</summary>
    public const string Name = "buyer";

    /// <summary>Her treasury at the world's start, in Wh.</summary>
    public const int TreasuryWh = 20_000;

    /// <summary>Her price for one ore with an empty store, in Wh.</summary>
    public const int HighestPriceWh = 60;

    /// <summary>What each full hundred ore in her store takes off the price, in Wh.</summary>
    public const int LessPerHundredWh = 5;

    /// <summary>The least she gives for one ore, in Wh.</summary>
    public const int LowestPriceWh = 30;

    /// <summary>Her price for one ore now.</summary>
    /// <param name="storeOre">The ore in her store, 0 or more.</param>
    /// <returns>The price in Wh.</returns>
    public static int PriceWh(long storeOre)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(storeOre);
        return (int)Math.Max(LowestPriceWh, HighestPriceWh - (LessPerHundredWh * (storeOre / 100)));
    }

    /// <summary>
    /// What she buys at one weighing: as much as is carried, as one weighing takes (<see cref="Ore.MostPerWeighing"/>) and as
    /// she can pay for, all of it at the price her store gives before the weighing.
    /// </summary>
    /// <param name="carriedOre">The ore offered, 0 or more.</param>
    /// <param name="treasuryWh">Her cells in Wh, 0 or more.</param>
    /// <param name="storeOre">The ore in her store, 0 or more.</param>
    /// <returns>The ore bought and what she pays for it in Wh; 0 and 0 when she buys nothing.</returns>
    public static (int Ore, int Wh) Buys(int carriedOre, long treasuryWh, long storeOre)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(carriedOre);
        ArgumentOutOfRangeException.ThrowIfNegative(treasuryWh);
        var price = PriceWh(storeOre);
        var ore = (int)Math.Min(Math.Min(carriedOre, Outposts.Ore.MostPerWeighing), treasuryWh / price);
        return (ore, ore * price);
    }
}
