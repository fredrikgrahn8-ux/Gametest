using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The owner's rule of 24 December 2026: a step that a comrade has begun is taken over only by a new press (Cell.NewPress.cs).
// Two clients as they are: each reads its key in frames (WorkHold) and sends its state fifteen times a second; the states and
// the answers are on their way for a while; the cell server works ten turns a second. Fast, the casing is 400 turns, the lock
// and the vessel 300 each and the lift 200.
public class CellNewPressTests
{
    private const int FrameMs = 5;
    private const int Lock = 1;
    private const int Vessel = 2;

    private static State At(int id) => new(Silo.XCm, id == 1 ? 0 : -500, 0);

    private static readonly State Away = new(Silo.XCm + 20_000, 0, 0);

    private sealed class Two
    {
        private readonly List<(long AtMs, int PlayerId, PlayerState State)> toServer = [];
        private readonly List<(long AtMs, int PlayerId, JobNow Job)> toClient = [];
        private readonly JobNow?[] told = new JobNow?[2];
        private readonly long[] sent = [-1, -1];
        private long nowMs;

        public Two(int delayMs = 25, bool twoHands = true)
        {
            DelayMs = delayMs;
            Cell = Silos(twoHands);
            Cell.Join(1, At(1), "abc");
            Cell.Join(2, At(2), "abc");
        }

        public int DelayMs { get; set; }

        public Cell Cell { get; private set; }

        public uint Turn { get; private set; }

        public WorkHold[] Windows { get; } = [new(), new()];

        public bool[] Key { get; } = new bool[2];

        // Whether the finger is on the key while the client holds no work, as the quiet screen's E does while a comrade works (EKey).
        public bool[] Waits { get; } = new bool[2];

        // The window with the controls when one plays both; 0 when each has its own.
        public int Controls { get; set; }

        // Whether what a client sends now is lost.
        public bool[] Lost { get; } = new bool[2];

        public State[] Places { get; } = [At(1), At(2)];

        public List<HandChange> Hands { get; } = [];

        public JobNow Job(int id) => Cell.JobOf(id)!;

        public JobPause Pause(int id) => (JobPause)Job(id).Pause;

        public static Cell Silos(bool twoHands) => new() { Silo = true, SideBySide = true, TwoHands = twoHands };

        public void Run(int ms)
        {
            for (var end = nowMs + ms; nowMs < end; nowMs += FrameMs)
            {
                foreach (var id in new[] { 1, 2 })
                {
                    Frame(id);
                }

                if (nowMs % TurnClock.TurnMilliseconds == 0)
                {
                    ServerTurn();
                }
            }
        }

        private void ServerTurn()
        {
            Turn++;
            foreach (var (_, id, state) in toServer.Where(s => s.AtMs <= nowMs).ToList())
            {
                Cell.Update(id, state);
            }

            toServer.RemoveAll(s => s.AtMs <= nowMs);
            foreach (var (id, job) in Cell.Work(Turn))
            {
                toClient.Add((nowMs + DelayMs, id, job));
            }

            Hands.AddRange(Cell.HandsChanged);
            Cell.Tick(Turn);
        }

        private void Frame(int id)
        {
            foreach (var (_, _, job) in toClient.Where(m => m.PlayerId == id && m.AtMs <= nowMs).ToList())
            {
                told[id - 1] = job;
            }

            toClient.RemoveAll(m => m.PlayerId == id && m.AtMs <= nowMs);
            var controls = Controls == 0 || Controls == id;
            var beside = Places[id - 1] != Away;
            Windows[id - 1].Look(new WorkSeen(true, controls, controls && Key[id - 1] && !Waits[id - 1], beside, false, true, told[id - 1]) { FingerDown = Key[id - 1] }, nowMs);
            var clientTurn = nowMs * Gametest.Rules.Protocol.Protocol.ClientTurnsPerSecond / 1000;
            if (clientTurn == sent[id - 1])
            {
                return;
            }

            sent[id - 1] = clientTurn;
            if (!Lost[id - 1])
            {
                var window = Windows[id - 1];
                toServer.Add((nowMs + DelayMs, id, PlayerState.Of((uint)clientTurn + 1, Places[id - 1], false, window.Held, (byte)WorkWay.Fast, window.Presses)));
            }
        }

