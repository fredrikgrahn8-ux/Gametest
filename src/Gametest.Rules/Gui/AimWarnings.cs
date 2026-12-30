namespace Gametest.Rules.Gui;

/// <summary>
/// Who aims at the player, and for how long it is said in a fight: from when an aim begins and not for as long as it lasts, so that the place it
/// takes on the screen is free again. An aim begins when somebody aims who has not done so for <see cref="ForgottenAfterMs"/>; whoever steps
/// behind something and out again goes on with the same one. Not thread-safe.
/// </summary>
/// <remarks>Both figures are the AI's first, of 29 December 2026, and are for the play evening of part 5 to judge.</remarks>
public sealed class AimWarnings
{
    /// <summary>For how long the warning stands from when an aim begins, in milliseconds.</summary>
    public const long StandsForMs = 4_000;

    /// <summary>For how long somebody must not have aimed for the next time to be a new aim, in milliseconds.</summary>
    public const long ForgottenAfterMs = 3_000;

    // Those who aim, by id, and since when they do not any more; null for one who does.
    private readonly Dictionary<int, long?> aimed = [];
    private long begunAtMs;

    /// <summary>Whether the warning still stands. To be asked each time the screen is made anew, also while nobody aims.</summary>
    /// <param name="aiming">The ids of those who aim now.</param>
    /// <param name="nowMs">The time, on any clock that only goes forward.</param>
    public bool Look(IReadOnlyCollection<int> aiming, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(aiming);
        foreach (var (id, goneAtMs) in aimed.ToList())
        {
            if (nowMs - goneAtMs >= ForgottenAfterMs)
            {
                aimed.Remove(id);
            }
            else if (!aiming.Contains(id))
            {
                aimed[id] = goneAtMs ?? nowMs;
            }
        }

        foreach (var id in aiming)
        {
            begunAtMs = aimed.ContainsKey(id) ? begunAtMs : nowMs;
            aimed[id] = null;
        }

        return aiming.Count > 0 && nowMs - begunAtMs < StandsForMs;
    }

    /// <summary>Whether the warning still stands, of those who the screen says aim. Whoever lies there gets up with no memory of who aimed.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="isCovered">Whether the start screen covers the land. The time does not run then, for nobody can read it: whoever aims when the land comes into sight begins to then.</param>
    public bool Look(ClientSees sees, bool isCovered = false)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (isCovered || GuiMatch.Lies(sees))
        {
            aimed.Clear();
        }

        return !isCovered && Look([.. GuiMatch.Aiming(sees).Select(o => o.Id)], sees.NowMs);
    }
}
