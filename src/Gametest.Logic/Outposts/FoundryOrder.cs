namespace Gametest.Logic.Outposts;

/// <summary>
/// The foundry's purchase order on the outpost's board (concept 9.1, 9.4). Its figures are in <see cref="EveningFigures"/>.
/// The pay for all of it is set aside when it is hung up, so that it can always be paid.
/// What is delivered is what has been paid, so it is read from the pay that is left and kept nowhere else.
/// </summary>
public static class FoundryOrder
{
    /// <summary>The order's id: its account is <c>order:1</c> and its paper <c>order-1</c>.</summary>
    public const int Id = 1;

    /// <summary>The name of the foundry's account, <c>actor:foundry</c>.</summary>
    public const string Foundry = "foundry";

    /// <summary>The ore wanted.</summary>
    public const int WantsOre = EveningFigures.OrderWantsOre;

    /// <summary>The pay for one ore, in Wh.</summary>
    public const int PriceWh = EveningFigures.OrderPriceWh;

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
