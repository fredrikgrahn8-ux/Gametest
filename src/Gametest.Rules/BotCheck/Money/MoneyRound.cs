using Gametest.Logic.Ledger;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>One line of a round.</summary>
/// <param name="Account">The account.</param>
/// <param name="Way">The reason the ledger has for it, or empty for a balance.</param>
/// <param name="Amount">How much: Wh, or ore.</param>
public sealed record MoneyLine(string Account, string Way, long Amount)
{
    /// <summary>Who gave and who got it, when the reason is known and is not one of those two's (<see cref="MoneyGates"/>); else null.</summary>
    public (string From, string To)? Astray { get; init; }
}

/// <summary>What came in for the same reason, from the same source and to the same account, more than once.</summary>
/// <param name="To">Who got it.</param>
/// <param name="Way">The reason.</param>
/// <param name="Times">How many times.</param>
/// <param name="Amount">All of them together.</param>
public sealed record MoneyAgain(string To, string Way, int Times, long Amount);

/// <summary>An account whose stored balance is not the sum of its entries.</summary>
/// <param name="Account">The account.</param>
/// <param name="Entries">The sum of its entries.</param>
/// <param name="Stored">Its stored balance.</param>
public sealed record Missing(string Account, long Entries, long Stored);

/// <summary>
/// Where all there is of one asset came from and where it is. What came in and what was used up are read from the entries, and
/// what is left from the stored balances: two tables, so that the sum is a test and not an identity.
/// </summary>
/// <param name="CameIn">What each source gave, by the reason.</param>
/// <param name="UsedUp">What each sink took, by the reason.</param>
/// <param name="Left">The stored balance of every other account, also when it is 0.</param>
/// <param name="Paid">What players and the actors and orders have given each other, by who got it and the reason: read from the legs, so whoever shares a pay is there.</param>
/// <param name="Given">What players have given the actors and orders, by who gave it and the reason, from the legs.</param>
/// <param name="Off">What came in, less what was used up and what is left: more than 0 is missing, less is too many.</param>
/// <param name="At">Every account whose balance is not the sum of its entries, sources and sinks too.</param>
/// <param name="Unbalanced">The keys of the bookings whose entries are not what their legs say, both sides of each.</param>
/// <param name="WithoutName">What went a way, or lies on an account, that <see cref="MoneyWords"/> has no words for: for a way, who got it. A known reason between the wrong two is there too, with <see cref="MoneyLine.Astray"/>.</param>
/// <param name="OutOfBounds">The stored balances that cannot be: a source's above 0, and any other below.</param>
/// <param name="Again">What came in once more than it should: each way in is booked once to each that gets something by it.</param>
public sealed record MoneyRound(
    IReadOnlyList<MoneyLine> CameIn,
    IReadOnlyList<MoneyLine> UsedUp,
    IReadOnlyList<MoneyLine> Left,
    IReadOnlyList<MoneyLine> Paid,
    IReadOnlyList<MoneyLine> Given,
    long Off,
    IReadOnlyList<Missing> At,
    IReadOnlyList<string> Unbalanced,
    IReadOnlyList<MoneyLine> WithoutName,
    IReadOnlyList<MoneyLine> OutOfBounds,
    IReadOnlyList<MoneyAgain> Again)
{
    /// <summary>Whether the sum holds: as a whole, account by account and booking by booking.</summary>
    public bool Holds => Off == 0 && At.Count == 0 && Unbalanced.Count == 0;

    /// <summary>Follows an asset through the ledger.</summary>
    /// <param name="rows">The ledger's tables.</param>
    /// <param name="asset">The asset: cells or ore.</param>
    /// <returns>The round.</returns>
    public static MoneyRound Of(LedgerRows rows, string asset)
    {
        ArgumentNullException.ThrowIfNull(rows);
        List<LedgerEntryRow> entries = [.. rows.Entries.Where(e => e.Asset == asset)];
        List<LedgerTransferRow> legs = [.. rows.Transfers.Where(t => t.Asset == asset)];
        var booked = entries.GroupBy(e => e.Account, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Sum(e => e.Amount), StringComparer.Ordinal);
        var stored = rows.Balances.Where(b => b.Asset == asset).GroupBy(b => b.Account, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.Balance), StringComparer.Ordinal);
        string WayOf(string key) => rows.Reasons.GetValueOrDefault(key, string.Empty);
        bool HasWords(string way) => MoneyWords.Way(way, MoneyWords.English) is not null;

        // What an entry's other side is stands in the legs alone.
        var astray = legs.Where(t => HasWords(WayOf(t.Key)) && !MoneyGates.IsRight(asset, WayOf(t.Key), t.From, t.To)).ToList();
        MoneyLine LineAt(LedgerEntryRow entry, long amount) => new(entry.Account, WayOf(entry.Key), amount)
        {
            Astray = astray.Where(t => t.Key == entry.Key && (t.From == entry.Account || t.To == entry.Account)).Select(t => ((string, string)?)(t.From, t.To)).FirstOrDefault(),
        };

        var cameIn = Lines(entries.Where(e => MoneyGates.IsSource(e.Account)).Select(e => LineAt(e, -e.Amount)));
        var usedUp = Lines(entries.Where(e => MoneyGates.IsSink(e.Account)).Select(e => LineAt(e, e.Amount)));
        var left = Lines(stored.Where(b => !MoneyGates.IsSource(b.Key) && !MoneyGates.IsSink(b.Key)).Select(b => new MoneyLine(b.Key, string.Empty, b.Value)));
        MoneyLine LineOf(LedgerTransferRow leg, string account) => new(account, WayOf(leg.Key), leg.Amount);
        List<LedgerTransferRow> given = [.. legs.Where(t => IsPlayer(t.From) && IsActorOrOrder(t.To))];
        return new(
            cameIn,
            usedUp,
            left,
            Lines(given.Concat(legs.Where(t => IsActorOrOrder(t.From) && IsPlayer(t.To))).Select(t => LineOf(t, t.To))),
            Lines(given.Select(t => LineOf(t, t.From))),
            cameIn.Sum(l => l.Amount) - usedUp.Sum(l => l.Amount) - left.Sum(l => l.Amount),
            [
                .. booked.Keys.Union(stored.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal)
                    .Select(a => new Missing(a, booked.GetValueOrDefault(a), stored.GetValueOrDefault(a)))
                    .Where(m => m.Entries != m.Stored),
            ],
            UnbalancedOf(entries, legs),
            [
                .. Lines(legs.Where(t => !HasWords(WayOf(t.Key))).Select(t => LineOf(t, t.To))),
                .. Lines(astray.Select(t => LineOf(t, t.To) with { Astray = (t.From, t.To) })),
                .. left.Where(l => MoneyWords.Holds(l.Account, asset, MoneyWords.English) is null),
            ],
            Lines(stored.Where(b => MoneyGates.IsSource(b.Key) ? b.Value > 0 : b.Value < 0).Select(b => new MoneyLine(b.Key, string.Empty, b.Value))),
            [
                .. legs.Where(t => MoneyGates.IsSource(t.From) && MoneyGates.IsRight(asset, WayOf(t.Key), t.From, t.To)).GroupBy(t => (t.To, Way: WayOf(t.Key))).Where(g => g.Count() > 1)
                    .Select(g => new MoneyAgain(g.Key.To, g.Key.Way, g.Count(), g.Sum(t => t.Amount))).OrderBy(a => a.To, StringComparer.Ordinal).ThenBy(a => a.Way, StringComparer.Ordinal),
            ]);
    }

    // What each account got in each booking by its entries, against what the booking's legs say it should have.
    private static IReadOnlyList<string> UnbalancedOf(IEnumerable<LedgerEntryRow> entries, IEnumerable<LedgerTransferRow> legs)
    {
        var differs = new Dictionary<(string Key, string Account), long>();
        var asSaid = legs.SelectMany(t => new[] { (t.Key, Account: t.From, Amount: t.Amount), (t.Key, Account: t.To, Amount: -t.Amount) });
        foreach (var (key, account, amount) in entries.Select(e => (e.Key, e.Account, e.Amount)).Concat(asSaid))
        {
            differs[(key, account)] = differs.GetValueOrDefault((key, account)) + amount;
        }

        return [.. differs.Where(d => d.Value != 0).Select(d => d.Key.Key).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    }

    // One line for each account and reason, in their order; what went astray is not added to what did not.
    private static IReadOnlyList<MoneyLine> Lines(IEnumerable<MoneyLine> each) =>
    [
        .. each.GroupBy(l => (l.Account, l.Way, l.Astray)).Select(g => new MoneyLine(g.Key.Account, g.Key.Way, g.Sum(l => l.Amount)) { Astray = g.Key.Astray })
            .OrderBy(l => l.Account, StringComparer.Ordinal).ThenBy(l => l.Way, StringComparer.Ordinal),
    ];

    private static bool IsPlayer(string account) => LedgerAccount.TryParse(account, out var parsed) && parsed.Kind == AccountKind.Holder;

    private static bool IsActorOrOrder(string account) => LedgerAccount.TryParse(account, out var parsed) && parsed.Kind is AccountKind.Actor or AccountKind.Order;
}
