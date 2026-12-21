namespace Gametest.Logic.Things;

/// <summary>
/// A thing's durability: how much is left now, and the most it can hold. <c>default(Durability)</c> is (0, 0), which
/// is not a valid durability.
/// </summary>
public readonly record struct Durability
{
    /// <summary>Creates a durability.</summary>
    /// <param name="now">What is left, from 0 to <paramref name="max"/>.</param>
    /// <param name="max">The most, from 1 to 100.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> is not 1 to 100, or <paramref name="now"/> is not 0 to <paramref name="max"/>.</exception>
    public Durability(int now, int max)
    {
        if (max is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(max), max, "the maximum is 1 to 100");
        }

        if (now < 0 || now > max)
        {
            throw new ArgumentOutOfRangeException(nameof(now), now, "what is left is 0 to the maximum");
        }

        Now = now;
        Max = max;
    }

    /// <summary>What is left.</summary>
    public int Now { get; }

    /// <summary>The most it can hold.</summary>
    public int Max { get; }

    /// <summary>Whether nothing is left.</summary>
    public bool Broken => Now == 0;

    /// <summary>The durability broken: nothing left, the maximum kept.</summary>
    /// <returns>A durability of 0 and the same maximum.</returns>
    public Durability Break() => new(0, Max);

    /// <summary>The durability with its maximum lowered, never below 1; what is left is kept within the new maximum.</summary>
    /// <param name="by">How much the maximum is lowered, 0 or more.</param>
    /// <returns>The lowered durability.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="by"/> is below 0.</exception>
    public Durability Lowered(int by)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(by);
        int max = Math.Max(1, Max - by);
        return new(Math.Min(Now, max), max);
    }
}
