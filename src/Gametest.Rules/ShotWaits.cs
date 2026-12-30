namespace Gametest.Rules;

/// <summary>
/// The shot of one who lets go of the work and presses at once, in a world without a fight. The server refuses what is fired from
/// hands at work and does not say so, and it knows that they are free from the next state that is sent: until then the shot waits
/// here. That state must come before the shot, and states are else sent in a way that keeps no order with it: so it is said here too
/// which state goes the shot's own way (<see cref="MustArrive"/>). It goes at whoever is marked when it goes, and so it is dropped when that is another
/// than when it was pressed (<see cref="MarkChanges"/>). It reads no clock. Not thread-safe.
/// </summary>
public sealed class ShotWaits
{
    /// <summary>The longest that a shot waits, in milliseconds. After that whoever pressed has given it up.</summary>
    public const long AtMostMs = 500;

    // What the last state said of the hands; null before the first, when the server has not been told anything.
    private bool? toldWork;
    private long? askedAtMs;

    /// <summary>The player fires, with hands that are free as the window knows it.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>True when the shot is sent now; false when it waits, since the last state that was sent said work, or none has been sent.</returns>
    public bool Asks(long nowMs)
    {
        var goes = toldWork == false;
        askedAtMs = goes ? null : nowMs;
        return goes;
    }

    /// <summary>The mark is changed, or let go of: a shot that waits was pressed for whoever was marked before, and is dropped.</summary>
    public void MarkChanges() => askedAtMs = null;

    /// <summary>
    /// Whether a state that is to be sent now must arrive, and before the shot that is sent after it: the first with free hands after
    /// one that said work, and the first of all. Asked before <see cref="Told"/>, and it changes nothing.
    /// </summary>
    /// <param name="works">Whether it says that the hands are at work.</param>
    /// <returns>True when it is sent reliably, in order with the shot.</returns>
    public bool MustArrive(bool works) => !works && toldWork != false;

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
