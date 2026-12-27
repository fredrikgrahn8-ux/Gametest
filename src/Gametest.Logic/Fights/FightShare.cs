namespace Gametest.Logic.Fights;

/// <summary>
/// How much of something: an exact fraction. Whatever makes a hit more or less is multiplied into it exactly and rounded once,
/// in <see cref="Of"/>, so the order of the factors never matters. The default is nothing at all. Two that are as much may still
/// be kept in different numbers: compare what they give, not the shares.
/// </summary>
public readonly record struct FightShare
{
    private readonly UInt128 _parts;
    private readonly UInt128 _of;

    private FightShare(UInt128 parts, UInt128 of)
    {
        _parts = parts;
        _of = of;
    }

    /// <summary>All of it.</summary>
    public static FightShare Whole { get; } = new(1, 1);

    /// <summary>That many parts of this share: 3 of 4 is three quarters of it, 5 of 4 a quarter more.</summary>
    /// <param name="parts">How many parts, 0 or more.</param>
    /// <param name="of">Of how many, 1 or more; thousandths unless said otherwise.</param>
    /// <exception cref="OverflowException">So many factors that the exact fraction no longer has room.</exception>
    public FightShare Times(long parts, long of = 1000)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(parts);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(of);
        var common = Common(parts, of);
        return Times(new FightShare((UInt128)(parts / common), (UInt128)(of / common)));
    }

    /// <summary>That share of this share.</summary>
    /// <param name="share">The other share.</param>
    /// <exception cref="OverflowException">So many factors that the exact fraction no longer has room.</exception>
    internal FightShare Times(FightShare share) => new(checked(_parts * share._parts), checked(_of * share._of));

    /// <summary>This share of an amount, to the nearest whole number, a half upwards.</summary>
    /// <param name="amount">The amount, 0 or more.</param>
    /// <exception cref="OverflowException">The answer is more than an <see cref="int"/> holds, or the exact fraction no longer has room.</exception>
    public int Of(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (_of == 0)
        {
            return 0;
        }

        var (whole, left) = UInt128.DivRem(checked(_parts * (UInt128)amount), _of);
        return checked((int)(left >= _of - left ? whole + 1 : whole));
    }

    // The greatest number that both can be divided by.
    private static long Common(long one, long other)
    {
        while (other != 0)
        {
            (one, other) = (other, one % other);
        }

        return one;
    }
}
