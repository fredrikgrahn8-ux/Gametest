using Gametest.Rules.Protocol;

namespace Gametest.Rules.Sending;

/// <summary>
/// Puts the messages an <see cref="Outbox"/> sends back together into a <see cref="WorldState"/> snapshot, in whatever
/// order they arrive. Per other it keeps the newest position by turn, the last <see cref="Rarely"/> and the last
/// <see cref="Effect"/>. An other is shown once it has a position, with default rarely-values (place 0, suit 100,
/// body 0) and no effect until those arrive. An id seen in <see cref="PlayerLeft"/> is never shown again, since player
/// ids are never reused. An other whose newest position is more than <see cref="StaleAfterTurns"/> turns behind the
/// newest turn seen is no longer shown (its rare values and effects are kept): after a hand-over or a replacement the new
/// cell server neither sends it nor its leaving. One view is kept per client or bot.
/// </summary>
public sealed class View(int ownId)
{
    /// <summary>
    /// An other not sent for more than this many turns (3 s) is no longer shown; at exactly this many it stays. The sending
    /// rates (Task 3) must send every other in range at least once in this many turns.
    /// </summary>
    public const uint StaleAfterTurns = 30;

    private readonly Dictionary<int, (uint Turn, State State)> _positions = [];
    private readonly Dictionary<int, Rarely> _rarely = [];
    private readonly Dictionary<int, Effect> _effect = [];
    private readonly HashSet<int> _departed = [];

    /// <summary>
    /// For an other sent out of range: positions of this turn or older are stale and are not taken, so a late chunk
    /// does not bring it back.
    /// </summary>
    private readonly Dictionary<int, uint> _outSince = [];

    private uint _newestTurn;

    /// <summary>
    /// The time of day of the newest turn's positions, taken from every chunk of that turn or a newer one (news or
    /// not), and passed on in every snapshot; <see cref="_dayTurn"/> is that turn.
    /// </summary>
    private uint _dayMs;
    private byte _weather;
    private uint _dayTurn;
    private You? _you;
    private uint _youTurn;

    /// <summary>
    /// Takes any message from the gateway; returns the snapshot when a <see cref="Positions"/> made it news (null
    /// otherwise), and which ids got a new state from it. A chunk is news when it gives at least one other a newer
    /// state or carries the receiver's own condition.
    /// </summary>
    public (WorldState Snapshot, IReadOnlySet<int> Moved)? Take(IMessage message)
    {
        switch (message)
        {
            case Positions positions:
                return TakePositions(positions);
            case Rarely rarely when Shows(rarely.PlayerId):
                _rarely[rarely.PlayerId] = rarely;
                return null;
            case Effect effect when Shows(effect.PlayerId):
                _effect[effect.PlayerId] = effect;
                return null;
            case OutOfRange outOfRange:
                Forget(outOfRange.PlayerId);
                // The cell server's turn, so a position sent before it and arriving after it is stale even when this view
                // has not seen that turn yet.
                _outSince[outOfRange.PlayerId] = Math.Max(outOfRange.Turn, _newestTurn);
                return null;
            case PlayerLeft left:
                Forget(left.PlayerId);
                _outSince.Remove(left.PlayerId);
                _departed.Add(left.PlayerId);
                return null;
            default:
                return null;
        }
    }

    private (WorldState Snapshot, IReadOnlySet<int> Moved)? TakePositions(Positions positions)
    {
        if (positions.Turn >= _dayTurn)
        {
            _dayTurn = positions.Turn;
            _dayMs = positions.DayMs;
            _weather = positions.Weather;
        }

        var moved = new HashSet<int>();
        foreach (var entry in positions.Others)
        {
            if (!Shows(entry.PlayerId)
                || (_outSince.TryGetValue(entry.PlayerId, out var outAt) && positions.Turn <= outAt)
                || (_positions.TryGetValue(entry.PlayerId, out var known) && positions.Turn <= known.Turn))
            {
                continue;
            }

            _outSince.Remove(entry.PlayerId);
            _positions[entry.PlayerId] = (positions.Turn, entry.State);
            moved.Add(entry.PlayerId);
        }

        // Only a newer turn's own condition is taken, so a duplicated first chunk does not flash the hit again.
        var tookYou = positions.You is not null && (_you is null || positions.Turn > _youTurn);
        if (tookYou)
        {
            _you = positions.You;
            _youTurn = positions.Turn;
        }
        else if (moved.Count == 0)
        {
            return null;
        }

        if (positions.Turn > _newestTurn)
        {
            _newestTurn = positions.Turn;
        }

        // Others no server sends any more are no longer shown: only the position goes. Their rare values and effects
        // stay, since a new server sends those once, possibly before the old position is swept; the next positions
        // show the other again with them.
        foreach (var stale in _positions.Where(p => _newestTurn - p.Value.Turn > StaleAfterTurns).Select(p => p.Key).ToList())
        {
            _positions.Remove(stale);
            moved.Remove(stale);
        }

        if (!tookYou && moved.Count == 0)
        {
            return null;
        }

        // The hit flash belongs to the chunk that carried it; a later chunk keeps the suit and body only.
        var shownYou = tookYou ? _you : _you is { } kept ? kept with { HitDamage = 0 } : null;
        // Stamped with the newest turn seen, so a late chunk of an older turn that moved someone is not dropped as old.
        return (new WorldState(_newestTurn, [.. _positions.Select(p => Show(p.Key, p.Value.State))], shownYou, _dayMs, _weather), moved);
    }

    private Other Show(int id, State state)
    {
        var rarely = _rarely.GetValueOrDefault(id) ?? new Rarely(id, 0, 0, 100, 0);
        var effect = _effect.GetValueOrDefault(id) ?? new Effect(id, 0, false, 0);
        return new Other(
            id,
            state,
            rarely.NoticesYou,
            rarely.Place,
            effect.YourLock,
            effect.Marked,
            effect.WarnPercent,
            Suit: rarely.Suit,
            Body: rarely.Body,
            WorkStep: rarely.WorkStep,
            WorkGoes: rarely.WorkGoes,
            WorkJob: rarely.WorkJob,
            Hands: rarely.Hands,
            Strolls: rarely.Strolls,
            Leaves: rarely.Leaves == true);
    }

    private bool Shows(int id) => id != ownId && !_departed.Contains(id);

    private void Forget(int id)
    {
        _positions.Remove(id);
        _rarely.Remove(id);
        _effect.Remove(id);
    }
}
