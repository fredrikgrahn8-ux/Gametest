using Gametest.Rules.BotCheck;
using Gametest.Rules.BotCheck.Money;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.BotCheck.Trades;

namespace Gametest.Rules.Tests.BotCheck.Money;

// The files made of an evening: the page, its text, the page that shows a missing cell, and the verdict.
public class MoneyReportTests
{
    private static readonly string[] Written = [.. MoneyRows.Diary.Select(Diary.Line)];
    private static readonly MoneyRun Run = new(false, false, []);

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
        Assert.Contains("1 av 1 kom hem med betalt", report.Page, StringComparison.Ordinal);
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

    // Whatever the one who ran the evening saw go wrong, the page does not stay green.
    [Fact]
    public void AFaultAroundTheEveningIsOnThePage()
    {
        foreach (var fault in Enum.GetValues<MoneyFault>())
        {
            var report = Of(MoneyRows.Evening, Written, Run with { Faults = [fault] });

            Assert.False(report.IsGreen);
            Assert.Contains("<header class=\"bad\">", report.Page, StringComparison.Ordinal);
            Assert.Contains("<ul class=\"reasons\"><li>", report.Page, StringComparison.Ordinal);
            Assert.Equal(2, report.Verdict.Trim().Split('\n').Length);
        }
    }

    [Fact]
    public void AnEveningPlayedTwiceIsRedAndTheFirstIsShown()
    {
        string[] lost = [.. MoneyRows.Diary.Select(l => Diary.Line(l with { End = EndReason.Lost, Leg = Leg.Home }))];

        var report = Of(MoneyRows.Evening, [.. lost, .. Written]);

        Assert.False(report.IsGreen);
        Assert.Contains("Kväll 1 står mer än en gång i bottarnas dagbok", report.Page, StringComparison.Ordinal);
        Assert.Contains("0 av 1 kom hem med betalt", report.Page, StringComparison.Ordinal);
    }

    // A second cell would be missing on the page that is to show one.
    [Fact]
    public void ATamperedEveningSaysSoAndHasNoTrialPageBesideIt()
    {
        var report = Of(MoneyRows.Evening.Stored("player:1", -1_000), Written, Run with { IsTampered = true });

        Assert.Contains("Det här är ett prov: 1,000 cell togs ur kassaboken", report.Page, StringComparison.Ordinal);
        Assert.StartsWith("THE SUM DOES NOT HOLD.", report.Text, StringComparison.Ordinal);
        Assert.Contains("A TRIAL:", report.Text, StringComparison.Ordinal);
        Assert.Null(report.Missing);
    }

    [Fact]
    public void OneAloneIsSaidToBeAlone()
    {
        var report = Of(MoneyRows.Evening, Written, Run with { IsAlone = true });

        Assert.Contains("En bott skickades ensam", report.Page, StringComparison.Ordinal);
        Assert.DoesNotContain("En bott skickades ensam", Of(MoneyRows.Evening, Written).Page, StringComparison.Ordinal);
    }

    // One bot alone on the test's server, as its own seat writes the diary and the ledger books: it finds that the lift takes
    // two, and that is no fault.
    [Fact]
    public void AnEveningPlayedAloneIsGreenAndSaysThatOneCannotLift()
    {
        var trade = new SiloTrade(Part.Taker, Habits.Week[0], alone: true);
        var world = new TradeWorld(trade);
        var began = world.Now;
        world.RunUntil(() => trade.Ended is not null, TimeSpan.FromMinutes(21));
        var line = new DiaryLine(
            1, 1, 1, trade.Name, Part.Taker, Habits.Week[0].Way, began, world.Now, trade.Ended!.Reason, trade.Ended.Leg, trade.Ended.Detail,
            trade.OreLifted, trade.OreDelivered, trade.OreSold, 0, world.Window(1).Bag!.CellsWh, world.Window(1).Heard, world.Window(1).PutBacks);
        world.Run(TimeSpan.FromSeconds(3));

        var report = Of(world.Rows, [Diary.Line(line)], Run with { IsAlone = true });

        Assert.Equal("THE SUM HOLDS.\n", report.Verdict);
        Assert.True(report.IsGreen);
        Assert.Contains("En bott skickades ensam", report.Page, StringComparison.Ordinal);
        Assert.Contains("0 av 1 kom hem med betalt", report.Page, StringComparison.Ordinal);
        Assert.Contains(
            "Spelare 1 stod vid lyftet, som kräver två, fick ingen hjälp inom 2 minuter och gick hem utan malm.", report.Page, StringComparison.Ordinal);
        Assert.Contains("Det var väntat: en ensam bott kan inte lyfta.", report.Page, StringComparison.Ordinal);
        Assert.Contains("<td>Köparens kassa</td><td>20,000</td>", report.Page, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTimeOnThePageIsTheOwnersWhereverItIsMade()
    {
        var report = MoneyReport.Of(MoneyRows.Evening, Written, Run, new BuildStamp("b7cc456b", 151), new(2026, 12, 26, 18, 42, 0, TimeSpan.Zero));

        Assert.Contains("26 december 2026 klockan 19.42", report.Page, StringComparison.Ordinal);
        Assert.Contains("26 December 2026, 19:42 Swedish time", report.Text, StringComparison.Ordinal);
    }

    // The ledger's things and papers: a balance that is not what was booked, a booking with one side, and a paper in two hands.
    [Fact]
    public void AThingWhoseBalanceIsNotWhatWasBookedIsRed()
    {
        var rows = MoneyRows.Evening;
        rows = rows with { Balances = [.. rows.Balances.Select(b => b is { Asset: "crate-100011", Balance: 1 } ? b with { Balance = 2 } : b)] };

        Assert.Equal("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\nThings are not where the bookings say.\n", Of(rows, Written).Verdict);
    }

    [Fact]
    public void ABookingOfAThingWithOneSideIsRed()
    {
        var rows = MoneyRows.Evening;
        var lost = rows.Entries.First(e => e is { Asset: "crate-100011", Amount: < 0 });

        Assert.Contains("1 booking of things does not balance.", Of(rows with { Entries = [.. rows.Entries.Where(e => e != lost)] }, Written).Verdict, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOrdersPaperInTwoHandsIsRed()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("hang-order-again", "source:world-written", "player:2", 1, "hung up on the board", "order-1"));

        Assert.Equal("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\n1 paper of an order is in two places or nowhere.\n", Of(rows, Written).Verdict);

        rows = MoneyRows.Evening;
        rows = rows with { Balances = [.. rows.Balances.Where(b => b.Asset != "order-1")] };
        Assert.Contains("1 paper of an order is in two places or nowhere.", Of(rows, Written).Verdict, StringComparison.Ordinal);
    }

    private static MoneyReport Of(LedgerRows rows, IEnumerable<string> diary, MoneyRun? run = null) =>
        MoneyReport.Of(rows, diary, run ?? Run, new BuildStamp("b7cc456b", 151), rows.BookedAt.Values.DefaultIfEmpty(MoneyRows.T).Max());
}
