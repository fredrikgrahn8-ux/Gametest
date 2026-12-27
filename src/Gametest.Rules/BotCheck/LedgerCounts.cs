using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;

namespace Gametest.Rules.BotCheck;

/// <summary>One row of <c>ledger_entries</c>: the transfer it belongs to, the account, the signed amount and the asset.</summary>
public sealed record LedgerEntryRow(string Key, string Account, long Amount, string Asset = LedgerAssets.Cells);

/// <summary>One row of <c>ledger_transfers</c>, or one of <c>ledger_legs</c>: a further leg of the transfer with the same key.</summary>
public sealed record LedgerTransferRow(string Key, string From, string To, long Amount, string Asset = LedgerAssets.Cells);

/// <summary>One row of <c>ledger_balances</c>: an account's balance in one asset.</summary>
public sealed record LedgerBalanceRow(string Account, long Balance, string Asset = LedgerAssets.Cells);

/// <summary>
/// What the bot check reads off the ledger: the totals of cells (Exists from the stored balances, Sourced and Sunk from
/// the entries, so the identity compares two independent sources), the transfers whose entries are not exactly two that
/// sum to 0, the balances and transfers whose stored figures differ from their entries, the refused bookings, and for
/// each thing who holds it: the things made, those in two places or nowhere, and the things picked up, given and put down.
/// </summary>
public sealed record LedgerCounts(LedgerSum Sum, int OneSided, int BalancesDiffer, int OutOfBounds, long Duplicates, long Refused)
{
    private const string PickPrefix = "pick-";
    private const string GivePrefix = "give-";
    private const string DropPrefix = "drop-";
    private const string BurnedSink = "sink:burned";
    private const string ThingPrefix = "thing:";

    /// <summary>For each thing seen in the ledger, how many players or the ground hold it (more than 0); in a correct ledger 1 once it is placed, and 0 once it is thrown away.</summary>
    public IReadOnlyDictionary<string, int> ThingHolders { get; init; } = new Dictionary<string, int>();

    /// <summary>For each thing seen in the ledger, the holder accounts (players or the ground) with a balance above 0, in ordinal order.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> ThingOwners { get; init; } = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>How many distinct things a booked transfer from a source made.</summary>
    public int ThingsMade { get; init; }

    /// <summary>How many made things no holder holds, those thrown away (<see cref="BoxBookings.ThrownAway"/>) left out.</summary>
    public int ThingsNowhere { get; init; }

    /// <summary>How many things lie in <see cref="BoxBookings.ThrownAway"/>. No bot throws anything away, so a bot check with any is red.</summary>
    public int ThingsThrownAway { get; init; }

    /// <summary>How many things more than one holder holds.</summary>
    public int ThingsInTwoPlaces => ThingHolders.Values.Count(held => held > 1);

    /// <summary>The booked transfers of things whose key starts with <c>pick-</c>.</summary>
    public int ThingsPickedUp { get; init; }

    /// <summary>The booked transfers of things whose key starts with <c>give-</c>.</summary>
    public int ThingsGiven { get; init; }

    /// <summary>The booked transfers of things whose key starts with <c>drop-</c>.</summary>
    public int ThingsPutDown { get; init; }

    /// <summary>How many <c>thing:</c> accounts hold a cells balance above 0.</summary>
    public int ThingsCharged { get; init; }

    /// <summary>The sum of the cells balances of the charged <c>thing:</c> accounts, in Wh.</summary>
    public long ChargeWh { get; init; }

    /// <summary>How many charged things are things no booked transfer from a source made (<c>crate-&lt;id&gt;</c>).</summary>
    public int ChargeInNothing { get; init; }

    /// <summary>The Wh charged into things by the world, its own and new players' (<see cref="CellFlow.Charged"/>) (cells transfers).</summary>
    public long ChargedWh { get; init; }

    /// <summary>The Wh booked to <c>sink:burned</c> (cells transfers).</summary>
    public long BurnedWh { get; init; }

    /// <summary>The cells transfers to <c>sink:burned</c>: one lump each.</summary>
    public int BurnLumps { get; init; }

    /// <summary>How many distinct <c>thing:</c> accounts were burned from.</summary>
    public int ThingsBurned { get; init; }

