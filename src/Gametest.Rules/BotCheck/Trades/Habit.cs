using Gametest.Logic;
using Gametest.Logic.Work;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>The part each of the two has in an expedition, agreed before they go, as between people.</summary>
public enum Part
{
    /// <summary>Takes the foundry's order, and has the tool that answers the lock.</summary>
    Taker,

    /// <summary>Goes along, with the torch that answers the casing.</summary>
    Helper,
}

/// <summary>How an evening is played: brisk or calm, loud or careful.</summary>
/// <param name="Way">The way the silo is worked in.</param>
/// <param name="Out">The pace out to it.</param>
/// <param name="Home">The pace home with the ore.</param>
public sealed record Habit(WorkWay Way, Pace Out, Pace Home);

/// <summary>The habits the bots play by.</summary>
public static class Habits
{
    /// <summary>The seven evenings of a week, in order; no two after each other are alike.</summary>
    public static IReadOnlyList<Habit> Week { get; } =
    [
        new(WorkWay.Safe, Pace.Run, Pace.Walk),
        new(WorkWay.Fast, Pace.Walk, Pace.Walk),
        new(WorkWay.Safe, Pace.Run, Pace.Run),
        new(WorkWay.Fast, Pace.Run, Pace.Run),
        new(WorkWay.Fast, Pace.Run, Pace.Walk),
        new(WorkWay.Fast, Pace.Walk, Pace.Walk),
        new(WorkWay.Fast, Pace.Run, Pace.Run),
    ];

    /// <summary>The quiet way: too slow for a week in an hour, so it is played only when somebody asks for it.</summary>
    public static Habit Quiet { get; } = new(WorkWay.Quiet, Pace.Walk, Pace.Walk);

    /// <summary>The habit of an evening.</summary>
    /// <param name="day">The evening, from 1; after the seventh the week begins again.</param>
    /// <param name="name">The way asked for, safe, fast or quiet: the week's first evening of that way, or <see cref="Quiet"/>. Null for the day's own.</param>
    public static Habit Of(int day, string? name) => name switch
    {
        null => Week[(day - 1) % Week.Count],
        "quiet" => Quiet,
        _ => Week.First(h => h.Way == (name == "fast" ? WorkWay.Fast : WorkWay.Safe)),
    };
}
