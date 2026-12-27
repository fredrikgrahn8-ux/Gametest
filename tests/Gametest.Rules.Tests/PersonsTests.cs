using System.Security.Cryptography;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PersonsTests
{
    private static readonly byte[] One = [1, 2, 3];
    private static readonly byte[] Two = [1, 2, 4];

    private readonly Persons persons = new();

    [Fact]
    public void OneWhoComesAgainWithItsKeyIsTheSamePlayer()
    {
        Assert.Equal((1, false, 0L, false), persons.Come(One, 0));
        Assert.Equal((2, false, 0L, false), persons.Come(Two, 10));
        persons.Leave(1, 1_000);

        Assert.Equal((1, true, 0L, false), persons.Come(One, 1_000 + Persons.QuietMs));
        persons.Leave(1, 90_000);
        Assert.Equal((1, true, Persons.QuietMs - 400, false), persons.Come(One, 90_400));
    }

    // Killed and opened at once, or opened twice: the older connection goes, the new one waits, and it is the same player with
    // what is that player's. Never a stranger, and never two.
    [Fact]
    public void AKeyThatIsConnectedNowDropsTheOlderAndWaits()
    {
        persons.Come(One, 0);

        Assert.Equal((1, true, Persons.QuietMs, true), persons.Come(One, 10));
        Assert.Equal((1, true, Persons.QuietMs, true), persons.Come(One, 2_000));

        // The one that is here now leaves as any other does.
        persons.Leave(1, 50_000);
        Assert.Equal((1, true, Persons.QuietMs, false), persons.Come(One, 50_000));
        Assert.Equal((2, false, 0L, false), persons.Come(Two, 50_000));
    }

    // A gateway that starts again knows no key; the numbers the ledger has goods, money or a locker for are taken.
    [Fact]
    public void NewPlayersAreNumberedAboveAllTheLedgerKnows()
    {
        persons.StartAbove(new ThingsReply(
            [new ThingOwner("crate-1", "player:3", 0, 0, 0), new ThingOwner("crate-2", "ground", 0, 0, 0), new ThingOwner("crate-100071", "locker:7", 0, 0, 0)],
            [new HoldingNow("player:12", "ore", 0), new HoldingNow("actor:buyer", "ore", 90), new HoldingNow("thing:1000", "cells", 90), new HoldingNow("order:99", "cells", 5)]));

        Assert.Equal(13, persons.Come(One, 0).PlayerId);
        Assert.Equal(14, persons.Come([], 0).PlayerId);
    }

    [Fact]
    public void WithAnEmptyLedgerTheFirstIsNumberOne()
    {
        persons.StartAbove(new ThingsReply([], null));

        Assert.Equal(1, persons.Come(One, 0).PlayerId);
    }

    // A gateway of a kept world: the ones of last evening are given to it before anyone comes.
    [Fact]
    public void OneKnownFromDiskIsTheSamePlayerAndDoesNotWait()
    {
        persons.Know(new PersonsReply([new KnownPerson(SHA256.HashData(Two), 1), new KnownPerson(SHA256.HashData(One), 2)], 4));

        Assert.Equal((2, true, 0L, false), persons.Come(One, 0));
        Assert.Equal((2, true, Persons.QuietMs, true), persons.Come(One, 10));
        Assert.Equal((5, false, 0L, false), persons.Come([], 0));
        Assert.Null(persons.ToRemember(2));
    }

    [Fact]
    public void TheHigherOfTheLedgersNumberAndTheSavedOneIsTaken()
    {
        persons.StartAbove(new ThingsReply([new ThingOwner("crate-1", "player:9", 0, 0, 0)], null));
        persons.Know(new PersonsReply([], 4));

        Assert.Equal(10, persons.Come(One, 0).PlayerId);
    }

    [Fact]
    public void ANewPersonIsToBeRememberedUntilItIs()
    {
        persons.Come(One, 0);
        persons.Come([], 0);
        Assert.Equal(SHA256.HashData(One), persons.ToRemember(1)!.KeyHash);
        Assert.Equal(1, persons.ToRemember(1)!.PlayerId);
        Assert.Null(persons.ToRemember(2));

        // It could not be kept, and it was let go: the next time it is still to be.
        persons.Leave(1, 1_000);
        persons.Come(One, 9_000);
        Assert.NotNull(persons.ToRemember(1));

        persons.Remembered(1);
        Assert.Null(persons.ToRemember(1));
        persons.Remembered(2);
    }

    [Theory]
    [InlineData(1, "1 second.")]
    [InlineData(1_000, "1 second.")]
    [InlineData(1_001, "2 seconds.")]
    [InlineData(3_000, "3 seconds.")]
    public void TheWindowSaysThatItWaits(int ms, string end)
    {
        var said = AgainText.Waiting(ms);

        Assert.StartsWith("You were here a moment ago. Waiting to let you in again: ", said, StringComparison.Ordinal);
        Assert.EndsWith(": " + end, said, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutAKeyEachIsANewPlayer()
    {
        Assert.Equal(1, persons.Come([], 0).PlayerId);
        persons.Leave(1, 10);
        Assert.Equal((2, false, 0L, false), persons.Come([], 20));
        persons.Leave(9, 30);
    }
}
