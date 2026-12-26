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
    private static readonly DiaryLine NoHand = Taker with { End = EndReason.NoSecondHand, Leg = Leg.Work, Detail = "it waited 120 s at the lift, and no one lifted with it", OreLifted = 0, OreDelivered = 0 };

    // The ledger when nothing was sold or delivered.
    private static readonly LedgerRows Unpaid = MoneyRows.Evening with
    {
        Entries = [.. MoneyRows.Evening.Entries.Where(IsNoPay)],
        Transfers = [.. MoneyRows.Evening.Transfers.Where(t => !IsPay(t.Key))],
        Balances = [.. MoneyRows.Evening.Entries.Where(IsNoPay).GroupBy(e => (e.Account, e.Asset)).Select(g => new Rules.BotCheck.LedgerBalanceRow(g.Key.Account, g.Sum(e => e.Amount), g.Key.Asset))],
    };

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

        Assert.Equal(2, reasons.Count);
        Assert.StartsWith("The sum does not hold: ", reasons[0], StringComparison.Ordinal);
        Assert.EndsWith(" missing, and no account shows where.", reasons[0], StringComparison.Ordinal);
        Assert.Equal($"1 booking does not balance: {lost.Key}.", reasons[1]);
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

        Assert.Equal(["0 of 1 expeditions came home.", "Evening 1: broken off. Player 1 and player 2 have no ending in the diary."], ReasonsOf(MoneyRows.Evening, diary));
        Assert.Equal(["0 av 1 expeditioner kom hem.", "Kväll 1: avbruten. Spelare 1 och spelare 2 har inget slut i dagboken."], ReasonsOf(MoneyRows.Evening, diary, "sv"));
    }

    [Fact]
    public void OneThatDidNotComeHomeIsNotHidden()
    {
        IReadOnlyList<DiaryLine> diary = [NoHand, Helper with { Player = 0, End = EndReason.NotLetIn, Leg = Leg.Town }];

        Assert.Equal(
            [
                "0 of 1 expeditions came home.",
                "Evening 1: did not come home. Player 1 stood at the lift, which takes two, and no second hand came within 2 minutes. Bot 2 was never let into the world.",
            ],
            ReasonsOf(Unpaid, diary));
        Assert.Equal(
            [
                "0 av 1 expeditioner kom hem.",
                "Kväll 1: kom inte hem. Spelare 1 stod vid lyftet, som kräver två, och ingen hjälpte till inom 2 minuter. Bott 2 släpptes aldrig in i världen.",
            ],
            ReasonsOf(Unpaid, diary, "sv"));
    }

    [Fact]
    public void TheOthersEveningsAreStillCounted()
    {
        IReadOnlyList<DiaryLine> diary = [.. MoneyRows.Diary, Taker with { Day = 2 }, Helper with { Day = 2, End = EndReason.Lost, Leg = Leg.Home }];

        Assert.Equal(
            ["1 of 2 expeditions came home.", "Evening 2: did not come home. Player 1 came home and got rid of its ore. Player 2 lost its connection to the server, on the way home."],
            ReasonsOf(MoneyRows.Evening, diary));
    }

    // The pay is what the ledger says, not what the ending is called.
    [Fact]
    public void AnEveningCalledPaidWithNoPayInTheLedgerIsRed()
    {
        Assert.Equal(["0 of 1 expeditions came home.", "Evening 1: the bots say that they were paid, but the ledger has no pay."], ReasonsOf(Unpaid, MoneyRows.Diary));
        Assert.Equal(["0 av 1 expeditioner kom hem.", "Kväll 1: bottarna säger att de fick betalt, men ingen betalning finns i kassaboken."], ReasonsOf(Unpaid, MoneyRows.Diary, "sv"));
    }

    [Fact]
    public void OneOfTheTwoThatIsNotInTheDiaryIsMissed() =>
        Assert.Equal(["Evening 1: only one of the two is in the diary."], ReasonsOf(MoneyRows.Evening, [Helper]));

    [Fact]
    public void AloneTheLiftNeedsTwoAndThatIsNotAFault()
    {
        Assert.Empty(Alone(Unpaid, NoHand));
        Assert.Empty(Alone(MoneyRows.Evening, Taker));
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
            MoneyVerdict.Reasons(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), 0, MoneyRows.Diary, alone: false, [2, 5]));
        Assert.Equal(
            ["Rad 2 i bottarnas dagbok går inte att läsa: här kan en expedition saknas."],
            MoneyVerdict.Reasons(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), 0, MoneyRows.Diary, alone: false, [2], "sv"));
    }

    private static bool IsPay(string key) => key.StartsWith("deliver-", StringComparison.Ordinal) || key.StartsWith("sell-", StringComparison.Ordinal);

    private static bool IsNoPay(Rules.BotCheck.LedgerEntryRow entry) => !IsPay(entry.Key);

    private static MoneyRound Cells(LedgerRows rows) => MoneyRound.Of(rows, LedgerAssets.Cells);

    private static MoneyRound Ore(LedgerRows rows) => MoneyRound.Of(rows, LedgerAssets.Ore);

    private static IReadOnlyList<string> ReasonsOf(LedgerRows rows, IReadOnlyList<DiaryLine> diary, string language = "en") =>
        MoneyVerdict.Reasons(Cells(rows), Ore(rows), 0, diary, alone: false, language: language);

    private static IReadOnlyList<string> Alone(LedgerRows rows, DiaryLine line) => MoneyVerdict.Reasons(Cells(rows), Ore(rows), 0, [line], alone: true);
}
