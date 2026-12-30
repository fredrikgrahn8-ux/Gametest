using Gametest.Logic.Ledger;
using Gametest.Rules.BotCheck.Money;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck.Money;

// What makes an evening red, in words, and what does not.
public class MoneyVerdictTests
{
    private static readonly DiaryLine Taker = MoneyRows.Diary[0];
    private static readonly DiaryLine Helper = MoneyRows.Diary[1];
    private static readonly DiaryLine NoHand = Taker with { End = EndReason.NoSecondHand, Leg = Leg.Work, Detail = "it waited 120 s at the lift, and no one lifted with it", OreLifted = 0, OreDelivered = 0, WhAfter = 0 };

    // The ledger when nothing was sold or delivered.
    private static readonly LedgerRows Unpaid = MoneyRows.Evening.Without(IsPay);

    // The ledger when only the first player delivered.
    private static readonly LedgerRows OnlyTaker = MoneyRows.Evening.Without(k => IsPay(k) && !k.StartsWith("deliver-1-1-", StringComparison.Ordinal));

    [Fact]
    public void AnEveningThatAddsUpAndIsPaidHasNoReasons()
    {
        Assert.Empty(ReasonsOf(MoneyRows.Evening, MoneyRows.Diary));
        Assert.Empty(ReasonsOf(MoneyRows.Evening, MoneyRows.Diary, "sv"));
    }

    [Theory]
    [InlineData(-1_000, "en", "The sum does not hold: 1.000 cell is missing, at player 1.")]
    [InlineData(1_000, "en", "The sum does not hold: 1.000 cell too many, at player 1.")]
    [InlineData(-2_500, "en", "The sum does not hold: 2.500 cells are missing, at player 1.")]
    [InlineData(-1_000, "sv", "Summan stämmer inte: 1,000 cell saknas, hos spelare 1.")]
    [InlineData(1_000, "sv", "Summan stämmer inte: 1,000 cell för mycket, hos spelare 1.")]
    [InlineData(-2_500, "sv", "Summan stämmer inte: 2,500 celler saknas, hos spelare 1.")]
    public void WhatIsMissingOrTooManyIsNamedWithItsHolder(long more, string language, string reason) =>
        Assert.Equal([reason], ReasonsOf(MoneyRows.Evening.Stored("player:1", more), MoneyRows.Diary, language));

    [Fact]
    public void TwoFaultsThatHideEachOtherAreBothNamed()
    {
        var rows = MoneyRows.Evening.Stored("player:1", -1_000).Stored("actor:buyer", 1_000);

        Assert.Equal(
            ["The whole adds up, but not account by account: 1.000 cell too many at the buyer; 1.000 cell is missing at player 1."],
            ReasonsOf(rows, MoneyRows.Diary));
        Assert.Equal(
            ["Helheten går ihop, men inte konto för konto: 1,000 cell för mycket hos köparen; 1,000 cell saknas hos spelare 1."],
            ReasonsOf(rows, MoneyRows.Diary, "sv"));
    }

    [Fact]
    public void TwoFaultsThatDoNotHideEachOtherAreNamedEachForItself() => Assert.Equal(
        ["The sum does not hold: 1.000 cell is missing. Account by account: 3.000 cells are missing at player 1; 2.000 cells too many at player 2."],
        ReasonsOf(MoneyRows.Evening.Stored("player:1", -3_000).Stored("player:2", 2_000), MoneyRows.Diary));

