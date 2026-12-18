namespace Gametest.Logic;

/// <summary>The state of a body once the suit is gone: it is hurt first, then down.</summary>
public enum BodyState
{
    /// <summary>Unhurt.</summary>
    Healthy,

    /// <summary>Hurt by a hit that came when the suit was already gone.</summary>
    Damaged,

    /// <summary>Out of the game; further hits change nothing.</summary>
    Downed,
}

/// <summary>A player's condition: the suit in percent (100 to 0) and the body behind it.</summary>
public readonly record struct Condition(int Suit, BodyState Body)
{
    /// <summary>An unhurt player: a full suit (100) and a healthy body.</summary>
    public static Condition Fresh => new(100, BodyState.Healthy);

    /// <summary>
    /// The condition after a hit of this damage. A hit of 0 changes nothing, and neither does any hit on a downed
    /// player. Otherwise the suit takes the damage (down to 0 at the lowest); a hit that finds the suit already at 0
    /// moves the body one step, Healthy to Damaged to Downed. A negative damage is refused.
    /// </summary>
    public Condition Hit(int damage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(damage);
        if (damage == 0 || Body == BodyState.Downed)
        {
            return this;
        }

        if (Suit > 0)
        {
            return this with { Suit = Math.Max(0, Suit - damage) };
        }

        return this with { Body = Body == BodyState.Healthy ? BodyState.Damaged : BodyState.Downed };
    }
}
