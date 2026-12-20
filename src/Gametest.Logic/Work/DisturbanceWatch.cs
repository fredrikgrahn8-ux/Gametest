using Gametest.Logic.Things;

namespace Gametest.Logic.Work;

/// <summary>What one member has seen of the disturbance in the step being worked.</summary>
/// <remarks>
/// A countdown ended by a change of way ("gone") is not settled: back in a way in which it disturbs, the step is looked
/// at afresh, and at or past its end it goes off. Only answered and went off settle the step.
/// </remarks>
public sealed class DisturbanceWatch
{
    private Disturbance? last;

    // Whether a countdown has come in this step; one that is gone still goes off when the step is found past its end.
    private bool came;

    /// <summary>Where the member stands to the disturbance.</summary>
    public DisturbancePhase Phase { get; private set; } = DisturbancePhase.Ahead;

    /// <summary>The kind seen counting, none while ahead.</summary>
    public DisturbanceKind Kind { get; private set; }

    /// <summary>
    /// Looks at the disturbance of the step now: none, or before its start, is ahead (gone when it was counting); from
    /// the start to the end it counts; at or past the end it goes off if it has come in this step, else it was jumped
    /// past and stays ahead.
    /// </summary>
    /// <param name="now">The disturbance of the step in the way worked, or null.</param>
    /// <param name="turnsIntoStep">The turns worked into the step.</param>
    /// <param name="stepSeconds">The step's seconds in the way worked.</param>
    /// <param name="turnsPerSecond">Turns in one second.</param>
    /// <returns>What changed.</returns>
    public DisturbanceChange See(Disturbance? now, int turnsIntoStep, int stepSeconds, int turnsPerSecond)
    {
        if (Phase is DisturbancePhase.Answered or DisturbancePhase.WentOff)
        {
            return DisturbanceChange.None;
        }

        var wasCounting = Phase == DisturbancePhase.Counting;
        if (now is null || turnsIntoStep < now.StartTurn(stepSeconds, turnsPerSecond))
        {
            return Reset(wasCounting);
        }

        if (turnsIntoStep < now.EndTurn(stepSeconds, turnsPerSecond))
        {
            last = now;
            Phase = DisturbancePhase.Counting;
            Kind = now.Kind;
            came = true;
            return wasCounting ? DisturbanceChange.None : DisturbanceChange.Came;
        }

        if (!came)
        {
            return Reset(false);
        }

        Phase = DisturbancePhase.WentOff;
        Kind = now.Kind;
        return DisturbanceChange.WentOff;
    }

    /// <summary>Answers the disturbance with an ability.</summary>
    /// <param name="ability">The ability used.</param>
    /// <returns>True when it was counting and the ability answers it.</returns>
    public bool Answer(ToolAbility ability)
    {
        if (Phase != DisturbancePhase.Counting || last is null || last.Answer != ability)
        {
            return false;
        }

        Phase = DisturbancePhase.Answered;
        return true;
    }

    /// <summary>Starts fresh for the next step.</summary>
    public void NextStep()
    {
        Phase = DisturbancePhase.Ahead;
        Kind = DisturbanceKind.None;
        last = null;
        came = false;
    }

    private DisturbanceChange Reset(bool wasCounting)
    {
        Phase = DisturbancePhase.Ahead;
        Kind = DisturbanceKind.None;
        return wasCounting ? DisturbanceChange.Gone : DisturbanceChange.None;
    }
}
