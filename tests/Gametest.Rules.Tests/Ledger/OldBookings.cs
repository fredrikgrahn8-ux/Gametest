using Gametest.Logic.Ledger;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Ledger;

/// <summary>Bookings that no server makes any more, and that kept ledgers have.</summary>
internal static class OldBookings
{
    // What the lift gave each hand until protocol 49, letter for letter.
    internal static BookRequest TakeOre(int player, int ore) => new($"take-ore-{Silo.ThingId}-{player}", LedgerAccount.Thing(Silo.ThingId), LedgerAccount.Player(player), ore, "lifted aboard", LedgerAssets.Ore);
}
