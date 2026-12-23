namespace Gametest.Logic.Outposts;

/// <summary>
/// The foundry's purchase order on the outpost's board (concept 9.1, 9.4). The AI's first figures of 23 December 2026, not
/// the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Ore wanted</term><description>400: what its furnace takes to be lit, less than one share of the silo, so that one taker can fill it, even after a fast release</description></item>
/// <item><term>Price</term><description>80 Wh an ore, a third over the buyer's best: the foundry melts it and needs it now</description></item>
/// <item><term>Pay set aside when the order is hung up</term><description>400 times 80 Wh, 32 cells: an order can always be paid</description></item>
/// </list>
/// What is delivered is what has been paid, so it is read from the pay that is left and kept nowhere else.
/// </summary>
public static class FoundryOrder
{
    /// <summary>The order's id: its account is <c>order:1</c> and its paper <c>order-1</c>.</summary>
    public const int Id = 1;

    /// <summary>The name of the foundry's account, <c>actor:foundry</c>.</summary>
    public const string Foundry = "foundry";

    /// <summary>The ore wanted.</summary>
    public const int WantsOre = 400;

    /// <summary>The pay for one ore, in Wh.</summary>
    public const int PriceWh = 80;

    /// <summary>The pay set aside for the whole order, in Wh.</summary>
    public const int PayWh = WantsOre * PriceWh;

    /// <summary>What has been delivered on the order.</summary>
    /// <param name="payLeftWh">The pay still set aside, 0 to <see cref="PayWh"/>.</param>
    /// <returns>The ore delivered and paid.</returns>
    public static int Delivered(long payLeftWh)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(payLeftWh);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(payLeftWh, PayWh);
        return (int)((PayWh - payLeftWh) / PriceWh);
    }

    /// <summary>What one weighing delivers: as much as is carried, as one weighing takes and as is still short.</summary>
    /// <param name="carriedOre">The ore carried, 0 or more.</param>
    /// <param name="delivered">What has been delivered before, 0 to <see cref="WantsOre"/>.</param>
    /// <returns>The ore delivered and the pay for it in Wh.</returns>
    public static (int Ore, int Wh) Takes(int carriedOre, int delivered)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(carriedOre);
        ArgumentOutOfRangeException.ThrowIfNegative(delivered);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(delivered, WantsOre);
        var ore = Math.Min(Math.Min(carriedOre, Ore.MostPerWeighing), WantsOre - delivered);
        return (ore, ore * PriceWh);
    }
}
