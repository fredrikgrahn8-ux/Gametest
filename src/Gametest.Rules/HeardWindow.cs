namespace Gametest.Rules;

/// <summary>
/// Which of the two windows of a test match is heard. It is the one with the keys, until a press there turns the ear round: then it is the other, as if it had them, and this one is silent. Each window has one of these, and they
/// tell each other: what is to be said and what was heard goes through whoever has it. Handing the keys over does not change it, and the next start does not know of it. Not thread-safe; it reads no clock.
/// </summary>
public sealed class HeardWindow
{
    private bool hasThem;
    private bool hadThemLast;
    private bool asks;

    /// <summary>Whether the window without the keys is the one that is heard.</summary>
    public bool OtherHears { get; private set; }

    /// <summary>Whether this window has the keys, as far as the ear cares. While the other is heard they are with the one that had them last, also when a third program has them: else both would be heard then.</summary>
    public bool HasKeys => hasThem || (OtherHears && hadThemLast);

    /// <summary>Whether this window is heard although it does not have the keys.</summary>
    public bool IsHeard => OtherHears && !HasKeys;

    /// <summary>Whether this window is silent although it has the keys.</summary>
    public bool IsSilent => OtherHears && HasKeys;

    /// <summary>
    /// A press in the window with the keys. It turns the ear back at once; to turn it round is only asked for, and is so when the other window has answered: with none there nothing would be heard at all.
    /// </summary>
    /// <returns>What is to be said to the other window: whether the one without the keys is heard.</returns>
    public bool Press()
    {
        asks = !OtherHears;
        OtherHears = false;
        return asks;
    }

    /// <summary>The window has the keys now, or has them no more.</summary>
    /// <param name="has">Whether it has them.</param>
    /// <returns>What is to be said to the other window, as after a press; null for nothing.</returns>
    public bool? Keys(bool has)
    {
        var gets = has && !hasThem;
        hasThem = has;
        hadThemLast |= gets;
        return gets ? OtherHears : null;
    }

    /// <summary>The other window has said how it is.</summary>
    /// <param name="otherHears">What it said.</param>
    /// <returns>Whether it is to be told the same back, which is what it waits for after a press.</returns>
    public bool Hear(bool otherHears)
    {
        // But for an answer it says so only when it has the keys. It can have got them before this one is told that they are gone.
        hadThemLast &= asks;
        asks = false;
        var isNew = otherHears && !OtherHears;
        OtherHears = otherHears;
        return isNew && !hasThem;
    }
}
