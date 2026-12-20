namespace Gametest.Logic.Work;

/// <summary>How far a job has come: which step is being worked and how many turns into it.</summary>
public sealed class JobProgress
{
    private readonly IReadOnlyList<WorkStep> steps;

    /// <summary>Starts a job at its first step.</summary>
    /// <param name="steps">The steps in order; not empty.</param>
    /// <exception cref="ArgumentException">The list is null or empty.</exception>
    public JobProgress(IReadOnlyList<WorkStep> steps)
    {
        if (steps is null || steps.Count == 0)
        {
            throw new ArgumentException("a job needs at least one step", nameof(steps));
        }

        this.steps = steps;
    }

    /// <summary>How many steps are finished.</summary>
    public int StepsDone { get; private set; }

    /// <summary>How many turns have been worked on the current step.</summary>
    public int TurnsIntoStep { get; private set; }

    /// <summary>Whether every step is finished.</summary>
    public bool Done => StepsDone >= steps.Count;

    /// <summary>The step being worked, or null when the job is done.</summary>
    public WorkStep? Current => Done ? null : steps[StepsDone];

    /// <summary>Works one turn on the current step.</summary>
    /// <param name="turnsPerSecond">Turns in one second, at least 1.</param>
    /// <returns>The step that this turn finished, or null when none did or the job was already done.</returns>
    public WorkStep? WorkOneTurn(int turnsPerSecond)
    {
        var step = Current;
        if (step is null)
        {
            return null;
        }

        TurnsIntoStep++;
        if (TurnsIntoStep < step.Turns(turnsPerSecond))
        {
            return null;
        }

        StepsDone++;
        TurnsIntoStep = 0;
        return step;
    }
}
