using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Places;

// The clock of a fall is one turn, and it holds when who fell is handed to another cell server, when somebody else is there, and when
// a server is replaced. Player 1 starts west of the border and player 2 east of it, as they do in fight-car, which has no border.
public class TrialAcrossTheBorderTests
{
    private const int One = 1;
    private const int Two = 2;

    private const uint Up = 60;
    private const uint Whole = 100;

    // The turn most tests let somebody fall in.
    private const uint F = 1_020;

    private static readonly State StartOne = At(-129_800, 9_000);
    private static readonly State StartTwo = At(-120_200);

    // One shot from its fall, with the suit gone.
    private static readonly Condition AlmostDown = new(0, BodyState.Damaged);
    private static readonly Condition Down = new(0, BodyState.Downed);
    private static readonly Condition HurtTo60 = new(60, BodyState.Healthy);

    [Fact]
    public void BothFireTheLastShotInTheSameTurnAcrossTheBorder()
    {
        var world = Border();
        world.Join(One, At(-125_300, 9_000), AlmostDown);
        world.Join(Two, At(-124_700), AlmostDown);
        world.RunTo(1_002);
        Assert.Equal((Two, One), (world.CellOf(1).Mark(One, world.CellOf(1).Turn), world.CellOf(2).Mark(Two, world.CellOf(2).Turn)));
        world.RunTo(1_200);

        Assert.NotNull(world.CellOf(1).Fire(One));
        Assert.NotNull(world.CellOf(2).Fire(Two));
        world.RunTo(1_201);

        Assert.Equal((Down, Down), (world.Condition(One), world.Condition(Two)));
        var (first, last) = (world.Of(One).DownedAt, world.Of(Two).DownedAt);
        (first, last) = (Math.Min(first, last), Math.Max(first, last));
        Assert.InRange(first, 1_200u, 1_201u);
        Assert.InRange(last, first, 1_201u);

        world.RunTo(first + Up - 1);
        Assert.Equal((Down, Down), (world.Condition(One), world.Condition(Two)));
        world.RunTo(last + Up);
        Assert.Equal((StartOne, Condition.Fresh, StartTwo, Condition.Fresh), (world.Place(One), world.Condition(One), world.Place(Two), world.Condition(Two)));
        Assert.Equal((1, 2), (world.ServerOf(One), world.ServerOf(Two)));
        world.RunTo(last + Whole + 2);
        Assert.All([One, Two], p => Assert.Equal((Condition.Fresh, 0u), (world.Condition(p), world.Of(p).DownedAt)));
        Assert.Empty(world.HandOvers);
    }

    [Fact]
    public void OneStandsUpOnTheOtherServersSide()
    {
        var world = Border();
        world.Join(One, At(-126_000, 9_000));
        world.Join(Two, At(-125_500), AlmostDown);
        world.RunTo(F);
        world.Hit(One, 40);
        world.Fell(Two);
        world.RunTo(F + Up - 1);
        Assert.Equal((1, Down), (world.ServerOf(Two), world.Condition(Two)));

        // It is on its way for two turns, and never in two places.
        world.RunTo(F + Up);
        Assert.Equal((1, StartTwo), (world.ServerOf(Two), world.Place(Two)));
        world.RunTo(F + Whole + 20, () => Assert.InRange(world.Bodies(Two), world.Turn is F + Up + 1 or F + Up + 2 ? 0 : 1, 1));

        Assert.Equal([(F + Up + 1, Two, 2)], world.HandOvers);
        Assert.Equal((2, StartTwo.XCm), (world.ServerOf(Two), world.Place(Two).XCm));
        Assert.All([One, Two], p => Assert.Equal((Condition.Fresh, 0u), (world.Condition(p), world.Of(p).DownedAt)));
    }

    [Fact]
    public void TheOneAcrossTheBorderIsWholeToo()
    {
        var world = Border();
        world.Join(One, At(-125_500, 9_000));
        world.Join(Two, At(-124_500));
        world.RunTo(F);
        world.Hit(One, 40);
        world.Fell(Two);

        world.RunTo(F + Whole - 1);
        Assert.Equal((HurtTo60, Condition.Fresh), (world.Condition(One), world.Condition(Two)));
        world.RunTo(F + Whole + 2);
        Assert.Equal((Condition.Fresh, Condition.Fresh), (world.Condition(One), world.Condition(Two)));
    }

