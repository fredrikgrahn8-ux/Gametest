namespace Gametest.Logic.Things;

/// <summary>
/// The law of the backpack: sixteen slots with one kind in each, and a weight for all of it. A slot asks for the kind and
/// nothing more, whatever a thing's size, its charge or its owner. The cell server and the screen ask here. The figures of
/// 26 December 2026; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Weight</term><description>30 kg, all together</description></item>
/// <item><term>Slots</term><description>16</description></item>
/// <item><term>Ore in one slot</term><description>250, ten kilograms: 30 kg of ore are 3 slots of 16, and the weight alone says when it is full (the owner, 30 December 2026)</description></item>
/// <item><term>Cell packs in one slot</term><description>5</description></item>
/// <item><term>Anything else in one slot</term><description>1</description></item>
/// </list>
/// </summary>
public static class Backpack
{
    /// <summary>The most weight a backpack holds, in grams.</summary>
    public const int MaxWeightG = 30_000;

    /// <summary>The slots of a backpack.</summary>
    public const int Slots = 16;

    /// <summary>The most ore that lies in one slot.</summary>
    public const int OreInOneSlot = 250;

    private const int PacksInOneSlot = 5;

    /// <summary>How many things of a kind lie in one slot.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The number, 1 or more.</returns>
    public static int InOneSlot(ThingKind kind) => kind == ThingKind.Pack ? PacksInOneSlot : 1;

    /// <summary>The slots that things and ore take: each kind by itself, and the last slot of a kind is taken when it is begun.</summary>
    /// <param name="packed">The things.</param>
    /// <param name="ore">The ore, 0 or more (<see cref="Outposts.Ore"/>).</param>
    /// <returns>The slots; more than <see cref="Slots"/> for a backpack that holds too much.</returns>
    public static int SlotsUsed(IReadOnlyList<Packed> packed, int ore)
    {
        ArgumentNullException.ThrowIfNull(packed);
        ArgumentOutOfRangeException.ThrowIfNegative(ore);
        return packed.GroupBy(p => p.Kind).Sum(kind => Begun(kind.Count(), InOneSlot(kind.Key))) + Begun(ore, OreInOneSlot);
    }

    /// <summary>
    /// Whether <paramref name="thing"/> fits beside what is <paramref name="packed"/>. Weight is asked first, so a thing
    /// that is too heavy and has no slot is <see cref="BackpackFit.TooHeavy"/>.
    /// </summary>
    /// <param name="packed">The things in the backpack.</param>
    /// <param name="thing">The thing that is to go in.</param>
    /// <param name="ore">The ore in the backpack, 0 or more.</param>
    /// <returns>Whether it fits, or what it lacks.</returns>
    public static BackpackFit Fits(IReadOnlyList<Packed> packed, Packed thing, int ore = 0) =>
        Holds(WeightG(packed, ore) + thing.WeightG, SlotsUsed([.. packed, thing], ore));

    /// <summary>How much more loose ore fits beside what is packed.</summary>
    /// <param name="packed">The things in the backpack.</param>
    /// <param name="ore">The ore in the backpack, 0 or more.</param>
    /// <returns>The ore, 0 or more.</returns>
    public static int RoomForOre(IReadOnlyList<Packed> packed, int ore)
    {
        var bySlots = ((Slots - SlotsUsed(packed, 0)) * OreInOneSlot) - ore;
        var byWeight = (MaxWeightG - WeightG(packed, ore)) / Outposts.Ore.GramsEach;
        return (int)Math.Max(0, Math.Min(byWeight, bySlots));
    }

    /// <summary>Why no more ore fits beside what is packed.</summary>
    /// <param name="packed">The things in the backpack.</param>
    /// <param name="ore">The ore in the backpack, 0 or more.</param>
    /// <returns><see cref="BackpackFit.Fits"/> while one more fits, or what it lacks.</returns>
    public static BackpackFit WhyNoMoreOre(IReadOnlyList<Packed> packed, int ore) =>
        Holds(WeightG(packed, ore) + Outposts.Ore.GramsEach, SlotsUsed(packed, ore + 1));

    /// <summary>What things and ore weigh together.</summary>
    /// <param name="packed">The things.</param>
    /// <param name="ore">The ore, 0 or more.</param>
    /// <returns>The grams.</returns>
    public static long WeightG(IReadOnlyList<Packed> packed, int ore)
    {
        ArgumentNullException.ThrowIfNull(packed);
        return packed.Sum(p => (long)p.WeightG) + Outposts.Ore.WeightG(ore);
    }

    /// <summary>
    /// The total weight of what is <paramref name="carried"/>, in grams. A null list throws
    /// <see cref="ArgumentNullException"/>; a null among the things throws <see cref="ArgumentException"/>.
    /// </summary>
    public static int WeightG(IReadOnlyList<CrateMeasures> carried)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var weight = 0;
        foreach (var c in carried)
        {
            if (c is null)
            {
                throw new ArgumentException("A carried thing is null.", nameof(carried));
            }

            weight += c.WeightG;
        }

        return weight;
    }

    private static BackpackFit Holds(long weightG, int slots) =>
        weightG > MaxWeightG ? BackpackFit.TooHeavy : slots > Slots ? BackpackFit.NoSlot : BackpackFit.Fits;

    private static int Begun(int count, int inOneSlot) => (count + inOneSlot - 1) / inOneSlot;
}
