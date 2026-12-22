namespace Gametest.Logic.Work;

/// <summary>One step of a job: what it is called, how long it takes and how loud it is.</summary>
/// <param name="Name">The step's name; not empty.</param>
/// <param name="Seconds">How long the step takes, at least 1.</param>
/// <param name="Sound">The sound strength while the step is worked, not negative.</param>
/// <param name="Vibration">The vibration strength while the step is worked, not negative.</param>
public sealed record WorkStep(string Name, int Seconds, int Sound, int Vibration)
{
    /// <summary>The step's name.</summary>
    public string Name { get; } = string.IsNullOrEmpty(Name)
        ? throw new ArgumentException("a step needs a name", nameof(Name))
        : Name;

    /// <summary>How long the step takes in seconds.</summary>
    public int Seconds { get; } = Seconds < 1
        ? throw new ArgumentOutOfRangeException(nameof(Seconds), Seconds, "a step takes at least 1 second")
        : Seconds;

    /// <summary>The sound strength while the step is worked.</summary>
    public int Sound { get; } = Sound < 0
        ? throw new ArgumentOutOfRangeException(nameof(Sound), Sound, "a strength is not negative")
        : Sound;

    /// <summary>The vibration strength while the step is worked.</summary>
    public int Vibration { get; } = Vibration < 0
        ? throw new ArgumentOutOfRangeException(nameof(Vibration), Vibration, "a strength is not negative")
        : Vibration;

    /// <summary>What the step gives off while it is worked: sound and vibration, no heat and no light.</summary>
    public ChannelStrengths Strengths => new(0, Sound, Vibration, 0);

    /// <summary>How many turns the step takes.</summary>
    /// <param name="turnsPerSecond">Turns in one second, at least 1.</param>
    /// <returns>Seconds times turns per second.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="turnsPerSecond"/> is below 1.</exception>
    public int Turns(int turnsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(turnsPerSecond, 1);
        return Seconds * turnsPerSecond;
    }
}
