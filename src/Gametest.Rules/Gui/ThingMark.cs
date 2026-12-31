namespace Gametest.Rules.Gui;

/// <summary>
/// The mark of a click on what is no person: a thing, the silo, a place in the town, a buoy. It is the client's own, and no server
/// hears of it: it shows corners round what one has chosen, and E is for that one first when it is within reach. A person's mark is
/// kept beside it (<see cref="MarkHeld"/>). Not thread-safe.
/// </summary>
public sealed class ThingMark
{
    /// <summary>What has been out of reach for so long is let go, in milliseconds, so that nothing is left standing on the screen.</summary>
    public const long AwayMs = 10_000;

    // When it was clicked, or last seen within reach.
    private long nearAtMs;

    /// <summary>What is marked; nothing for no mark.</summary>
    public Pointed Held { get; private set; }

    /// <summary>A click on something: that is marked instead of what was. A click on a person, on nothing, or on what is marked already changes nothing.</summary>
    /// <param name="at">What was clicked.</param>
    /// <param name="nowMs">When.</param>
    /// <returns>Whether it is marked by this click.</returns>
    public bool Click(Pointed at, long nowMs)
    {
        if (at.Kind is PointedKind.Nothing or PointedKind.Player || at == Held)
        {
            return false;
        }

        (Held, nearAtMs) = (at, nowMs);
        return true;
    }

    /// <summary>Asked at every look at the screen: lets go of what is gone or taken up, and of what has been out of reach for <see cref="AwayMs"/> since it was clicked or last within it.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="nowMs">When.</param>
    public void Look(ClientSees sees, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (GuiMatch.IsInReach(sees, Held))
        {
            nearAtMs = nowMs;
        }

        if (!GuiMatch.IsThere(sees, Held) || nowMs - nearAtMs >= AwayMs)
        {
            LetGo();
        }
    }

    /// <summary>Lets go of it.</summary>
    public void LetGo() => Held = default;
}
