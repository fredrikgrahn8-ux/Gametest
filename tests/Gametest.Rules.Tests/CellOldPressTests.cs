using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A press of the work key from before a step lay free never takes it over, also when the one who holds the key could not have
// worked meanwhile (Cell.NewPress.cs, review 4): one works the casing for 35 s and lets go for a second, and the other, who has
// had the key down by one press since long before, comes to rest beside it in that second.
public class CellOldPressTests
{
    private const int Tool = 5;
    private const int Torch = 7;
    private const uint LetsGoAt = 350;

    private static readonly State Works = new(Silo.XCm, 0, 0);
    private static readonly State Waits = new(Silo.XCm, -500, 0);

    [Theory]
    [InlineData("stands beside")]
    [InlineData("walks about")]
    [InlineData("out of reach")]
    [InlineData("changes tools")]
    public void OneWhoCouldNotWorkMeanwhileDoesNotTakeTheStepOver(string how)
    {
        var cell = AtTheSilo();
        List<HandChange> hands = [];
        for (var turn = 1u; turn <= 380; turn++)
        {
            Turn(cell, turn, how, 1, hands);
        }

        Assert.Empty(hands);
        Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(2)!.Pause);
        Assert.InRange(cell.JobOf(1)!.TurnsIntoStep, 360, 380);
        Assert.True(cell.JobOf(1)!.Working);
    }

    // And while the step lies free, one who comes with a press from before is told what to do, and a new press takes it over.
    [Theory]
    [InlineData("walks about")]
    [InlineData("out of reach")]
    [InlineData("changes tools")]
    public void ItIsToldToPressAgainAndThenHasIt(string how)
    {
        var cell = AtTheSilo();
        List<HandChange> hands = [];
        for (var turn = 1u; turn <= 356; turn++)
        {
            Turn(cell, turn, how, 1, hands);
        }

        Assert.Equal((byte)JobPause.PressAgain, cell.JobOf(2)!.Pause);
        Turn(cell, 357, how, 2, hands);
        Turn(cell, 358, how, 2, hands);

        Assert.Equal(new HandChange(1, 2, 1, (int)LetsGoAt), Assert.Single(hands));
        Assert.True(cell.JobOf(2)!.Working);
    }

    // The step lies half done already when the press is made, far off or on the way: that press is a new one when it gets there.
    [Fact]
    public void APressMadeWhileTheStepLiesFreeTakesItOnArrival()
    {
        var cell = AtTheSilo();
        List<HandChange> hands = [];
        for (var turn = 1u; turn <= 400; turn++)
        {
            var client = (turn * 3 / 2) + 1;
            cell.Update(1, PlayerState.Of(client, Works, false, turn <= 300, (byte)WorkWay.Fast, 1));
            var at = turn < 380 ? Waits with { XCm = Waits.XCm + 500 } : Waits;
            cell.Update(2, PlayerState.Of(client, at, false, turn >= 330, (byte)WorkWay.Fast, turn >= 330 ? 1 : 0));
            cell.Work(turn);
            hands.AddRange(cell.HandsChanged);
            cell.Tick(turn);
        }

        Assert.Equal((1, 2), (Assert.Single(hands).From, hands[0].To));
    }

    private static Cell AtTheSilo()
    {
        var cell = new Cell
        {
            Silo = true,
            SideBySide = true,
            TwoHands = true,
            GroundThings = [(Tool, Waits.XCm + 100, Waits.ZCm, GearThings.TestTool), (Torch, Waits.XCm + 100, Waits.ZCm, GearThings.CuttingTorch)],
        };
        cell.Join(1, Works, "abc");
        cell.Join(2, Waits, "abc");
        cell.TakeThings(new ThingsReply([]), 0);
        foreach (var thing in new[] { Tool, Torch })
        {
            cell.Settle(cell.TryPickUp(2, thing, 1).Booking!.Key, BookOutcome.Booked, 1);
        }

        cell.TryPlace(2, Tool, (byte)GearPlace.Tool, 1);
        return cell;
    }

    // One turn: the first works but for the second from LetsGoAt; the other has the key down by the press given, and comes to rest
    // just as the first lets go.
    private static void Turn(Cell cell, uint turn, string how, byte press, List<HandChange> hands)
    {
        var client = (turn * 3 / 2) + 1;
        var changes = how == "changes tools";
        if (changes && turn == LetsGoAt - 34)
        {
            Assert.Equal(ThingRefusal.None, cell.TryPlace(2, Torch, (byte)GearPlace.Tool, turn));
        }

        cell.Update(1, PlayerState.Of(client, Works, false, turn is <= LetsGoAt or > LetsGoAt + 10, (byte)WorkWay.Fast, turn > LetsGoAt ? 2 : 1));
        var at = how switch
        {
            "walks about" when turn < LetsGoAt => Waits with { XCm = Waits.XCm + ((int)(turn % 4 < 2 ? turn % 4 : 4 - (turn % 4)) * 40) },
            "out of reach" when turn <= LetsGoAt => Waits with { XCm = Waits.XCm + 500 },
            _ => Waits,
        };
        cell.Update(2, PlayerState.Of(client, at, false, turn >= (changes ? LetsGoAt - 33 : 50), (byte)WorkWay.Fast, press));
        cell.Work(turn);
        cell.FinishMoves(turn);
        hands.AddRange(cell.HandsChanged);
        cell.Tick(turn);
    }
}