    // It lies just on the other side, where the one that has it keeps it (the band of Partition.InertiaCm).
    [Fact]
    public void AHandOverKeepsTheClock()
    {
        var world = Border();
        world.Join(Two, At(-125_100), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + 28);
        world.HandOver(Two);
        world.RunTo(F + 30);
        Assert.Equal((2, F), (world.ServerOf(Two), world.Of(Two).DownedAt));

        world.RunTo(F + Up - 1);
        Assert.Equal(Down, world.Condition(Two));
        world.RunTo(F + Up);
        Assert.Equal((StartTwo, Condition.Fresh), (world.Place(Two), world.Condition(Two)));
        world.RunTo(F + Whole);
        Assert.Equal(0u, world.Of(Two).DownedAt);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(80)]
    public void AReplacedServerGoesByTheSameClock(uint back)
    {
        var world = Border();
        world.Join(One, At(-126_000, 9_000));
        world.Join(Two, At(-125_500), AlmostDown);
        world.RunTo(F);
        world.Hit(One, 40);
        world.Fell(Two);
        Replaced(world, 1, F + 5, F + back);

        world.RunTo(F + back + 1);
        if (back < Up)
        {
            Assert.Equal((HurtTo60, Down, F), (world.Condition(One), world.Condition(Two), world.Of(Two).DownedAt));
            world.RunTo(F + Up - 1);
            Assert.Equal(Down, world.Condition(Two));
            world.RunTo(F + Up);
        }

        Assert.Equal((StartTwo, Condition.Fresh), (world.Place(Two), world.Condition(Two)));
        world.RunTo(F + Whole - 1);
        Assert.Equal(HurtTo60, world.Condition(One));
        world.RunTo(F + Whole);
        Assert.Equal(Condition.Fresh, world.Condition(One));
    }

    [Fact]
    public void ASaveFromAfterItStoodUpStillMakesAllWhole()
    {
        var world = Border(two: At(-128_000));
        world.Join(One, At(-126_000, 9_000));
        world.Join(Two, At(-125_500), AlmostDown);
        world.RunTo(F);
        world.Hit(One, 40);
        world.Fell(Two);
        Replaced(world, 1, F + 70, F + 90);

        world.RunTo(F + Whole - 1, () => Assert.Equal((HurtTo60, Condition.Fresh), world.Turn > F + 90 ? (world.Condition(One), world.Condition(Two)) : (HurtTo60, Condition.Fresh)));
        world.RunTo(F + Whole);
        Assert.Equal(Condition.Fresh, world.Condition(One));
        world.RunTo(F + 400, () => Assert.All([One, Two], p => Assert.Equal((Condition.Fresh, 0u), (world.Condition(p), world.Of(p).DownedAt))));
        Assert.Equal(-128_000, world.Place(Two).XCm);
    }

    // Its window believes that it lies there, and is told that it does not.
    [Fact]
    public void ASaveFromBeforeTheFallLeavesOneStanding()
    {
        var world = Border();
        world.Join(Two, At(-125_500), HurtTo60);
        world.RunTo(F - 5);
        world.Save(1);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + 5);
        world.Falls(1);
        world.RunTo(F + 40);
        world.Back(1);
        world.RunTo(F + 41);

