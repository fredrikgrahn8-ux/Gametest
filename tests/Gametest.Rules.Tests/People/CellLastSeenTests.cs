using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.People;

// Where a player that leaves was, and as what it comes back.
public class CellLastSeenTests
{
    private static readonly State At = new(Silo.XCm - 1_000, Silo.ZCm, 900);

    [Fact]
    public void WhatIsToldIsTheLastJudgedPlaceAndTheCondition()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, At, "abc", condition: new Condition(35, BodyState.Damaged));
        cell.Tick(10);
        Assert.Equal(UpdateResult.Updated, cell.Update(1, new PlayerState(10, At with { XCm = Silo.XCm - 990 })));

        Assert.Equal(new LastSeen(At with { XCm = Silo.XCm - 990 }, 35, (byte)BodyState.Damaged), cell.LastSeenOf(1));

        // A step that is refused is no place it has been.
        Assert.Equal(UpdateResult.Refused, cell.Update(1, new PlayerState(11, At with { XCm = At.XCm + 90_000 })));
        Assert.Equal(Silo.XCm - 990, cell.LastSeenOf(1)!.Place.XCm);
        Assert.Null(cell.LastSeenOf(2));
        cell.Leave(1);
        Assert.Null(cell.LastSeenOf(1));
    }

    [Fact]
    public void OneWhoWasDownedComesBackDowned()
    {
        var cell = new Cell();
        cell.Join(1, At, "abc", condition: new Condition(0, BodyState.Downed));

        Assert.Equal(UpdateResult.Ignored, cell.Update(1, new PlayerState(2, At with { XCm = Silo.XCm - 990 })));
        var you = cell.Tick(5).Single(t => t.PlayerId == 1).Message.You;
        Assert.Equal((0, (int)BodyState.Downed), (you!.Suit, (int)you.Body));
        Assert.Equal(new LastSeen(At, 0, (byte)BodyState.Downed), cell.LastSeenOf(1));
    }

    // The silo came into being where it stood: it stands inside, and walks out any way it likes, as after a take-over.
    [Fact]
    public void OneWhoseLastPlaceHasBecomeSolidWalksOut()
    {
        var cell = new Cell(Ground.SmallWorld) { Silo = true };
        State inside = new(Silo.XCm, Silo.ZCm, 0);
        cell.Join(1, inside, "abc");

        for (var step = 1; step <= 5; step++)
        {
            var turn = (uint)(step * 10);
            cell.Tick(turn);
            Assert.Equal(UpdateResult.Updated, cell.Update(1, new PlayerState(turn, inside with { XCm = Silo.XCm + (step * 40) })));
        }
    }
}
