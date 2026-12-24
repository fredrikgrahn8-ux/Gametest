using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The owner's rule of 24 December 2026: a step that a comrade has begun is taken over only by a new press. A key that is
// still held from before never takes it over and starts it over: not from one's own step, which ended, was broken off or was
// stopped, and not from waiting beside the comrade who worked.
//
// The server judges it. A state says which press of the key it is (PlayerState.Press), and the server remembers, for the last
// press it has heard, whether the player has had a step under it, could have worked and got none, or had the key down while no
// half step lay free, whatever kept it from working: that press is then spent, for good. So:
// - whoever holds the key while walking, changing tools or standing out of reach takes nothing over by it afterwards, but by a
//   press made while the half step lies free, near it or on the way, it does;
// - a let-go and a press between two states, or with all the states between them lost, is still a new press;
// - silence, a late state or walking out of reach and back with the key down make none up: the number is the same;
// - a state that comes late is older than the last one taken, and is not read at all (Update).
// A press goes with its player to another cell server (HandOver). One taken up from a fallen server, where nothing is known of
// what it had done, counts as spent.
public sealed partial class Cell
{
    // Whether the safe run that goes has had a step; the ask for it is then spent, as a press is.
    private bool safelySpent;

    // Whether the run of this player, or the one it asks for, may take over what another has begun.
    private bool RunMayTakeOver(int playerId) => playerId != safelyHand || !safelySpent;

    // Those who take over nothing that another has begun: the run by its ask, the others by their press.
    private List<int> OldPresses(Dictionary<int, WorkLook> looks) =>
        [.. looks.Where(l => l.Key == safelyHand ? safelySpent : !l.Value.New).Select(l => l.Key)];

    // Those with the key down while there is no half step to take over: what they hold is from before any that comes to lie free.
    private static IEnumerable<int> PressedTooSoon(Dictionary<int, WorkLook> looks, SiloJob job) =>
        job.LeftHalfDone ? [] : looks.Where(l => l.Value.Wishes).Select(l => l.Key);

    // Whoever keeps a step now has had one, and whoever could work and got none has waited beside a comrade's: what it holds
    // is from before that lies free. One who alone keeps a step that needs two has neither: it waits for the second hand.
    private void SpendPresses(SiloJob job, IEnumerable<int> couldWork)
    {
        var keep = job.Steps.SelectMany(s => s.Keepers).ToHashSet();
        var worked = job.Steps.Where(s => s.Keepers.Count >= s.Needs).SelectMany(s => s.Keepers);
        foreach (var playerId in worked.Concat(couldWork.Where(id => !keep.Contains(id))))
        {
            members[playerId].PressSpent = true;
            safelySpent |= playerId == safelyHand;
        }
    }

    // A half step that another takes over is broken off for the one who had it: what it holds now is from before that.
    private void LosesItsStep(HandChange change)
    {
        if (change.TurnsDoneOver > 0 && members.TryGetValue(change.From, out var from))
        {
            from.PressSpent = true;
        }
    }

    // Why one who could work has no step: only what needs a new press is left, or every step has its hand.
    private static JobPause WhyNoStep(SiloJob job, WorkLook look) =>
        !look.New && job.LeftHalfDone ? JobPause.PressAgain : JobPause.OtherHand;

    private sealed partial class Member
    {
        /// <summary>The last press of the work key heard of (<see cref="PlayerState.Press"/>).</summary>
        public byte Press { get; private set; }

        /// <summary>Whether the player has had a step under that press, or has waited with it beside a comrade's.</summary>
        public bool PressSpent { get; set; }

        /// <summary>Takes the press of a state: another number than the last is a new press.</summary>
        public void HearPress(byte press)
        {
            if (press != Press)
            {
                SetPress(press, spent: false);
            }
        }

        /// <summary>Sets the press and whether it is spent, as another server told them.</summary>
        public void SetPress(byte press, bool spent)
        {
            Press = press;
            PressSpent = spent;
        }
    }
}
