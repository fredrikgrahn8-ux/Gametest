using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Ledger;

public class TrialBookingsTests
{
    private static readonly int[] Three = [7, 3, 5];

    [Fact]
    public void EveryHundredthTurnEachMemberGetsTenFromTheSource()
    {
        var bookings = TrialBookings.At(300, 2, 9, Three);
        Assert.Equal(3, bookings.Count);
        Assert.Equal(
            new BookRequest("trial-2-9-300-g-3", "source:trial-grant", "player:3", 10, "trial grant"),
            bookings[0]);
        Assert.Equal(["trial-2-9-300-g-3", "trial-2-9-300-g-5", "trial-2-9-300-g-7"], bookings.Select(b => b.Key));
        Assert.All(bookings, b => Assert.Equal(10, b.Amount));
    }

    [Fact]
    public void OnTurnFiftyOfTwoHundredEachMemberGivesOneToTheNext()
    {
        var bookings = TrialBookings.At(250, 1, 4, Three);
        Assert.Equal(3, bookings.Count);
        Assert.Equal(("trial-1-4-250-h-3", "player:3", "player:5"), (bookings[0].Key, bookings[0].From, bookings[0].To));
        Assert.Equal(("trial-1-4-250-h-5", "player:5", "player:7"), (bookings[1].Key, bookings[1].From, bookings[1].To));
        Assert.Equal(("trial-1-4-250-h-7", "player:7", "player:3"), (bookings[2].Key, bookings[2].From, bookings[2].To));
        Assert.All(bookings, b => Assert.Equal(1, b.Amount));
    }

    [Fact]
    public void ThereIsNoHandOverWithOneMember()
    {
        Assert.Empty(TrialBookings.At(250, 1, 4, [3]));
    }

    [Fact]
    public void OnTurnHundredFiftyOfThreeHundredEachMemberPaysFiveToTheSink()
    {
        var bookings = TrialBookings.At(150, 1, 4, Three);
        Assert.Equal(3, bookings.Count);
        Assert.Equal(new BookRequest("trial-1-4-150-u-3", "player:3", "sink:trial-upkeep", 5, "trial upkeep"), bookings[0]);
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(49u)]
    [InlineData(51u)]
    [InlineData(99u)]
    [InlineData(101u)]
    [InlineData(151u)]
    [InlineData(200u)]
    public void OtherTurnsBookNothing(uint turn)
    {
        Assert.Equal(turn % 100 == 0 ? 3 : 0, TrialBookings.At(turn, 1, 1, Three).Count);
    }

    [Fact]
    public void NegativeAndRepeatedPlayerIdsAreLeftOut()
    {
        var bookings = TrialBookings.At(100, 1, 1, [-1, 4, 4]);
        Assert.Equal(["trial-1-1-100-g-4"], bookings.Select(b => b.Key));
    }

    [Fact]
    public void EveryBookingPassesTheLedgersOwnCheck()
    {
        foreach (var turn in new uint[] { 100, 150, 250, 450 })
        {
            foreach (var b in TrialBookings.At(turn, 12, 345, Three))
            {
                Assert.True(b.IsValid());
                Assert.Equal(BookOutcome.Booked, Transfer.Check(new Transfer(b.Key, b.From, b.To, b.Amount, b.Reason)));
            }
        }
    }

    [Fact]
    public void ANewFenceGivesNewKeys()
    {
        var old = TrialBookings.At(100, 1, 1, Three).Select(b => b.Key);
        var fresh = TrialBookings.At(100, 1, 2, Three).Select(b => b.Key);
        Assert.Empty(old.Intersect(fresh));
    }

    [Fact]
    public void ASkippedTurnIsBookedOnce()
    {
        Assert.Equal<uint>([5, 6, 7], TrialBookings.TurnsToBook(4, 7));
        Assert.Equal<uint>([8], TrialBookings.TurnsToBook(7, 8));
    }

    [Fact]
    public void ARepeatedTurnBooksNothing()
    {
        Assert.Empty(TrialBookings.TurnsToBook(7, 7));
        Assert.Empty(TrialBookings.TurnsToBook(7, 5));
    }

    [Fact]
    public void AJumpOfMoreThanTenBooksOnlyTheLastTen()
    {
        var turns = TrialBookings.TurnsToBook(100, 200);

        Assert.Equal(10, turns.Count);
        Assert.Equal<uint>(191, turns[0]);
        Assert.Equal<uint>(200, turns[^1]);
        Assert.Equal<uint>(8, (uint)TrialBookings.TurnsToBook(0, 8).Count);
    }
}
