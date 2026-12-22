using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A player handed over stays in its giver's claim until the target claims it, so no player is ever in no claim while
// the target that should take it falls, and never in two.
public class ClaimsInTransitTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static ClaimsInTransit OneToTwoCommitted()
    {
        var transit = new ClaimsInTransit();
        transit.ClaimOf(1, [], [new InTransit(7, 2)]);
        transit.Commit(transit.ReleasesFor(2, [7]));
        return transit;
    }

    [Fact]
    public void ATakenPlayerIsOnlyReportedForTheTargetThatTookIt()
    {
        var transit = OneToTwoCommitted();

        Assert.Empty(transit.TakenFrom(1, [new InTransit(7, 3)]));
        Assert.Equal([7], transit.TakenFrom(1, [new InTransit(7, 2)]));
    }

    [Fact]
    public void AGiverKeepsClaimingAPlayerInTransit()
    {
        var transit = new ClaimsInTransit();

        Assert.Equal([4, 7], transit.ClaimOf(1, [4], [new InTransit(7, 2)]));
    }

    [Fact]
    public void TheTargetsClaimReleasesTheGiver()
    {
        var transit = new ClaimsInTransit();
        transit.ClaimOf(1, [4], [new InTransit(7, 2)]);

        var releases = transit.ReleasesFor(2, [7, 9]);
        var release = Assert.Single(releases);
        Assert.Equal(1, release.Server);
        Assert.Equal([7], release.Players);

        transit.Commit(releases);
        Assert.Equal([4], transit.ClaimOf(1, [4], [new InTransit(7, 2)]));
        Assert.Equal([7], transit.TakenFrom(1, [new InTransit(7, 2)]));
    }

    [Fact]
    public void AnotherServersClaimReleasesNothing()
    {
        var transit = new ClaimsInTransit();
        transit.ClaimOf(1, [4], [new InTransit(7, 2)]);

        Assert.Empty(transit.ReleasesFor(3, [7]));
    }

    [Fact]
    public void ReleasesForChangesNothing()
    {
        var transit = new ClaimsInTransit();
        transit.ClaimOf(1, [4], [new InTransit(7, 2)]);

        transit.ReleasesFor(2, [7]);

        Assert.Equal([4, 7], transit.ClaimOf(1, [4], [new InTransit(7, 2)]));
        Assert.Empty(transit.TakenFrom(1, [new InTransit(7, 2)]));
    }

    [Fact]
    public void ATargetThatFellIsReplacedByTheNextTarget()
    {
        var transit = new ClaimsInTransit();
        transit.ClaimOf(1, [], [new InTransit(7, 2)]);
        transit.Forget(2);

        Assert.Equal([7], transit.ClaimOf(1, [], [new InTransit(7, 3)]));
        Assert.Empty(transit.ReleasesFor(2, [7]));
        var release = Assert.Single(transit.ReleasesFor(3, [7]));
        Assert.Equal(1, release.Server);
        Assert.Equal([7], release.Players);
    }

    [Fact]
    public void ATakerThatHandsOnBeforeTheGiversNextReportIsNeverTwice()
    {
        var transit = OneToTwoCommitted();
        transit.ClaimOf(2, [], [new InTransit(7, 3)]);

        Assert.Empty(transit.ClaimOf(1, [], [new InTransit(7, 2)]));
        var release = Assert.Single(transit.ReleasesFor(3, [7]));
        Assert.Equal(2, release.Server);
        Assert.Equal([7], release.Players);
    }

    [Fact]
    public void APlayerHandedBackIsTheGiversOwnAgain()
    {
        var transit = OneToTwoCommitted();

        Assert.Equal([7], transit.ClaimOf(1, [7], []));

        Assert.Equal([7], transit.ClaimOf(1, [], [new InTransit(7, 2)]));
        var release = Assert.Single(transit.ReleasesFor(2, [7]));
        Assert.Equal(1, release.Server);
        Assert.Equal([7], release.Players);
    }

    [Fact]
    public void ATargetThatTookThePlayerAndFellLeavesItWithTheGiver()
    {
        var transit = OneToTwoCommitted();
        transit.Forget(2);

        Assert.Equal([7], transit.ClaimOf(1, [], [new InTransit(7, 3)]));
        var release = Assert.Single(transit.ReleasesFor(3, [7]));
        Assert.Equal(1, release.Server);
        Assert.Equal([7], release.Players);
    }

    [Fact]
    public void ANewTargetThatClaimedFirstReleasesTheGiverAtItsNextWrite()
    {
        var transit = OneToTwoCommitted();

        Assert.Equal([7], transit.ClaimOf(1, [], [new InTransit(7, 3)]));
        var releases = transit.ReleasesFor(3, [7]);
        var release = Assert.Single(releases);
        Assert.Equal(1, release.Server);
        Assert.Equal([7], release.Players);

        transit.Commit(releases);
        Assert.Empty(transit.ClaimOf(1, [], [new InTransit(7, 3)]));
    }

    [Fact]
    public void AReplacedGiverIsForgotten()
    {
        var transit = OneToTwoCommitted();
        transit.Forget(1);

        Assert.Empty(transit.TakenFrom(1, [new InTransit(7, 2)]));
        Assert.Empty(transit.ReleasesFor(2, [7]));
    }

    [Fact]
    public void ReplayedThroughTheHistoryNoPlayerIsNowhereOrTwice()
    {
        // Giver 1 hands player 7 to server 2, which is killed; the registry replaces it, the giver's kept hand-over
        // goes again to server 3, and server 3's claim of 7 is written right after the release of the giver's.
        HistoryRow[] history =
        [
            Row(1, 1, 0, 4, 7),
            Row(2, 1, 2.5, 4, 7),
            Row(3, 2, 2.5),
            Row(4, 1, 2.6, 4),
            Row(5, 3, 2.6, 7),
        ];
        // Welcomed a second before the first row, so the check starts with the giver's claim of it.
        BotRecord[] bots = [new(7, T - TimeSpan.FromSeconds(1), T + TimeSpan.FromSeconds(10), 0)];

        Assert.Equal(new Counts(0, 0, 0), OwnershipCounts.Count(history, bots));
    }

    private static HistoryRow Row(long seq, int server, double seconds, params int[] players) =>
        new(seq, server, players, 1, 1, T + TimeSpan.FromSeconds(seconds), false);
}