    /// <summary>How many <c>thing:</c> accounts had a charge booked and hold a cells balance of 0, those of things thrown away left out.</summary>
    public int ThingsRunDown { get; init; }

    /// <summary>The sum of every <c>thing:</c> account's cells balance, in Wh.</summary>
    public long HeldWh { get; init; }

    /// <summary>The totals of ore, as <see cref="Sum"/> has those of cells: Exists from the stored balances, Sourced and Sunk from the entries.</summary>
    public LedgerSum Ore { get; init; }

    /// <summary>Every Wh, in things and on accounts: where it came from and where it is.</summary>
    public CellFlow Flow { get; init; }

    /// <summary>The booked deals: sales, takes of the order, deliveries, and cells handed in and out at the bank.</summary>
    public int DealsBooked { get; init; }

    /// <summary>The booked deals of each kind, by the start of their keys (<see cref="DealPrefixes"/>); a kind with none is there with 0.</summary>
    public IReadOnlyDictionary<string, int> DealsOfKind { get; init; } = DealPrefixes.ToDictionary(p => p, _ => 0, StringComparer.Ordinal);

    /// <summary>The booked falls, each a backpack left where its owner fell, and the booked emptyings of one.</summary>
    public (int Falls, int Emptyings) Backpacks { get; init; }

    /// <summary>The refused deals, but the Duplicates.</summary>
    public long DealsRefused { get; init; }

    /// <summary>What the key of a deal starts with.</summary>
    public static IReadOnlyList<string> DealPrefixes { get; } = ["sell-", "take-order-", "deliver-", "deposit-", "withdraw-"];

    /// <summary>
    /// Whether what was charged less what was burned is what the things hold, with what was handed in at the bank and thrown away, and
    /// whether every Wh put into the world and not gone out of it is in a thing or on an account.
    /// </summary>
    public bool BurnHolds => ChargedWh - BurnedWh - Flow.HandedInWh - Flow.ThrownWh == HeldWh && Flow.Holds && Flow.ThingsHold;

    /// <summary>
    /// Counts the ledger. Every figure is per asset: an account's cells and its things are apart. The sum is of cells only:
    /// Exists is the sum of the holder balances in <c>ledger_balances</c>; Sourced is minus the sum of the cells entries on
    /// source accounts, Sunk the sum on sink accounts; Transfers the cells transfers. A transfer key is one-sided unless it
    /// has exactly two entries for each of its legs (one when it has no transfer row), each asset's sum to 0, on accounts
    /// that parse. Balances differ counts each account and
    /// asset whose stored balance is not the sum of its entries (a missing side is 0) and each transfer whose amount is not
    /// the credit in its asset on its to-account or whose debit in its asset on its from-account is not minus the amount
    /// (so a transfer row of another asset than its entries differs). Out of bounds counts the
    /// holders below 0, the sources above 0 and the sinks below 0, none of which a correct ledger has.
    /// </summary>
    public static LedgerCounts Count(
        IReadOnlyCollection<LedgerEntryRow> entries,
        IReadOnlyCollection<LedgerTransferRow> transfers,
        IReadOnlyCollection<LedgerBalanceRow> balances,
        long duplicates,
        long refused)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(transfers);
        ArgumentNullException.ThrowIfNull(balances);
        var sourced = new Dictionary<string, long>(StringComparer.Ordinal);
        var sunk = new Dictionary<string, long>(StringComparer.Ordinal);
        var perKey = new Dictionary<string, (int Count, bool Bad)>(StringComparer.Ordinal);
        var perKeyAsset = new Dictionary<(string Key, string Asset), long>();
        var perAccount = new Dictionary<(string, string), long>();
        var perKeyAccount = new Dictionary<(string, string, string), long>();
        foreach (var transfer in transfers)
        {
            perKey.TryAdd(transfer.Key, (0, false));
        }