        // An older state of a player, come late.
        public void Late(int id, bool working, int press) =>
            Cell.Update(id, PlayerState.Of(1, Places[id - 1], false, working, (byte)WorkWay.Fast, press));

        public void Hold(int id, int ms)
        {
            Key[id - 1] = true;
            Run(ms);
        }

        public void LetGo(int id, int ms = 500)
        {
            Key[id - 1] = false;
            Run(ms);
        }

        // Another cell server has them both from now on; with nothing kept, the first one fell.
        public void MoveTo(Cell other, bool fell)
        {
            Assert.True(other.TakeSiloSave(Cell.SiloSave()!));
            foreach (var id in new[] { 1, 2 })
            {
                if (fell)
                {
                    other.Expect(id);
                }
                else
                {
                    other.Adopt(Cell.Release(id)!);
                }
            }

            Cell = other;
        }
    }

    // The casing is off, by the first; the other has begun its own step beside, a while behind. The first is on the lock.
    private static Two SideBySide(int behindMs = 5_000, int delayMs = 25, bool twoHands = true)
    {
        var two = new Two(delayMs, twoHands);
        two.Hold(1, 41_000);
        two.Run(behindMs);
        two.Key[1] = true;
        two.Run(2_000);
        Assert.Equal((byte)1, two.Job(1).DoneSteps);
        Assert.Equal((Lock, Vessel), ((int)two.Job(1).Step!, (int)two.Job(2).Step!));
        return two;
    }

    // As above, and the first has finished the lock with the key down while the vessel lies half done, let go by the other.
    private static Two DoneBesideAHalfStep(bool twoHands = true, int delayMs = 25)
    {
        var two = SideBySide(delayMs: delayMs, twoHands: twoHands);
        two.LetGo(2);
        two.Run(30_000);
        Assert.Equal((byte)0b0011, two.Job(1).DoneSteps);
        return two;
    }

    private static int VesselTurns(Two two)
    {
        Assert.Equal((byte)Vessel, two.Job(2).Step);
        return two.Job(2).TurnsIntoStep;
    }

    // The review's case (quiet-match, review 2, question 3): one finishes its step with the key down about the turn in which the
    // comrade lets go of a half-done one. Whichever comes first, by however little, the comrade's work stands.
    [Theory]
    [InlineData(25)]
    [InlineData(50)]
    public void TheComradesHalfStepStandsWhicheverComesFirst(int delayMs)
    {
        var inTheSameTurn = 0;
        for (var early = -300; early <= 300; early += 20)
        {
            var two = SideBySide(delayMs: delayMs);
            while (two.Job(1).TurnsIntoStep < 290)
            {
                two.Run(FrameMs);
            }

            var worked = 0;
            two.Run(700 - early);
            two.Key[1] = false;
            var (doneAt, letGoAt) = (0u, 0u);
            for (var i = 0; i < 40; i++)
            {
                two.Run(TurnClock.TurnMilliseconds);
                doneAt = doneAt == 0 && two.Job(1).DoneSteps == 0b0011 ? two.Turn : doneAt;
                letGoAt = letGoAt == 0 && !two.Job(2).Working ? two.Turn : letGoAt;
                Assert.True(VesselTurns(two) >= worked, $"{early} ms: {worked} turns became {VesselTurns(two)}");
                worked = VesselTurns(two);
            }

            inTheSameTurn += doneAt == letGoAt ? 1 : 0;
            Assert.InRange(worked, 200, 299);
            Assert.DoesNotContain(two.Hands, h => h.TurnsDoneOver > 0);
            Assert.Equal(JobPause.PressAgain, two.Pause(1));

            // The other goes on with it where it was.
            two.Hold(2, 1_000);
            Assert.InRange(VesselTurns(two), worked + 5, worked + 10);
        }

        Assert.True(inTheSameTurn > 0, "the two never came in the same turn");
    }

