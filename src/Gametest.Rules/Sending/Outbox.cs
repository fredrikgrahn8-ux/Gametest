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
/// <see cref="FarEveryTurns"/>th turn beyond.
/// </para>
/// <para>
/// Everything to one receiver stays within <see cref="MaxDownBytesPerTurn"/> a turn on average (30 kB/s): the turn's
/// reliable messages, the load figures (<see cref="ServerFiguresReserveBytes"/> kept for them) and the positions. The
/// positions get what is left; what a turn spends over the ceiling (a burst of reliable messages, say) is a debt taken
/// from the next turns' positions. The due others get room in this order:
/// <list type="number">
/// <item>must-go: not sent for <see cref="View.StaleAfterTurns"/> turns, the longest waiting first; these go even over
/// the ceiling, so the receiver never stops showing an other in range;</item>
/// <item>entered: never sent yet, the nearest first, so a newly entered other is normally sent in its first turn;</item>
/// <item>overdue: due on an earlier turn and left out, the longest waiting first, then the nearest;</item>
/// <item>just due, the nearest first.</item>
/// </list>
/// The rest, the farthest, are left out and stay due. The first chunk, which carries the receiver's own condition, is
/// sent every turn.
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

    /// <summary>The most bytes sent down to one receiver in one turn, on average: 30 kB/s, reliable messages included.</summary>
    public const int MaxDownBytesPerTurn = 3000;

    /// <summary>The bytes a turn keeps free of positions for the cell server's load figures, which go to every player.</summary>
    public const int ServerFiguresReserveBytes = 100;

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

    /// <summary>The others in range or lingering, nearest first by their distance in <see cref="_distance"/>.</summary>
    private List<int> _order = [];

    /// <summary>The bytes spent over <see cref="MaxDownBytesPerTurn"/> in earlier turns and not yet made up.</summary>
    private long _debt;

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
            _order.Clear();
            _debt = 0;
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
                    _order.Remove(expired);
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
        }

        // A lingering other is always sent, so one not sent this turn is missing from the full state and is gone already.
        if (_leftAt.Count > 0)
        {
            foreach (var missing in _leftAt.Keys.Where(id => !rarely.ContainsKey(id)).ToList())
            {
                _leftAt.Remove(missing);
                _order.Remove(missing);
            }
        }

        _rarely = rarely;
        _effect = effect;
        if (grid is null)
        {
            foreach (var (chunk, _) in Chunks(full.Turn, [.. others.Select(o => new Moved(o.PlayerId, o.State))], full.You, long.MaxValue, 0))
            {
                sent.Add((false, chunk));
            }

            return sent;
        }

        long reliableBytes = 0;
        foreach (var (_, message) in sent)
        {
            reliableBytes += Codec.Encode(message).Length;
        }

        var (ordered, forced) = Due(full.Turn, others);
        var budget = Math.Max(0, MaxDownBytesPerTurn - ServerFiguresReserveBytes - reliableBytes - _debt);
        long positionsBytes = 0;
        foreach (var (chunk, bytes) in Chunks(full.Turn, ordered, full.You, budget, forced))
        {
            foreach (var moved in chunk.Others)
            {
                _lastSent[moved.PlayerId] = full.Turn;
            }

            positionsBytes += bytes;
            sent.Add((false, chunk));
        }

        _debt = Math.Max(0, _debt + reliableBytes + ServerFiguresReserveBytes + positionsBytes - MaxDownBytesPerTurn);
        return sent;
    }

    /// <summary>
    /// The others due a position this turn, in the order they get room under the ceiling (see the class), and how many at
    /// the front are must-go. <see cref="_order"/> is already nearest first, so each kind keeps that order and only the
    /// must-go and the overdue, few as a rule, are sorted again by how long they have waited.
    /// </summary>
    private (List<Moved> Ordered, int Forced) Due(uint turn, List<Other> others)
    {
        var byId = new Dictionary<int, State>(others.Count);
        foreach (var other in others)
        {
            byId[other.PlayerId] = other.State;
        }

        var mustGo = new List<(long Age, int Rank, Moved Moved)>();
        var overdue = new List<(long Age, int Rank, Moved Moved)>();
        var entered = new List<Moved>();
        var justDue = new List<Moved>();
        for (var rank = 0; rank < _order.Count; rank++)
        {
            var id = _order[rank];
            if (!byId.TryGetValue(id, out var state))
            {
                continue;
            }

            if (!_lastSent.TryGetValue(id, out var last))
            {
                entered.Add(new Moved(id, state));
                continue;
            }

            var age = (long)turn - last;
            var every = EveryTurns(_distance.GetValueOrDefault(id, RangeCm));
            if (age >= View.StaleAfterTurns)
            {
                mustGo.Add((age, rank, new Moved(id, state)));
            }
            else if (age > every)
            {
                overdue.Add((age, rank, new Moved(id, state)));
            }
            else if (age == every)
            {
                justDue.Add(new Moved(id, state));
            }
        }

        static int LongestWaitingFirst((long Age, int Rank, Moved Moved) a, (long Age, int Rank, Moved Moved) b)
        {
            var order = b.Age.CompareTo(a.Age);
            return order != 0 ? order : a.Rank.CompareTo(b.Rank);
        }

        mustGo.Sort(LongestWaitingFirst);
        overdue.Sort(LongestWaitingFirst);
        var ordered = new List<Moved>(mustGo.Count + entered.Count + overdue.Count + justDue.Count);
        foreach (var (_, _, moved) in mustGo)
        {
            ordered.Add(moved);
        }

        ordered.AddRange(entered);
        foreach (var (_, _, moved) in overdue)
        {
            ordered.Add(moved);
        }

        ordered.AddRange(justDue);
        return (ordered, mustGo.Count);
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
                _order.Insert(OrderIndex(distance, id), id);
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

        _order = [.. _distance.OrderBy(d => d.Value).ThenBy(d => d.Key).Select(d => d.Key)];
        return inRange;
    }

    /// <summary>Where an other at <paramref name="distance"/> goes in <see cref="_order"/>: after all nearer, by id among equals.</summary>
    private int OrderIndex(int distance, int id)
    {
        int low = 0, high = _order.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            var at = _order[middle];
            var atDistance = _distance.GetValueOrDefault(at, RangeCm);
            if (atDistance < distance || (atDistance == distance && at < id))
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>
    /// Splits the turn's positions, in order, into chunks that each encode to at most <see cref="MaxPacketBytes"/>; the
    /// first carries <paramref name="you"/> and is sent even with no positions or no budget left. The positions together
    /// stay within <paramref name="budget"/> bytes, counting every chunk whole: the positions that do not fit are left
    /// out, except the first
    /// <paramref name="forced"/>, which go regardless. Each entry's size is measured on its own, and each chunk is
    /// measured whole and shortened if it still does not fit (the array header grows with the count). Each chunk comes
    /// with its encoded size.
    /// </summary>
    private static List<(Positions Chunk, int Bytes)> Chunks(uint turn, List<Moved> moved, You? you, long budget, int forced)
    {
        // Room for the array header to grow from one byte to three once it holds more than 15 entries.
        const int HeaderGrowth = 2;
        var chunks = new List<(Positions Chunk, int Bytes)>();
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

            chunks.Add((chunk, encoded));
            spent += encoded;
            next += count;
        }
        while (next < moved.Count && !full);

        return chunks;
    }

    private static int Encoded(Positions chunk) => Codec.Encode(chunk).Length;
}
