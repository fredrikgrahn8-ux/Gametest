using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class OwnershipCountsTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static HistoryRow Claim(long seq, int server, double seconds, params int[] players) =>
        new(seq, server, players, 1, 1, T + TimeSpan.FromSeconds(seconds), false);

    private static BotRecord Bot(int player, double welcomed, double left) =>
        new(player, T + TimeSpan.FromSeconds(welcomed), T + TimeSpan.FromSeconds(left), 0);

    [Fact]
    public void AHandOverInOrderIsNotTwice()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), Claim(2, 1, 0.1), Claim(3, 2, 0.2, 7)];

        Assert.Equal(new Counts(0, 0, 0), OwnershipCounts.Count(history, [Bot(7, -2, 1)]));
    }

    [Fact]
    public void AHandOverOutOfOrderIsTwice()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), Claim(2, 2, 0.1, 7), Claim(3, 1, 0.2)];

        Assert.Equal(1, OwnershipCounts.Count(history, [Bot(7, -2, 1)]).Twice);
    }

    [Fact]
    public void APlayerOnTwoServersCountsOnceHoweverLong()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7, 8), Claim(2, 2, 1, 7), Claim(3, 1, 2, 7, 8), Claim(4, 2, 3, 7), Claim(5, 1, 4, 7)];

        Assert.Equal(1, OwnershipCounts.Count(history, [Bot(7, -2, 5), Bot(8, -2, 5)]).Twice);
    }

    [Fact]
    public void AReplacementThenATakeUpIsNotNowhere()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), Claim(2, 1, 3.0), Claim(3, 2, 3.6, 7)];

        Assert.Equal(new Counts(0, 0, 0), OwnershipCounts.Count(history, [Bot(7, -2, 10)]));
    }

    [Fact]
    public void AGapLongerThanASecondIsNowhere()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), Claim(2, 1, 3.0), Claim(3, 2, 4.2, 7)];

        Assert.Equal(new Counts(0, 1, 0), OwnershipCounts.Count(history, [Bot(7, -2, 10)]));
    }

    [Fact]
    public void APlayerNowhereTwiceCountsOnce()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), Claim(2, 1, 1), Claim(3, 2, 3, 7), Claim(4, 2, 4), Claim(5, 1, 6, 7)];

        Assert.Equal(1, OwnershipCounts.Count(history, [Bot(7, -2, 10)]).Nowhere);
    }

    [Fact]
    public void APlayerNeverClaimedWhileConnectedIsNowhere()
    {
        Assert.Equal(1, OwnershipCounts.Count([Claim(1, 1, 0, 8)], [Bot(7, 0, 10), Bot(8, 0, 10)]).Nowhere);
    }

    [Fact]
    public void APlayerStillUnclaimedWhenItsBotLeavesIsNowhere()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), Claim(2, 1, 3)];

        Assert.Equal(1, OwnershipCounts.Count(history, [Bot(7, -2, 4.5)]).Nowhere);
    }

    [Fact]
    public void TheFirstSecondAfterTheWelcomeIsNotChecked()
    {
        HistoryRow[] history = [Claim(1, 1, 0.9, 7)];

        Assert.Equal(new Counts(0, 0, 0), OwnershipCounts.Count(history, [Bot(7, 0, 10)]));
    }

    [Fact]
    public void AGapFromTheEndOfTheFirstSecondIsChecked()
    {
        HistoryRow[] history = [Claim(1, 1, 2.5, 7)];

        Assert.Equal(1, OwnershipCounts.Count(history, [Bot(7, 0, 10)]).Nowhere);
    }

    [Fact]
    public void APlayerAfterItsBotLeftIsNotChecked()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), Claim(2, 1, 5), Claim(3, 2, 20, 8)];

        Assert.Equal(new Counts(0, 0, 0), OwnershipCounts.Count(history, [Bot(7, -2, 5.5)]));
    }

    [Fact]
    public void ABotThatNeverGotAWelcomeIsNotChecked()
    {
        Assert.Equal(new Counts(0, 0, 0), OwnershipCounts.Count([Claim(1, 1, 0, 7)], [Bot(7, -2, 10), Bot(0, 0, 10)]));
    }

    [Fact]
    public void AWriteAfterTheServersOwnReplacementIsAStaleWrite()
    {
        HistoryRow[] history =
        [
            Claim(1, 1, 0, 7),
            new(2, 1, [], 1, 1, T + TimeSpan.FromSeconds(3), false),
            Claim(3, 2, 3.5, 7),
            new(4, 1, [], 1, 1, T + TimeSpan.FromSeconds(4), true),
        ];

        Assert.Equal(new Counts(0, 0, 1), OwnershipCounts.Count(history, [Bot(7, -2, 5)]));
    }

    [Fact]
    public void TheReplacementsEmptyClaimIsNotAStaleWrite()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), new(2, 1, [], 1, 1, T + TimeSpan.FromSeconds(0.5), false)];

        Assert.Equal(0, OwnershipCounts.Count(history, []).StaleWrites);
    }

    [Fact]
    public void AWriteUnderAnOlderFenceThanTheRegistrysIsAStaleWrite()
    {
        HistoryRow[] history = [Claim(1, 1, 0, 7), new(2, 2, [], 3, 5, T + TimeSpan.FromSeconds(0.5), false)];

        Assert.Equal(new Counts(0, 0, 1), OwnershipCounts.Count(history, [Bot(7, -2, 1)]));
    }

    [Fact]
    public void TheNowhereLimitIsOneSecond()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), OwnershipCounts.NowhereLimit);
    }
}
