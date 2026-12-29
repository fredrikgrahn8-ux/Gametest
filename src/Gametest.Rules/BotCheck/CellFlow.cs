using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// Where every Wh in the ledger came from and where it is, from the booked rows on one side and the stored balances on the
/// other. A cell handed in at the bank goes on being counted: its charge has left the things and is on an account. A Wh lost
/// or doubled anywhere, in a thing, on an account, in a treasury or in an order's pay, breaks one of the two sums.
/// </summary>
/// <param name="ChargedWh">Charged into things by the world: from <c>source:world-charged</c>, and from <c>source:starting-kit</c> for a new player's.</param>
/// <param name="PutInWh">Put in from every other source: a treasury, an order's pay, a trial's grant.</param>
/// <param name="BurnedWh">Burned out of things to <c>sink:burned</c>.</param>
/// <param name="TakenOutWh">Gone to every other sink, but for <see cref="ThrownWh"/>.</param>
/// <param name="HandedInWh">Handed in at the bank, from a thing to a player by <c>deposit-&lt;thing&gt;-</c>, less what was taken out by <c>withdraw-&lt;thing&gt;-</c>.</param>
/// <param name="InThingsWh">The balances of the things.</param>
/// <param name="InAccountsWh">The balances of every other holder: players, actors and orders.</param>
public readonly record struct CellFlow(long ChargedWh, long PutInWh, long BurnedWh, long TakenOutWh, long HandedInWh, long InThingsWh, long InAccountsWh)
{
    /// <summary>The sources a thing's charge comes from: the world, and what a new player starts with.</summary>
    internal static readonly string[] Charged = ["source:world-charged", "source:starting-kit"];
    private const string Burned = "sink:burned";

    /// <summary>Moved out of or into a thing by any other booking than the bank's, both ways counted: nothing does that, so a check with any is red.</summary>
    public long AstrayWh { get; init; }

    /// <summary>Thrown away with the thing it was in, out of things to <see cref="BoxBookings.ThrownAway"/>; not in <see cref="TakenOutWh"/>.</summary>
    public long ThrownWh { get; init; }

    /// <summary>Whether what came in less what went out is what the things and the accounts hold together.</summary>
    public bool Holds => ChargedWh + PutInWh - BurnedWh - TakenOutWh - ThrownWh == InThingsWh + InAccountsWh;

    /// <summary>Whether the things hold what was charged, less what was burned, handed in and thrown away, and none went by another booking: a Wh that changed sides by no booking, or by one that moves no charge, shows.</summary>
    public bool ThingsHold => AstrayWh == 0 && ChargedWh - BurnedWh - HandedInWh - ThrownWh == InThingsWh;

    /// <summary>Counts the rows of cells; those of any other asset, and accounts that do not parse, are left out.</summary>
    /// <param name="transfers">Every booked leg.</param>
    /// <param name="balances">Every stored balance.</param>
    /// <returns>The figures.</returns>
    public static CellFlow Of(IReadOnlyCollection<LedgerTransferRow> transfers, IReadOnlyCollection<LedgerBalanceRow> balances)
    {
        ArgumentNullException.ThrowIfNull(transfers);
        ArgumentNullException.ThrowIfNull(balances);
        var flow = transfers.Where(t => t.Asset == LedgerAssets.Cells).Aggregate(default(CellFlow), With);
        foreach (var balance in balances.Where(b => b.Asset == LedgerAssets.Cells))
        {
            if (LedgerAccount.TryParse(balance.Account, out var account) && account.IsHolder)
            {
                flow = account.Kind == AccountKind.Thing
                    ? flow with { InThingsWh = flow.InThingsWh + balance.Balance }
                    : flow with { InAccountsWh = flow.InAccountsWh + balance.Balance };
            }
        }

        return flow;
    }

    private static CellFlow With(CellFlow flow, LedgerTransferRow leg)
    {
        if (!LedgerAccount.TryParse(leg.From, out var from) || !LedgerAccount.TryParse(leg.To, out var to))
        {
            return flow;
        }

        if (Charged.Contains(leg.From) && to.Kind == AccountKind.Thing)
        {
            return flow with { ChargedWh = flow.ChargedWh + leg.Amount };
        }

        if (leg.To == Burned && from.Kind == AccountKind.Thing)
        {
            return flow with { BurnedWh = flow.BurnedWh + leg.Amount };
        }

        if (leg.To == BoxBookings.ThrownAway && from.Kind == AccountKind.Thing)
        {
            return flow with { ThrownWh = flow.ThrownWh + leg.Amount };
        }

        if (from.Kind == AccountKind.Source)
        {
            return flow with { PutInWh = flow.PutInWh + leg.Amount };
        }

        if (to.Kind == AccountKind.Sink)
        {
            return flow with { TakenOutWh = flow.TakenOutWh + leg.Amount };
        }

        if (from.Kind == AccountKind.Thing && to.Kind == AccountKind.Holder && AtTheBank(leg, "deposit", from))
        {
            return flow with { HandedInWh = flow.HandedInWh + leg.Amount };
        }

        if (from.Kind == AccountKind.Holder && to.Kind == AccountKind.Thing && AtTheBank(leg, "withdraw", to))
        {
            return flow with { HandedInWh = flow.HandedInWh - leg.Amount };
        }

        return from.Kind == AccountKind.Thing || to.Kind == AccountKind.Thing ? flow with { AstrayWh = flow.AstrayWh + leg.Amount } : flow;
    }

    private static bool AtTheBank(LedgerTransferRow leg, string deal, LedgerAccount thing) =>
        leg.Key.StartsWith($"{deal}-{thing.Name}-", StringComparison.Ordinal);
}
