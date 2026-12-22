using Gametest.Rules.Saving;

namespace Gametest.Rules.Tests.Saving;

public class SaveBookTests
{
    private static SavedRow Row(int player, int server, uint turn) =>
        new(player, server, 1, turn, 0, -1, 0, [1, 2, 3]);

    [Fact]
    public void AFirstSaveIsWritten()
    {
        var book = new SaveBook();

        var counts = book.Save([Row(7, 1, 1025)]);

        Assert.Equal(new SaveCounts(1, 0), counts);
        var rows = book.Load(1);
        var row = Assert.Single(rows);
        Assert.Equal(7, row.PlayerId);
        Assert.Equal(1025u, row.Turn);
        Assert.Equal(new byte[] { 1, 2, 3 }, row.State);
        Assert.Empty(book.Load(2));
        Assert.Equal(1, book.Count);
    }

    [Fact]
    public void ANewerTurnOverwritesAndTheSameTurnToo()
    {
        var book = new SaveBook();
        book.Save([Row(7, 1, 1025)]);

        Assert.Equal(new SaveCounts(1, 0), book.Save([Row(7, 2, 1075)]));
        Assert.Empty(book.Load(1));
        var row = Assert.Single(book.Load(2));
        Assert.Equal(1075u, row.Turn);
        Assert.Equal(new SaveCounts(1, 0), book.Save([Row(7, 2, 1075)]));
    }

    [Fact]
    public void AnOlderTurnIsKept()
    {
        var book = new SaveBook();
        book.Save([Row(7, 2, 1075)]);

        Assert.Equal(new SaveCounts(0, 1), book.Save([Row(7, 1, 1050)]));

        var row = Assert.Single(book.Load(2));
        Assert.Equal(1075u, row.Turn);
        Assert.Empty(book.Load(1));
    }

    [Fact]
    public void ASaveOfManyCountsEach()
    {
        var book = new SaveBook();
        book.Save([Row(7, 1, 1000), Row(9, 1, 1100)]);

        var counts = book.Save([Row(7, 1, 1050), Row(8, 1, 1050), Row(9, 1, 1050)]);

        Assert.Equal(new SaveCounts(2, 1), counts);
    }

    [Fact]
    public void LoadIsInPlayerOrder()
    {
        var book = new SaveBook();
        book.Save([Row(9, 1, 1), Row(3, 1, 1), Row(7, 1, 1)]);

        Assert.Equal([3, 7, 9], book.Load(1).Select(r => r.PlayerId));
    }

    [Fact]
    public void SaveOfNullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new SaveBook().Save(null!));
    }
}