        foreach (var entry in entries)
        {
            var known = LedgerAccount.TryParse(entry.Account, out var account);
            if (known && account.Kind == AccountKind.Source)
            {
                sourced[entry.Asset] = sourced.GetValueOrDefault(entry.Asset) - entry.Amount;
            }
            else if (known && account.Kind == AccountKind.Sink)
            {
                sunk[entry.Asset] = sunk.GetValueOrDefault(entry.Asset) + entry.Amount;
            }

            var (count, bad) = perKey.GetValueOrDefault(entry.Key);
            perKey[entry.Key] = (count + 1, bad || !known);
            perKeyAsset[(entry.Key, entry.Asset)] = perKeyAsset.GetValueOrDefault((entry.Key, entry.Asset)) + entry.Amount;
            perAccount[(entry.Account, entry.Asset)] = perAccount.GetValueOrDefault((entry.Account, entry.Asset)) + entry.Amount;
            perKeyAccount[(entry.Key, entry.Account, entry.Asset)] = perKeyAccount.GetValueOrDefault((entry.Key, entry.Account, entry.Asset)) + entry.Amount;
        }

        long exists = 0;
        long oreExists = 0;
        var outOfBounds = 0;
        var stored = new Dictionary<(string, string), long>();
        var holders = new Dictionary<string, int>(StringComparer.Ordinal);
        var chargedAssets = new List<string>();
        long chargeWh = 0;
        long heldWh = 0;
        var owners = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var asset in transfers.Select(t => t.Asset).Concat(entries.Select(e => e.Asset)).Concat(balances.Select(b => b.Asset)))
        {
            if (LedgerAssets.IsThing(asset))
            {
                holders.TryAdd(asset, 0);
                owners.TryAdd(asset, []);
            }
        }

        foreach (var balance in balances)
        {
            stored[(balance.Account, balance.Asset)] = stored.GetValueOrDefault((balance.Account, balance.Asset)) + balance.Balance;
            if (!LedgerAccount.TryParse(balance.Account, out var account))
            {
                continue;
            }

            if (account.IsHolder)
            {
                if (balance.Asset == LedgerAssets.Cells)
                {
                    exists += balance.Balance;
                    if (account.Kind == AccountKind.Thing)
                    {
                        heldWh += balance.Balance;
                    }

                    if (account.Kind == AccountKind.Thing && balance.Balance > 0 && int.TryParse(account.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var thingId) && thingId >= 1)
                    {
                        chargeWh += balance.Balance;
                        chargedAssets.Add(LedgerAssets.Crate(thingId));
                    }
                }
                else if (balance.Asset == LedgerAssets.Ore)
                {
                    oreExists += balance.Balance;
                }
                else if (balance.Balance > 0 && holders.TryGetValue(balance.Asset, out var held))
                {
                    holders[balance.Asset] = held + 1;
                    owners[balance.Asset].Add(balance.Account);
                }

                if (balance.Balance < 0)
                {
                    outOfBounds++;
                }
            }
            else if ((account.Kind == AccountKind.Source && balance.Balance > 0) || (account.Kind == AccountKind.Sink && balance.Balance < 0))
            {
                outOfBounds++;
            }
        }

        var differ = perAccount.Keys.Union(stored.Keys)
            .Count(a => perAccount.GetValueOrDefault(a) != stored.GetValueOrDefault(a));

        // What the legs of a key say each account should have got of each asset, against what its entries say.
        var said = new Dictionary<(string, string, string), long>();
        foreach (var t in transfers)
        {
            said[(t.Key, t.To, t.Asset)] = said.GetValueOrDefault((t.Key, t.To, t.Asset)) + t.Amount;
            said[(t.Key, t.From, t.Asset)] = said.GetValueOrDefault((t.Key, t.From, t.Asset)) - t.Amount;
        }

        differ += transfers.Count(t =>
            perKeyAccount.GetValueOrDefault((t.Key, t.To, t.Asset)) != said[(t.Key, t.To, t.Asset)] || perKeyAccount.GetValueOrDefault((t.Key, t.From, t.Asset)) != said[(t.Key, t.From, t.Asset)]);

        var legs = transfers.GroupBy(t => t.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        var unbalanced = perKeyAsset.Where(a => a.Value != 0).Select(a => a.Key.Key).ToHashSet(StringComparer.Ordinal);
        var oneSided = perKey.Count(k => k.Value.Count != 2 * legs.GetValueOrDefault(k.Key, 1) || k.Value.Bad || unbalanced.Contains(k.Key));
        var booked = transfers.Where(t => t.Asset == LedgerAssets.Cells).Select(t => t.Key).Distinct(StringComparer.Ordinal).Count();
        var thingTransfers = transfers.Where(t => LedgerAssets.IsThing(t.Asset)).ToList();
        var made = thingTransfers
            .Where(t => LedgerAccount.TryParse(t.From, out var from) && from.Kind == AccountKind.Source)
            .Select(t => t.Asset)
            .ToHashSet(StringComparer.Ordinal);
        var cellsTransfers = transfers.Where(t => t.Asset == LedgerAssets.Cells).ToList();
        var charges = cellsTransfers.Where(t => CellFlow.Charged.Contains(t.From)).ToList();
        var burns = cellsTransfers.Where(t => t.To == BurnedSink).ToList();
        var chargedAccounts = charges.Select(t => t.To).Where(to => to.StartsWith(ThingPrefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
        var thrown = stored.Where(s => s.Key.Item1 == BoxBookings.ThrownAway && LedgerAssets.IsThing(s.Key.Item2) && s.Value > 0).Select(s => s.Key.Item2).ToHashSet(StringComparer.Ordinal);
        var thrownAccounts = thrown.Select(asset => ThingPrefix + asset[(asset.IndexOf('-', StringComparison.Ordinal) + 1)..]);
        var keys = transfers.Select(t => t.Key).Distinct(StringComparer.Ordinal).ToList();
        var dealsOfKind = DealPrefixes.ToDictionary(p => p, p => keys.Count(k => k.StartsWith(p, StringComparison.Ordinal)), StringComparer.Ordinal);
        var thingKeys = thingTransfers.Select(t => t.Key).Distinct(StringComparer.Ordinal).ToList();
        return new LedgerCounts(new LedgerSum(exists, sourced.GetValueOrDefault(LedgerAssets.Cells), sunk.GetValueOrDefault(LedgerAssets.Cells), booked), oneSided, differ, outOfBounds, duplicates, refused)
        {
            Ore = new LedgerSum(
                oreExists,
                sourced.GetValueOrDefault(LedgerAssets.Ore),
                sunk.GetValueOrDefault(LedgerAssets.Ore),
                transfers.Where(t => t.Asset == LedgerAssets.Ore).Select(t => t.Key).Distinct(StringComparer.Ordinal).Count()),
            ThingHolders = holders,
            ThingOwners = owners.ToDictionary(o => o.Key, o => (IReadOnlyList<string>)[.. o.Value.Order(StringComparer.Ordinal)], StringComparer.Ordinal),
            ThingsMade = made.Count,
            ThingsNowhere = made.Count(asset => holders.GetValueOrDefault(asset) == 0 && !thrown.Contains(asset)),
            ThingsThrownAway = thrown.Count,
            ThingsPickedUp = thingKeys.Count(k => k.StartsWith(PickPrefix, StringComparison.Ordinal)),
            ThingsGiven = thingKeys.Count(k => k.StartsWith(GivePrefix, StringComparison.Ordinal)),
            ThingsCharged = chargedAssets.Count,
            ChargeWh = chargeWh,
            ChargeInNothing = chargedAssets.Count(asset => !made.Contains(asset)),
            ChargedWh = charges.Sum(t => t.Amount),
            BurnedWh = burns.Sum(t => t.Amount),
            BurnLumps = burns.Count,
            ThingsBurned = burns.Select(t => t.From).Where(from => from.StartsWith(ThingPrefix, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal).Count(),
            ThingsRunDown = chargedAccounts.Except(thrownAccounts).Count(account => stored.GetValueOrDefault((account, LedgerAssets.Cells)) == 0),
            HeldWh = heldWh,
            Flow = CellFlow.Of(transfers, balances),
            DealsBooked = dealsOfKind.Values.Sum(),
            DealsOfKind = dealsOfKind,
            Backpacks = (keys.Count(k => k.StartsWith("fall-", StringComparison.Ordinal)), keys.Count(k => k.StartsWith("empty-", StringComparison.Ordinal))),
            ThingsPutDown = thingKeys.Count(k => k.StartsWith(DropPrefix, StringComparison.Ordinal)),
        };
    }
}
