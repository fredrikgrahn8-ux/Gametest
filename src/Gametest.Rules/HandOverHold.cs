using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Hand-overs a cell server has decided on but not yet sent. Each waits for the world module to accept a report
/// that leaves its player out, so the registry never has the player under two servers.
/// </summary>
public sealed class HandOverHold
{
    private readonly Dictionary<int, Held> _held = [];

    public bool IsEmpty => _held.Count == 0;

    public int Count => _held.Count;

    /// <summary>Holds a hand-over until a report numbered <paramref name="report"/> or later is accepted. A second hold of the same player replaces the first.</summary>
    public void Hold(int target, HandOver handOver, long report, uint turn)
    {
        ArgumentNullException.ThrowIfNull(handOver);
        _held[handOver.PlayerId] = new Held(target, handOver, report, turn, false);
    }

    /// <summary>
    /// The verdict on report <paramref name="report"/>. Accepted releases every hand-over held at that number or earlier,
    /// Stale releases nothing, Replaced drops everything (the server stops).
    /// </summary>
    public IReadOnlyList<ReleasedHandOver> Release(long report, Verdict verdict)
    {
        if (verdict == Verdict.Replaced)
        {
            _held.Clear();
            return [];
        }

        if (verdict != Verdict.Accepted)
        {
            return [];
        }

        var released = _held.Where(p => p.Value.Report <= report).OrderBy(p => p.Key).ToList();
        foreach (var p in released)
        {
            _held.Remove(p.Key);
        }

        return released.Select(p => p.Value.Released).ToList();
    }

    public void Drop() => _held.Clear();

    /// <summary>The hand-over held for <paramref name="playerId"/>, or null.</summary>
    public HandOver? HandOverOf(int playerId) => _held.TryGetValue(playerId, out var held) ? held.HandOver : null;

    /// <summary>The players whose hand-overs are held, in order.</summary>
    public IReadOnlyList<int> Players => [.. _held.Keys.Order()];

    /// <summary>Each held player with its target, in player order.</summary>
    public IReadOnlyList<InTransit> Targets => [.. _held.OrderBy(p => p.Key).Select(p => new InTransit(p.Key, p.Value.Target))];

    /// <summary>
    /// Whether a report should go now for the hold's sake: a hand-over waits for a report not yet sent (numbered after
    /// <paramref name="lastSent"/>), or the last report sent has had its verdict (<paramref name="lastAnswered"/> is
    /// at least <paramref name="lastSent"/>) and something is still held. While the last report's verdict is still
    /// out, it is not; the caller's regular reports go on.
    /// </summary>
    public bool WantsReport(long lastSent, long lastAnswered) =>
        _held.Count > 0 && (lastAnswered >= lastSent || _held.Values.Any(h => h.Report > lastSent));

    /// <summary>The players held for more than <paramref name="turns"/> turns at <paramref name="turn"/>, each named once.</summary>
    public IReadOnlyList<int> HeldLongerThan(uint turn, uint turns)
    {
        List<int> names = [];
        foreach (var key in _held.Keys.Order().ToList())
        {
            var h = _held[key];
            if (!h.Named && h.Released.IsHeldLongerThan(turn, turns))
            {
                _held[key] = h with { Named = true };
                names.Add(key);
            }
        }

        return names;
    }

    private readonly record struct Held(int Target, HandOver HandOver, long Report, uint Since, bool Named)
    {
        public ReleasedHandOver Released => new(Target, HandOver, Since);
    }
}

/// <summary>A hand-over that may be sent now.</summary>
/// <param name="Target">The cell server it goes to.</param>
/// <param name="HandOver">The hand-over, as it was when it was held.</param>
/// <param name="Since">The turn it was held in.</param>
public readonly record struct ReleasedHandOver(int Target, HandOver HandOver, uint Since)
{
    /// <summary>Whether it has been held for more than so many turns.</summary>
    /// <param name="turn">The turn it is sent in.</param>
    /// <param name="turns">How many.</param>
    /// <returns>Whether it has.</returns>
    public bool IsHeldLongerThan(uint turn, uint turns) => turn > Since && turn - Since > turns;
}
