using Gametest.Logic.Work;
using Gametest.Rules.BotCheck;
using Gametest.Rules.BotCheck.Money;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.BotCheck.Trades;

namespace Gametest.Rules.Tests.BotCheck.Money;

// The ledger's tables as the economy service would have written them for some bookings, an evening of the bots' to read, and
// what a test does to them.
internal static class MoneyRows
{
    public static readonly DateTimeOffset T = new(2026, 12, 26, 19, 42, 0, TimeSpan.FromHours(1));

    private static readonly Lazy<LedgerRows> First = new(() =>
    {
        ITrade[] trades = [new SiloTrade(Part.Taker, Habits.Week[0]), new SiloTrade(Part.Helper, Habits.Week[0])];
        var world = new TradeWorld(trades);
        world.RunUntil(() => trades.All(t => t.Ended is not null), TimeSpan.FromMinutes(21));
        world.Run(TimeSpan.FromSeconds(3));
        return world.Rows;
    });

    // The week's first evening, played by two bots on the test's server.
    public static LedgerRows Evening => First.Value;

    // The diary of such an evening.
    public static IReadOnlyList<DiaryLine> Diary { get; } =
    [
        new(1, 1, 1, "the silo's ore", Part.Taker, WorkWay.Safe, T, T + TimeSpan.FromSeconds(566), EndReason.Paid, Leg.Sell, "500 delivered, 0 sold, 0 left", 500, 500, 0, 0, 40_000, 2, 0),
        new(1, 2, 2, "the silo's ore", Part.Helper, WorkWay.Safe, T, T + TimeSpan.FromSeconds(582.4), EndReason.Paid, Leg.Sell, "100 delivered, 377 sold, 23 left", 500, 100, 377, 0, 19_965, 2, 0),
    ];

    public static LedgerRows Of(IReadOnlyList<(BookRequest Booking, DateTimeOffset At)> booked)
    {
        List<LedgerTransferRow> transfers =
        [
            .. booked.SelectMany(b => b.Booking.And.Select(l => new LedgerTransferRow(b.Booking.Key, l.From, l.To, l.Amount, l.Asset))
                .Prepend(new LedgerTransferRow(b.Booking.Key, b.Booking.From, b.Booking.To, b.Booking.Amount, b.Booking.Asset))),
        ];
        List<LedgerEntryRow> entries = [.. transfers.SelectMany(t => new[] { new LedgerEntryRow(t.Key, t.From, -t.Amount, t.Asset), new LedgerEntryRow(t.Key, t.To, t.Amount, t.Asset) })];
        return new(
            entries,
            transfers,
            [.. entries.GroupBy(e => (e.Account, e.Asset)).Select(g => new LedgerBalanceRow(g.Key.Account, g.Sum(e => e.Amount), g.Key.Asset))],
            booked.ToDictionary(b => b.Booking.Key, b => b.Booking.Reason, StringComparer.Ordinal),
            booked.ToDictionary(b => b.Booking.Key, b => b.At, StringComparer.Ordinal));
    }

    // The rows with one stored balance changed.
    public static LedgerRows Stored(this LedgerRows rows, string account, long more) => rows with
    {
        Balances = [.. rows.Balances.Select(b => b.Account == account && b.Asset == "cells" ? b with { Balance = b.Balance + more } : b)],
    };

    // The rows as if some bookings had never been made.
    public static LedgerRows Without(this LedgerRows rows, Func<string, bool> key)
    {
        List<LedgerEntryRow> entries = [.. rows.Entries.Where(e => !key(e.Key))];
        return rows with
        {
            Entries = entries,
            Transfers = [.. rows.Transfers.Where(t => !key(t.Key))],
            Balances = [.. entries.GroupBy(e => (e.Account, e.Asset)).Select(g => new LedgerBalanceRow(g.Key.Account, g.Sum(e => e.Amount), g.Key.Asset))],
        };
    }

    // The rows with one more booking.
    public static LedgerRows Booked(this LedgerRows rows, BookRequest booking)
    {
        var more = Of([(booking, T)]);
        return new(
            [.. rows.Entries, .. more.Entries],
            [.. rows.Transfers, .. more.Transfers],
            [.. rows.Balances.Concat(more.Balances).GroupBy(b => (b.Account, b.Asset)).Select(g => new LedgerBalanceRow(g.Key.Account, g.Sum(b => b.Balance), g.Key.Asset))],
            rows.Reasons.Concat(more.Reasons).ToDictionary(StringComparer.Ordinal),
            rows.BookedAt.Concat(more.BookedAt).ToDictionary(StringComparer.Ordinal));
    }
}
