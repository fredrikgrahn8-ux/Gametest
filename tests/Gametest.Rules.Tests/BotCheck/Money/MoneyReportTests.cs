using Gametest.Rules.BotCheck;
using Gametest.Rules.BotCheck.Money;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.Tests.BotCheck.Money;

// The files made of an evening: the page, its text, the page that shows a missing cell, and the verdict.
public class MoneyReportTests
{
    private static readonly string[] Written = [.. MoneyRows.Diary.Select(Diary.Line)];

    [Fact]
    public void AGreenEveningsFiles()
    {
        var report = Of(MoneyRows.Evening, Written);

        Assert.True(report.IsGreen);
        Assert.Equal("THE SUM HOLDS.\n", report.Verdict);
        Assert.Contains("Summan stämmer.", report.Page, StringComparison.Ordinal);
        Assert.Contains("Pull request 151", report.Page, StringComparison.Ordinal);
        Assert.StartsWith("THE SUM HOLDS.", report.Text, StringComparison.Ordinal);

        // The world's start is the first booking, three seconds before the bots were let in on the test's server.
        Assert.Contains($"took {(int)(MoneyRows.Evening.BookedAt.Values.Max() - MoneyRows.Evening.BookedAt.Values.Min()).TotalMinutes} min", report.Text, StringComparison.Ordinal);
    }

    // It is the same page of the same evening, and nothing is taken from the evening's own rows.
    [Fact]
    public void ThePageThatShowsAMissingCell()
    {
        var before = MoneyRows.Evening.Balances.ToList();

        var report = Of(MoneyRows.Evening, Written);

        Assert.Contains("Så här ser sidan ut när en cell saknas. Det här är ett prov.", report.Missing!, StringComparison.Ordinal);
        Assert.Contains("Summan stämmer inte: 1,000 cell saknas, hos spelare 1.", report.Missing!, StringComparison.Ordinal);
        Assert.DoesNotContain("Det här är ett prov", report.Page, StringComparison.Ordinal);
        Assert.Equal(before, MoneyRows.Evening.Balances);
    }

    [Fact]
    public void ARedEveningsVerdictHasItsReasons()
    {
        var report = Of(MoneyRows.Evening.Stored("player:1", -1_000), Written);

        Assert.False(report.IsGreen);
        Assert.Equal("THE SUM DOES NOT HOLD.\nThe sum does not hold: 1.000 cell is missing, at player 1.\n", report.Verdict);
        Assert.Contains("1.000 cell is missing, at player 1.", report.Text, StringComparison.Ordinal);
        Assert.Contains("1,000 cell saknas, hos spelare 1.", report.Page, StringComparison.Ordinal);
    }

    // The page is still made of what can be read, and the evening is not called green.
    [Fact]
    public void ADiaryWithALineThatCannotBeReadIsSaidOnThePageAndIsRed()
    {
        var report = Of(MoneyRows.Evening, [.. Written, "{\"day\":2,\"bot\":1,\"pla" + Written[0]]);

        Assert.False(report.IsGreen);
        Assert.Contains("Rad 3 i bottarnas dagbok går inte att läsa", report.Page, StringComparison.Ordinal);
        Assert.Contains("1 av 1 kom hem", report.Page, StringComparison.Ordinal);
        Assert.StartsWith("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\n", report.Verdict, StringComparison.Ordinal);
    }

    [Fact]
    public void AThingThatIsNowhereIsFoundInTheLedger()
    {
        var rows = MoneyRows.Evening;
        rows = rows with { Balances = [.. rows.Balances.Where(b => b.Asset != "crate-100011")] };

        Assert.Contains("1 thing is in two places or nowhere.", Of(rows, Written).Verdict, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutADiaryThePageIsStillMade()
    {
        var report = Of(MoneyRows.Evening, []);

        Assert.False(report.IsGreen);
        Assert.Contains("Ingen expedition påbörjades.", report.Page, StringComparison.Ordinal);
    }

    // With no player who has a cell it is taken where there is one; with none anywhere there is nothing to show.
    [Fact]
    public void TheMissingCellIsTakenWhereThereIsOne()
    {
        var rows = MoneyRows.Evening with { Balances = [new("actor:buyer", 20_000), new("order:1", 48_000), new("player:1", 999), new("source:x", 5_000)] };

        Assert.Equal(new LedgerBalanceRow("actor:buyer", 19_000), rows.WithACellTaken()!.Balances[0]);
        Assert.Null((rows with { Balances = [new("player:1", 999)] }).WithACellTaken());
        Assert.Null(Of(MoneyRows.Of([]), Written).Missing);
    }

    private static MoneyReport Of(LedgerRows rows, IEnumerable<string> diary) =>
        MoneyReport.Of(rows, diary, alone: false, new BuildStamp("b7cc456b", 151), rows.BookedAt.Values.DefaultIfEmpty(MoneyRows.T).Max());
}
