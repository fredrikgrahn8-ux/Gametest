using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>
/// The ways cells and ore come into the world and go out of it. The ledger's own checks let any source give to any account, so a
/// reason that is known says nothing of where it went: here each has the source or the sink it belongs to and the one at its
/// other end. A new way in or out is a new row; without it the evening is red.
/// </summary>
public static class MoneyGates
{
    private static readonly (string Asset, string Reason, string Gate, Func<LedgerAccount, bool> Other)[] Gates =
    [
        (LedgerAssets.Cells, "starting capital", "source:world-capital", IsBuyer),
        (LedgerAssets.Cells, "set aside by the foundry", "source:world-capital", IsOrder),
        (LedgerAssets.Cells, "starting kit", "source:starting-kit", IsChargedThing),
        (LedgerAssets.Cells, "world charged", "source:world-charged", IsChargedThing),
        (LedgerAssets.Cells, "burned", "sink:burned", IsChargedThing),
        (LedgerAssets.Cells, MoneyWords.ThrownAway, BoxBookings.ThrownAway, IsChargedThing),
        (LedgerAssets.Ore, "world filled", "source:world-ore", IsSilo),
        (LedgerAssets.Ore, "lost working fast", "sink:lost", IsSilo),
        (LedgerAssets.Ore, MoneyWords.ThrownAway, BoxBookings.ThrownAway, IsPlayer),
    ];

    /// <summary>Whether a leg goes where its reason says: only what leaves a source or enters a sink, or goes back through one, can go astray here.</summary>
    /// <param name="asset">Cells or ore.</param>
    /// <param name="reason">The reason of its booking.</param>
    /// <param name="from">Who gave.</param>
    /// <param name="to">Who got it.</param>
    /// <returns>False for a way through a source or a sink that is none of the game's.</returns>
    public static bool IsRight(string asset, string reason, string from, string to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (!(IsSource(from) || IsSink(from) || IsSource(to) || IsSink(to)))
        {
            return true;
        }

        // A source only gives and a sink only takes: what goes the other way through one is astray.
        var (gate, other) = IsSource(from) ? (from, to) : IsSink(to) ? (to, from) : (string.Empty, string.Empty);
        return LedgerAccount.TryParse(other, out var parsed) && Array.Exists(Gates, g => (g.Asset, g.Reason, g.Gate) == (asset, reason, gate) && g.Other(parsed));
    }

    /// <summary>Whether an account is a source: what it gives is new.</summary>
    internal static bool IsSource(string account) => account.StartsWith("source:", StringComparison.Ordinal);

    /// <summary>Whether an account is a sink: what it gets is gone.</summary>
    internal static bool IsSink(string account) => account.StartsWith("sink:", StringComparison.Ordinal);

    private static bool IsPlayer(LedgerAccount account) => account.Kind == AccountKind.Holder;

    private static bool IsBuyer(LedgerAccount account) => account is { Kind: AccountKind.Actor, Name: Buyer.Name };

    private static bool IsOrder(LedgerAccount account) => account.Kind == AccountKind.Order;

    private static bool IsSilo(LedgerAccount account) => account.ToString() == LedgerAccount.Thing(Silo.ThingId);

    private static bool IsChargedThing(LedgerAccount account) => account.Kind == AccountKind.Thing && !account.IsBackpack && !IsSilo(account);
}