        Assert.Equal((At(-125_500), HurtTo60, 0u), (world.Place(Two), world.Condition(Two), world.Of(Two).DownedAt));
        world.Client(Two).Walks = (-600, 0);
        world.RunTo(F + 60);
        Assert.InRange(world.Place(Two).XCm, -126_700, -126_000);
        world.RunTo(F + 200);
        Assert.Equal((HurtTo60, 0u), (world.Condition(Two), world.Of(Two).DownedAt));
    }

    // The two more since then are the fighter, from the pull request of the branch combat/4a-burst, and what he has been told of the last
    // shots, from that of combat/4b-seen, which no save has anything in.
    [Fact]
    public void NothingNewIsSaved() => Assert.Equal(25 + 2, typeof(HandOver).GetProperties().Count(p => p.CanWrite));

    // Who has stood up is waited for at its start by the server that takes it over too: its old states do not take it back to where
    // it lay, whether the old server's bridge judges them or the new server, and its window is not thrown to and fro.
    [Theory]
    [MemberData(nameof(Falls))]
    public void AcrossTheBorderNobodyIsTakenBackToWhereItFell(int cm, int delayMs, bool toldAtOnce, bool walks)
    {
        // Its start is so near the border that one who comes from the west can lie on either side of it and still be server 1's.
        var world = Border(two: At(TrialOnTwoServers.BorderXCm + 290), delayMs: delayMs);
        world.TellsWhere = toldAtOnce;
        world.Join(Two, At(TrialOnTwoServers.BorderXCm + 290 - cm), AlmostDown, server: 1);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + Up);

        LetBe(world, F + Up, walks);

        Assert.Equal([(F + Up + 1, Two, 2)], world.HandOvers);
    }

    // The same when the server was away for so long that all are whole in the turn one stands up in: then nothing is left of the fall.
    [Theory]
    [MemberData(nameof(Falls))]
    public void AcrossTheBorderNobodyIsTakenBackHoweverLateItStandsUp(int cm, int delayMs, bool toldAtOnce, bool walks)
    {
        var world = Border(two: At(TrialOnTwoServers.BorderXCm + 290), delayMs: delayMs);
        world.TellsWhere = toldAtOnce;
        world.Join(Two, At(TrialOnTwoServers.BorderXCm + 290 - cm), AlmostDown, server: 1);
        world.RunTo(F);
        world.Fell(Two);
        Replaced(world, 1, F + 5, F + 150);

        LetBe(world, F + 150, walks);

        Assert.Equal([(F + 152, Two, 2)], world.HandOvers);
    }

    // The same when the server is replaced in the second after one stood up, before its window was told or heard.
    [Theory]
    [MemberData(nameof(Falls))]
    public void AReplacedServerTakesNobodyBackToWhereItFell(int cm, int delayMs, bool toldAtOnce, bool walks)
    {
        var world = Border(two: At(-126_000), delayMs: delayMs);
        world.TellsWhere = toldAtOnce;
        world.Join(Two, At(-126_000 - cm), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + Up - 1);
        world.LosesWords = true;
        Replaced(world, 1, F + Up, F + 90);
        world.LosesWords = false;

        LetBe(world, F + 90, walks);
    }

    // And when it stood up with nobody there: it lies in the save, and its time is out as it is taken up.
    [Theory]
    [MemberData(nameof(Falls))]
    public void OneWhoStandsUpAsItsServerComesBackIsNotTakenBack(int cm, int delayMs, bool toldAtOnce, bool walks)
    {
        var world = Border(two: At(-126_000), delayMs: delayMs);
        world.TellsWhere = toldAtOnce;
        world.Join(Two, At(-126_000 - cm), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        Replaced(world, 1, F + 5, F + 80);

        LetBe(world, F + 80, walks);
    }

    // With its keys held it runs off over where it lay as soon as it stands there, and is put there once: not again for each state from where it lay that was
    // on its way then, however long the way is.
    [Theory]
    [InlineData(40, 1_500)]
    [InlineData(100, 1_500)]
    [InlineData(200, 1_500)]
    [InlineData(300, 1_500)]
    [InlineData(100, 18)]
    [InlineData(300, 18)]
    [InlineData(300, 25)]
    public void WhoRunsOffAtOnceIsPutThereOnce(int delayMs, int cm)
    {
        var world = Border(two: At(-126_000), delayMs: delayMs);
        world.Join(Two, At(-126_000 - cm), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + Up - 1);
        world.Client(Two).Walks = (-800, 0);
        world.RunTo(F + Up + 30);

        Assert.Single(world.Client(Two).PutBackAtMs);
        Assert.InRange(world.Place(Two).XCm, -126_000 - 2_400, -126_000 - 1_500);
    }

    // For two seconds an answer about what was sent from where it lay is old. A refused step from the start itself is not: it is called back to
    // that same place at once, and goes on from there.
    [Theory]
    [InlineData(40)]
    [InlineData(300)]
    public void AStepTooLongJustAfterItStoodUpStillCounts(int delayMs)
    {
        var world = Border(two: At(-126_000), delayMs: delayMs);
        world.Join(Two, At(-127_500), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + Up + 8);
        Assert.Single(world.Client(Two).PutBackAtMs);
        world.Client(Two).Walks = (0, -60_000);
        world.RunTo(F + Up + 9);
        world.Client(Two).Walks = (0, 0);
        world.RunTo(F + Up + 19);

        var backs = world.Client(Two).PutBackAtMs;
        Assert.InRange(backs[1] - backs[0], 1, TrialFacts.PlaceMs - 1);
        Assert.Equal((world.Starts(Two), world.Starts(Two)), (world.Client(Two).Place, world.Place(Two)));
    }

    // It had stood up, was heard, and was put back for a step too long, and walks off; then the server falls, and the one that comes back has a save in
    // which it lies there. A window takes no put-back older than its last, so what it is told now is to be newer than that.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhoWasPutBackSinceTheSaveIsNotHeldAtItsStart(bool toldAtOnce)
    {
        var world = Border(two: At(-126_000));
        world.Join(Two, At(-127_500), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + 55);
        world.Save(1);
        world.RunTo(F + 70);
        var backs = world.Client(Two).PutBackAtMs.Count;
        world.Client(Two).Walks = (0, -60_000);
        world.RunTo(F + 71);
        world.Client(Two).Walks = (-600, 0);
        world.RunTo(F + 80);
        Assert.True(world.Client(Two).PutBackAtMs.Count > backs);
        world.Falls(1);
        world.RunTo(F + 90);
        world.TellsWhere = toldAtOnce;
        world.Back(1);

        // Told in the turn it stands up in, it goes by that, and need not wait for a refused step.
        world.RunTo(F + 110);
        Assert.Equal(toldAtOnce, world.Client(Two).PutBackAtMs.Any(at => at is >= (F + 91) * TurnClock.TurnMilliseconds and < (F + 92) * TurnClock.TurnMilliseconds));
        world.RunTo(F + 150, () => Assert.Equal(world.Client(Two).Sent[world.Of(Two).LastTurn!.Value], world.Place(Two)));
        Assert.True(world.Place(Two).XCm < -128_000, $"it is at {world.Place(Two)}");
    }

    // Every put-back out of the wait is of the state it answers, also from the server that has handed one over.
    [Fact]
    public void APutBackOutOfTheWaitIsOfTheStateItAnswers()
    {
        var cell = OneCell();
        cell.Tick(F);
        cell.Adopt(new HandOver(Two, At(-124_500), 20, Place: 2, Suit: 0, Body: (byte)BodyState.Downed, DownedAt: F - Up));
        cell.Tick(F + 1);
        Assert.Single(cell.RisenToTell());

        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(300, At(-124_500)), out var refusal));
        Assert.Equal(new PutBack(300, StartTwo), refusal!.PutBack);
        cell.Release(Two);
        cell.Tick(F + 4);
        Assert.Equal(UpdateResult.Refused, cell.UpdateBridge(Two, new PlayerState(305, At(-124_500)), out refusal));
        Assert.Equal(new PutBack(305, StartTwo), refusal!.PutBack);
    }

    // Whoever ran as it fell ran on until it was told, and its window has it elsewhere than the save does. It is what the window says that
    // is not taken for a step from the start.
    [Fact]
    public void WhereItLayIsWhereItsWindowHasIt()
    {
        var world = Border(two: At(-126_000));
        var cell = world.CellOf(1);
        cell.Expect(Two);
        var lay = new HandOver(Two, At(-126_400), 20, Place: 2, Suit: 0, Body: (byte)BodyState.Downed, DownedAt: world.Turn - 80);
        cell.TakeSave([new SavedPlayer(lay, 0, 0, 0, world.Turn - 70)]);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(Two, new PlayerState(200, At(-126_100))));
        cell.Tick(world.Turn + 1);

        Assert.Equal(At(-126_000), world.Place(Two));
        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(201, At(-126_100))));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(202, At(-126_050))));
    }

    // The window that has been heard from the start is not waited for again: whoever has walked off since the save walks on.
    [Fact]
    public void WhoHasWalkedOffSinceTheSaveIsNotCalledBack()
    {
        var world = Border(two: At(-126_000));
        world.Join(Two, At(-127_500), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + 70);
        Assert.Equal(At(-126_000), world.Place(Two));
        world.Save(1);
        world.Client(Two).Walks = (-600, 0);
        world.RunTo(F + 71);
        world.Falls(1);
        world.RunTo(F + 90);
        var backs = world.Client(Two).PutBackAtMs.Count;
        world.Back(1);
        world.RunTo(F + 92);

        Assert.InRange(world.Place(Two).XCm, -127_600, -127_000);
        Assert.Equal(backs, world.Client(Two).PutBackAtMs.Count);
    }

    // Whoever is waited for where a server takes it over is told of its place by that server too, also when it did not stand up there: one
    // that was handed over, and one that is taken up from a save. Nothing is said of where it stands before that, however many of its
    // states come first in the turn it is taken over in.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoIsTakenOverAtItsStartIsToldWhereItStands(bool saved)
    {
        var cell = OneCell();
        cell.Tick(F + 70);
        var up = new HandOver(Two, StartTwo, 20, Place: 2, DownedAt: F);
        if (saved)
        {
            cell.Expect(Two);
            cell.TakeSave([new SavedPlayer(up, 0, 0, 0, F + 60)]);
            Assert.Equal(UpdateResult.TakenUp, cell.Update(Two, new PlayerState(140, At(-124_500))));
        }
        else
        {
            cell.Adopt(up);
        }

        for (var turn = 141u; turn < 144; turn++)
        {
            Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(turn, At(-124_500)), out var early));
            Assert.Null(early!.PutBack);
        }

        cell.Tick(F + 71);

        Assert.Equal([(Two, new TrialNow((byte)TrialState.Waits, 29), new PutBack(143, StartTwo))], cell.RisenToTell());
        Assert.Empty(cell.TrialToTell());
        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(144, At(-124_500)), out var refusal));
        Assert.Equal(new PutBack(144, StartTwo), refusal!.PutBack);
        cell.Tick(F + 72);
        Assert.Empty(cell.RisenToTell());
    }

    // Nobody can see from a hand-over whether one who stands exactly at its start has stood up there. But with nothing left of a fall it
    // is not said that it stands up, nor is it put back: it is told how it stands, as anybody who comes here is. Only what it says from
    // elsewhere is refused, and then it is put back.
    [Fact]
    public void WhoNeverFellIsNotToldThatItStandsUp()
    {
        var cell = OneCell();
        cell.Tick(F + 70);
        cell.Adopt(new HandOver(Two, StartTwo, 20, Place: 2));

        cell.Tick(F + 71);

        Assert.Empty(cell.RisenToTell());
        Assert.Equal([(Two, new TrialNow((byte)TrialState.Whole, 0))], cell.TrialToTell());
        Assert.Equal(UpdateResult.Refused, cell.Update(Two, new PlayerState(144, At(-124_500)), out var refusal));
        Assert.Equal(new PutBack(144, StartTwo), refusal!.PutBack);
    }

    // Heard from its start before the turn is told, it needs no telling; and one that has been shot down there meanwhile is told that.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoIsNoLongerWaitedForIsNotToldWhereItStands(bool shot)
    {
        var cell = OneCell();
        cell.Tick(F + 70);
        cell.Adopt(new HandOver(Two, StartTwo, 20, Place: 2, Suit: 0, Body: (byte)BodyState.Damaged, DownedAt: F));
        if (shot)
        {
            cell.SetShadows(3, [new Other(99, At(-120_000), ShotTarget: Two, ShotDamage: 100, ShotTurn: F + 70)], F + 70);
        }
        else
        {
            Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(140, StartTwo)));
        }

        cell.Tick(F + 71);

        Assert.Empty(cell.RisenToTell());
        Assert.Equal((Two, shot ? new TrialNow(1, 59, 1) : new TrialNow(2, 29)), Assert.Single(cell.TrialToTell()));
    }

    // Handed on again before it was told, it is refused by the bridge without a word: the next server says it.
    [Fact]
    public void ABridgeOfOneWhoIsNotToldSaysNothing()
    {
        var cell = OneCell();
        cell.Tick(F + 70);
        cell.Adopt(new HandOver(Two, StartTwo, 20, Place: 2, DownedAt: F));
        cell.Release(Two);

        Assert.Equal(UpdateResult.Refused, cell.UpdateBridge(Two, new PlayerState(140, At(-124_500)), out var refusal));
        Assert.Null(refusal!.PutBack);
    }

    // The save from the turn one stood up in cannot tell whether its window has been heard since. The one from the turn it is heard in can.
    [Fact]
    public void WhoHasWalkedOffSinceItStoodUpIsNotCalledBack()
    {
        var world = Border(two: At(-126_000));
        world.SavesAtOnce = true;
        world.Join(Two, At(-127_500), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + Up);
        world.Save(1);
        world.Client(Two).Walks = (-600, 0);
        world.RunTo(F + 100);
        world.Falls(1);
        world.RunTo(F + 120);
        var backs = world.Client(Two).PutBackAtMs.Count;
        world.Back(1);
        world.RunTo(F + 130);

        Assert.InRange(world.Place(Two).XCm, -130_300, -129_000);
        Assert.Equal(backs, world.Client(Two).PutBackAtMs.Count);
    }

    // Taken up at its start, and heard from there in that very state: the save it was taken up from does not know that.
    [Fact]
    public void WhoIsTakenUpFromItsStartIsSavedAsHeard()
    {
        var cell = OneCell();
        cell.Tick(F + 70);
        cell.Expect(Two);
        cell.TakeSave([new SavedPlayer(new HandOver(Two, StartTwo, 20, Place: 2, DownedAt: F), 0, 0, 0, F + 60)]);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(Two, new PlayerState(140, StartTwo)));

        Assert.Equal([Two], cell.HeardFromTheirStart());
    }

    // The window knows how it stands also after its server has changed, and what the first one said of the shot.
    [Fact]
    public void TheWindowKnowsOfItsFallAcrossTheBorder()
    {
        var world = Border();
        world.Join(One, At(-126_000, 9_000));
        world.Join(Two, At(-125_100), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + 28);
        Assert.Equal((TrialState.Down, TrialHit.AimedShot, TrialState.Waits), (world.Client(Two).Trial.State, world.Client(Two).Trial.What, world.Client(One).Trial.State));
        world.HandOver(Two);
        world.RunTo(F + 40);
        Assert.Equal((2, TrialState.Down, TrialHit.AimedShot), (world.ServerOf(Two), world.Client(Two).Trial.State, world.Client(Two).Trial.What));
        world.RunTo(F + Up + 2);
        Assert.Equal(TrialState.Waits, world.Client(Two).Trial.State);
        world.RunTo(F + Whole + 4);
        Assert.All([One, Two], p => Assert.InRange(world.Client(p).Trial.WholeAtMs ?? 0, (F + Whole) * TurnClock.TurnMilliseconds, (F + Whole + 3) * TurnClock.TurnMilliseconds));
    }

    // The neighbour takes the cells over while one lies there. It has seen it lie since the turn after it fell, and goes by that
    // when there is no save, or only one from before the fall; one from after it says the turn itself.
    [Theory]
    [InlineData(null, 1)]
    [InlineData(-5, 1)]
    [InlineData(5, 0)]
    public void ANeighbourThatTakesOverGoesByTheFallItSaw(int? savedAfter, uint later)
    {
        var world = Border();
        world.Join(One, At(-125_500, 9_000));
        world.Join(Two, At(-124_500), AlmostDown);
        world.RunTo(F - 5);
        world.Save(2);
        world.RunTo(F);
        world.Hit(One, 40);
        world.Fell(Two);
        if (savedAfter > 0)
        {
            world.RunTo(F + (uint)savedAfter);
            world.Save(2);
        }

        world.RunTo(F + 40);
        world.TakenOver(2, withSave: savedAfter is not null);

        world.RunTo(F + Up + later - 1);
        Assert.Equal((1, Down), (world.ServerOf(Two), world.Condition(Two)));
        world.RunTo(F + Up + later);
        Assert.Equal((StartTwo.XCm, Condition.Fresh), (world.Place(Two).XCm, world.Condition(Two)));
        world.RunTo(F + Whole - 1);
        Assert.Equal(HurtTo60, world.Condition(One));
        world.RunTo(F + Whole + 2);
        Assert.Equal((Condition.Fresh, 0u, 0u), (world.Condition(One), world.Of(One).DownedAt, world.Of(Two).DownedAt));
    }

    // A save that has an earlier fall does not get one up from the later.
    [Fact]
    public void ANeighbourThatTakesOverGoesByTheLastFall()
    {
        var world = Border();
        world.Join(One, At(-125_500, 9_000));
        world.Join(Two, At(-124_500), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + 70);
        world.Save(2);
        world.RunTo(F + 80);
        world.Fell(Two);
        world.RunTo(F + 85);
        world.TakenOver(2, withSave: true);

        world.RunTo(F + 80 + Up - 1, () => Assert.True(world.ServerOf(Two) == 0 || world.Lies(Two), $"up at turn {world.Turn}"));
        world.RunTo(F + 80 + Up + 2);
        Assert.Equal(Condition.Fresh, world.Condition(Two));
    }

    // It takes them over just as one has stood up, and knows that from the shadows alone.
    [Theory]
    [MemberData(nameof(Falls))]
    public void ANeighbourThatTakesOverTakesNobodyBackToWhereItFell(int cm, int delayMs, bool toldAtOnce, bool walks)
    {
        var world = Border(two: At(-124_000), delayMs: delayMs);
        world.TellsWhere = toldAtOnce;
        world.Join(One, At(-125_500, 9_000));
        world.Join(Two, At(-124_000 + cm), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + Up + 1);
        world.TakenOver(2, withSave: false);

        LetBe(world, F + Up + 1, walks);
    }

    // The save is old, and the two are heard in different turns, whoever comes first. Both are whole, for ten seconds have gone.
    [Theory]
    [InlineData(One)]
    [InlineData(Two)]
    public void WhoIsTakenUpAfterAllWereWholeIsWholeToo(int later)
    {
        var world = Border();
        world.Join(One, At(-126_000, 9_000));
        world.Join(Two, At(-125_500), AlmostDown);
        world.RunTo(F);
        world.Hit(One, 40);
        world.Fell(Two);
        world.RunTo(F + 5);
        world.Save(1);
        world.Falls(1);
        world.RunTo(F + 200);
        world.Back(1, later);
        world.RunTo(F + 203);
        world.CellOf(1).Expect(later);
        world.RunTo(F + 210);

        Assert.All([One, Two], p => Assert.Equal((Condition.Fresh, 0u), (world.Condition(p), world.Of(p).DownedAt)));
    }

    // The same for one with nobody at the window, whom the server takes up by itself.
    [Fact]
    public void WhoIsTakenUpWithoutAWindowAfterAllWereWholeIsWholeToo()
    {
        var cell = new Cell(Ground.SmallWorld) { LogOut = true, Trial = new TrialWorld(new(Up, Whole), place => place == 0 ? StartOne : StartTwo) };
        var hurt = new HandOver(One, At(-126_000), 20, Place: 1, Suit: 60);
        var lies = new HandOver(Two, At(-125_500), 20, Place: 2, Suit: 0, Body: (byte)BodyState.Downed, DownedAt: F);
        cell.Tick(F + 200);
        cell.Expect(One);
        cell.Expect(Two);
        cell.TakeSave([new SavedPlayer(hurt, 0, 0, 0, F + 5), new SavedPlayer(lies, 0, 0, 0, F + 5)]);
        cell.Update(Two, new PlayerState(300, At(-125_500)));
        cell.Tick(F + 201);
        cell.WindowLeft(One);
        cell.Tick(F + 202);

        Assert.Equal((byte)100, cell.SaveOf(One)!.Suit);
    }

    // But a wound from after that is a wound, also when the server that comes back knows of the fall.
    [Fact]
    public void AWoundFromAfterAllWereWholeStays()
    {
        var world = Border();
        world.Join(One, At(-126_000, 9_000));
        world.Join(Two, At(-125_500), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + Whole + 5);
        world.Hit(One, 40);
        Replaced(world, 1, F + Whole + 6, F + Whole + 40);
        world.RunTo(F + Whole + 200);

        Assert.Equal(HurtTo60, world.Condition(One));
    }

    // Also when the fallen comes back only after that, and with it the word that there was a fall.
    [Fact]
    public void AWoundFromBeforeTheFallenComesBackStays()
    {
        var world = Border();
        world.Join(One, At(-126_000, 9_000));
        world.Join(Two, At(-125_500), AlmostDown);
        world.RunTo(F);
        world.Fell(Two);
        world.RunTo(F + 5);
        world.Save(1);
        world.Falls(1);
        world.RunTo(F + 200);
        world.Back(1, later: Two);
        world.RunTo(F + 215);
        world.Hit(One, 40);
        world.RunTo(F + 230);
        world.CellOf(1).Expect(Two);
        world.RunTo(F + 240);

        Assert.Equal((HurtTo60, Condition.Fresh), (world.Condition(One), world.Condition(Two)));
    }

    // A clock that is set back does not make a new fall one from before all were whole.
    [Fact]
    public void AClockThatIsSetBackKeepsNobodyDown()
    {
        var cell = OneCell();
        cell.Join(Two, At(-124_500), "abc", 2, condition: Down);
        for (var turn = F; turn <= F + Whole; turn++)
        {
            cell.Tick(turn);
        }

        const uint Back = F - 200;
        cell.Tick(Back);
        for (var shooter = 90; shooter < 95; shooter++)
        {
            cell.SetShadows(3, [new Other(shooter, At(-120_000), ShotTarget: Two, ShotDamage: 100, ShotTurn: Back)], Back);
        }

        cell.SetShadows(3, [], Back);
        for (var turn = Back + 1; turn <= Back + Up; turn++)
        {
            Assert.Equal((byte)BodyState.Downed, cell.SaveOf(Two)!.Body);
            cell.Tick(turn);
        }

        Assert.Equal((byte)100, cell.SaveOf(Two)!.Suit);
    }

    // Nor does it keep a wound from before that for good: it heals after the next fall, as any other.
    [Fact]
    public void AWoundFromBeforeTheClockWasSetBackHeals()
    {
        var cell = OneCell();
        cell.Join(One, At(-126_000, 9_000), "abc", 1);
        cell.Tick(F);
        cell.SetShadows(3, [new Other(99, At(-120_000), ShotTarget: One, ShotDamage: 40, ShotTurn: F)], F);
        cell.SetShadows(3, [], F);
        Assert.Equal((byte)60, cell.SaveOf(One)!.Suit);

        const uint Back = F - 300;
        cell.Tick(Back);
        cell.Join(Two, At(-124_500), "abc", 2, condition: Down);
        for (var turn = Back + 1; turn <= Back + 1 + Whole; turn++)
        {
            Assert.Equal((byte)60, cell.SaveOf(One)!.Suit);
            cell.Tick(turn);
        }

        Assert.Equal((byte)100, cell.SaveOf(One)!.Suit);
    }

    // It lay on a server that froze, was still shown lying there when all here were whole, and comes here only then. It stands up; it
    // is the fall they were made whole after, so nobody is made whole again, and it keeps nothing of it for the next server. It fell in
    // the turn it was first seen to lie here, or in the one before.
    [Theory]
    [InlineData(F)]
    [InlineData(F - 1)]
    public void AFallThatIsOverIsOverForWhoeverComesWithIt(uint fell)
    {
        var cell = OneCell();
        cell.Join(One, At(-126_000, 9_000), "abc", 1);
        var lies = new Other(Two, At(-124_500), Suit: 0, Body: (byte)BodyState.Downed, Place: 2);
        for (var turn = F; turn <= F + Whole + 5; turn++)
        {
            cell.SetShadows(2, [lies], turn);
            cell.Tick(turn);
        }

        cell.SetShadows(3, [new Other(99, At(-120_000), ShotTarget: One, ShotDamage: 40, ShotTurn: F + Whole + 5)], F + Whole + 5);
        cell.SetShadows(2, [], F + Whole + 6);
        cell.Adopt(new HandOver(Two, At(-124_500), 20, Place: 2, Suit: 0, Body: (byte)BodyState.Downed, DownedAt: fell));
        cell.Tick(F + Whole + 6);

        Assert.Equal((StartTwo, (byte)100, 0u), (cell.SaveOf(Two)!.State, cell.SaveOf(Two)!.Suit, cell.SaveOf(Two)!.DownedAt));
        Assert.Equal(60, cell.SaveOf(One)!.Suit);
    }

    // How far from its start it lay, how long a message is on its way, whether the server that has it says where it stands as soon as it
    // is up there, and whether it walks as soon as it can. One who may walk and is not told where it stands, a step from where it lay, is
    // left out: it is put back to and fro without end, on one server too, and so it is always to be told.
    public static TheoryData<int, int, bool, bool> Falls()
    {
        var data = new TheoryData<int, int, bool, bool>();
        foreach (var cm in new[] { 100, 130, 700, 1_500, 3_000 })
        {
            foreach (var delayMs in new[] { 40, 100, 200 })
            {
                data.Add(cm, delayMs, true, false);
                data.Add(cm, delayMs, true, true);
                data.Add(cm, delayMs, false, false);
                if (cm > 133)
                {
                    data.Add(cm, delayMs, false, true);
                }
            }
        }

        return data;
    }

    // From this turn on player 2 is up. It stands at its start, or, when it walks, goes south from there as soon as it can. Its server
    // never has it anywhere else, and soon has it where its window says; two seconds later nothing is put back any more.
    private static void LetBe(TrialOnTwoServers world, uint from, bool walks)
    {
        var start = world.Starts(Two);
        world.Client(Two).Walks = walks ? (0, -600) : (0, 0);
        world.RunTo(from + 60, () =>
        {
            if (world.ServerOf(Two) == 0)
            {
                return;
            }

            Assert.False(world.Lies(Two));
            Assert.InRange(world.Place(Two).XCm, start.XCm - 10, start.XCm + 10);
            if (world.Turn >= from + 20)
            {
                Assert.Equal(world.Client(Two).Sent[world.Of(Two).LastTurn!.Value], world.Place(Two));
                Assert.True(walks ? world.Place(Two).ZCm < start.ZCm - 100 : world.Place(Two) == start, $"it is at {world.Place(Two)}");
            }
        });
        Assert.DoesNotContain(world.Client(Two).PutBackAtMs, at => at > (from + 20) * TurnClock.TurnMilliseconds);
    }

    // A server falls just after this save, and another is there in that turn.
    private static void Replaced(TrialOnTwoServers world, int server, uint savedAt, uint back)
    {
        world.RunTo(savedAt);
        world.Save(server);
        world.Falls(server);
        world.RunTo(back);
        world.Back(server);
    }

    private static Cell OneCell() => new(Ground.SmallWorld) { Trial = new TrialWorld(new(Up, Whole), place => place == 0 ? StartOne : StartTwo) };

    private static TrialOnTwoServers Border(State? two = null, int delayMs = 40) => new([StartOne, two ?? StartTwo], delayMs);

    private static State At(int xCm, short heading = -9_000) => new(xCm, TrialOnTwoServers.ZCm, heading);
}
