using Gametest.Logic.Things;

namespace Gametest.Logic.Work;

/// <summary>One disturbance in a step: when it starts, how long it counts and what answers it.</summary>
/// <param name="Kind">The kind; not none.</param>
/// <param name="Step">The step's index, 0 or more.</param>
/// <param name="Ways">The ways in which it comes; not empty.</param>
/// <param name="StartPercent">How far into the step it starts, 1 to 99.</param>
/// <param name="CountdownSeconds">How long it counts, at least 1.</param>
/// <param name="Answer">The ability that answers it; not none.</param>
public sealed record Disturbance(
    DisturbanceKind Kind, int Step, IReadOnlyList<WorkWay> Ways, int StartPercent, int CountdownSeconds, ToolAbility Answer)
{
    /// <summary>The kind.</summary>
    public DisturbanceKind Kind { get; } = Kind != DisturbanceKind.None
        ? Kind
        : throw new ArgumentOutOfRangeException(nameof(Kind), Kind, "a disturbance has a kind");

    /// <summary>The step's index.</summary>
    public int Step { get; } = Step >= 0
        ? Step
        : throw new ArgumentOutOfRangeException(nameof(Step), Step, "a step index is not negative");

    /// <summary>The ways in which it comes.</summary>
    public IReadOnlyList<WorkWay> Ways { get; } = Ways is null
        ? throw new ArgumentNullException(nameof(Ways))
        : Ways.Count > 0
            ? Ways
            : throw new ArgumentException("a disturbance comes in some way", nameof(Ways));

    /// <summary>How far into the step it starts, in percent.</summary>
    public int StartPercent { get; } = StartPercent is >= 1 and <= 99
        ? StartPercent
        : throw new ArgumentOutOfRangeException(nameof(StartPercent), StartPercent, "the start is 1 to 99 percent");

    /// <summary>How long it counts, in seconds.</summary>
    public int CountdownSeconds { get; } = CountdownSeconds >= 1
        ? CountdownSeconds
        : throw new ArgumentOutOfRangeException(nameof(CountdownSeconds), CountdownSeconds, "it counts at least 1 second");

    /// <summary>The ability that answers it.</summary>
    public ToolAbility Answer { get; } = Answer != ToolAbility.None
        ? Answer
        : throw new ArgumentOutOfRangeException(nameof(Answer), Answer, "something answers it");

    /// <summary>The turn into the step at which it starts.</summary>
    /// <param name="stepSeconds">The step's seconds in the way worked, at least 1.</param>
    /// <param name="turnsPerSecond">Turns in one second, at least 1.</param>
    /// <returns>Step seconds times turns per second times the start percent, divided by 100.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An argument is below 1.</exception>
    public int StartTurn(int stepSeconds, int turnsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stepSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(turnsPerSecond, 1);
        return stepSeconds * turnsPerSecond * StartPercent / 100;
    }

    /// <summary>The turn into the step at which it goes off.</summary>
    /// <param name="stepSeconds">The step's seconds in the way worked, at least 1.</param>
    /// <param name="turnsPerSecond">Turns in one second, at least 1.</param>
    /// <returns>The start turn plus the countdown's turns.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An argument is below 1.</exception>
    public int EndTurn(int stepSeconds, int turnsPerSecond) =>
        StartTurn(stepSeconds, turnsPerSecond) + (CountdownSeconds * turnsPerSecond);
}
