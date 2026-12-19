using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules.Sending;

/// <summary>
/// Turns one receiver's full <see cref="WorldState"/> of a turn into the messages that go on the wire: a
/// <see cref="Rarely"/> and an <see cref="Effect"/> for each other whose values changed since they were last sent
/// (reliable), then the turn's positions in <see cref="Positions"/> chunks of at most <see cref="MaxPacketBytes"/>
/// encoded (unreliable). Only others within <see cref="RangeCm"/> of the receiver are sent; who is in range is found in a
/// <see cref="Neighbourhood"/> every <see cref="RecomputeEveryTurns"/> turns. An other that leaves the range is still
/// sent for <see cref="LingerTurns"/> turns, then it is sent an <see cref="OutOfRange"/> (reliable); back in range before
/// then, nothing new is sent. An other that was sent and is missing from a turn's full state is sent an
/// <see cref="OutOfRange"/> at once. Either way the receiver stops showing it. One outbox is kept per receiver.
/// </summary>
public sealed class Outbox(int receiverId)
{
    /// <summary>The most bytes one unreliable message to a client may encode to.</summary>
    public const int MaxPacketBytes = 1000;

    /// <summary>An other at most this far from the receiver (1 km) is in range.</summary>
    public const int RangeCm = 100_000;

    /// <summary>Who is in range is worked out on turns that are a multiple of this (twice a second).</summary>
    public const int RecomputeEveryTurns = 5;

    /// <summary>An other that leaves the range is still sent for this many turns (2 s) before its <see cref="OutOfRange"/>.</summary>
    public const int LingerTurns = 20;

    private Dictionary<int, Rarely> _rarely = [];
    private Dictionary<int, Effect> _effect = [];

    /// <summary>The others found in range at the last recompute; null before the first.</summary>
    private HashSet<int>? _inRange;

    /// <summary>Others that were sent and have left the range, with the turn they were found out of it.</summary>
    private readonly Dictionary<int, uint> _leftAt = [];

    /// <summary>As <see cref="Next(WorldState, State, Neighbourhood?)"/> with no grid: every other is in range.</summary>
    public IReadOnlyList<(bool Reliable, IMessage Message)> Next(WorldState full, State receiver) => Next(full, receiver, null);

    /// <summary>
    /// Everything to send to the receiver after this turn's full state, reliable ones first. <paramref name="receiver"/> is
    /// the receiver's own state. On a turn that is a multiple of <see cref="RecomputeEveryTurns"/>, and on the outbox's
    /// first turn with a grid, the range is worked out again from <paramref name="grid"/>; an other not in the grid is not
    /// in range. With no grid every other in <paramref name="full"/> is in range. An other sent an
    /// <see cref="OutOfRange"/> is forgotten, so it gets its <see cref="Rarely"/> and <see cref="Effect"/> again if it
    /// comes back.
    /// </summary>
    public IReadOnlyList<(bool Reliable, IMessage Message)> Next(WorldState full, State receiver, Neighbourhood? grid)
    {
        ArgumentNullException.ThrowIfNull(full);
        List<Other> others;
        if (grid is null)
        {
            _inRange = null;
            _leftAt.Clear();
            others = [.. full.Others.Where(o => o.PlayerId != receiverId)];
        }
        else
        {
            if (_inRange is null || full.Turn % RecomputeEveryTurns == 0)
            {
                _inRange = Recompute(full, receiver, grid);
            }

            if (_leftAt.Count > 0)
            {
                foreach (var expired in _leftAt.Where(l => full.Turn >= (long)l.Value + LingerTurns).Select(l => l.Key).ToList())
                {
                    _leftAt.Remove(expired);
                }
            }

            var inRange = _inRange;
            others = [.. full.Others.Where(o => o.PlayerId != receiverId && (inRange.Contains(o.PlayerId) || _leftAt.ContainsKey(o.PlayerId)))];
        }

        var sent = new List<(bool Reliable, IMessage Message)>();
        var rarely = new Dictionary<int, Rarely>(others.Count);
        var effect = new Dictionary<int, Effect>(others.Count);
        foreach (var other in others)
        {
            var r = new Rarely(other.PlayerId, other.Place, other.NoticesYou, other.Suit, other.Body);
            if (!_rarely.TryGetValue(other.PlayerId, out var lastRarely) || lastRarely != r)
            {
                sent.Add((true, r));
            }

            var e = new Effect(other.PlayerId, other.YourLock, other.Marked, other.WarnPercent);
            if (!_effect.TryGetValue(other.PlayerId, out var lastEffect) || lastEffect != e)
            {
                sent.Add((true, e));
            }

            rarely[other.PlayerId] = r;
            effect[other.PlayerId] = e;
        }

        foreach (var gone in _rarely.Keys.Where(id => !rarely.ContainsKey(id)))
        {
            sent.Add((true, new OutOfRange(gone)));
        }

        // A lingering other is always sent, so one not sent this turn is missing from the full state and is gone already.
        if (_leftAt.Count > 0)
        {
            foreach (var missing in _leftAt.Keys.Where(id => !rarely.ContainsKey(id)).ToList())
            {
                _leftAt.Remove(missing);
            }
        }

        _rarely = rarely;
        _effect = effect;
        foreach (var chunk in Chunks(full.Turn, others.Select(o => new Moved(o.PlayerId, o.State)).ToList(), full.You))
        {
            sent.Add((false, chunk));
        }

        return sent;
    }

