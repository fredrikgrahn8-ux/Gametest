using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// What is seen of one who is down, as long as it lies there and not after.
//
// Whoever had a person in sight as it went down sees it lie there for a while (DistressSignal.SeenToFallSeconds), wherever it
// lies: a lock is let go in the turn of the fall (IsOutOfAim), and with it went the sight of everybody who was seen by the lock
// alone. It is sight and nothing else, it is given to nobody new, and what stands or rises between hides the fallen.
//
// Who gets up, by the distress signal or in a trial, does so in another place, and is somebody new there: no sight from before
// (SenseMemory) shows anyone the way to it.
// Every cell server knows it by itself, for how a body is and where goes with every copy, bridge and hand-over.
public sealed partial class Cell
{
    private const uint SeenToFallTurns = DistressSignal.SeenToFallSeconds * ServerTurnsPerSecond;

    // So long after one was last known here to lie down no sight of it is left: a memory is dropped at the first verdict without it.
    private const uint LyingKeptTurns = SenseMemory.MemoryTurns;

    // Who was seen to lie down in the last turns, a member or not, and the last turn of it.
    private readonly Dictionary<int, uint> lying = [];

    // Before anything is sent: whoever lay there and is up has woken, or stood up in a trial, in another place. Nobody's
    // sight of it goes along; whoever is there is judged anew, at once.
    private void ForgetTheWoken()
    {
        if (lying.Count == 0)
        {
            return;
        }

        var woke = Seen().Where(o => !IsOutOfAim(o) && lying.Remove(o.PlayerId)).Select(o => o.PlayerId).ToList();
        if (woke.Count == 0)
        {
            return;
        }

        foreach (var member in members.Values)
        {
            woke.ForEach(member.Forget);
        }

        DecidePerceiving();
    }

    private void RememberWhoLies(Other[] seen)
    {
        foreach (var other in seen.Where(IsOutOfAim))
        {
            lying[other.PlayerId] = Turn;
        }

        foreach (var gone in lying.Where(l => TurnsSince(l.Value, Turn) > LyingKeptTurns).Select(l => l.Key).ToList())
        {
            lying.Remove(gone);
        }
    }

    // Whether the receiver sees the other lie where it saw it fall. It is over for good when the other is up or is moved.
    private bool SeesFallen(Member receiver, Other other)
    {
        if (!IsOutOfAim(other))
        {
            receiver.FallsSeen.Remove(other.PlayerId);
            return false;
        }

        if (receiver.SawUp.Contains(other.PlayerId))
        {
            receiver.FallsSeen[other.PlayerId] = (Turn, other.State);
        }

        if (!receiver.FallsSeen.TryGetValue(other.PlayerId, out var fall))
        {
            return false;
        }

        if (TurnsSince(fall.Turn, Turn) >= SeenToFallTurns || other.State != fall.At)
        {
            receiver.FallsSeen.Remove(other.PlayerId);
            return false;
        }

        return !IsHidden(receiver.State, other.State) && (Fight is not null || IsOverLand(receiver.State, other.State));
    }

    // Whom each member was sent in this turn that is up: whoever of them is down in the next was seen to fall.
    private void RememberWhoIsUp(IReadOnlyList<(int PlayerId, WorldState Message)> states)
    {
        if (!GetsUpHere)
        {
            return;
        }

        foreach (var (playerId, message) in states)
        {
            var member = members[playerId];
            member.SawUp.Clear();
            member.SawUp.UnionWith(message.Others.Where(o => !IsOutOfAim(o)).Select(o => o.PlayerId));
            foreach (var old in member.FallsSeen.Where(f => TurnsSince(f.Value.Turn, Turn) >= SeenToFallTurns).Select(f => f.Key).ToList())
            {
                member.FallsSeen.Remove(old);
            }
        }
    }

    private sealed partial class Member
    {
        /// <summary>Whom it was sent in the last turn that was up.</summary>
        public HashSet<int> SawUp { get; } = [];

        /// <summary>Whom it saw go down a moment ago: the turn, and where they lie.</summary>
        public Dictionary<int, (uint Turn, State At)> FallsSeen { get; } = [];

        /// <summary>It is in another place: nothing it saw before is seen on.</summary>
        public void ForgetAll()
        {
            others.Clear();
            perceived = [];
            SawUp.Clear();
            FallsSeen.Clear();
        }

        /// <summary>Both, for the server that takes it over.</summary>
        public Sighting[] Sees() =>
            [.. SawUp.Select(id => new Sighting(id)), .. FallsSeen.Select(f => new Sighting(f.Key, f.Value.Turn, f.Value.At))];

        /// <summary>Takes both, as another server had them.</summary>
        public void TakeSees(IEnumerable<Sighting> sees)
        {
            foreach (var one in sees)
            {
                if (one.FellAt == 0)
                {
                    SawUp.Add(one.PlayerId);
                }
                else
                {
                    FallsSeen[one.PlayerId] = (one.FellAt, one.At);
                }
            }
        }
    }
}
