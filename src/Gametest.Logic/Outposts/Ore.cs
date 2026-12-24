namespace Gametest.Logic.Outposts;

/// <summary>
/// Ore as something carried. The AI's first figures of 23 December 2026, not the owner's; the owner changes them by
/// playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Weight of one</term><description>40 g: half a silo, 500, is 20 kg, and two tools beside it stay under the backpack's 30 kg</description></item>
/// <item><term>Volume of one</term><description>20 ml: two kilograms to the litre, as broken ore</description></item>
/// <item><term>One weighing</term><description>100 ore, 4 kg: what a counter or a board takes at one press, so that a deal can be stopped half way</description></item>
/// </list>
/// </summary>
public static class Ore
{
    /// <summary>The weight of one ore in grams.</summary>
    public const int GramsEach = 40;

    /// <summary>The volume of one ore in millilitres.</summary>
    public const int MillilitresEach = 20;

    /// <summary>The most ore one weighing takes.</summary>
    public const int MostPerWeighing = 100;

    /// <summary>The most ore one player can be said to carry: a thousand silos, far past any play, so that the weight is a number.</summary>
    public const int MostCarried = 1_000_000;

    /// <summary>The weight of some ore in grams.</summary>
    /// <param name="ore">The ore, 0 to <see cref="MostCarried"/>.</param>
    /// <returns>The grams.</returns>
    public static int WeightG(int ore) => Checked(ore) * GramsEach;

    /// <summary>The volume of some ore in millilitres.</summary>
    /// <param name="ore">The ore, 0 to <see cref="MostCarried"/>.</param>
    /// <returns>The millilitres.</returns>
    public static int VolumeMl(int ore) => Checked(ore) * MillilitresEach;

    private static int Checked(int ore)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ore);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ore, MostCarried);
        return ore;
    }
}
