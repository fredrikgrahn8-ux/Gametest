namespace Gametest.Logic.Outposts;

/// <summary>
/// The buyer at the outpost's counter: an actor with a treasury and a store of its own in the ledger (concept 8.3, 8.5).
/// Her figures are in <see cref="EveningFigures"/>.
/// </summary>
public static class Buyer
{
    /// <summary>The name of her account, <c>actor:buyer</c>.</summary>
    public const string Name = "buyer";

    /// <summary>Her treasury at the world's start, in Wh.</summary>
    public const int TreasuryWh = EveningFigures.BuyerTreasuryWh;

    /// <summary>Her price for one ore with an empty store, in Wh.</summary>
    public const int HighestPriceWh = EveningFigures.BuyerHighestPriceWh;

    /// <summary>What each full hundred ore in her store takes off the price, in Wh.</summary>
    public const int LessPerHundredWh = EveningFigures.BuyerLessPerHundredWh;

    /// <summary>The least she gives for one ore, in Wh.</summary>
    public const int LowestPriceWh = EveningFigures.BuyerLowestPriceWh;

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
