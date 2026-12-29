using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Hand-overs a cell server has sent and keeps, in case the target falls before it adopts the player: no one would
/// then send the gateway a route, the player would stay routed to the giver, and the server given the target's cells
/// would find no save of it. A kept hand-over is sent again to the server that now owns the player's leaf when a
/// partition change moves the target's cells (<see cref="TargetsFell"/>), or taken back when that leaf is the giver's.
/// <para>
/// It is dropped once the player's states have not come for more than the quiet turns: the gateway has switched the
/// route away, so the target adopted it. That says nothing of one that nobody sits at (<see cref="IsAlone"/>), whose states
/// do not come at all. And it is dropped after the keep turns in any case.
/// </para>
/// </summary>
/// <param name="keepTurns">The most turns a hand-over is kept after it was first sent.</param>
/// <param name="quietTurns">A hand-over whose player's states have not come for more than this many turns is dropped.</param>
public sealed class KeptHandOvers(uint keepTurns, uint quietTurns)
{
    private readonly Dictionary<int, Kept> _kept = [];

    // Those that nobody sits at, said before their hand-overs were sent, each with the turn it was said in.
    private readonly Dictionary<int, uint> _alone = [];

    /// <summary>Whether a hand-over of the player is kept.</summary>
    public bool Holds(int playerId) => _kept.ContainsKey(playerId);

    /// <summary>Keeps a hand-over just sent to <paramref name="target"/> at <paramref name="turn"/>; a second keep of the same player replaces the first.</summary>
    public void Keep(int target, HandOver handOver, uint turn)
    {
        ArgumentNullException.ThrowIfNull(handOver);
        _kept[handOver.PlayerId] = new Kept(target, handOver, turn, turn, _alone.Remove(handOver.PlayerId) || handOver.Away);
    }

    /// <summary>
    /// Nobody sits at the player's window, or not yet: that no state comes is no sign that the target has it. Said of one that is not
    /// kept, it is remembered for the keep turns, for the hand-over may be waiting to be sent.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <param name="turn">The turn.</param>
    public void IsAlone(int playerId, uint turn)
    {
        if (_kept.TryGetValue(playerId, out var kept))
        {
            _kept[playerId] = kept with { IsAlone = true };
        }
        else
        {
            _alone[playerId] = turn;
        }
    }

    /// <summary>A state of the player came at <paramref name="turn"/>: the route still leads here. Players not kept are ignored.</summary>
    public void Heard(int playerId, uint turn)
    {
        if (_kept.TryGetValue(playerId, out var kept) && turn > kept.LastHeard)
        {
            _kept[playerId] = kept with { LastHeard = turn };
        }
    }

    /// <summary>Each kept player with its current target, in player order.</summary>
    public IReadOnlyList<InTransit> InTransit() =>
        [.. _kept.OrderBy(p => p.Key).Select(p => new InTransit(p.Key, p.Value.Target))];

    /// <summary>Drops the player's hand-over, as when it left; whether one was kept.</summary>
    public bool Forget(int playerId)
    {
        _alone.Remove(playerId);
        return _kept.Remove(playerId);
    }

    /// <summary>
    /// The world module says the players <paramref name="taken"/> were claimed by the targets the report it answers
    /// <paramref name="listed"/> for them. Each is forgotten only when its kept hand-over still goes to that listed
    /// target: one sent again since, to a new target, is kept, for the target that took it may have fallen. Returns the
    /// players forgotten, in order.
    /// </summary>
    public IReadOnlyList<int> ForgetTaken(IReadOnlyList<int> taken, IReadOnlyList<InTransit> listed)
    {
        ArgumentNullException.ThrowIfNull(taken);
        ArgumentNullException.ThrowIfNull(listed);
        var targets = new Dictionary<int, int>();
        foreach (var t in listed)
        {
            targets[t.PlayerId] = t.Target;
        }

        List<int> forgotten = [];
        foreach (var playerId in taken.Distinct().Order())
        {
            if (targets.TryGetValue(playerId, out var target)
                && _kept.TryGetValue(playerId, out var kept)
                && kept.Target == target)
            {
                _kept.Remove(playerId);
                forgotten.Add(playerId);
            }
        }

        return forgotten;
    }

    /// <summary>
    /// Drops, at <paramref name="turn"/>, each hand-over whose player's states have not come for more than the quiet
    /// turns though somebody sits there, or that was first sent the keep turns ago or more. Returns their players, in order.
    /// </summary>
    public IReadOnlyList<int> Expire(uint turn)
    {
        foreach (var playerId in _alone.Where(a => turn >= a.Value && turn - a.Value >= keepTurns).Select(a => a.Key).ToList())
        {
            _alone.Remove(playerId);
        }

        List<int> dropped = [.. _kept
            .Where(p => (!p.Value.IsAlone && turn > p.Value.LastHeard && turn - p.Value.LastHeard > quietTurns) || (turn >= p.Value.Since && turn - p.Value.Since >= keepTurns))
            .Select(p => p.Key)
            .Order()];
        foreach (var playerId in dropped)
        {
            _kept.Remove(playerId);
        }

        return dropped;
    }

    /// <summary>
    /// A partition change: for each kept hand-over whose target's cells moved (a move from the target), the hand-over
    /// as <paramref name="latest"/> makes it, to go again to the owner of its player's leaf in
    /// <paramref name="partition"/>. When that owner is <paramref name="self"/>, the player is taken back and the
    /// hand-over is no longer kept; otherwise it is kept for its new target. A player that
    /// <paramref name="isMember"/> says is a member here again (it came back) is neither: its hand-over is dropped. In
    /// player order.
    /// </summary>
    public IReadOnlyList<HandOverAgain> TargetsFell(
        IReadOnlyList<Move> moves,
        Partition partition,
        int self,
        Func<HandOver, HandOver> latest,
        Func<int, bool>? isMember = null)
    {
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentNullException.ThrowIfNull(partition);
        ArgumentNullException.ThrowIfNull(latest);
        var fallen = moves.Select(m => m.From).ToHashSet();
        List<HandOverAgain> again = [];
        foreach (var (playerId, kept) in _kept.Where(p => fallen.Contains(p.Value.Target)).OrderBy(p => p.Key).ToList())
        {
            if (isMember?.Invoke(playerId) == true)
            {
                _kept.Remove(playerId);
                continue;
            }

            var handOver = latest(kept.HandOver);
            var to = partition.OwnerOf(handOver.State.XCm, handOver.State.ZCm);
            if (to == self)
            {
                _kept.Remove(playerId);
            }
            else
            {
                _kept[playerId] = kept with { Target = to, HandOver = handOver };
            }

            again.Add(new HandOverAgain(playerId, kept.Target, to, to == self, handOver));
        }

        return again;
    }

    private readonly record struct Kept(int Target, HandOver HandOver, uint Since, uint LastHeard, bool IsAlone);
}

/// <summary>A kept hand-over whose target fell: sent again to <paramref name="To"/>, or taken back when <paramref name="TakenBack"/>.</summary>
public readonly record struct HandOverAgain(int PlayerId, int Fallen, int To, bool TakenBack, HandOver HandOver);
