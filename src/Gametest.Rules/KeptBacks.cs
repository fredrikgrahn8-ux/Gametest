namespace Gametest.Rules;

/// <summary>
/// The windows that are back on a body which is not at this cell server yet: each is kept until the body is taken up here. If the
/// body never comes, the gateway is to hear so, or the window would be left outside. It has no clock and no network of its own.
/// Single-threaded.
/// </summary>
/// <param name="atMostTurns">How long a window waits for a body that nobody here knows of, and for how long it is remembered that one has gone.</param>
public sealed class KeptBacks(uint atMostTurns)
{
    private readonly SortedDictionary<int, (int Window, uint Since)> kept = [];
    private readonly Dictionary<int, (uint At, int Window)> went = [];

    /// <summary>Gets the players and the numbers of their windows, in the order of the players.</summary>
    public IReadOnlyList<(int PlayerId, int Window)> Kept => [.. kept.Select(k => (k.Key, k.Value.Window))];

    /// <summary>
    /// The player's window is back. Not kept when its body has just gone: the gateway has been told, and lets it in again. If that word
    /// was the answer to one window alone, the gateway passes it over for a newer one, which is kept.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="window">The window's number.</param>
    /// <param name="turn">The turn.</param>
    public void Keep(int playerId, int window, uint turn)
    {
        if (!went.TryGetValue(playerId, out var last) || Passed(last.At, turn) || (last.Window != 0 && window > last.Window))
        {
            kept[playerId] = (window, turn);
        }
    }

    /// <summary>The number of the window that waits.</summary>
    /// <param name="playerId">The player.</param>
    /// <returns>The number; 0 when none does.</returns>
    public int WindowOf(int playerId) => kept.TryGetValue(playerId, out var back) ? back.Window : 0;

    /// <summary>It waits no more: its body is here, or its window is closed again.</summary>
    /// <param name="playerId">The player.</param>
    public void Forget(int playerId) => kept.Remove(playerId);

    /// <summary>The player's body is here, or is to come here: that one of its bodies went before says nothing of it.</summary>
    /// <param name="playerId">The player.</param>
    public void Comes(int playerId) => went.Remove(playerId);

    /// <summary>The gateway is told in this turn that the player's body is gone.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="window">The number of the window that this is the answer to; 0 when a body went.</param>
    public void Went(int playerId, uint turn, int window = 0)
    {
        kept.Remove(playerId);
        foreach (var old in went.Where(w => Passed(w.Value.At, turn)).Select(w => w.Key).ToList())
        {
            went.Remove(old);
        }

        went[playerId] = (turn, window);
    }

    /// <summary>The windows that have waited too long for a body that nobody here knows of; they are no longer kept.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="isKnown">Whether it is known here where a player's body is; the wait begins anew while it is.</param>
    /// <returns>The players and the numbers of their windows, in order.</returns>
    public IReadOnlyList<(int PlayerId, int Window)> Late(uint turn, Func<int, bool> isKnown)
    {
        ArgumentNullException.ThrowIfNull(isKnown);
        List<(int PlayerId, int Window)> late = [];
        foreach (var (playerId, back) in kept.ToList())
        {
            if (isKnown(playerId))
            {
                kept[playerId] = back with { Since = turn };
            }
            else if (Passed(back.Since, turn))
            {
                kept.Remove(playerId);
                late.Add((playerId, back.Window));
            }
        }

        return late;
    }

    private bool Passed(uint since, uint turn) => turn >= since && turn - since >= atMostTurns;
}
