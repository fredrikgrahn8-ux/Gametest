using Gametest.Logic.Ledger;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>What is written of the bots' evenings, each the whole of a file.</summary>
/// <param name="Page">The owner's page.</param>
/// <param name="Text">The same as text.</param>
/// <param name="Missing">The page as it looks when a cell is missing, from a copy of the rows; null when no one had a cell to take.</param>
/// <param name="Verdict">The verdict and its reasons, in English.</param>
/// <param name="IsGreen">Whether there are no reasons.</param>
public sealed record MoneyReport(string Page, string Text, string? Missing, string Verdict, bool IsGreen)
{
    /// <summary>Makes the report.</summary>
    /// <param name="rows">The ledger's tables.</param>
    /// <param name="diary">The lines of the bots' diary.</param>
    /// <param name="alone">Whether one bot went alone.</param>
    /// <param name="build">What the program was built from.</param>
    /// <param name="now">The time, as it is to be shown.</param>
    /// <returns>The report.</returns>
    public static MoneyReport Of(LedgerRows rows, IEnumerable<string> diary, bool alone, BuildStamp build, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(build);
        var read = Diary.Read(diary);
        var stamp = new PageStamp(
            build.PullRequest ?? 0,
            build.Commit,
            now,
            now - rows.BookedAt.Values.DefaultIfEmpty(now).Min(),
            read.Lines.Select(l => l.Day).Distinct().Count());
        var (cells, ore, inEnglish) = Judge(rows, read, alone, MoneyWords.English);
        var missing = rows.WithACellTaken();
        return new(
            PageOf(rows, isTrial: false),
            MoneyPage.Text(cells, ore, read.Lines, inEnglish, stamp),
            missing is null ? null : PageOf(missing, isTrial: true),
            MoneyPage.VerdictOf(cells, ore, read.Lines, inEnglish, stamp),
            inEnglish.Count == 0);

        string PageOf(LedgerRows of, bool isTrial)
        {
            var (roundOfCells, roundOfOre, reasons) = Judge(of, read, alone, MoneyWords.Swedish);
            return MoneyPage.Html(roundOfCells, roundOfOre, read.Lines, reasons, stamp, isTrial);
        }
    }

    // The things are counted from the same rows: each that was made is with one holder.
    private static (MoneyRound Cells, MoneyRound Ore, IReadOnlyList<string> Reasons) Judge(LedgerRows rows, DiaryRead diary, bool alone, string language)
    {
        var (cells, ore) = (MoneyRound.Of(rows, LedgerAssets.Cells), MoneyRound.Of(rows, LedgerAssets.Ore));
        var counts = LedgerCounts.Count(rows.Entries, rows.Transfers, rows.Balances, duplicates: 0, refused: 0);
        return (cells, ore, MoneyVerdict.Reasons(cells, ore, counts.ThingsInTwoPlaces + counts.ThingsNowhere, diary.Lines, alone, diary.Unreadable, language));
    }
}
