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
/// <see cref="OutOfRange"/> at once. Either way the receiver stops showing it. A new other close by is sent at once,
/// without waiting for the next recompute.
/// <para>
/// Positions go at a rate by the other's distance at the last recompute (or at its entry): every turn under
/// <see cref="NearCm"/>, every <see cref="MiddleEveryTurns"/>th turn under <see cref="MiddleCm"/>, and every
/// <see cref="FarEveryTurns"/>th turn beyond. A newly entered other is sent in its first turn. The positions to one
/// receiver in one turn encode to at most <see cref="MaxPositionsBytesPerTurn"/> over all chunks: overdue others go
/// first, the longest waiting first (then the nearest), then those just due, the nearest first; the farthest are left
/// out and stay due. An other not sent for <see cref="View.StaleAfterTurns"/> turns is sent even over the ceiling, so
/// the receiver never stops showing an other in range.
/// </para>
/// One outbox is kept per receiver.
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

    /// <summary>An other nearer than this (100 m) is sent every turn.</summary>
    public const int NearCm = 10_000;

    /// <summary>An other at least <see cref="NearCm"/> and nearer than this (300 m) is sent every <see cref="MiddleEveryTurns"/>th turn.</summary>
    public const int MiddleCm = 30_000;

    /// <summary>How often an other in the middle band is sent: every second turn (5 a second).</summary>
    public const int MiddleEveryTurns = 2;

    /// <summary>How often an other at <see cref="MiddleCm"/> or farther is sent: every tenth turn (once a second).</summary>
    public const int FarEveryTurns = 10;

    /// <summary>The most bytes the <see cref="Positions"/> to one receiver may encode to in one turn (30 kB/s).</summary>
    public const int MaxPositionsBytesPerTurn = 3000;

    private Dictionary<int, Rarely> _rarely = [];
    private Dictionary<int, Effect> _effect = [];

    /// <summary>The others found in range at the last recompute; null before the first.</summary>
    private HashSet<int>? _inRange;

    /// <summary>Others that were sent and have left the range, with the turn they were found out of it.</summary>
    private readonly Dictionary<int, uint> _leftAt = [];

    /// <summary>The distance of each other in range or lingering at the last recompute, or at its entry.</summary>
    private Dictionary<int, int> _distance = [];

    /// <summary>The turn each other in range or lingering was last sent a position.</summary>
    private Dictionary<int, uint> _lastSent = [];

    /// <summary>
    /// The others found beyond the range (and not lingering) at the last recompute, or since; any other not in range, not
    /// lingering and not here is new, and is checked by distance at once.
    /// </summary>
    private HashSet<int> _beyond = [];

    /// <summary>How often an other at <paramref name="distanceCm"/> is sent: every 1, <see cref="MiddleEveryTurns"/> or <see cref="FarEveryTurns"/> turns.</summary>
    public static int EveryTurns(int distanceCm) =>
        distanceCm < NearCm ? 1 : distanceCm < MiddleCm ? MiddleEveryTurns : FarEveryTurns;

    /// <summary>As <see cref="Next(WorldState, State, Neighbourhood?)"/> with no grid: every other is in range.</summary>
    public IReadOnlyList<(bool Reliable, IMessage Message)> Next(WorldState full, State receiver) => Next(full, receiver, null);

    /// <summary>
    /// Everything to send to the receiver after this turn's full state, reliable ones first. <paramref name="receiver"/> is
    /// the receiver's own state. On a turn that is a multiple of <see cref="RecomputeEveryTurns"/>, and on the outbox's
    /// first turn with a grid, the range is worked out again from <paramref name="grid"/>; an other not in the grid is not
    /// in range. On any other turn an other new in <paramref name="full"/> is in range if it is within
    /// <see cref="RangeCm"/> of <paramref name="receiver"/>. With no grid every other in <paramref name="full"/> is in
    /// range and sent every turn, with no ceiling. An other sent an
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
            _distance.Clear();
            _lastSent.Clear();
            _beyond.Clear();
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

            others = InRange(full, receiver, _inRange);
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
            _lastSent.Remove(gone);
            _distance.Remove(gone);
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
        if (grid is null)
        {
            foreach (var chunk in Chunks(full.Turn, [.. others.Select(o => new Moved(o.PlayerId, o.State))], full.You, int.MaxValue, 0))
            {
                sent.Add((false, chunk));
            }

            return sent;
        }

        var (ordered, forced) = Due(full.Turn, others);
        foreach (var chunk in Chunks(full.Turn, ordered, full.You, MaxPositionsBytesPerTurn, forced))
        {
            foreach (var moved in chunk.Others)
            {
                _lastSent[moved.PlayerId] = full.Turn;
            }

            sent.Add((false, chunk));
        }

        return sent;
    }

    /// <summary>
    /// The others due a position this turn, in the order they get room under the ceiling: first those not sent for
    /// <see cref="View.StaleAfterTurns"/> turns, the longest waiting first, which go even over the ceiling (how many is
    /// returned too); then the newly entered, never sent; then the overdue (due on an earlier turn and left out), the
    /// longest waiting first; then those due just now. Each kind is nearest first after that.
    /// </summary>
    private (List<Moved> Ordered, int Forced) Due(uint turn, List<Other> others)
    {
        const int MustGo = 0, Entered = 1, Overdue = 2, JustDue = 3;
        var due = new List<(int Kind, long Age, int Distance, Moved Moved)>(others.Count);
        var forced = 0;
        foreach (var other in others)
        {
            var distance = _distance.GetValueOrDefault(other.PlayerId, RangeCm);
            if (!_lastSent.TryGetValue(other.PlayerId, out var last))
            {
                due.Add((Entered, 0, distance, new Moved(other.PlayerId, other.State)));
                continue;
            }

            var age = (long)turn - last;
            var every = EveryTurns(distance);
            if (age >= every)
            {
                var kind = age >= View.StaleAfterTurns ? MustGo : age > every ? Overdue : JustDue;
                forced += kind == MustGo ? 1 : 0;
                due.Add((kind, age, distance, new Moved(other.PlayerId, other.State)));
            }
        }

        due.Sort(static (a, b) =>
        {
            var order = a.Kind.CompareTo(b.Kind);
            order = order != 0 ? order : b.Age.CompareTo(a.Age);
            order = order != 0 ? order : a.Distance.CompareTo(b.Distance);
            return order != 0 ? order : a.Moved.PlayerId.CompareTo(b.Moved.PlayerId);
        });
        return (due.ConvertAll(d => d.Moved), forced);
    }

    /// <summary>
    /// The others of <paramref name="full"/> to send this turn: those in range and those lingering. An other new since
    /// the last recompute (not in range, not lingering and not found beyond it) is put in range at once if it is within
    /// <see cref="RangeCm"/> of <paramref name="receiver"/>, with that distance for its rate until the next recompute;
    /// otherwise it is beyond until then.
    /// </summary>
    private List<Other> InRange(WorldState full, State receiver, HashSet<int> inRange)
    {
        var others = new List<Other>(inRange.Count + _leftAt.Count);
        foreach (var other in full.Others)
        {
            var id = other.PlayerId;
            if (id == receiverId || _beyond.Contains(id))
            {
                continue;
            }

            if (inRange.Contains(id) || _leftAt.ContainsKey(id))
            {
                others.Add(other);
                continue;
            }

            var distance = Cell.DistanceCm(receiver, other.State);
            if (distance <= RangeCm)
            {
                inRange.Add(id);
                _distance[id] = distance;
                others.Add(other);
            }
            else
            {
                _beyond.Add(id);
            }
        }

        return others;
    }

    /// <summary>
    /// The others in <paramref name="full"/> within <see cref="RangeCm"/> of <paramref name="receiver"/> in
    /// <paramref name="grid"/>. An other that was sent and is no longer in range starts to linger, unless it already does;
    /// one back in range stops. Each one's distance is kept for its rate.
    /// </summary>
    private HashSet<int> Recompute(WorldState full, State receiver, Neighbourhood grid)
    {
        var within = grid.Within(receiver, RangeCm);
        var inRange = new HashSet<int>();
        _distance = [];
        _beyond = [];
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
                _distance[other.PlayerId] = Cell.DistanceCm(receiver, other.State);
            }
            else if (_rarely.ContainsKey(other.PlayerId))
            {
                _leftAt.TryAdd(other.PlayerId, full.Turn);
                _distance[other.PlayerId] = Cell.DistanceCm(receiver, other.State);
            }
            else
            {
                _beyond.Add(other.PlayerId);
            }
        }

        return inRange;
    }

    /// <summary>
    /// Splits the turn's positions, in order, into chunks that each encode to at most <see cref="MaxPacketBytes"/>; the
    /// first carries <paramref name="you"/> and is sent even with no positions. All chunks together encode to at most
    /// <paramref name="budget"/> bytes: the positions that do not fit are left out, except the first
    /// <paramref name="forced"/>, which go regardless. Each entry's size is measured on its own, and each chunk is
    /// measured whole and shortened if it still does not fit (the array header grows with the count).
    /// </summary>
    private static List<Positions> Chunks(uint turn, List<Moved> moved, You? you, int budget, int forced)
    {
        // Room for the array header to grow from one byte to three once it holds more than 15 entries.
        const int HeaderGrowth = 2;
        var chunks = new List<Positions>();
        var next = 0;
        long spent = 0;
        var full = false;
        do
        {
            var carried = chunks.Count == 0 ? you : null;
            var size = Encoded(new Positions(turn, [], carried));
            var count = 0;
            while (next + count < moved.Count)
            {
                var entry = MessagePackSerializer.Serialize(moved[next + count]).Length;
                if (size + entry + HeaderGrowth > MaxPacketBytes && count > 0)
                {
                    break;
                }

                if (spent + size + entry + HeaderGrowth > budget && next + count >= forced)
                {
                    full = true;
                    break;
                }

                size += entry;
                count++;
            }

            if (count == 0 && chunks.Count > 0)
            {
                break;
            }

            var chunk = new Positions(turn, moved.GetRange(next, count).ToArray(), carried);
            var encoded = Encoded(chunk);
            while (count > 1 && encoded > MaxPacketBytes)
            {
                count--;
                chunk = new Positions(turn, moved.GetRange(next, count).ToArray(), carried);
                encoded = Encoded(chunk);
            }

            chunks.Add(chunk);
            spent += encoded;
            next += count;
        }
        while (next < moved.Count && !full);

        return chunks;
    }

    private static int Encoded(Positions chunk) => Codec.Encode(chunk).Length;
}
