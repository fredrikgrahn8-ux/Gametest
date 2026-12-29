namespace Gametest.Logic.Ledger;

/// <summary>The sources and sinks that exist; any other name is refused.</summary>
public static class LedgerNames
{
    /// <summary>The named sources.</summary>
    public static readonly IReadOnlyList<string> Sources = ["trial-grant", "world-placed", "world-charged", "world-ore", "world-capital", "world-written", "starting-kit"];

    /// <summary>The named actors: the buyer at the outpost, and the foundry that orders ore.</summary>
    public static readonly IReadOnlyList<string> Actors = ["buyer", "foundry"];

    /// <summary>The named sinks.</summary>
    public static readonly IReadOnlyList<string> Sinks = ["trial-upkeep", "burned", "lost", "filled", "thrown-away"];

    /// <summary>Whether an account is allowed: a player, the ground, a thing, an order, a locker or the vault always, a source, a sink or an actor only by a listed name.</summary>
    /// <param name="account">The account.</param>
    /// <returns>True when the account is known.</returns>
    public static bool IsNamed(LedgerAccount account) => account.Kind switch
    {
        AccountKind.Holder or AccountKind.Ground or AccountKind.Thing or AccountKind.Order or AccountKind.Locker or AccountKind.Vault => true,
        AccountKind.Source => Sources.Contains(account.Name),
        AccountKind.Actor => Actors.Contains(account.Name),
        _ => Sinks.Contains(account.Name),
    };
}
