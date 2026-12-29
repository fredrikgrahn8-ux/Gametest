namespace Gametest.Rules;

/// <summary>
/// The shot of one who lets go of the work and presses at once, in a world without a fight. The server refuses what is fired from
/// hands at work and does not say so, and it knows that they are free from the next state that is sent: until then the shot waits
/// here. It reads no clock. Not thread-safe.
/// </summary>
public sealed class ShotWaits
{
    /// <summary>The longest that a shot waits, in milliseconds. After that whoever pressed has given it up.</summary>
    public const long AtMostMs = 500;

    private bool toldWork;
    private long? askedAtMs;

    /// <summary>The player fires, with hands that are free as the window knows it.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>True when the shot is sent now; false when it waits, since the last state that was sent said work.</returns>
    public bool Asks(long nowMs)
    {
        askedAtMs = toldWork ? nowMs : null;
        return !toldWork;
    }

    /// <summary>A state has been sent. One that says work again drops a shot that waited.</summary>
    /// <param name="works">Whether it said that the hands are at work.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>True when a shot that waited is sent now, once.</returns>
    public bool Told(bool works, long nowMs)
    {
        var goes = !works && askedAtMs is { } asked && nowMs - asked <= AtMostMs;
        (toldWork, askedAtMs) = (works, null);
        return goes;
    }
}
