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

    // Two half steps at once: the lock lies free when the third presses, walking, and the tank is worked. What it pressed for is
    // the lock alone, also when the one who began the lock is back at it and the tank lies free instead.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APressForAFreeStepDoesNotTakeOneThatWasWorkedThen(bool lockStaysFree)
    {
        var cell = AtTheSilo();
        cell.Join(3, Waits with { XCm = Waits.XCm + 500 }, "abc");
        List<HandChange> hands = [];
        void Turns(uint from, uint to, bool first, bool second, int third, bool thirdStands)
        {
            for (var turn = from; turn <= to; turn++)
            {
                var client = (turn * 3 / 2) + 1;
                cell.Update(1, PlayerState.Of(client, Works, false, first, (byte)WorkWay.Fast, (int)from));
                cell.Update(2, PlayerState.Of(client, Waits, false, second, (byte)WorkWay.Fast, (int)from));
                cell.Update(3, PlayerState.Of(client, Waits with { XCm = Waits.XCm + (thirdStands ? 200 : 500) }, false, third > 0, (byte)WorkWay.Fast, third));
                cell.Work(turn);
                hands.AddRange(cell.HandsChanged);
                cell.Tick(turn);
            }
        }

        // The casing off by the first, which goes on with the lock; the second at the tank.
        Turns(1, 420, true, false, 0, false);
        Turns(421, 500, true, true, 0, false);
        Turns(501, 520, false, true, 0, false);
        hands.Clear();
        Turns(521, 540, false, true, 1, false);
        Assert.Equal((byte)1, cell.JobOf(1)!.DoneSteps);

        // The tank free too, and the lock as it was or its own hand's again; and the third comes to rest with the key down.
        Turns(541, 560, !lockStaysFree, false, 1, true);

        Assert.Equal(lockStaysFree ? [(1, 3, 2)] : [], hands.Select(h => (h.From, h.To, h.Step)));
        Assert.Equal(lockStaysFree ? JobPause.None : JobPause.PressAgain, (JobPause)cell.JobOf(3)!.Pause);
        if (!lockStaysFree)
        {
            Turns(561, 562, true, false, 2, true);
            Assert.Equal((2, 3, 3), hands.Select(h => (h.From, h.To, h.Step)).Single());
        }
    }

    // The key E acts when it goes down and at nothing after that; and no press of it touches a comrade's step.
    [Fact]
    public void TheKeyThatPicksUpDoesNothingAtAComradesStep()
    {
        var cell = AtTheSilo();
        var key = new KeyPress();
        List<uint> acts = [];
        List<HandChange> hands = [];
        for (var turn = 1u; turn <= 450; turn++)
        {
            var client = (turn * 3 / 2) + 1;
            cell.Update(1, PlayerState.Of(client, Works, false, turn <= LetsGoAt, (byte)WorkWay.Fast, 1));
            cell.Update(2, PlayerState.Of(client, turn < 340 ? Waits with { XCm = Waits.XCm + 500 } : Waits, false, false, (byte)WorkWay.Fast));
            if (key.Pressed(turn is >= 50 and < 400 or >= 410))
            {
                acts.Add(turn);
                Assert.Null(cell.TryPickUp(2, 0, turn).Booking);
            }

            cell.Work(turn);
            hands.AddRange(cell.HandsChanged);
            cell.Tick(turn);
        }

        Assert.Equal([50u, 410u], acts);
        Assert.Empty(hands);
        Assert.Equal((int)LetsGoAt, cell.JobOf(1)!.TurnsIntoStep);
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

    // A key that acts when it is pressed and never by being held: one act for each time it goes down, however long it stays there.
    private sealed class KeyPress
    {
        private bool wasDown;

        // Looked at once a turn; true in the one it went down in.
        public bool Pressed(bool down)
        {
            var pressed = down && !wasDown;
            wasDown = down;
            return pressed;
        }
    }
}
