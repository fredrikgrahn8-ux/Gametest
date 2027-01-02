using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.Fights;

// Whoever logs out of a fight, by the card or by the cross, and whoever comes back to a body: in a world with the way to log out, and
// in one that is kept over the night. The figures are the tests' own: a suit of 200, a body of 50 and a pause of a second.
public class FightLeavingTests
{
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const int One = 1;
    private const int Two = 2;

    // The turn before the first, how long a full lock takes on one who stands still, and how long one stands after the window.
    private const uint Start = 500;
    private const uint Locks = 60;
    private const uint Stands = LogOut.Seconds * 10;

    private static readonly FightWorld Ours = new(FightFile.Parse(OurFight.Json), 0x9E37_79B9_7F4A_7C15, OurFight.Json);
    private static readonly uint Pause = (uint)Ours.Figures.PauseTurns;
    private static readonly uint Kept = (uint)Ours.Figures.PressKeptTurns;
    private static readonly State AtOne = new(-136_900, -36_900, 1_100);
    private static readonly State AtTwo = new(-136_400, -36_900, 2_200);

    // He has the other marked, has just fired, and has pressed again. The card lets go of the press and the cross of the mark too; the
    // body stands and is hit, and nothing goes off in the thirty seconds. When it is gone he is nobody's mark, and he comes in again as
    // hurt as he was, cold, with nobody marked, and fires when he has been back for his thirty seconds.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoLogsOutInTheMiddleOfAFightStandsThereAndNothingOfHisGoesOff(bool byWindow)
    {
        var (cell, turn) = Locked(logOut: true);
        cell.Press(Two, Burst, 1, ++turn);
        Turn(cell, turn);
        turn = Run(cell, turn, Pause - Kept);
        cell.Press(Two, Burst, 2, turn + 1);
        if (byWindow)
        {
            Assert.True(cell.WindowLeft(Two));
        }
        else
        {
            cell.AskLogOut(Two, on: true);
        }

        var gone = turn + Stands;
        Assert.Equal((byWindow ? null : One, byWindow ? 0 : FightLock.Full), (cell.FighterOf(Two)!.Marked, cell.FighterOf(Two)!.Lock));
        cell.Press(One, Burst, 1, ++turn);
        Assert.Equal([One], WhoFired(Turn(cell, turn)));
        Assert.True(cell.FighterOf(Two)!.SuitTenths < 2_000, "the body that stands there was not hit");
        while (turn < gone - 1)
        {
            Assert.Empty(WhoFired(Turn(cell, ++turn)));
            Assert.Empty(cell.Leaving(turn));
        }

        Assert.Empty(WhoFired(Turn(cell, ++turn)));
        Assert.Equal([Two], cell.Leaving(turn));
        Assert.Equal(Two, cell.FighterOf(One)!.Marked);
        var body = cell.FighterOf(Two)!.BodyTenths;
        var last = cell.LastSeenOf(Two)!;
        Assert.InRange(last.Suit, 1, 99);
        cell.Leave(Two);
        Turn(cell, ++turn);
        Assert.Equal((null, null), (cell.FighterOf(Two), cell.FighterOf(One)!.Marked));

        cell.Join(Two, last.Place, "abc", 2, condition: new(last.Suit, (BodyState)last.Body), returns: true, bodyTenths: last.BodyTenths);
        var he = cell.FighterOf(Two)!;
        Assert.Equal((last.Suit * 20, body, 0, null, 0), (he.SuitTenths, he.BodyTenths, he.Heat, he.Marked, he.Lock));
        Assert.Equal(One, cell.Mark(Two, turn));
        turn = Run(cell, turn, (LogOut.BackSeconds * 10) - 1);
        cell.Press(Two, Burst, 1, turn + 1);
        Assert.Equal([Two], WhoFired(Turn(cell, turn + 1)));
    }