    // The same with the tank done by the one who holds on, and the lock left half done.
    [Theory]
    [InlineData(25)]
    [InlineData(50)]
    public void TheTankDoneTheLocksWorkStands(int delayMs)
    {
        var two = SideBySide(delayMs: delayMs);
        two.LetGo(1);
        two.Run(40_000);
        Assert.Equal((byte)0b0101, two.Job(2).DoneSteps);
        Assert.Equal(JobPause.PressAgain, two.Pause(2));
        Assert.Equal((byte)Lock, two.Job(1).Step);
        Assert.InRange(two.Job(1).TurnsIntoStep, 60, 90);
        Assert.DoesNotContain(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // One waits with the key down beside the comrade who works, who lets go for a moment to look round: the work stands, and
    // the comrade goes on where it was. The same when both pressed at once, and the one who waits has never had a step.
    [Theory]
    [InlineData(30_000)]
    [InlineData(0)]
    public void OneWhoWaitsBesideWithTheKeyDownDoesNotTakeTheStep(int waitsFromMs)
    {
        var two = new Two();
        two.Hold(1, waitsFromMs);
        two.Hold(2, 35_000 - waitsFromMs);
        Assert.Equal(JobPause.OtherHand, two.Pause(2));
        var worked = two.Job(1).TurnsIntoStep;
        two.LetGo(1, 300);

        Assert.Equal(JobPause.PressAgain, two.Pause(2));
        Assert.False(two.Job(2).Working);
        two.Hold(1, 1_000);
        Assert.InRange(two.Job(1).TurnsIntoStep, worked + 5, worked + 12);
        Assert.Empty(two.Hands);

        // Let go and pressed again, while the comrade's hand is off it, it is a new press.
        two.LetGo(1);
        two.LetGo(2, 200);
        two.Hold(2, 1_000);
        Assert.Single(two.Hands, h => h is { From: 1, To: 2, TurnsDoneOver: > 0 });
    }

    // The same with E, which holds no work while the comrade works (review 4 of the quiet match, I2). The comrade ends the step,
    // begins the next and lets go at once; the client still has the card of a free step, and works. It passes the begun one by.
    [Fact]
    public void OneWhoWaitsWithoutHoldingWorkDoesNotTakeTheNextStepEither()
    {
        var two = new Two(delayMs: 100);
        two.Hold(1, 35_000);
        two.Waits[1] = true;
        two.Hold(2, 1_000);
        while (two.Job(1).DoneSteps == 0)
        {
            two.Run(FrameMs);
        }

        two.LetGo(1, 300);
        var begun = two.Job(1).TurnsIntoStep;
        Assert.Equal((byte)Lock, two.Job(1).Step);
        Assert.InRange(begun, 1, 5);
        two.Waits[1] = false;
        two.Run(1_000);

        Assert.True(two.Job(2).Working);
        Assert.Equal((byte)Vessel, two.Job(2).Step);
        Assert.Equal(((byte)Lock, begun), (two.Job(1).Step!.Value, two.Job(1).TurnsIntoStep));
        Assert.DoesNotContain(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // A press on a step that lies half done is fair, also when the client holds no work before some turns later.
    [Fact]
    public void ANewPressThatWorksSomeTurnsLaterTakesTheStepOver()
    {
        var two = new Two(delayMs: 100);
        two.Hold(1, 10_000);
        two.Waits[1] = true;
        two.Hold(2, 1_000);
        two.LetGo(1);
        two.LetGo(2, 200);
        two.Hold(2, 1_000);
        Assert.Empty(two.Hands);
        two.Waits[1] = false;
        two.Run(1_000);

        Assert.Single(two.Hands, h => h is { From: 1, To: 2, TurnsDoneOver: > 0 });
    }

    // A press on the way is new still when another cell server takes the player over: the one left knows of no half step.
    [Fact]
    public void APressOnTheWayIsNotSpentByTheServerThatIsLeft()
    {
        var two = new Two();
        two.Places[0] = Away;
        two.Hold(1, 1_000);

        var handOver = two.Cell.Release(1)!;
        Assert.Equal((1, false), (handOver.Press, handOver.PressSpent));
    }

    // What nobody has begun is still taken by the key that waited: the casing done, the one beside goes on to the tank.
    [Fact]
    public void OneWhoWaitedTakesAFreeStep()
    {
        var two = new Two();
        two.Hold(1, 20_000);
        two.Hold(2, 25_000);

        Assert.Equal((byte)Vessel, two.Job(2).Step);
        Assert.True(two.Job(2).Working);
        Assert.Equal(1, two.Windows[1].Presses);
    }

    [Fact]
    public void LetGoAndPressedAgainItTakesTheStepOverAsToday()
    {
        var two = DoneBesideAHalfStep();
        Assert.Equal(JobPause.PressAgain, two.Pause(1));
        Assert.True(two.Job(1).OtherHand);

        two.LetGo(1, 200);
        Assert.Equal(JobPause.None, two.Pause(1));
        two.Hold(1, 1_000);

        Assert.True(two.Job(1).Working);
        var over = Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
        Assert.Equal((2, 1, Vessel + 1), (over.From, over.To, over.Step));
    }

    // A press that is a new one is known by its number: also when the key was up for less than a state, or every state with it
    // up was lost.
    [Theory]
    [InlineData(20, false)]
    [InlineData(400, true)]
    public void AShortLetGoOrALostOneIsStillANewPress(int upMs, bool lost)
    {
        var two = DoneBesideAHalfStep();
        two.Lost[0] = lost;
        two.LetGo(1, upMs);
        two.Key[0] = true;
        two.Run(FrameMs);
        two.Lost[0] = false;
        two.Run(1_000);

        Assert.True(two.Job(1).Working);
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // Silence longer than a hold is believed, and a state from before that comes late, make no new press.
    [Fact]
    public void SilenceAndLateStatesMakeNoPressUp()
    {
        var two = DoneBesideAHalfStep();
        two.Lost[0] = true;
        two.Run(3_000);
        Assert.Equal(JobPause.None, two.Pause(1));
        two.Late(1, working: false, press: 0);
        two.Late(1, working: true, press: 9);
        two.Lost[0] = false;
        two.Run(1_000);

        Assert.Equal(JobPause.PressAgain, two.Pause(1));
        Assert.DoesNotContain(two.Hands, h => h.TurnsDoneOver > 0);
    }

    [Fact]
    public void WalkingAwayAndBackWithTheKeyDownIsNoNewPress()
    {
        var two = DoneBesideAHalfStep();
        two.Places[0] = Away;
        two.Run(1_000);
        Assert.False(two.Windows[0].Held);
        two.Places[0] = At(1);
        two.Run(2_000);

        Assert.True(two.Windows[0].Held);
        Assert.Equal(JobPause.PressAgain, two.Pause(1));
    }

    // One's own half step is taken over by the comrade while one is away with the key down; back, one does not take it again.
    [Fact]
    public void AStepBrokenOffAndTakenIsNotTakenBackByTheSameHold()
    {
        var two = SideBySide();
        two.LetGo(2);
        two.Places[0] = Away;
        two.Run(1_000);
        two.Hold(2, 3_000);
        Assert.Equal((byte)Vessel, two.Job(2).Step);

        two.Run(30_000);
        Assert.Equal((byte)0b0101, two.Job(2).DoneSteps);
        two.LetGo(2);
        two.Hold(2, 3_000);
        Assert.Equal((byte)Lock, two.Job(2).Step);
        two.LetGo(2);
        two.Places[0] = At(1);
        two.Run(2_000);

        Assert.Equal(JobPause.PressAgain, two.Pause(1));
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // The same when the key went down again before the comrade took the step, but out of reach: that hold never had it.
    [Fact]
    public void AHoldFromBeforeTheTakeOverDoesNotTakeItBack()
    {
        var two = SideBySide();
        two.LetGo(1);
        two.Places[0] = new State(Silo.XCm + 600, 0, 0);
        two.Hold(1, 1_000);
        Assert.Equal(JobPause.OutOfReach, two.Pause(1));
        two.Run(30_000);
        two.LetGo(2);
        two.Hold(2, 3_000);
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
        two.LetGo(2);
        two.Places[0] = At(1);
        two.Run(2_000);

        Assert.Equal(JobPause.PressAgain, two.Pause(1));
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // What nobody has begun is as it was: the key held on from one's own step takes it.
    [Fact]
    public void AFreeStepIsTakenByTheKeyStillHeld()
    {
        var two = new Two();
        two.Hold(1, 41_000 + 31_000 + 5_000);

        Assert.Equal((byte)0b0011, two.Job(1).DoneSteps);
        Assert.Equal((byte)Vessel, two.Job(1).Step);
        Assert.True(two.Job(1).Working);
        Assert.Equal(1, two.Windows[0].Presses);
    }

    // Half a step that another has begun is passed by for one that nobody has.
    [Fact]
    public void PastAHalfStepItTakesTheFreeOne()
    {
        var two = new Two();
        two.Hold(1, 10_000);
        two.Places[0] = Away;
        two.Run(1_000);
        two.Hold(2, 44_000);
        two.LetGo(2);
        Assert.Equal(((byte)1, (byte)Lock), (two.Job(2).DoneSteps!.Value, two.Job(2).Step!.Value));
        var worked = two.Job(2).TurnsIntoStep;
        Assert.InRange(worked, 20, 50);

        two.Places[0] = At(1);
        two.Run(2_000);
        Assert.Equal((byte)Vessel, two.Job(1).Step);
        Assert.True(two.Job(1).Working);
        Assert.Equal(1, two.Windows[0].Presses);
        Assert.Equal(worked, two.Job(2).TurnsIntoStep);
    }

    // The lift is as it was: with one hand on each step, one who holds on from its own step lifts what another began to lift.
    [Fact]
    public void TheLiftIsNotTouchedByTheRule()
    {
        var two = SideBySide(twoHands: false);
        two.Run(36_000);
        Assert.Equal((byte)0b0111, two.Job(1).DoneSteps);
        Assert.True(two.Job(2).Working);
        two.LetGo(2);
        two.Run(1_000);

        Assert.True(two.Job(1).Working);
        Assert.Contains(two.Hands, h => h is { From: 2, To: 1, Step: 4, TurnsDoneOver: > 0 });
    }

    // K: a run asked for before its own step ended stops at the comrade's half step, and says why; asked for anew it takes it.
    [Fact]
    public void ASafeRunTakesTheHalfStepOnlyWhenAskedForAnew()
    {
        var two = SideBySide();
        two.LetGo(2);
        two.LetGo(1);
        two.Places[1] = Away;
        two.Run(500);
        two.Cell.AskSafely(1, true);
        two.Run(200);
        Assert.True(two.Job(1).Safely);
        two.Run(100_000);

        Assert.Equal((byte)0b0011, two.Job(1).DoneSteps);
        Assert.False(two.Job(1).Safely);
        Assert.Equal((byte)SafelyReason.PressAgain, two.Job(1).SafelyWhy);
        Assert.InRange(VesselTurns(two), 20, 40);
        Assert.DoesNotContain(two.Hands, h => h.TurnsDoneOver > 0);

        two.Cell.AskSafely(1, true);
        two.Run(1_000);
        Assert.True(two.Job(1).Safely);
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // The run is stopped by F, and that press goes on with the step the run had.
    [Fact]
    public void TheHoldThatStopsTheRunGoesOnWithItsStep()
    {
        var two = DoneBesideAHalfStep();
        two.LetGo(1);
        two.Places[1] = Away;
        two.Run(500);
        two.Cell.AskSafely(1, true);
        two.Run(1_000);
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
        two.Hold(1, 1_000);

        Assert.False(two.Job(1).Safely);
        Assert.True(two.Job(1).Working);
        Assert.InRange(two.Job(1).TurnsIntoStep, 5, 30);
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // One person, one keyboard, two windows and F1: the window left behind holds on and frees the tank while the key is up at
    // the lock. Its hold is the old one; back there, F pressed anew is a new one.
    [Fact]
    public void TheWindowBehindDoesNotTakeWhatTheOneInFrontHasLetGoOf()
    {
        var two = SideBySide();
        two.Controls = 1;
        two.Key[1] = false;
        two.Run(1_000);
        Assert.True(two.Windows[1].HoldsOn);
        Assert.True(two.Job(2).Working);
        two.LetGo(1);
        two.Run(40_000);

        Assert.Equal((byte)0b0101, two.Job(2).DoneSteps);
        Assert.False(two.Windows[1].Held);
        Assert.InRange(two.Job(1).TurnsIntoStep, 60, 100);
        Assert.DoesNotContain(two.Hands, h => h.TurnsDoneOver > 0);
        Assert.Equal(1, two.Windows[1].Presses);

        two.Controls = 2;
        two.Run(500);
        two.Hold(2, 1_000);
        Assert.Equal(2, two.Windows[1].Presses);
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
    }

    // Handed over to another cell server the press goes with the player; after a fall nothing is known of it, and it is old.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnotherCellServerJudgesTheSame(bool fell)
    {
        var two = SideBySide();
        two.LetGo(2);
        two.Run(30_000);
        Assert.Equal((byte)0b0011, two.Job(1).DoneSteps);
        two.Places[0] = Away;
        two.Run(500);
        two.MoveTo(Two.Silos(twoHands: true), fell);
        two.Run(500);
        two.Hold(2, 3_000);
        two.LetGo(2);
        Assert.InRange(VesselTurns(two), 20, 40);

        two.Places[0] = At(1);
        two.Run(2_000);
        Assert.Equal(JobPause.PressAgain, two.Pause(1));
        Assert.InRange(VesselTurns(two), 20, 40);

        two.LetGo(1, 200);
        two.Hold(1, 1_000);
        Assert.True(two.Job(1).Working);
        Assert.Single(two.Hands, h => h.TurnsDoneOver > 0);
    }

    [Fact]
    public void TheNumberOfThePressGoesRoundAndTheStateStaysOneByteLonger()
    {
        foreach (var press in Enumerable.Range(0, 40))
        {
            var sent = PlayerState.Of(123_456, new State(-250_000, 250_000, 17_999), true, true, (byte)WorkWay.Fast, press);
            var back = Assert.IsType<PlayerState>(Codec.Decode(Codec.Encode(sent)));
            Assert.Equal((press % PlayerState.Presses, (byte)WorkWay.Fast, true), (back.Press, back.Way, back.Working));
            Assert.True(Codec.Encode(sent).Length <= 24);
        }

        // What is not a way stays none.
        Assert.False(WorkWays.IsWay(PlayerState.Of(1, At(1), false, true, 9, 5).Way));
    }

    [Fact]
    public void AHandOverKeepsThePress()
    {
        var handOver = new HandOver(7, At(1), 9, Press: 11, PressSpent: true);
        var back = Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(handOver));

        Assert.Equal(handOver, back);
        Assert.NotEqual(handOver, handOver with { PressSpent = false });
        Assert.NotEqual(handOver, handOver with { Press = 10 });
    }

    [Fact]
    public void ThePlayerIsToldToLetGoAndPressAgain()
    {
        Assert.Equal(
            "another hand has begun to bypass the lock: let go, then hold F to take it over; it starts over",
            JobText.Work(1, 9, false, JobPause.PressAgain, true, WorkWay.Fast, 1000, otherHand: true));
        Assert.Equal("another hand has begun what is left: press K again to take it over", JobText.SafelyWhy(SafelyReason.PressAgain, 1));
    }
}
