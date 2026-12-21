using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Ledger;

public class BookingOutboxTests
{
    private static BookRequest Req(string key) => new(key, "source:trial-grant", "player:1", 10, "trial grant");

    [Fact]
    public void ABookingIsDueAtOnceAndAgainAfterOneSecondNotBefore()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("a"), 5000);
        Assert.Single(outbox.Due(5000));
        Assert.Empty(outbox.Due(5999));
        Assert.Single(outbox.Due(6000));
        Assert.Empty(outbox.Due(6999));
        Assert.Single(outbox.Due(7000));
    }

    [Fact]
    public void ASettledKeyIsNeverDueAgain()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("a"), 0);
        Assert.Single(outbox.Due(0));
        outbox.Settle("a", BookOutcome.Booked);
        Assert.Empty(outbox.Due(10_000));
        Assert.Equal(0, outbox.Waiting);
        Assert.Equal(1, outbox.Booked);
    }

    [Fact]
    public void AReplyForAnUnknownKeyIsIgnored()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("a"), 0);
        outbox.Settle("zzz", BookOutcome.Booked);
        Assert.Equal(1, outbox.Waiting);
        Assert.Equal(0, outbox.Booked);
    }

    [Fact]
    public void ARepeatedReplyCountsOnce()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("a"), 0);
        outbox.Settle("a", BookOutcome.Duplicate);
        outbox.Settle("a", BookOutcome.Duplicate);
        Assert.Equal(1, outbox.Duplicates);
    }

    [Theory]
    [InlineData(BookOutcome.Invalid)]
    [InlineData(BookOutcome.UnknownAccount)]
    [InlineData(BookOutcome.Lacking)]
    public void RefusalsAreCountedAsRefused(BookOutcome outcome)
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("a"), 0);
        outbox.Settle("a", outcome);
        Assert.Equal(1, outbox.Refused);
        Assert.Equal(0, outbox.Booked);
        Assert.Equal(0, outbox.Waiting);
    }

    [Fact]
    public void AKeyAlreadyWaitingIsNotAddedTwice()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("a"), 0);
        outbox.Add(Req("a"), 0);
        Assert.Equal(1, outbox.Waiting);
        Assert.Single(outbox.Due(0));
    }

    [Fact]
    public void BeyondTheCapANewBookingIsDroppedAndCounted()
    {
        var outbox = new BookingOutbox();
        for (var i = 0; i < BookingOutbox.MaxWaiting; i++)
        {
            outbox.Add(Req("k" + i), 0);
        }

        outbox.Add(Req("extra"), 0);
        Assert.Equal(BookingOutbox.MaxWaiting, outbox.Waiting);
        Assert.Equal(1, outbox.Dropped);
        Assert.DoesNotContain(outbox.Due(0), r => r.Key == "extra");
    }

    [Fact]
    public void ASendTwiceBookingIsDueTwiceTheFirstTimeAndOnceOnAResend()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("h"), 0, sendTwice: true);
        Assert.Equal(2, outbox.Due(0).Count);
        Assert.Empty(outbox.Due(999));
        Assert.Single(outbox.Due(1000));
        Assert.Single(outbox.Due(2000));
    }

    [Fact]
    public void ASettledSendTwiceBookingIsNeverDueAndASecondReplyIsIgnored()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("h"), 0, sendTwice: true);
        Assert.Equal(2, outbox.Due(0).Count);
        outbox.Settle("h", BookOutcome.Booked);
        outbox.Settle("h", BookOutcome.Duplicate);
        Assert.Empty(outbox.Due(10_000));
        Assert.Equal(1, outbox.Booked);
        Assert.Equal(0, outbox.Duplicates);
    }

    [Fact]
    public void ANormalBookingIsDueOnceTheFirstTime()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("g"), 0);
        Assert.Single(outbox.Due(0));
    }

    [Fact]
    public void DueReturnsAtMostTheGivenCountAndLeavesTheRestDue()
    {
        var outbox = new BookingOutbox();
        for (var i = 0; i < 5; i++)
        {
            outbox.Add(Req("k" + i), 0);
        }

        Assert.Equal(3, outbox.Due(0, 3).Count);
        Assert.Equal(2, outbox.Due(0, 3).Count);
        Assert.Empty(outbox.Due(0, 3));
    }

    [Fact]
    public void TheSendsOfAWaitingKeyAreCounted()
    {
        var outbox = new BookingOutbox();
        outbox.Add(Req("a"), 0);
        outbox.Add(Req("b"), 0, sendTwice: true);
        Assert.Equal(0, outbox.Sends("a"));

        outbox.Due(0);
        Assert.Equal(1, outbox.Sends("a"));
        Assert.Equal(2, outbox.Sends("b"));

        outbox.Due(1000);
        Assert.Equal(2, outbox.Sends("a"));
        Assert.Equal(3, outbox.Sends("b"));

        outbox.Settle("a", BookOutcome.Duplicate);
        Assert.Equal(0, outbox.Sends("a"));
        Assert.Equal(0, outbox.Sends("never"));
        Assert.Equal(0, outbox.Sends(null!));
    }
}