    /// <summary>
    /// The others in <paramref name="full"/> within <see cref="RangeCm"/> of <paramref name="receiver"/> in
    /// <paramref name="grid"/>. An other that was sent and is no longer in range starts to linger, unless it already does;
    /// one back in range stops.
    /// </summary>
    private HashSet<int> Recompute(WorldState full, State receiver, Neighbourhood grid)
    {
        var within = grid.Within(receiver, RangeCm);
        var inRange = new HashSet<int>();
        foreach (var other in full.Others)
        {
            if (other.PlayerId == receiverId)
            {
                continue;
            }

            if (within.Contains(other.PlayerId))
            {
                inRange.Add(other.PlayerId);
                _leftAt.Remove(other.PlayerId);
            }
            else if (_rarely.ContainsKey(other.PlayerId))
            {
                _leftAt.TryAdd(other.PlayerId, full.Turn);
            }
        }

        return inRange;
    }

    /// <summary>
    /// Splits the turn's positions into chunks that each encode to at most <see cref="MaxPacketBytes"/>; the first
    /// carries <paramref name="you"/>. Each entry's size is measured on its own, and each chunk is measured whole and
    /// shortened if it still does not fit (the array header grows with the count).
    /// </summary>
    private static IEnumerable<Positions> Chunks(uint turn, List<Moved> moved, You? you)
    {
        var next = 0;
        var first = true;
        do
        {
            var carried = first ? you : null;
            var size = Encoded(new Positions(turn, [], carried));
            var count = 0;
            // Room for the array header to grow from one byte to three once it holds more than 15 entries.
            const int HeaderGrowth = 2;
            while (next + count < moved.Count)
            {
                var entry = MessagePackSerializer.Serialize(moved[next + count]).Length;
                if (size + entry + HeaderGrowth > MaxPacketBytes && count > 0)
                {
                    break;
                }

                size += entry;
                count++;
            }

            var chunk = new Positions(turn, moved.GetRange(next, count).ToArray(), carried);
            while (count > 1 && Encoded(chunk) > MaxPacketBytes)
            {
                count--;
                chunk = new Positions(turn, moved.GetRange(next, count).ToArray(), carried);
            }

            yield return chunk;
            next += count;
            first = false;
        }
        while (next < moved.Count);
    }

    private static int Encoded(Positions chunk) => Codec.Encode(chunk).Length;
}
