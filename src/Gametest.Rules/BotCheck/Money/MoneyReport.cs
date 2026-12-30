using Gametest.Logic.Ledger;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>What is written of the bots' evenings, each the whole of a file.</summary>
/// <param name="Page">The owner's page.</param>
/// <param name="Text">The same as text.</param>
/// <param name="Missing">The page as it looks when a cell is missing, from a copy of the rows; null when no one had a cell to take, or when one is taken already.</param>
/// <param name="Verdict">The verdict and its reasons, in English.</param>
/// <param name="IsGreen">Whether there are no reasons.</param>
public sealed record MoneyReport(string Page, string Text, string? Missing, string Verdict, bool IsGreen)
{
    /// <summary>Makes the report.</summary>
    /// <param name="rows">The ledger's tables.</param>
    /// <param name="diary">The lines of the bots' diary.</param>
    /// <param name="run">How the evening was run.</param>
    /// <param name="build">What the program was built from.</param>
    /// <param name="now">The time.</param>
    /// <returns>The report.</returns>
    public static MoneyReport Of(LedgerRows rows, IEnumerable<string> diary, MoneyRun run, BuildStamp build, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(build);
        var read = Diary.Read(diary);
        var (at, isUtc) = MoneyClock.Of(now);
        var stamp = new PageStamp(
            build.PullRequest ?? 0,
            build.Commit,
            at,
            now - rows.BookedAt.Values.DefaultIfEmpty(now).Min(),
            read.Lines.Select(l => l.Day).Distinct().Count()) { IsUtc = isUtc, IsAlone = run.IsAlone, IsTampered = run.IsTampered };
        var (cells, ore, inEnglish) = Judge(rows, read, run, MoneyWords.English);
        var missing = run.IsTampered ? null : rows.WithACellTaken();
        return new(
            PageOf(rows, isTrial: false),
            MoneyPage.Text(cells, ore, read.Lines, inEnglish, stamp),
            missing is null ? null : PageOf(missing, isTrial: true),
            MoneyPage.VerdictOf(cells, ore, read.Lines, inEnglish, stamp),
            inEnglish.Count == 0);

        string PageOf(LedgerRows of, bool isTrial)
        {
            var (roundOfCells, roundOfOre, reasons) = Judge(of, read, run, MoneyWords.Swedish);
            return MoneyPage.Html(roundOfCells, roundOfOre, read.Lines, reasons, stamp, isTrial);
        }
    }

    // The things and papers are counted from the same rows: each that was made is with one holder, and there by its bookings.
    private static (MoneyRound Cells, MoneyRound Ore, IReadOnlyList<string> Reasons) Judge(LedgerRows rows, DiaryRead diary, MoneyRun run, string language)
    {
        var (cells, ore) = (MoneyRound.Of(rows, LedgerAssets.Cells), MoneyRound.Of(rows, LedgerAssets.Ore));
        var counts = LedgerCounts.Count(rows.Entries, rows.Transfers, rows.Balances, duplicates: 0, refused: 0);
        var rest = LedgerCounts.Count(
            [.. rows.Entries.Where(e => IsRest(e.Asset))], [.. rows.Transfers.Where(t => IsRest(t.Asset))], [.. rows.Balances.Where(b => IsRest(b.Asset))], duplicates: 0, refused: 0);
        var notes = new MoneyNotes
        {
            Unreadable = diary.Unreadable,
            Twice = diary.Twice,
            Faults = run.Faults,
            ThingsThrownAway = counts.ThingsThrownAway,
            PapersAstray = PapersAstray(rows),
            ThingBookingsOff = rest.OneSided,
            ThingsOffTheirPlaces = rest.BalancesDiffer + rest.OutOfBounds > 0,

            // LedgerCounts.BurnHolds asks three things. That the whole holds is asked of the round, and that nothing but things is
            // charged and burned from is asked of the ways (MoneyGates): each is said there, with who it is. What the things hold is
            // left for here, and it is not said when the round is off, which names the one who misses it.
            ChargeOff = counts.ChargeInNothing > 0 || (cells.Holds && !counts.Flow.ThingsHold),
        };
        return (cells, ore, MoneyVerdict.Reasons(cells, ore, counts.ThingsInTwoPlaces + counts.ThingsNowhere, diary.Lines, run.IsAlone, notes, language));
    }

    private static bool IsRest(string asset) => asset is not (LedgerAssets.Cells or LedgerAssets.Ore);

    // A paper is on the board, with its taker, or done with: then it is in a sink, and that is a place too.
    private static int PapersAstray(LedgerRows rows) => rows.Transfers.Where(t => LedgerAssets.IsPaper(t.Asset)).Select(t => t.Asset).Distinct(StringComparer.Ordinal)
        .Count(paper => rows.Balances.Where(b => b.Asset == paper && b.Balance > 0 && !b.Account.StartsWith("source:", StringComparison.Ordinal)).Sum(b => b.Balance) != 1);
}
