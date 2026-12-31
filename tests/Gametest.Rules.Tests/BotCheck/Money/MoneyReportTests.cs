using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.BotCheck;
using Gametest.Rules.BotCheck.Money;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Ledger;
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

    // The ledger takes each of these, both its sides are there and the sum holds: only who gave and who got it is wrong.
    [Theory]
    [InlineData(
        "source:world-capital", "player:1", 48_000, "delivered on the order", LedgerAssets.Cells,
        "Something is booked as \"Delivered on the order\" but went another way: 48.000 cells from nowhere (source:world-capital) to player 1.",
        "Något är bokfört som ”Lämnat på uppdraget” men gick en annan väg: 48,000 celler från ingenstans (source:world-capital) till spelare 1.",
        "<td>”Lämnat på uppdraget”, men till spelare 1</td><td>48,000</td>")]
    [InlineData(
        "player:1", "sink:burned", 1_000, "burned", LedgerAssets.Cells,
        "Something is booked as \"The lamps on the way home\" but went another way: 1.000 cell from player 1 to nowhere (sink:burned).",
        "Något är bokfört som ”Lamporna på vägen hem” men gick en annan väg: 1,000 cell från spelare 1 till ingenstans (sink:burned).",
        "<td>”Lamporna på vägen hem”, men från spelare 1</td><td>1,000</td>")]
    [InlineData(
        "player:1", "sink:lost", 2_000, "handed in at the bank", LedgerAssets.Cells,
        "Something is booked as \"Handed in at the bank\" but went another way: 2.000 cells from player 1 to nowhere (sink:lost).",
        "Något är bokfört som ”Inlämnat på banken” men gick en annan väg: 2,000 celler från spelare 1 till ingenstans (sink:lost).",
        "<td>”Inlämnat på banken”, men från spelare 1</td><td>2,000</td>")]
    [InlineData(
        "source:world-ore", "player:1", 5, "world filled", LedgerAssets.Ore,
        "Something is booked as \"Filled into the silo at the world's start\" but went another way: 5 ore from nowhere (source:world-ore) to player 1.",
        "Något är bokfört som ”Fyllt i silon när världen började” men gick en annan väg: 5 malm från ingenstans (source:world-ore) till spelare 1.",
        "<td>”Fyllt i silon när världen började”, från ingenstans (source:world-ore) till spelare 1</td><td>5 malm</td>")]
    public void AKnownReasonBetweenTheWrongTwoIsRed(string from, string to, long amount, string reason, string asset, string english, string swedish, string row)
    {
        var report = Of(MoneyRows.Evening.Booked(new BookRequest("astray-1", from, to, amount, reason, asset)), Written);

        Assert.False(report.IsGreen);
        Assert.Equal($"THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\n{english}\n", report.Verdict);
        Assert.Contains($"<li>{swedish}</li>", report.Page, StringComparison.Ordinal);
        Assert.Contains(row, report.Page, StringComparison.Ordinal);
    }

    // The same money once more, under a key of its own.
    [Fact]
    public void WhatComesInOnceAndIsBookedTwiceIsRed()
    {
        var report = Of(MoneyRows.Evening.Booked(OutpostBookings.BuyersTreasury() with { Key = "capital-buyer-2" }), Written);

        Assert.False(report.IsGreen);
        Assert.Equal("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\n\"The buyer's purse\" is booked 2 times to the buyer, 40.000 cells in all: it should be once.\n", report.Verdict);
        Assert.Contains("<li>”Köparens kassa” är bokfört 2 gånger till köparen, 40,000 celler tillsammans: det ska ske en gång.</li>", report.Page, StringComparison.Ordinal);
    }

    [Fact]
    public void ChargeInAThingThatWasNeverMadeIsRed()
    {
        var report = Of(MoneyRows.Evening.Booked(ThingBookings.Charge(4_242, 1_000)), Written);

        Assert.False(report.IsGreen);
        Assert.Equal("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\nThe charge in the things does not add up.\n", report.Verdict);
        Assert.Contains("<li>Laddningen i sakerna går inte ihop.</li>", report.Page, StringComparison.Ordinal);
    }

    // A player may throw away what it has, and no bot does: the sum holds, and a thing, its charge or some ore is gone.
    [Fact]
    public void WhatIsThrownAwayIsRed()
    {
        var evening = MoneyRows.Evening;
        var (pack, wh) = evening.Balances.Where(b => b is { Account: "player:1", Balance: 1 } && LedgerAssets.IsThing(b.Asset)).Select(b => int.Parse(b.Asset["crate-".Length..], CultureInfo.InvariantCulture))
            .Select(id => (Thing: id, Wh: (int)evening.Balances.Where(b => b.Account == LedgerAccount.Thing(id) && b.Asset == LedgerAssets.Cells).Sum(b => b.Balance))).Single(t => t.Wh > 0);

        var report = Of(evening.Booked(BoxBookings.ThrowAway(1, pack, wh, new(1, 10), 1)).Booked(BoxBookings.ThrowOreAway(2, 23, new(1, 10), 1)), Written);

        Assert.False(report.IsGreen);
        Assert.Equal(
            string.Create(CultureInfo.InvariantCulture, $"THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\n1 thing was thrown away, which no bot does.\n{wh / 1000m:0.000} cells were thrown away, which no bot does.\n23 ore was thrown away, which no bot does.\n"),
            report.Verdict);
        Assert.Contains("<li>1 sak slängdes, och det gör ingen bott.</li>", report.Page, StringComparison.Ordinal);
        Assert.Contains("<li>23 malm slängdes, och det gör ingen bott.</li>", report.Page, StringComparison.Ordinal);
    }

    // A tool holds no charge: with it goes nothing that any sum counts.
    [Fact]
    public void AToolThrownAwayIsRedThoughNoSumMissesIt()
    {
        var tool = MoneyRows.Evening.Balances.Where(b => b is { Account: "player:1", Balance: 1 } && LedgerAssets.IsThing(b.Asset)).Select(b => int.Parse(b.Asset["crate-".Length..], CultureInfo.InvariantCulture))
            .Single(id => Locker.RecipeOf(id) == GearThings.TestTool);

        var report = Of(MoneyRows.Evening.Booked(BoxBookings.ThrowAway(1, tool, 0, new(1, 10), 1)), Written);

        Assert.Equal("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\n1 thing was thrown away, which no bot does.\n", report.Verdict);
    }

    // It moves what a thing holds by a booking that moves no charge.
    [Fact]
    public void ChargeThatLeavesAThingByNoWayOfItsOwnIsRed()
    {
        var thing = MoneyRows.Evening.Balances.First(b => b is { Asset: LedgerAssets.Cells, Balance: >= 100 } && b.Account.StartsWith("thing:", StringComparison.Ordinal)).Account;

        var report = Of(MoneyRows.Evening.Booked(new BookRequest("astray-1", thing, "player:1", 100, "sold at the counter")), Written);

        Assert.False(report.IsGreen);
        Assert.Equal("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.\nThe charge in the things does not add up.\n", report.Verdict);
    }

    // A missing cell is told of once, and at the one who misses it, also when that is a thing.
    [Fact]
    public void ACellMissingInAThingIsNotToldOfTwice()
    {
        var thing = MoneyRows.Evening.Balances.First(b => b is { Asset: LedgerAssets.Cells, Balance: >= 100 } && b.Account.StartsWith("thing:", StringComparison.Ordinal)).Account;

        Assert.Equal(2, Of(MoneyRows.Evening.Stored(thing, -100), Written).Verdict.Trim().Split('\n').Length);
    }

    private static MoneyReport Of(LedgerRows rows, IEnumerable<string> diary, MoneyRun? run = null) =>
        MoneyReport.Of(rows, diary, run ?? Run, new BuildStamp("b7cc456b", 151), rows.BookedAt.Values.DefaultIfEmpty(MoneyRows.T).Max());
}
