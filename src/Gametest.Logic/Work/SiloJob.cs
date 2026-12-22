namespace Gametest.Logic.Work;

/// <summary>A change of the hand that works the silo.</summary>
/// <param name="From">The old hand's player id, 0 for none.</param>
/// <param name="To">The new hand's player id.</param>
/// <param name="Step">The step the new hand goes on with, counted from 1.</param>
/// <param name="TurnsDoneOver">The turns of the step that are done over; 0 at a checkpoint.</param>
public readonly record struct HandChange(int From, int To, int Step, int TurnsDoneOver);

/// <summary>
/// The silo's job: its steps done, the step in progress, the way, the disturbance watch, and the one hand that works
/// it. Another hand that takes the silo in the middle of a step does the step over; at a checkpoint nothing is lost.
/// These are the AI's first figures of 20 December 2026, not the owner's.
/// <list type="table">
/// <listheader><term>Figure</term><description>value; where</description></listheader>
/// <item><term>The silo's job</term><description>one per cell; the silo's steps done, step in progress, way, watch and ore; <c>Cell</c> (<c>SiloJob</c>)</description></item>
/// <item><term>Hands at once</term><description>one: the hand; anyone else who holds F waits (<c>JobPause.OtherHand</c>); <c>Cell.Work</c></description></item>
/// <item><term>The hand keeps the silo</term><description>while it holds F, is heard, is within reach (350 cm) and is not downed; <c>Cell.Work</c></description></item>
/// <item><term>Another takes the hand</term><description>the first turn it would work while the hand does not keep the silo; the lowest player id if several; <c>Cell.Work</c></description></item>
/// <item><term>A half step on a change of hands</term><description>done over: the step's turns to 0 and its watch fresh; no time limit; <c>SiloJob.TakeHand</c></description></item>
/// <item><term>A change of hands at a checkpoint (0 turns into the step)</term><description>nothing lost; <c>SiloJob.TakeHand</c></description></item>
/// <item><term>The same hand coming back (let go, walked off, handed over and back, left and joined)</term><description>goes on where it stood; <c>SiloJob.TakeHand</c></description></item>
/// <item><term>Fast's ore</term><description>the silo pays it once per finished step; the booking names the player whose turn finished it; <c>Cell.Work</c></description></item>
/// <item><term>The preset <c>silo-two</c></term><description>places 2 m west and 2 m east of the silo's centre, the torch 1 m from the first, the breaching tool 1 m from the second; <c>cluster/presets/silo-two.json</c></description></item>
/// </list>
/// </summary>
public sealed class SiloJob
{
    /// <summary>Starts the silo's job at its first step, with no hand.</summary>
    /// <param name="steps">The steps in order; not empty.</param>
    /// <exception cref="ArgumentException">The list is null or empty.</exception>
    public SiloJob(IReadOnlyList<JobStep> steps) => Progress = new JobProgress(steps);

    /// <summary>How far the silo's job has come.</summary>
    public JobProgress Progress { get; }

    /// <summary>What has been seen of the disturbance in the step being worked.</summary>
    public DisturbanceWatch Watch { get; } = new();

    /// <summary>The player id of the hand: the one who works the silo, or last worked it; 0 until the first.</summary>
    public int Hand { get; private set; }

    /// <summary>
    /// Gives the silo to a player. When the step in progress has turns worked by another hand, the step is done over:
    /// its turns go back to 0 and the watch starts fresh. At a checkpoint nothing is lost.
    /// </summary>
    /// <param name="playerId">The player's id, at least 1.</param>
    /// <returns>The change, or null when the player already is the hand or the job is done.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="playerId"/> is below 1.</exception>
    public HandChange? TakeHand(int playerId)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(playerId, 1);
        if (playerId == Hand || Progress.Done)
        {
            return null;
        }

        var turns = Progress.TurnsIntoStep;
        if (turns > 0)
        {
            Progress.StartStepOver();
            Watch.NextStep();
        }

        var from = Hand;
        Hand = playerId;
        return new HandChange(from, playerId, Progress.StepsDone + 1, turns);
    }

    /// <summary>Whether the step in progress has turns worked by a hand other than the player's.</summary>
    /// <param name="playerId">The player's id.</param>
    /// <returns>True when working it would start it over.</returns>
    public bool InOtherHands(int playerId) => !Progress.Done && Progress.TurnsIntoStep > 0 && Hand != playerId;
}
