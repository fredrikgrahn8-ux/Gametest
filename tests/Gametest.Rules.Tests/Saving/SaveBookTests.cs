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

    private static SavedThing Thing(int id, int server, uint turn, byte mark = 1) => new(id, server, 1, turn, [mark]);

    [Fact]
    public void AThingRowFollowsThePlayersRule()
    {
        var book = new SaveBook();

        Assert.True(book.SaveThing(Thing(1_000_000, 1, 100)));
        Assert.True(book.SaveThing(Thing(1_000_000, 1, 100, 2)));
        Assert.Equal(new byte[] { 2 }, Assert.Single(book.LoadThings(1)).State);
        Assert.False(book.SaveThing(Thing(1_000_000, 1, 99, 3)));
        Assert.Equal(new byte[] { 2 }, Assert.Single(book.LoadThings(1)).State);
        Assert.True(book.SaveThing(Thing(1_000_000, 2, 101, 4)));
        Assert.Empty(book.LoadThings(1));
        Assert.Equal(new byte[] { 4 }, Assert.Single(book.LoadThings(2)).State);
    }

    [Fact]
    public void LoadThingsListsOnlyTheServersRowsByThingId()
    {
        var book = new SaveBook();
        book.SaveThing(Thing(9, 2, 1));
        book.SaveThing(Thing(3, 2, 1));
        book.SaveThing(Thing(5, 1, 1));

        Assert.Equal([3, 9], book.LoadThings(2).Select(t => t.ThingId));
        Assert.Equal([5], book.LoadThings(1).Select(t => t.ThingId));
        Assert.Empty(book.LoadThings(3));
        Assert.Throws<ArgumentNullException>(() => book.SaveThing(null!));
    }

    [Fact]
    public void AThingIsLoadedByItsIdWhoeverWroteIt()
    {
        var book = new SaveBook();
        book.SaveThing(Thing(1_000_000, 2, 100));
        book.SaveThing(Thing(1_000_000, 1, 200));

        var row = book.LoadThing(1_000_000);

        Assert.NotNull(row);
        Assert.Equal(1, row.Server);
        Assert.Equal(200u, row.Turn);
    }

    [Fact]
    public void ALoadThingWithoutARowIsNull()
    {
        var book = new SaveBook();
        book.SaveThing(Thing(5, 1, 100));

        Assert.Null(book.LoadThing(6));
    }
}