    // The entry of the pay is gone and the balance follows it: no account differs, but the booking has one side, and a cell is gone.
    [Fact]
    public void ACellThatNoAccountMissesIsFoundByItsBooking()
    {
        var rows = MoneyRows.Evening;
        var lost = rows.Entries.Last(e => e is { Account: "player:2", Asset: "cells" });
        rows = (rows with { Entries = [.. rows.Entries.Where(e => e != lost)] }).Stored("player:2", -lost.Amount);

        var reasons = ReasonsOf(rows, MoneyRows.Diary);

        Assert.Equal(3, reasons.Count);
        Assert.StartsWith("The sum does not hold: ", reasons[0], StringComparison.Ordinal);
        Assert.EndsWith(" missing, and no account shows where.", reasons[0], StringComparison.Ordinal);
        Assert.Equal($"1 booking does not balance: {lost.Key}.", reasons[1]);

        // Its own window was told of that pay.
        Assert.StartsWith("Player 2's window showed 19.965 cells at the end, but the ledger has ", reasons[2], StringComparison.Ordinal);
    }

    [Fact]
    public void OreThatIsMissingIsNamedAsOre()
    {
        var rows = MoneyRows.Evening;
        rows = rows with { Balances = [.. rows.Balances.Select(b => b is { Account: "player:2", Asset: "ore" } ? b with { Balance = 20 } : b)] };

        Assert.Equal(["The sum does not hold: 3 ore is missing, at player 2."], ReasonsOf(rows, MoneyRows.Diary));
        Assert.Equal(["Summan stämmer inte: 3 malm saknas, hos spelare 2."], ReasonsOf(rows, MoneyRows.Diary, "sv"));
    }