    // A new window begins with its hands at rest, also in a fight: what waited was pressed at the window before, and nobody at this one
    // would know why it goes off. So whether the old window was closed first or not.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANewWindowDoesNotFireWhatWasPressedAtTheOldOne(bool closedFirst)
    {
        var (cell, turn) = Locked(logOut: true);
        cell.Press(Two, Burst, 1, ++turn);
        Turn(cell, turn);
        turn = Run(cell, turn, Pause - Kept);
        cell.Press(Two, Burst, 2, turn + 1);
        if (closedFirst)
        {
            cell.WindowLeft(Two);
        }

        Assert.True(cell.WindowBack(Two));
        Assert.Equal(One, cell.FighterOf(Two)!.Marked ?? cell.Mark(Two, turn));
        for (var until = turn + Kept + 2; turn < until;)
        {
            Assert.Empty(WhoFired(Turn(cell, ++turn)));
            Assert.Empty(cell.AnswersToTell());
        }

        cell.Press(Two, Burst, 1, ++turn);
        Assert.Equal([Two], WhoFired(Turn(cell, turn)));
        Assert.Equal((1, 0), (Assert.Single(cell.AnswersToTell()).Answer.Number, cell.AnswersToTell()[0].Answer.Why));
    }

    // He runs as the burst fells him, so his window has him 3 m on. It is closed, and a new one opened while he lies there: that one has
    // him where he lies, and what it says before it is told is no step from his start. He is whole there and fires.
    [Fact]
    public void WhoComesBackToABodyThatLiesThereStandsUpAtItsStartAndFights()
    {
        var start = StartOf(1);
        var lies = start with { ZCm = start.ZCm + 40 };
        var (cell, turn) = Locked(logOut: true, trial: true, two: lies);
        Harms(cell, Two, 2_499, turn);
        cell.Press(One, Burst, 1, ++turn);
        cell.Update(Two, new PlayerState(5_000, lies));
        Turn(cell, turn);
        var fell = turn;
        Assert.Equal((0, new Condition(0, BodyState.Downed)), (cell.FighterOf(Two)!.BodyTenths, Of(cell, Two)));
        cell.Update(Two, new PlayerState(5_001, lies with { ZCm = lies.ZCm + 300 }));
        turn = Run(cell, turn, 20);

        cell.WindowLeft(Two);
        turn = Run(cell, turn, 20);
        Assert.True(cell.WindowBack(Two));
        Assert.Equal((lies, OurFight.Json), (cell.WelcomeOf(Two, "abc")!.Place, cell.WelcomeOf(Two, "abc")!.Fight));
        cell.Press(Two, Burst, 1, turn + 1);
        Assert.Empty(WhoFired(Turn(cell, ++turn)));
        Assert.Equal((byte)FightRefusal.Down, Assert.Single(cell.AnswersToTell()).Answer.Why);
        Run(cell, turn, fell + 60 - turn);

        turn = fell + 60;
        Assert.Equal((2_000, 500), (cell.FighterOf(Two)!.SuitTenths, cell.FighterOf(Two)!.BodyTenths));
        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(1, lies)));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(2, start)));
        Assert.Equal(One, cell.Mark(Two, turn));
        cell.Press(Two, Burst, 2, turn + 1);
        Assert.Equal([Two], WhoFired(Turn(cell, turn + 1)));
    }

    // All was closed in the middle of it: one stood there hurt with his window gone, hot and waiting, and one lay there. The next evening
    // the first is where he stood, as hurt, cold, with nobody marked and no clock. The second begins whole at his start, whatever his row
    // says that his body had left.
    [Fact]
    public void AWorldClosedInTheMiddleOfAFightGoesOnWithTheWoundsAndNotWithTheHeat()
    {
        var (cell, turn) = Locked(logOut: true, trial: true);
        cell.Press(One, Burst, 1, ++turn);
        Turn(cell, turn);
        Harms(cell, One, 2_123, turn);
        Harms(cell, Two, 2_500, turn);
        cell.WindowLeft(One);
        turn = Run(cell, turn, 5);
        SavedPlayer[] rows = [.. cell.Saves().Select(s => Codec.DecodeInternal<SavedPlayer>(Codec.EncodeInternal(new SavedPlayer(s, 0, 0, 0, turn))))];
        var kept = rows.Single(r => r.Player.PlayerId == One).Player;
        Assert.True(kept is { Away: true, LeavesAt: > 0, Fight: { Heat: > 0, ActsFrom: > 0 } }, "he is not in the middle of it");
        Assert.Equal(0, rows.Single(r => r.Player.PlayerId == Two).Player.Fight!.BodyTenths);

        var world = new World(Car, new Registry(Car.Partition, Car.CellManager));
        world.Resume(rows);
        var next = New(logOut: true, trial: true);
        turn += 500_000;
        next.Tick(turn);
        foreach (var (who, row) in new[] { (One, rows[0]), (Two, rows[1]) })
        {
            var reply = Codec.DecodeInternal<JoinReply>(Codec.EncodeInternal(world.Join(who)));
            Assert.Equal(who == One, reply.Returns);
            next.Join(who, reply.Place, "abc", reply.PlaceNumber, condition: new(reply.Suit, (BodyState)reply.Body), returns: reply.Returns, bodyTenths: reply.BodyTenths);
            next.WearAgain(who, row.Player);
        }

        turn = Run(next, turn, 2);
        var (one, two) = (next.FighterOf(One)!, next.FighterOf(Two)!);
        Assert.Equal((0, 377, 0, null, 0u), (one.SuitTenths, one.BodyTenths, one.Heat, one.Marked, one.ActsFrom));
        Assert.Equal((2_000, 500, 0, null), (two.SuitTenths, two.BodyTenths, two.Heat, two.Marked));
        Assert.Equal((AtOne, StartOf(1)), (PlaceOf(next, One), PlaceOf(next, Two)));
        Assert.False(next.IsAway(One));
        Assert.False(next.IsTrialOn);
        Run(next, turn, Stands + 5);
        Assert.Empty(next.Leaving(turn + Stands + 5));
    }

    // One who was hurt as he left, and who is let in where the town is: it mends him before anybody sees him.
    [Fact]
    public void WhoComesInHurtInTownIsWholeInTheFirstTurn()
    {
        var cell = new Cell { Fight = Ours, LogOut = true, Outpost = true };
        cell.Tick(Start);
        cell.Join(One, new(Outpost.XCm, Outpost.ZCm + 1_500, 0), "abc", 1, condition: new(0, BodyState.Damaged), returns: true, bodyTenths: 77);
        Assert.Equal(77, cell.FighterOf(One)!.BodyTenths);
        Turn(cell, Start + 1);
        Assert.Equal((2_000, 500, Condition.Fresh), (cell.FighterOf(One)!.SuitTenths, cell.FighterOf(One)!.BodyTenths, Of(cell, One)));
    }

    private static readonly Preset Car = OutpostPresetTests.Load("fight-car") with { LogOut = true };

    private static State StartOf(int place) => Car.PlaceFor(place);

    private static Cell New(bool logOut, bool trial) => new(Ground.SmallWorld) { Fight = Ours, Car = trial, LogOut = logOut, Trial = trial ? new TrialWorld(new TrialRules(60, 100), StartOf) : null };

    // The two stand still 5 m apart, or where it is said, each with a full lock on the other.
    private static (Cell Cell, uint Turn) Locked(bool logOut, bool trial = false, State? two = null)
    {
        var cell = New(logOut, trial);
        cell.Tick(Start);
        cell.Join(One, two is { } at ? at with { XCm = at.XCm - 500 } : AtOne, "abc", 1);
        cell.Join(Two, two ?? AtTwo, "abc", 2);
        Assert.Equal((Two, One), (cell.Mark(One, Start), cell.Mark(Two, Start)));
        var turn = Run(cell, Start, Locks);
        Assert.Equal((FightLock.Full, FightLock.Full), (cell.FighterOf(One)!.Lock, cell.FighterOf(Two)!.Lock));
        return (cell, turn);
    }

    private static void Harms(Cell cell, int whom, int tenths, uint turn)
    {
        new FightTurn(Ours.Figures, 1).Take(turn, cell.FighterOf(whom)!, 99, tenths, FightAbility.ControlledBurst, []);
        Turn(cell, turn);
    }

    // A turn as the cell server runs it.
    private static FightEvent[] Turn(Cell cell, uint turn)
    {
        FightEvent[] events = [.. cell.RunFight(turn)];
        cell.Tick(turn);
        return events;
    }

    private static uint Run(Cell cell, uint after, uint turns)
    {
        for (var turn = after + 1; turn <= after + turns; turn++)
        {
            Turn(cell, turn);
        }

        return after + turns;
    }

    private static IEnumerable<int> WhoFired(FightEvent[] events) => events.Where(e => e.Kind == FightEventKind.Went).Select(e => e.Who);

    private static Condition Of(Cell cell, int who) => cell.Copies.Where(c => c.PlayerId == who).Select(c => new Condition(c.Suit, (BodyState)c.Body)).Single();

    private static State PlaceOf(Cell cell, int who) => cell.Members.Single(m => m.PlayerId == who).State;
}
