using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// The owner's rule of 24 December 2026: a step that a comrade has begun is taken over only by a new press. A key that is
// still held from before never takes it over and starts it over: not from one's own step, which ended, was broken off or was
// stopped, and not from waiting beside the comrade who worked.
//
// The server judges it. A state says which press of the key it is (PlayerState.Press), and the server remembers, for the last
// press it has heard, which steps it may take over: those that have lain half done with nobody on them in every turn since the
// press was heard, and none once the player has had a step under it. What it may not, it never may again. So:
// - whoever holds the key beside a comrade, or while walking, changing tools or standing out of reach, takes nothing over by it
//   that a comrade works or has worked since; a step that lay free when the key was pressed, near it or on the way, it does;
// - of two half steps, one free and one worked, the press may take the free one alone, also when they change places;
// - a let-go and a press between two states, or with all the states between them lost, is still a new press;
// - silence, a late state or walking out of reach and back with the key down make none up: the number is the same;
// - a state that comes late is older than the last one taken, and is not read at all (Update).
// A press goes with its player to another cell server (HandOver). One taken up from a fallen server, where nothing is known of
// what it had done, counts as spent.
public sealed partial class Cell
{
    // The steps that the safe run that goes may take over; the ask for it is spent as a press is.
    private int safelyTakes;

    // The steps that the run of this player, or the one it asks for, may take over from another.
    private int RunTakesOver(int playerId) => playerId == safelyHand ? safelyTakes : SiloJob.EveryStep;

    // The steps that a player may take over from another now: the run by its ask, the others by their press.
    private int TakesOver(int playerId, Dictionary<int, WorkLook> looks) => playerId == safelyHand ? safelyTakes : looks[playerId].Takes;

    // After the steps are given out: a press that is held, or the ask for the run, keeps only what lies free and half done still, and nothing
    // once its player has a step. One who alone keeps a step that needs two has none: it waits for the second hand.
    // So is it for everyone within reach of the silo, whether the client holds work or only waits: E holds none beside a comrade who
    // works. A press out of reach is left alone: the cell server that is left on the way there may know nothing of a half step.
    private void SpendPresses(SiloJob job, Dictionary<int, WorkLook> looks)
    {
        var free = job.LeftHalfDone;
        var worked = job.Steps.Where(s => s.Keepers.Count >= s.Needs).SelectMany(s => s.Keepers).ToHashSet();
        foreach (var (playerId, member) in members.Where(m => m.Value.Working || looks[m.Key].InReach))
        {
            member.PressTakes &= worked.Contains(playerId) ? 0 : free;
        }

        safelyTakes &= worked.Contains(safelyHand) ? 0 : free;
    }

    // A half step that another takes over is broken off for the one who had it: what it holds now is from before that.
    private void LosesItsStep(HandChange change)
    {
        if (change.TurnsDoneOver > 0 && members.TryGetValue(change.From, out var from))
        {
            from.PressTakes = 0;
        }
    }

    // Why one who could work has no step: only what needs a new press is left, or every step has its hand.
    private static JobPause WhyNoStep(SiloJob job, WorkLook look) =>
        (job.LeftHalfDone & ~look.Takes) != 0 ? JobPause.PressAgain : JobPause.OtherHand;

    private sealed partial class Member
    {
        /// <summary>The last press of the work key heard of (<see cref="PlayerState.Press"/>).</summary>
        public byte Press { get; private set; }

        /// <summary>The steps that press may take over from another, bit <c>i</c> for the step of index <c>i</c>.</summary>
        public int PressTakes { get; set; } = SiloJob.EveryStep;

        /// <summary>Whether that press is not a new one any more, as another cell server is told: there it takes nothing over.</summary>
        public bool PressSpent => PressTakes != SiloJob.EveryStep;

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
            PressTakes = spent ? 0 : SiloJob.EveryStep;
        }
    }
}
