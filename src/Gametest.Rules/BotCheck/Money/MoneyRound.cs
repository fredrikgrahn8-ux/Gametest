using Gametest.Logic.Ledger;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>One line of a round.</summary>
/// <param name="Account">The account.</param>
/// <param name="Way">The reason the ledger has for it, or empty for a balance.</param>
/// <param name="Amount">How much: Wh, or ore.</param>
public sealed record MoneyLine(string Account, string Way, long Amount);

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
/// <param name="WithoutName">What went a way, or lies on an account, that <see cref="MoneyWords"/> has no words for: for a way, who got it.</param>
/// <param name="OutOfBounds">The stored balances that cannot be: a source's above 0, and any other below.</param>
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
    IReadOnlyList<MoneyLine> OutOfBounds)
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

        var cameIn = Lines(entries.Where(e => IsSource(e.Account)).Select(e => new MoneyLine(e.Account, WayOf(e.Key), -e.Amount)));
        var usedUp = Lines(entries.Where(e => IsSink(e.Account)).Select(e => new MoneyLine(e.Account, WayOf(e.Key), e.Amount)));
        var left = Lines(stored.Where(b => !IsSource(b.Key) && !IsSink(b.Key)).Select(b => new MoneyLine(b.Key, string.Empty, b.Value)));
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
                .. Lines(legs.Select(t => new MoneyLine(t.To, WayOf(t.Key), t.Amount)).Where(l => MoneyWords.Way(l.Way, MoneyWords.English) is null)),
                .. left.Where(l => MoneyWords.Holds(l.Account, asset, MoneyWords.English) is null),
            ],
            Lines(stored.Where(b => IsSource(b.Key) ? b.Value > 0 : b.Value < 0).Select(b => new MoneyLine(b.Key, string.Empty, b.Value))));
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

    // One line for each account and reason, in their order.
    private static IReadOnlyList<MoneyLine> Lines(IEnumerable<MoneyLine> each) =>
    [
        .. each.GroupBy(l => (l.Account, l.Way)).Select(g => new MoneyLine(g.Key.Account, g.Key.Way, g.Sum(l => l.Amount)))
            .OrderBy(l => l.Account, StringComparer.Ordinal).ThenBy(l => l.Way, StringComparer.Ordinal),
    ];

    private static bool IsSource(string account) => account.StartsWith("source:", StringComparison.Ordinal);

    private static bool IsSink(string account) => account.StartsWith("sink:", StringComparison.Ordinal);

    private static bool IsPlayer(string account) => LedgerAccount.TryParse(account, out var parsed) && parsed.Kind == AccountKind.Holder;

    private static bool IsActorOrOrder(string account) => LedgerAccount.TryParse(account, out var parsed) && parsed.Kind is AccountKind.Actor or AccountKind.Order;
}
