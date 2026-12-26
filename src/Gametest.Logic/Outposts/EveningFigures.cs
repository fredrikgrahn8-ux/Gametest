namespace Gametest.Logic.Outposts;

/// <summary>
/// What an evening's ore is worth, all in one place, to be changed after playing. The AI's figures of 24 December 2026, not
/// the owner's. A silo holds 1000 ore: the order takes 600 and the buyer can pay for 377 more, so the two who opened it carry
/// home what both can pay for, and a little is left. A world keeps the pay and the treasury it was started with, so a change
/// needs a new world.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Ore the order wants</term><description>600: more than one share of the silo, 500, so that it takes what two carried home</description></item>
/// <item><term>The order's price</term><description>80 Wh an ore, a third over the buyer's best: the foundry melts it and needs it now</description></item>
/// <item><term>The buyer's treasury at the world's start</term><description>20 cells, 20 000 Wh: enough for 377 ore, so that it is seen to run out</description></item>
/// <item><term>The buyer's price with an empty store</term><description>60 Wh an ore: she sells on to the foundry, which pays 80</description></item>
/// <item><term>Less for each full hundred in her store</term><description>5 Wh: the more she has lying, the less she needs yours</description></item>
/// <item><term>Never less than</term><description>30 Wh</description></item>
/// </list>
/// </summary>
public static class EveningFigures
{
    /// <summary>The ore the foundry's order wants.</summary>
    public const int OrderWantsOre = 600;

    /// <summary>What the order pays for one ore, in Wh.</summary>
    public const int OrderPriceWh = 80;

    /// <summary>The buyer's treasury at the world's start, in Wh.</summary>
    public const int BuyerTreasuryWh = 20_000;

    /// <summary>The buyer's price for one ore with an empty store, in Wh.</summary>
    public const int BuyerHighestPriceWh = 60;

    /// <summary>What each full hundred ore in the buyer's store takes off her price, in Wh.</summary>
    public const int BuyerLessPerHundredWh = 5;

    /// <summary>The least the buyer gives for one ore, in Wh.</summary>
    public const int BuyerLowestPriceWh = 30;
}
