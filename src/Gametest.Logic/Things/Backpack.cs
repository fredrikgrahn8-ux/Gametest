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
    public static BackpackFit Fits(IReadOnlyList<CrateMeasures> carried, CrateMeasures thing)
    {
        ArgumentNullException.ThrowIfNull(carried);
        ArgumentNullException.ThrowIfNull(thing);
        long weight = thing.WeightG;
        long volume = thing.VolumeMl;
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
