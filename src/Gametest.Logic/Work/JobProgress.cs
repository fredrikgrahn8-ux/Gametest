namespace Gametest.Logic.Work;

/// <summary>How far a job has come: which step is being worked and how many turns into it.</summary>
public sealed class JobProgress
{
    private readonly IReadOnlyList<JobStep> steps;

    /// <summary>Starts a job at its first step.</summary>
    /// <param name="steps">The steps in order; not empty.</param>
    /// <exception cref="ArgumentException">The list is null or empty.</exception>
    public JobProgress(IReadOnlyList<JobStep> steps)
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
    public WorkStep? Current => Done ? null : steps[StepsDone].In(Way);

    /// <summary>The way the steps are worked in; safe at the start.</summary>
    public WorkWay Way { get; private set; } = WorkWay.Safe;

    /// <summary>
    /// Changes the way. The share of the current step that is done is kept: the turns into it are scaled to the new
    /// way, rounded down, so flipping back and forth never gains turns.
    /// </summary>
    /// <param name="way">The new way.</param>
    /// <param name="turnsPerSecond">Turns in one second, at least 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public void ChooseWay(WorkWay way, int turnsPerSecond)
    {
        if (!WorkWays.IsWay((byte)way))
        {
            throw new ArgumentOutOfRangeException(nameof(way), way, "not a way");
        }

        if (!Done && way != Way)
        {
            var step = steps[StepsDone];
            long oldTurns = step.In(Way).Turns(turnsPerSecond);
            long newTurns = step.In(way).Turns(turnsPerSecond);
            TurnsIntoStep = (int)((TurnsIntoStep * newTurns) / oldTurns);
        }

        Way = way;
    }

    /// <summary>Starts the current step over: its turns go back to 0; the steps done and the way are kept.</summary>
    public void StartStepOver() => TurnsIntoStep = 0;

    /// <summary>Marks every step done: no turns into a step, the way kept.</summary>
    public void Complete()
    {
        StepsDone = steps.Count;
        TurnsIntoStep = 0;
    }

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
