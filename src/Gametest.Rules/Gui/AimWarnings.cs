namespace Gametest.Rules.Gui;

/// <summary>
/// Who aims at the player, and for how long it is said in a fight: from when an aim begins and not for as long as it lasts, so that the place it
/// takes on the screen is free again. An aim begins when somebody aims who has not done so for <see cref="ForgottenAfterMs"/>; whoever steps
/// behind something and out again goes on with the same one. Whoever has been named as he took aim for a heavy shot is not told of again when that is over. Not thread-safe.
/// </summary>
/// <remarks>
/// Both figures are the AI's, and are for the play evenings to judge. It stood for four seconds at first, and was gone before the first shot of one who warns
/// for longer than that, as if the danger were over; since 1 January 2027 it stands until such a one has fired, be it a few seconds late.
/// </remarks>
public sealed class AimWarnings
{
    /// <summary>For how long the warning stands from when an aim begins, in milliseconds.</summary>
    public const long StandsForMs = 8_000;

    /// <summary>For how long somebody must not have aimed for the next time to be a new aim, in milliseconds.</summary>
    public const long ForgottenAfterMs = 3_000;

    // Those who aim, by id: when each began, and since when they do not any more; null for one who does. For one who has been read of it is so long ago
    // that nothing is left to say.
    private readonly Dictionary<int, (long BegunAtMs, long? GoneAtMs)> aimed = [];

    /// <summary>Whether the warning still stands. To be asked each time the screen is made anew, also while nobody aims.</summary>
    /// <param name="aiming">The ids of those who aim now.</param>
    /// <param name="nowMs">The time, on any clock that only goes forward.</param>
    /// <param name="named">Who is named on the screen now as one who takes aim, or null. That one's aim is read by that, and nobody else's.</param>
    public bool Look(IReadOnlyCollection<int> aiming, long nowMs, int? named = null)
    {
        ArgumentNullException.ThrowIfNull(aiming);
        foreach (var (id, (begunAtMs, goneAtMs)) in aimed.ToList())
        {
            if (nowMs - goneAtMs >= ForgottenAfterMs)
            {
                aimed.Remove(id);
            }
            else if (!aiming.Contains(id))
            {
                aimed[id] = (begunAtMs, goneAtMs ?? nowMs);
            }
        }

        foreach (var id in aiming)
        {
            aimed[id] = (aimed.TryGetValue(id, out var known) ? known.BegunAtMs : nowMs, null);
        }

        if (named is { } read)
        {
            aimed[read] = (nowMs - StandsForMs, null);
        }

        return aiming.Any(id => nowMs - aimed[id].BegunAtMs < StandsForMs);
    }

    /// <summary>Whether the warning still stands, of those who the screen says aim. Whoever lies there gets up with no memory of who aimed.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="isCovered">Whether the start screen covers the land. The time does not run then, for nobody can read it: whoever aims when the land comes into sight begins to then.</param>
    public bool Look(ClientSees sees, bool isCovered = false)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var canRead = !isCovered && !GuiMatch.Lies(sees);
        if (!canRead)
        {
            aimed.Clear();
        }

        return !isCovered && Look([.. GuiMatch.Aiming(sees).Select(o => o.Id)], sees.NowMs, canRead ? GuiMatch.TakesAim(sees)?.Id : null);
    }
}
