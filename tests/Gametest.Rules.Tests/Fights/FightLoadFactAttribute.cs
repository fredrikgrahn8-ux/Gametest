namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// A measurement of time, which says something only on a machine that does nothing else. Without <see cref="Variable"/> it is
/// skipped, by name and with the reason, so that no one takes a run without it for a run with it.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class FightLoadFactAttribute : FactAttribute
{
    /// <summary>
    /// The environment variable that asks for the measurement: 1 for all of it, which takes more than a quarter of an hour, "100" for the
    /// crowds of a hundred, or "300 OneHeap" for one crowd. What a turn costs among the things of the car knows 1, "40" and "100" alone:
    /// ask for a measurement by its name. What those who keep watch cost is asked with any of them, and is a hundred always.
    /// </summary>
    public const string Variable = "GAMETEST_FIGHT_LOAD";

    /// <summary>
    /// The environment variable that says which server is measured first of the two that are compared: "today" (also when it is not set)
    /// or "fight", and of what those who keep watch cost "players" (also when it is not set) or "watches". Whoever runs it more than once
    /// changes it from run to run, so that neither has the better place each time.
    /// </summary>
    public const string First = "GAMETEST_FIGHT_FIRST";

    /// <summary>Skips the measurement where nobody has asked for it.</summary>
    public FightLoadFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"DID NOT RUN: {Variable} is not set, so no time is measured here";
        }
    }
}
