namespace Gametest.Logic.Ledger;

/// <summary>The sources and sinks that exist; any other name is refused.</summary>
public static class LedgerNames
{
    /// <summary>The named sources.</summary>
    public static readonly IReadOnlyList<string> Sources = ["trial-grant", "world-placed", "world-charged", "world-ore", "world-capital"];

    /// <summary>The named actors: the buyer at the outpost.</summary>
    public static readonly IReadOnlyList<string> Actors = ["buyer"];

    /// <summary>The named sinks.</summary>
    public static readonly IReadOnlyList<string> Sinks = ["trial-upkeep", "burned", "lost"];

    /// <summary>Whether an account is allowed: a player, the ground or a thing always, a source, a sink or an actor only by a listed name.</summary>
    /// <param name="account">The account.</param>
    /// <returns>True when the account is known.</returns>
    public static bool IsNamed(LedgerAccount account) => account.Kind switch
    {
        AccountKind.Holder or AccountKind.Ground or AccountKind.Thing => true,
        AccountKind.Source => Sources.Contains(account.Name),
        AccountKind.Actor => Actors.Contains(account.Name),
        _ => Sinks.Contains(account.Name),
    };
}
