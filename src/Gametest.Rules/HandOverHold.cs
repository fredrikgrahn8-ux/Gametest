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
    public IReadOnlyList<(int Target, HandOver HandOver)> Release(long report, Verdict verdict)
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

        return released.Select(p => (p.Value.Target, p.Value.HandOver)).ToList();
    }

    public void Drop() => _held.Clear();

    /// <summary>The players held for more than <paramref name="turns"/> turns at <paramref name="turn"/>, each named once.</summary>
    public IReadOnlyList<int> HeldLongerThan(uint turn, uint turns)
    {
        List<int> names = [];
        foreach (var key in _held.Keys.Order().ToList())
        {
            var h = _held[key];
            if (!h.Named && turn - h.Since > turns)
            {
                _held[key] = h with { Named = true };
                names.Add(key);
            }
        }

        return names;
    }

    private readonly record struct Held(int Target, HandOver HandOver, long Report, uint Since, bool Named);
}
