namespace Gametest.Logic.Ledger;

/// <summary>The sources and sinks that exist; any other name is refused.</summary>
public static class LedgerNames
{
    /// <summary>The named sources.</summary>
    public static readonly IReadOnlyList<string> Sources = ["trial-grant", "world-placed"];

    /// <summary>The named sinks.</summary>
    public static readonly IReadOnlyList<string> Sinks = ["trial-upkeep"];

    /// <summary>Whether an account is allowed: a player or the ground always, a source or a sink only by a listed name.</summary>
    /// <param name="account">The account.</param>
    /// <returns>True when the account is known.</returns>
    public static bool IsNamed(LedgerAccount account) => account.Kind switch
    {
        AccountKind.Holder or AccountKind.Ground => true,
        AccountKind.Source => Sources.Contains(account.Name),
        _ => Sinks.Contains(account.Name),
    };
}
