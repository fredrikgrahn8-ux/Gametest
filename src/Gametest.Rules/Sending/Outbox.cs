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
/// reliable messages made here, what the caller sends beside them and says the size of, the load figures (<see cref="ServerFiguresReserveBytes"/> kept for them) and the positions. The
/// positions get what is left; what a turn spends over the ceiling (a burst of reliable messages, say) is a debt taken
/// from the next turns' positions, up to <see cref="MaxDebtTurns"/> turns' worth. The due others get room in this order:
/// <list type="number">
/// <item>must-go: not sent for <see cref="MustGoTurns"/> turns, or entered that long ago and never sent, the longest
/// waiting first; these go even over the ceiling, so the receiver never stops showing an other in range and every
/// entered other is shown in time;</item>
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

    /// <summary>
    /// The bytes a turn keeps free of positions for the cell server's load figures. They go to every player once a window
    /// of 50 turns and encode to well under 500 bytes, so 10 bytes a turn covers them.
    /// </summary>
    public const int ServerFiguresReserveBytes = 10;

    /// <summary>
    /// An other not sent a position for this many turns, or entered this many turns ago and never sent, is must-go and
    /// is sent even over the ceiling. It is 5 turns short of <see cref="View.StaleAfterTurns"/> (30), so a lost chunk
    /// or two still leaves the receiver a later position before it stops showing the other.
    /// </summary>
    public const int MustGoTurns = 25;

    /// <summary>
    /// The carried debt is at most this many turns' worth of positions, so after any burst of reliable messages the
    /// positions come back within this many turns.
    /// </summary>
    public const int MaxDebtTurns = 10;

    /// <summary>What was last sent of each other in range or lingering, by id.</summary>
    private readonly Dictionary<int, Known> _known = [];

    /// <summary>Counts the calls of <see cref="Next(WorldState, State, Neighbourhood?)"/>, to tell the others seen in this one.</summary>
    private uint _stamp;

    /// <summary>The turn each entered other that was never sent a position entered.</summary>
    private readonly Dictionary<int, uint> _enteredAt = [];

    /// <summary>The others found in range at the last recompute; null before the first.</summary>
    private HashSet<int>? _inRange;

    /// <summary>Others that were sent and have left the range, with the turn they were found out of it.</summary>
    private readonly Dictionary<int, uint> _leftAt = [];

    /// <summary>The distance of each other in range or lingering at the last recompute, or at its entry.</summary>
    private Dictionary<int, int> _distance = [];

    /// <summary>The turn each other in range or lingering was last sent a position.</summary>
    private readonly Dictionary<int, uint> _lastSent = [];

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
    /// the receiver's own state. Every <see cref="RecomputeEveryTurns"/> turns, staggered by the receiver's id so the
    /// receivers do not all recompute on the same turn, and on the outbox's first turn with a grid, the range is worked
    /// out again from <paramref name="grid"/>; an other not in the grid (newer than it) is checked by distance. On any
    /// other turn an other new in <paramref name="full"/> is in range if it is within
    /// <see cref="RangeCm"/> of <paramref name="receiver"/>. With no grid every other in <paramref name="full"/> is in
    /// range and sent every turn, with no ceiling. An other sent an
    /// <see cref="OutOfRange"/> is forgotten, so it gets its <see cref="Rarely"/> and <see cref="Effect"/> again if it
    /// comes back.
    /// </summary>
    /// <param name="full">The turn's full state.</param>
    /// <param name="receiver">The receiver's own state.</param>
    /// <param name="grid">Where everybody is; null for no range and no ceiling.</param>
    /// <param name="besideBytes">What else is sent to the receiver in this turn and is to count under the ceiling, in encoded bytes.</param>
    /// <returns>The messages.</returns>
    public IReadOnlyList<(bool Reliable, IMessage Message)> Next(WorldState full, State receiver, Neighbourhood? grid, int besideBytes = 0)
    {
        ArgumentNullException.ThrowIfNull(full);
        List<Other> others;
        if (grid is null)
        {
            _inRange = null;
            _leftAt.Clear();
            _distance.Clear();
            _lastSent.Clear();
            _enteredAt.Clear();
            _beyond.Clear();
            _order.Clear();
            _debt = 0;
            others = [.. full.Others.Where(o => o.PlayerId != receiverId)];
        }
        else
        {
            if (_inRange is null || ((long)full.Turn + receiverId) % RecomputeEveryTurns == 0)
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
        _stamp++;
        foreach (var other in others)
        {
            if (!_known.TryGetValue(other.PlayerId, out var known))
            {
                known = new Known(
                    RarelyOf(other),
                    new Effect(other.PlayerId, other.YourLock, other.Marked, other.WarnPercent));
                _known[other.PlayerId] = known;
                sent.Add((true, known.Rarely));
                sent.Add((true, known.Effect));
            }
            else
            {
                var rarely = RarelyOf(other);
                if (known.Rarely != rarely)
                {
                    known.Rarely = rarely;
                    sent.Add((true, known.Rarely));
                }

                var e = known.Effect;
                if (e.YourLock != other.YourLock || e.Marked != other.Marked || e.WarnPercent != other.WarnPercent)
                {
                    known.Effect = new Effect(other.PlayerId, other.YourLock, other.Marked, other.WarnPercent);
                    sent.Add((true, known.Effect));
                }
            }

            known.Stamp = _stamp;
        }

        if (_known.Count > others.Count)
        {
            // A lingering other is always among the others, so one gone now is missing from the full state.
            foreach (var gone in _known.Where(k => k.Value.Stamp != _stamp).Select(k => k.Key).ToList())
            {
                sent.Add((true, new OutOfRange(gone, full.Turn)));
                _known.Remove(gone);
                _lastSent.Remove(gone);
                _enteredAt.Remove(gone);
                if (_leftAt.Remove(gone))
                {
                    _order.Remove(gone);
                }
            }
        }

        if (grid is null)
        {
            foreach (var (chunk, _) in Chunks(full, [.. others.Select(o => new Moved(o.PlayerId, o.State))], long.MaxValue, 0))
            {
                sent.Add((false, chunk));
            }

            return sent;
        }

        long reliableBytes = besideBytes;
        foreach (var (_, message) in sent)
        {
            reliableBytes += Codec.Encode(message).Length;
        }

        var (ordered, forced) = Due(full.Turn, others);
        var budget = Math.Max(0, MaxDownBytesPerTurn - ServerFiguresReserveBytes - reliableBytes - _debt);
        long positionsBytes = 0;
        foreach (var (chunk, bytes) in Chunks(full, ordered, budget, forced))
        {
            foreach (var moved in chunk.Others)
            {
                _lastSent[moved.PlayerId] = full.Turn;
                _enteredAt.Remove(moved.PlayerId);
            }

            positionsBytes += bytes;
            sent.Add((false, chunk));
        }

        const long MaxDebt = (long)MaxDebtTurns * (MaxDownBytesPerTurn - ServerFiguresReserveBytes);
        _debt = Math.Clamp(_debt + reliableBytes + ServerFiguresReserveBytes + positionsBytes - MaxDownBytesPerTurn, 0, MaxDebt);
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
                if (!_enteredAt.TryGetValue(id, out var enteredAt))
                {
                    enteredAt = turn;
                    _enteredAt[id] = turn;
                }

                var waited = (long)turn - enteredAt;
                if (waited >= MustGoTurns)
                {
                    mustGo.Add((waited, rank, new Moved(id, state)));
                }
                else
                {
                    entered.Add(new Moved(id, state));
                }

                continue;
            }

            var age = (long)turn - last;
            var every = EveryTurns(_distance.GetValueOrDefault(id, RangeCm));
            if (age >= MustGoTurns)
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
            else if (!grid.Has(other.PlayerId) && Cell.DistanceCm(receiver, other.State) is var distance && distance <= RangeCm)
            {
                // Newer than the grid, which may be a few turns old: in range by its own distance.
                inRange.Add(other.PlayerId);
                _leftAt.Remove(other.PlayerId);
                _distance[other.PlayerId] = distance;
            }
            else if (_known.ContainsKey(other.PlayerId))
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
    /// first carries the receiver's own condition from <paramref name="full"/> and is sent even with no positions or no
    /// budget left, and every one carries the turn and the time of day of <paramref name="full"/>. The positions together
    /// stay within <paramref name="budget"/> bytes, counting every chunk whole: the positions that do not fit are left
    /// out, except the first
    /// <paramref name="forced"/>, which go regardless. Each entry's size is measured on its own, and each chunk is
    /// measured whole and shortened if it still does not fit (the array header grows with the count). Each chunk comes
    /// with its encoded size.
    /// </summary>
    private static List<(Positions Chunk, int Bytes)> Chunks(WorldState full, List<Moved> moved, long budget, int forced)
    {
        // Room for the array header to grow from one byte to three once it holds more than 15 entries.
        const int HeaderGrowth = 2;
        var chunks = new List<(Positions Chunk, int Bytes)>();
        var next = 0;
        long spent = 0;
        var spentAll = false;
        do
        {
            var carried = chunks.Count == 0 ? full.You : null;
            var size = Encoded(new Positions(full.Turn, [], carried, full.DayMs, full.Weather));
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
                    spentAll = true;
                    break;
                }

                size += entry;
                count++;
            }

            if (count == 0 && chunks.Count > 0)
            {
                break;
            }

            var chunk = new Positions(full.Turn, moved.GetRange(next, count).ToArray(), carried, full.DayMs, full.Weather);
            var encoded = Encoded(chunk);
            while (count > 1 && encoded > MaxPacketBytes)
            {
                count--;
                chunk = new Positions(full.Turn, moved.GetRange(next, count).ToArray(), carried, full.DayMs, full.Weather);
                encoded = Encoded(chunk);
            }

            chunks.Add((chunk, encoded));
            spent += encoded;
            next += count;
        }
        while (next < moved.Count && !spentAll);

        return chunks;
    }

    private static int Encoded(Positions chunk) => Codec.Encode(chunk).Length;

    private static Rarely RarelyOf(Other other) => new(
        other.PlayerId,
        other.Place,
        other.NoticesYou,
        other.Suit,
        other.Body,
        other.WorkStep,
        other.WorkGoes,
        other.WorkJob,
        other.Hands,
        other.Strolls,
        other.Leaves ? true : null,
        other.AimGoesAt,
        other.AimsAtYou);

    /// <summary>The rare values and the effect last sent of one other, and the call it was last seen in.</summary>
    private sealed class Known(Rarely rarely, Effect effect)
    {
        public Rarely Rarely { get; set; } = rarely;

        public Effect Effect { get; set; } = effect;

        public uint Stamp { get; set; }
    }
}