    [Fact]
    public void AWayWithoutANameIsAReason()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("gift-1", "player:1", "player:2", 3_000, "gift"));

        Assert.Equal(["Something went a way that this page has no words for: gift, 3.000 cells to player 2."], ReasonsOf(rows, MoneyRows.Diary));
        Assert.Equal(["Något tog en väg som sidan inte har ord för: ”gift”, 3,000 celler till spelare 2."], ReasonsOf(rows, MoneyRows.Diary, "sv"));
    }

    [Fact]
    public void AnAccountWithoutANameIsAReason()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("sell-9", "player:1", "actor:smith", 3_000, "sold at the counter"));

        Assert.Equal(["Something lies where this page has no words for: actor:smith, 3.000 cells."], ReasonsOf(rows, MoneyRows.Diary));
    }

    [Theory]
    [InlineData(1, "en", "1 thing is in two places or nowhere.")]
    [InlineData(2, "en", "2 things are in two places or nowhere.")]
    [InlineData(1, "sv", "1 sak finns på två ställen eller ingenstans.")]
    [InlineData(2, "sv", "2 saker finns på två ställen eller ingenstans.")]
    public void AThingInTwoPlacesOrNowhereIsAReason(int astray, string language, string reason) =>
        Assert.Equal([reason], MoneyVerdict.Reasons(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), astray, MoneyRows.Diary, alone: false, language: language));

    [Fact]
    public void AnEveningWithNoEndIsBrokenOff()
    {
        IReadOnlyList<DiaryLine> diary = [Taker with { Ended = null, End = null, Leg = null }, Helper with { Ended = null, End = null, Leg = null }];

        Assert.Equal(["0 of 1 expeditions came home paid.", "Evening 1: broken off. Player 1 and player 2 have no ending in the diary."], ReasonsOf(MoneyRows.Evening, diary));
        Assert.Equal(["0 av 1 expeditioner kom hem med betalt.", "Kväll 1: avbruten. Spelare 1 och spelare 2 har inget slut i dagboken."], ReasonsOf(MoneyRows.Evening, diary, "sv"));
    }

    [Fact]
    public void OneThatDidNotComeHomePaidIsNotHidden()
    {
        IReadOnlyList<DiaryLine> diary = [NoHand, Helper with { Player = 0, End = EndReason.NotLetIn, Leg = Leg.Town }];

        Assert.Equal(
            [
                "0 of 1 expeditions came home paid.",
                "Evening 1: did not get all the way to its pay. Player 1 stood at the lift, which takes two, got no second hand within 2 minutes and went home without ore. Bot 2 was never let into the world.",
            ],
            ReasonsOf(Unpaid, diary));
        Assert.Equal(
            [
                "0 av 1 expeditioner kom hem med betalt.",
                "Kväll 1: gick inte hela vägen till betalning. Spelare 1 stod vid lyftet, som kräver två, fick ingen hjälp inom 2 minuter och gick hem utan malm. Bott 2 släpptes aldrig in i världen.",
            ],
            ReasonsOf(Unpaid, diary, "sv"));
    }

    [Fact]
    public void TheOthersEveningsAreStillCounted()
    {
        IReadOnlyList<DiaryLine> diary = [.. MoneyRows.Diary, Taker with { Day = 2, OreDelivered = 0 }, Helper with { Day = 2, End = EndReason.Lost, Leg = Leg.Home, OreDelivered = 0, OreSold = 0 }];

        Assert.Equal(
            ["1 of 2 expeditions came home paid.", "Evening 2: did not get all the way to its pay. Player 1 came home and got rid of its ore. Player 2 lost its connection to the server, on the way home."],
            ReasonsOf(MoneyRows.Evening, diary));
    }

    // The pay is what the ledger says, not what the ending is called.
    [Fact]
    public void AnEveningCalledPaidWithNoPayInTheLedgerIsRed()
    {
        Assert.Equal(["0 of 1 expeditions came home paid.", "Evening 1: the bots say that they were paid, but the ledger has no pay."], ReasonsOf(Unpaid, MoneyRows.Diary).TakeLast(2));
        Assert.Equal(["0 av 1 expeditioner kom hem med betalt.", "Kväll 1: bottarna säger att de fick betalt, men ingen betalning finns i kassaboken."], ReasonsOf(Unpaid, MoneyRows.Diary, "sv").TakeLast(2));
    }

    [Fact]
    public void OneOfTheTwoThatIsNotInTheDiaryIsMissed() =>
        Assert.Equal(
            ["The ledger has 500 ore delivered on the order by player 1, who is not in the diary.", "Evening 1: only one of the two is in the diary."],
            ReasonsOf(MoneyRows.Evening, [Helper]));

    [Fact]
    public void AloneTheLiftNeedsTwoAndThatIsNotAFault()
    {
        Assert.Empty(Alone(Unpaid, NoHand));
        Assert.Empty(Alone(OnlyTaker, Taker));
        foreach (var end in Enum.GetValues<EndReason>().Except([EndReason.NoSecondHand, EndReason.Paid]))
        {
            Assert.Equal(2, Alone(Unpaid, NoHand with { End = end }).Count);
        }

        Assert.Equal(2, Alone(Unpaid, NoHand with { End = null, Ended = null, Leg = null }).Count);
    }

    [Fact]
    public void NoExpeditionAtAllIsNotGreen()
    {
        Assert.Equal(["No expedition was begun."], ReasonsOf(MoneyRows.Evening, []));
        Assert.Equal(["Ingen expedition påbörjades."], ReasonsOf(MoneyRows.Evening, [], "sv"));
        Assert.Single(MoneyVerdict.Reasons(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), 0, [], alone: true));
    }

    [Fact]
    public void ALineOfTheDiaryThatCannotBeReadIsAReason()
    {
        Assert.Equal(
            ["Line 2 of the bots' diary cannot be read: an expedition may be missing here.", "Line 5 of the bots' diary cannot be read: an expedition may be missing here."],
            MoneyVerdict.Reasons(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), 0, MoneyRows.Diary, alone: false, new() { Unreadable = [2, 5] }));
        Assert.Equal(
            ["Rad 2 i bottarnas dagbok går inte att läsa: här kan en expedition saknas."],
            MoneyVerdict.Reasons(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), 0, MoneyRows.Diary, alone: false, new() { Unreadable = [2] }, "sv"));
    }

    // The ledger books what it is told to: that a purse is below 0 breaks no sum.
    [Fact]
    public void ABalanceBelowZeroIsAReason()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("capital-2", "actor:buyer", "player:2", 5_000, "starting capital"))
            .Booked(new BookRequest("fall-2", "player:2", "actor:foundry", 27, "left where its owner fell", LedgerAssets.Ore));

        Assert.Equal(["The buyer's purse is below zero: -4.965 cells.", "The ore at player 2 is below zero: -4 ore."], ReasonsOf(rows, MoneyRows.Diary));
        Assert.Equal(["Köparens kassa är under noll: \u22124,965 celler.", "Malmen hos spelare 2 är under noll: \u22124 malm."], ReasonsOf(rows, MoneyRows.Diary, "sv"));
    }

    [Theory]
    [InlineData("player:1", "sv", "Spelare 1:s kassa är under noll: \u22121,000 cell.")]
    [InlineData("player:1", "en", "Player 1's purse is below zero: -1.000 cell.")]
    [InlineData("order:1", "sv", "Pengarna för uppdraget är under noll: \u22121,000 cell.")]
    [InlineData("actor:foundry", "sv", "Gjuteriets kassa är under noll: \u22121,000 cell.")]
    [InlineData("sink:burned", "sv", "sink:burned har gett tillbaka mer än det tog: 1,000 cell.")]
    [InlineData("sink:burned", "en", "sink:burned has given back more than it took: 1.000 cell.")]
    public void EachThatCanBeBelowZeroIsNamed(string account, string language, string reason)
    {
        var rows = MoneyRows.Of([(new BookRequest("a", account, "player:2", 1_000, "starting kit"), MoneyRows.T), (new BookRequest("b", "source:starting-kit", "player:3", 1, "starting kit"), MoneyRows.T)]);

        Assert.Contains(reason, ReasonsOf(rows, [NoHand], language));
    }

    [Fact]
    public void ASourceAboveZeroIsAReason()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("x-1", "player:1", "source:gifts", 5_000, "starting kit"));

        Assert.Equal(
            [
                "Something is booked as \"The bots' cell packs\" but went another way: 5.000 cells from player 1 to nowhere (source:gifts).",
                "source:gifts has got back more than it gave: 5.000 cells.",
            ],
            ReasonsOf(rows, MoneyRows.Diary));
        Assert.Equal(
            [
                "Något är bokfört som ”Bottarnas cellpack” men gick en annan väg: 5,000 celler från spelare 1 till ingenstans (source:gifts).",
                "source:gifts har fått tillbaka mer än den gav: 5,000 celler.",
            ],
            ReasonsOf(rows, MoneyRows.Diary, "sv"));
    }

    // The bot was told that it sold, and the ledger has no such sale, though the other's pay is there.
    [Fact]
    public void ASaleTheLedgerDoesNotHaveIsAReason()
    {
        var rows = MoneyRows.Evening.Without(k => k.StartsWith("sell-2-", StringComparison.Ordinal));

        Assert.Equal(
            ["Player 2 was told of 377 ore sold to the buyer, but the ledger has 0.", "Player 2's window showed 19.965 cells at the end, but the ledger has 0.000."],
            ReasonsOf(rows, MoneyRows.Diary));
        Assert.Equal(
            ["Spelare 2 fick besked om 377 malm såld till köparen, men kassaboken har 0.", "Spelare 2:s fönster visade 19,965 celler när kvällen var slut, men kassaboken har 0,000."],
            ReasonsOf(rows, MoneyRows.Diary, "sv"));
        Assert.Contains(ReasonsOf(rows, [Taker, Helper with { End = EndReason.Lost }]), r => r.Contains("377", StringComparison.Ordinal));
    }

    [Fact]
    public void ADeliveryTheLedgerDoesNotHaveIsAReason() => Assert.Equal(
        ["Spelare 1 fick besked om 600 malm lämnad på uppdraget, men kassaboken har 500."],
        ReasonsOf(MoneyRows.Evening, [Taker with { OreDelivered = 600 }, Helper], "sv"));

    // One's too much does not make up for the other's too little.
    [Fact]
    public void TheOreIsComparedPlayerByPlayer() => Assert.Equal(
        ["Player 1 was told of 600 ore delivered on the order, but the ledger has 500.", "Player 2 was told of 0 ore delivered on the order, but the ledger has 100."],
        ReasonsOf(MoneyRows.Evening, [Taker with { OreDelivered = 600 }, Helper with { OreDelivered = 0 }]));

    // The answer to the last press may never have come to one that was lost or broken off. To any other it did.
    [Fact]
    public void MoreInTheLedgerIsNoReasonOfItsOwnForOneThatWasLostOrBrokenOff()
    {
        Assert.Equal(["Player 2 was told of 300 ore sold to the buyer, but the ledger has 377."], ReasonsOf(MoneyRows.Evening, [Taker, Helper with { OreSold = 300 }]));
        foreach (var end in new EndReason?[] { EndReason.Lost, null })
        {
            Assert.DoesNotContain(ReasonsOf(MoneyRows.Evening, [Taker, Helper with { OreSold = 300, End = end, Leg = null }]), r => r.Contains("was told of", StringComparison.Ordinal));
        }
    }

    // What the window was told, against what is booked. Less is no fault: the other may deliver after this one is done.
    [Fact]
    public void AWindowThatShowedMoreCellsThanTheLedgerHasIsAReason()
    {
        Assert.Equal(
            ["Player 1's window showed 60.000 cells at the end, but the ledger has 48.000."],
            ReasonsOf(MoneyRows.Evening, [Taker with { WhAfter = 60_000 }, Helper]));
        Assert.Equal(
            ["Spelare 1:s fönster visade 60,000 celler när kvällen var slut, men kassaboken har 48,000."],
            ReasonsOf(MoneyRows.Evening, [Taker with { WhAfter = 60_000 }, Helper], "sv"));
        Assert.Empty(ReasonsOf(MoneyRows.Evening, [Taker with { WhAfter = 48_000 }, Helper]));
    }

    // Each evening's window is an evening's: what counts is the last it saw. And a cell taken from the balance is told of once.
    [Fact]
    public void TheLastWindowIsHeldAgainstWhatWasBooked()
    {
        IReadOnlyList<DiaryLine> diary = [Taker with { WhAfter = 60_000 }, Helper, Taker with { Day = 2, OreDelivered = 0, WhAfter = 48_000 }, Helper with { Day = 2, OreDelivered = 0, OreSold = 0 }];

        Assert.Empty(ReasonsOf(MoneyRows.Evening, diary));
        Assert.Single(ReasonsOf(MoneyRows.Evening.Stored("player:1", -1_000), [Taker with { WhAfter = 48_000 }, Helper]));
    }

    [Theory]
    [InlineData(MoneyFault.SentPast, "Från bottarna skickades mer än de själva hade bestämt: kvällen går inte att lita på.", "More was sent from the bots than they had decided themselves: the evening is not to be trusted.")]
    [InlineData(MoneyFault.Stopped, "Bottarnas program slutade inte som det ska: det stannade eller fick stoppas.", "The bots' program did not end as it should: it broke down or had to be stopped.")]
    [InlineData(MoneyFault.NotStill, "Kassaboken stod inte stilla när den lästes, eller gick inte att fråga: något kan fattas här.", "The ledger did not stand still when it was read, or could not be asked: something may be missing here.")]
    [InlineData(MoneyFault.NothingTaken, "En cell skulle tas som prov, men ingen hade någon: provet visar ingenting.", "A cell was to be taken as a trial, but no one had one: the trial shows nothing.")]
    public void WhatWentWrongAroundTheEveningIsAReason(MoneyFault fault, string swedish, string english)
    {
        Assert.Equal([swedish], With(new() { Faults = [fault] }, "sv"));
        Assert.Equal([english], With(new() { Faults = [fault] }, "en"));
    }

    [Fact]
    public void EveryFaultHasItsWords() => Assert.Equal(
        Enum.GetValues<MoneyFault>().Length,
        With(new() { Faults = Enum.GetValues<MoneyFault>() }, "sv").Distinct(StringComparer.Ordinal).Count());

    [Fact]
    public void AnEveningThatIsTwiceInTheDiaryIsAReason()
    {
        Assert.Equal(["Kväll 1 står mer än en gång i bottarnas dagbok: bara den första visas."], With(new() { Twice = [1] }, "sv"));
        Assert.Equal(["Evening 1 is more than once in the bots' diary: only the first is shown."], With(new() { Twice = [1] }, "en"));
    }

    [Fact]
    public void ThingsThatAreNotBookedAsTheyShouldAreReasons()
    {
        Assert.Equal(
            ["1 papper för ett uppdrag finns på två ställen eller ingenstans.", "1 bokning av saker går inte ihop.", "Saker ligger inte där bokningarna säger."],
            With(new() { PapersAstray = 1, ThingBookingsOff = 1, ThingsOffTheirPlaces = true }, "sv"));
        Assert.Equal(
            ["2 papers of orders are in two places or nowhere.", "2 bookings of things do not balance.", "Things are not where the bookings say."],
            With(new() { PapersAstray = 2, ThingBookingsOff = 2, ThingsOffTheirPlaces = true }, "en"));
    }

    // One alone that finds no second hand is no fault, but then the world it went out in was there.
    [Fact]
    public void ALedgerThatNoCellsCameIntoIsAReason()
    {
        var empty = MoneyRows.Of([]);

        Assert.Equal(["No cells came in: the ledger is empty, or the world never started."], Alone(empty, NoHand));
        Assert.Contains("Inga celler kom in: kassaboken är tom, eller så började världen aldrig.", ReasonsOf(empty, [NoHand], "sv"));
    }

    // Two of the endings are set at home, and it is not said that the bot did not come there.
    [Theory]
    [InlineData(EndReason.NoSecondHand, "sv", " och gick hem utan malm.")]
    [InlineData(EndReason.WorkStopped, "sv", "fick inte arbetet vid silon att gå vidare och gick hem utan malm.")]
    [InlineData(EndReason.NoSecondHand, "en", " and went home without ore.")]
    [InlineData(EndReason.WorkStopped, "en", "could not get the work at the silo to go on and went home without ore.")]
    public void OneThatWentHomeWithoutOreIsSaidToHaveDoneSo(EndReason end, string language, string words)
    {
        var line = ReasonsOf(Unpaid, [NoHand with { End = end }, NoHand with { Bot = 2, Player = 2, End = end }], language)[^1];

        Assert.EndsWith(words, line, StringComparison.Ordinal);
        Assert.DoesNotContain("kom inte hem", line, StringComparison.Ordinal);
        Assert.DoesNotContain("not come home", line, StringComparison.Ordinal);
    }

    private static bool IsPay(string key) => key.StartsWith("deliver-", StringComparison.Ordinal) || key.StartsWith("sell-", StringComparison.Ordinal);

    private static MoneyRound Cells(LedgerRows rows) => MoneyRound.Of(rows, LedgerAssets.Cells);

    private static MoneyRound Ore(LedgerRows rows) => MoneyRound.Of(rows, LedgerAssets.Ore);

    private static IReadOnlyList<string> ReasonsOf(LedgerRows rows, IReadOnlyList<DiaryLine> diary, string language = "en") =>
        MoneyVerdict.Reasons(Cells(rows), Ore(rows), 0, diary, alone: false, language: language);

    private static IReadOnlyList<string> With(MoneyNotes notes, string language) =>
        MoneyVerdict.Reasons(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), 0, MoneyRows.Diary, alone: false, notes, language);

    private static IReadOnlyList<string> Alone(LedgerRows rows, DiaryLine line) => MoneyVerdict.Reasons(Cells(rows), Ore(rows), 0, [line], alone: true);
}
