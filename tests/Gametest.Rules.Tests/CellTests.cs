using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellTests
{
    private const string TwoCloseJson =
        """{ "name": "two-close", "places": [ { "xCm": -250, "zCm": 0, "headingCentiDegrees": 9000 }, { "xCm": 250, "zCm": 0, "headingCentiDegrees": -9000 } ] }""";

    private static Cell NewCell() => new(Preset.Parse(TwoCloseJson));

    private static Cell TwoPlayers()
    {
        var cell = NewCell();
        cell.Join(1, "abc");
        cell.Join(2, "abc");
        return cell;
    }

    [Fact]
    public void TheFirstTwoJoinAtThePresetsPlaces()
    {
        var cell = NewCell();
        var first = cell.Join(1, "abc");
        var second = cell.Join(2, "abc");

        Assert.Equal(new State(-250, 0, 9000), first.Place);
        Assert.Equal(new State(250, 0, -9000), second.Place);
        Assert.Equal(1, first.PlayerId);
        Assert.Equal(2, second.PlayerId);
        Assert.Equal("abc", first.ServerCommit);
        Assert.Equal(cell.Turn, first.Turn);
    }

    [Fact]
    public void EachSeesTheOtherAndNotItself()
    {
        var cell = TwoPlayers();
        var tick = cell.Tick();

        Assert.Equal(2, tick.Count);
        var one = tick.Single(t => t.PlayerId == 1).Message;
        var two = tick.Single(t => t.PlayerId == 2).Message;
        Assert.Equal([new Other(2, new State(250, 0, -9000))], one.Others);
        Assert.Equal([new Other(1, new State(-250, 0, 9000))], two.Others);
    }

    [Fact]
    public void AMoveIsSeenAtTheNextTick()
    {
        var cell = TwoPlayers();
        var moved = new State(300, 40, 1200);
        cell.Update(2, new PlayerState(5, moved));

        var one = cell.Tick().Single(t => t.PlayerId == 1).Message;
        Assert.Equal([new Other(2, moved)], one.Others);
    }

    [Fact]
    public void AnOlderStateDoesNotOverwriteANewer()
    {
        var cell = TwoPlayers();
        var newer = new State(300, 40, 1200);
        cell.Update(2, new PlayerState(7, newer));
        cell.Update(2, new PlayerState(6, new State(0, 0, 0)));

        var one = cell.Tick().Single(t => t.PlayerId == 1).Message;
        Assert.Equal([new Other(2, newer)], one.Others);
    }

    [Fact]
    public void AnEqualTurnReplacesTheState()
    {
        var cell = TwoPlayers();
        cell.Update(2, new PlayerState(7, new State(1, 1, 1)));
        var replacement = new State(2, 2, 2);
        cell.Update(2, new PlayerState(7, replacement));

        var one = cell.Tick().Single(t => t.PlayerId == 1).Message;
        Assert.Equal([new Other(2, replacement)], one.Others);
    }

    [Fact]
    public void ALeaverIsAnnouncedAndNoLongerSent()
    {
        var cell = TwoPlayers();
        var left = cell.Leave(2);

        Assert.Equal([(1, new PlayerLeft(2))], left);
        var tick = cell.Tick();
        Assert.Equal([1], tick.Select(t => t.PlayerId));
        Assert.Empty(tick[0].Message.Others);
    }

    [Fact]
    public void ALeaverFreesItsPlaceForTheNextJoiner()
    {
        var cell = TwoPlayers();
        cell.Leave(2);
        var newcomer = cell.Join(3, "abc");

        Assert.Equal(new State(250, 0, -9000), newcomer.Place);
    }

    [Fact]
    public void LeavingWhenUnknownAnnouncesNothing()
    {
        var cell = TwoPlayers();
        Assert.Empty(cell.Leave(99));
    }

    [Fact]
    public void AThirdJoinerIsPlaced()
    {
        var cell = TwoPlayers();
        var third = cell.Join(3, "abc");

        Assert.Equal(new State(350, 0, -9000), third.Place);
        var tick = cell.Tick();
        Assert.Equal(3, tick.Count);
        Assert.Equal(2, tick.Single(t => t.PlayerId == 3).Message.Others.Length);
    }

    [Fact]
    public void JoiningTwiceWithTheSameIdIsRefused()
    {
        var cell = TwoPlayers();
        Assert.Throws<InvalidOperationException>(() => cell.Join(1, "abc"));
    }

    [Fact]
    public void UpdatesFromStrangersAreIgnored()
    {
        var cell = TwoPlayers();
        cell.Update(42, new PlayerState(1, new State(9, 9, 9)));

        var tick = cell.Tick();
        Assert.Equal([1, 2], tick.Select(t => t.PlayerId));
        Assert.All(tick, t => Assert.DoesNotContain(t.Message.Others, o => o.PlayerId == 42));
    }

    [Fact]
    public void TheTurnCountsUp()
    {
        var cell = NewCell();
        var start = cell.Turn;
        var first = cell.Tick();
        var second = cell.Tick();

        Assert.Equal(start + 2, cell.Turn);
        cell.Join(1, "abc");
        cell.Join(2, "abc");
        var turn = cell.Tick()[0].Message.Turn;
        Assert.Equal(cell.Turn, turn);
        Assert.Empty(first);
        Assert.Empty(second);
    }
}
