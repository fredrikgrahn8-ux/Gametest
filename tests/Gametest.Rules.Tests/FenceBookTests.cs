using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class FenceBookTests
{
    private static PartitionMap Map(params ServerFence[] servers) => new(1, [], 1, servers);

    private static FenceBook Book(params ServerFence[] servers)
    {
        var book = new FenceBook();
        book.Take(Map(servers));
        return book;
    }

    [Fact]
    public void AnUnknownServerIsAccepted()
    {
        var book = new FenceBook();
        Assert.True(book.Accepts(1, 1));
        Assert.True(book.Accepts(2, 0));
    }

    [Fact]
    public void AServerZeroIsNeverFenced() =>
        Assert.True(Book(new ServerFence(1, 5, 5, true)).Accepts(0, 0));

    [Fact]
    public void TheRunningInstanceIsAccepted()
    {
        var book = Book(new ServerFence(1, 5, 5, false));
        Assert.True(book.Accepts(1, 5));
        Assert.False(book.Accepts(1, 4));
    }

    [Fact]
    public void ANumberFromBeforeTheCellsChangedStillCounts()
    {
        var book = Book(new ServerFence(1, 5, 9, false));
        Assert.True(book.Accepts(1, 5));
        Assert.True(book.Accepts(1, 7));
    }

    [Fact]
    public void ANumberNewerThanTheMapIsAccepted() =>
        Assert.True(Book(new ServerFence(1, 5, 5, false)).Accepts(1, 12));

    [Fact]
    public void AReplacedInstanceIsRefused()
    {
        var book = Book(new ServerFence(1, 5, 5, true));
        Assert.False(book.Accepts(1, 5));
        Assert.False(book.Accepts(1, 9));
    }

    [Fact]
    public void ANewInstanceIsAcceptedAndTheOldOneNot()
    {
        var book = Book(new ServerFence(1, 5, 5, true));
        book.Take(Map(new ServerFence(1, 12, 12, false)));
        Assert.True(book.Accepts(1, 12));
        Assert.False(book.Accepts(1, 5));
    }

    [Fact]
    public void AnOlderEntryChangesNothing()
    {
        var book = Book(new ServerFence(1, 12, 12, false));
        Assert.Equal(0, book.Take(Map(new ServerFence(1, 5, 5, true))));
        Assert.True(book.Accepts(1, 12));

        var replaced = Book(new ServerFence(1, 5, 5, true));
        Assert.Equal(0, replaced.Take(Map(new ServerFence(1, 5, 5, false))));
        Assert.False(replaced.Accepts(1, 5));
    }

    [Fact]
    public void AReplacedMarkOnTheSameRegistrationIsTaken()
    {
        var book = Book(new ServerFence(1, 5, 5, false));
        Assert.Equal(1, book.Take(Map(new ServerFence(1, 5, 5, true))));
        Assert.False(book.Accepts(1, 5));
        Assert.True(book.Of(1)!.Replaced);
    }

    [Fact]
    public void TakeCountsTheChanges()
    {
        var map = Map(new ServerFence(1, 5, 5, false), new ServerFence(2, 6, 6, false));
        var book = new FenceBook();
        Assert.Equal(2, book.Take(map));
        Assert.Equal(0, book.Take(map));
    }

    [Fact]
    public void OfGivesTheEntryOrNull()
    {
        var entry = new ServerFence(1, 5, 5, false);
        var book = Book(entry);
        Assert.Equal(entry, book.Of(1));
        Assert.Null(book.Of(2));
    }

    [Fact]
    public void IsNewerComparesRegistrationThenReplaced()
    {
        var kept = new ServerFence(1, 5, 5, false);
        Assert.True(FenceBook.IsNewer(null, kept));
        Assert.True(FenceBook.IsNewer(kept, new ServerFence(1, 6, 6, false)));
        Assert.False(FenceBook.IsNewer(kept, new ServerFence(1, 4, 4, true)));
        Assert.True(FenceBook.IsNewer(kept, new ServerFence(1, 5, 5, true)));
        Assert.False(FenceBook.IsNewer(new ServerFence(1, 5, 5, true), new ServerFence(1, 5, 5, true)));
    }

    [Fact]
    public void TheStopLineNamesTheRefuserTheKeyAndTheNumber()
    {
        Assert.Equal(
            "cell server 1: the ledger refused pick-3-12-900: fencing number 7 is old; it stops",
            FenceBook.StopLine(1, 7, "ledger", "pick-3-12-900"));
        Assert.Equal(
            "cell server 2: the saving refused a save: fencing number 9 is old; it stops",
            FenceBook.StopLine(2, 9, "saving", null));
    }

    [Fact]
    public void TakeOfNullThrows() =>
        Assert.Throws<ArgumentNullException>(() => new FenceBook().Take(null!));
}
