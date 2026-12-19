using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests;

// Crates on the ground: every tenth turn each member is sent the ones within range, also when there are none.
public class CellThingsTests
{
    private static Cell WithCrates(params (int Id, int XCm, int ZCm)[] crates)
    {
        var cell = new Cell
        {
            GroundThings = [.. crates.Select(c => (c.Id, c.XCm, c.ZCm, CrateRecipe.First))],
        };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(50_000, 0, 0), "abc");
        return cell;
    }

    [Fact]
    public void AMemberIsSentTheCratesWithinRangeEveryTenthTurn()
    {
        var cell = WithCrates((1, 300, 0), (2, 99_000, 0));

        var sent = cell.ThingsToSend(10);

        var one = sent.Single(s => s.PlayerId == 1).Message;
        Assert.Equal(10u, one.Turn);
        Assert.Equal([1, 2], one.Things.Select(t => t.Id));
        Assert.Equal(new ThingSeen(1, 300, 0, CrateRecipeWire.Of(CrateRecipe.First)), one.Things[0]);
    }

    [Fact]
    public void ACrateBeyondRangeIsNotSent()
    {
        var cell = WithCrates((1, 100_001, 0), (2, 100_000, 0));

        var one = cell.ThingsToSend(10).Single(s => s.PlayerId == 1).Message;

        Assert.Equal([2], one.Things.Select(t => t.Id));
        Assert.Equal(2, cell.ThingsToSend(10).Single(s => s.PlayerId == 2).Message.Things.Length);
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(9u)]
    [InlineData(11u)]
    [InlineData(19u)]
    public void OtherTurnsSendNothing(uint turn) => Assert.Empty(WithCrates((1, 0, 0)).ThingsToSend(turn));

    [Fact]
    public void WithoutCratesTheMessageIsEmptyAllTheSame()
    {
        var sent = new Cell { GroundThings = [] };
        sent.Join(1, new State(0, 0, 0), "abc");

        var message = Assert.Single(sent.ThingsToSend(20)).Message;

        Assert.Empty(message.Things);
        Assert.Equal(20u, message.Turn);
    }

    [Fact]
    public void ACellWithoutTheKeyHasNoCrates() => Assert.Empty(new Cell().GroundThings);

    [Fact]
    public void OnlyTheNearestAreSentWhenThereAreMoreThanFit()
    {
        var crates = Enumerable.Range(1, Cell.MaxThingsSent + 5).Select(i => (i, i * 100, 0)).ToArray();
        var cell = WithCrates(crates);

        var one = cell.ThingsToSend(10).Single(s => s.PlayerId == 1).Message;

        Assert.Equal(Cell.MaxThingsSent, one.Things.Length);
        Assert.Equal(Enumerable.Range(1, Cell.MaxThingsSent), one.Things.Select(t => t.Id));
    }

    [Fact]
    public void ThingsComeEveryTenTurns() => Assert.Equal(10u, Cell.ThingsEveryTurns);

    [Fact]
    public void ThePacketLimitIsNotLessThanOneThousandBytes() => Assert.True(Outbox.MaxPacketBytes >= 1000);
}
