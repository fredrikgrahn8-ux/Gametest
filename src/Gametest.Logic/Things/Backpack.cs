namespace Gametest.Logic.Things;

/// <summary>A backpack's limits and what fits in it. These are the AI's first figures, not the owner's.</summary>
public static class Backpack
{
    /// <summary>The most weight a backpack holds, in grams.</summary>
    public const int MaxWeightG = 30_000;

    /// <summary>The most volume a backpack holds, in millilitres.</summary>
    public const int MaxVolumeMl = 65_000;

    /// <summary>
    /// Whether <paramref name="thing"/> fits beside what is <paramref name="carried"/>: both sums must stay within
    /// the limits. Weight is checked first, so a thing that is too heavy and too big is <see cref="BackpackFit.TooHeavy"/>.
    /// A null among the carried things throws <see cref="ArgumentException"/>.
    /// </summary>
    public static BackpackFit Fits(IReadOnlyList<CrateMeasures> carried, CrateMeasures thing) => Fits(carried, thing, 0);

    /// <summary>As <see cref="Fits(IReadOnlyList{CrateMeasures}, CrateMeasures)"/>, with loose ore in the backpack too.</summary>
    /// <param name="carried">The things in the backpack.</param>
    /// <param name="thing">The thing that is to go in.</param>
    /// <param name="ore">The ore in the backpack, 0 or more (<see cref="Outposts.Ore"/>).</param>
    /// <returns>Whether it fits.</returns>
    public static BackpackFit Fits(IReadOnlyList<CrateMeasures> carried, CrateMeasures thing, int ore)
    {
        ArgumentNullException.ThrowIfNull(carried);
        ArgumentNullException.ThrowIfNull(thing);
        long weight = thing.WeightG + (long)Outposts.Ore.WeightG(ore);
        long volume = thing.VolumeMl + (long)Outposts.Ore.VolumeMl(ore);
        foreach (var c in carried)
        {
            if (c is null)
            {
                throw new ArgumentException("A carried thing is null.", nameof(carried));
            }

            weight += c.WeightG;
            volume += c.VolumeMl;
        }

        if (weight > MaxWeightG)
        {
            return BackpackFit.TooHeavy;
        }

        return volume > MaxVolumeMl ? BackpackFit.TooBig : BackpackFit.Fits;
    }

    /// <summary>How much more loose ore fits beside what is carried.</summary>
    /// <param name="carried">The things in the backpack.</param>
    /// <param name="ore">The ore in the backpack, 0 or more.</param>
    /// <returns>The ore, 0 or more.</returns>
    public static int RoomForOre(IReadOnlyList<CrateMeasures> carried, int ore)
    {
        var weight = MaxWeightG - WeightG(carried) - Outposts.Ore.WeightG(ore);
        var volume = MaxVolumeMl - carried.Sum(c => c.VolumeMl) - Outposts.Ore.VolumeMl(ore);
        return Math.Max(0, Math.Min(weight / Outposts.Ore.GramsEach, volume / Outposts.Ore.MillilitresEach));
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
}
