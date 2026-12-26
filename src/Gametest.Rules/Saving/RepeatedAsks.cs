namespace Gametest.Rules.Saving;

/// <summary>
/// What is asked for until it is answered: at once, and again every so many turns. It has no clock and no network of its own;
/// whoever has them asks for what is <see cref="Due"/>. Single-threaded.
/// </summary>
/// <param name="everyTurns">How many turns pass before the same thing is asked for again.</param>
public sealed class RepeatedAsks(uint everyTurns)
{
    private readonly SortedDictionary<int, Ask> wanted = [];

    /// <summary>Gets a value indicating whether anything is waited for.</summary>
    public bool Any => wanted.Count > 0;

    /// <summary>Wants an answer about this; wanted already, it begins anew, and an answer to what was asked before does not count.</summary>
    /// <param name="id">What it is about.</param>
    public void Want(int id) => wanted[id] = new Ask(null, 0, false);

    /// <summary>What is to be asked for in this turn, and is reckoned as asked for by that.</summary>
    /// <param name="turn">The turn.</param>
    /// <returns>The ids, in order.</returns>
    public IReadOnlyList<int> Due(uint turn)
    {
        int[] due = [.. wanted.Where(w => w.Value.First is null || (turn > w.Value.Last && turn - w.Value.Last >= everyTurns)).Select(w => w.Key)];
        foreach (var id in due)
        {
            wanted[id] = wanted[id] with { First = wanted[id].First ?? turn, Last = turn };
        }

        return due;
    }

    /// <summary>An answer has come.</summary>
    /// <param name="id">What it is about.</param>
    /// <returns>Whether it was waited for; false for one that comes a second time.</returns>
    public bool Answered(int id) => wanted.Remove(id);

    /// <summary>An answer has come to what was asked in <paramref name="askedTurn"/>.</summary>
    /// <param name="id">What it is about.</param>
    /// <param name="askedTurn">The turn it was asked for in.</param>
    /// <returns>Whether it was waited for; false also for an answer to what was asked before it was wanted (<see cref="Want"/>).</returns>
    public bool Answered(int id, uint askedTurn) =>
        wanted.TryGetValue(id, out var ask) && ask.First is { } first && askedTurn >= first && wanted.Remove(id);

    /// <summary>It is no longer waited for.</summary>
    /// <param name="id">What it is about.</param>
    public void Forget(int id) => wanted.Remove(id);

    /// <summary>What has been waited for this long since it was first asked for; each is told once, so that it can be said in a log.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="afterTurns">How long.</param>
    /// <returns>The ids, in order.</returns>
    public IReadOnlyList<int> Late(uint turn, uint afterTurns)
    {
        int[] late = [.. wanted.Where(w => !w.Value.LateTold && w.Value.First is { } first && turn >= first && turn - first >= afterTurns).Select(w => w.Key)];
        foreach (var id in late)
        {
            wanted[id] = wanted[id] with { LateTold = true };
        }

        return late;
    }

    private readonly record struct Ask(uint? First, uint Last, bool LateTold);
}
