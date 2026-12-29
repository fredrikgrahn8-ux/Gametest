namespace Gametest.Rules.Saving;

/// <summary>
/// The last save of those whose bodies are to go: it is sent with them in it, and again every so many turns, until an answer to
/// one of those saves has come; and it is not waited for for ever. It has no clock and no network of its own. Single-threaded.
/// </summary>
/// <param name="everyTurns">How many turns pass before one is saved again.</param>
/// <param name="atMostTurns">How long an answer is waited for.</param>
public sealed class LastSaves(uint everyTurns, uint atMostTurns)
{
    private readonly SortedDictionary<int, Last> leaving = [];

    /// <summary>Who is to go in a turn. One that is new is waited for from now on; one that is to go no more is forgotten.</summary>
    /// <param name="players">Every player that is to go.</param>
    /// <param name="turn">The turn.</param>
    public void Keep(IReadOnlyList<int> players, uint turn)
    {
        ArgumentNullException.ThrowIfNull(players);
        foreach (var stays in leaving.Keys.Except(players).ToList())
        {
            leaving.Remove(stays);
        }

        foreach (var playerId in players)
        {
            leaving.TryAdd(playerId, new Last(turn));
        }
    }

    /// <summary>Those that are to be in this turn's save.</summary>
    /// <param name="turn">The turn.</param>
    /// <returns>The players, in order.</returns>
    public IReadOnlyList<int> Due(uint turn) =>
        [.. leaving.Where(l => l.Value.SentIn.Count == 0 || Passed(l.Value.SentIn[^1], turn, everyTurns)).Select(l => l.Key)];

    /// <summary>A save has been sent.</summary>
    /// <param name="turn">Its turn.</param>
    /// <param name="players">Everyone in it.</param>
    public void Sent(uint turn, IEnumerable<int> players)
    {
        ArgumentNullException.ThrowIfNull(players);
        foreach (var playerId in players)
        {
            if (leaving.TryGetValue(playerId, out var last))
            {
                last.SentIn.Add(turn);
            }
        }
    }

    /// <summary>The saving service has answered a save. It says nothing of one that was not in that save.</summary>
    /// <param name="turn">The save's turn.</param>
    public void Answered(uint turn)
    {
        foreach (var last in leaving.Values.Where(l => l.SentIn.Contains(turn)))
        {
            last.IsAnswered = true;
        }
    }

    /// <summary>Those that go now; they are no longer waited for.</summary>
    /// <param name="turn">The turn.</param>
    /// <returns>Each player, in order, and whether its last save was answered.</returns>
    public IReadOnlyList<(int PlayerId, bool IsSaved)> Ready(uint turn)
    {
        (int PlayerId, bool IsSaved)[] ready = [.. leaving.Where(l => l.Value.IsAnswered || Passed(l.Value.Since, turn, atMostTurns)).Select(l => (l.Key, l.Value.IsAnswered))];
        foreach (var (playerId, _) in ready)
        {
            leaving.Remove(playerId);
        }

        return ready;
    }

    private static bool Passed(uint since, uint turn, uint turns) => turn >= since && turn - since >= turns;

    private sealed class Last(uint since)
    {
        public uint Since { get; } = since;

        public List<uint> SentIn { get; } = [];

        public bool IsAnswered { get; set; }
    }
}
