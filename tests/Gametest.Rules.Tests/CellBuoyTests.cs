using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellBuoyTests
{
    private const int BuoyX = -120_000;

    private static readonly byte SoundBit = (byte)Channels.Sound;

    private static readonly byte SoundAndVibration = (byte)(Channels.Sound | Channels.Vibration);

    private static SensorNotice[] SensorsOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver) =>
        tick.Single(t => t.PlayerId == receiver).Message.You!.Sensors!;

    private static byte NoticedOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver) =>
        ChannelsOf(tick, receiver, Buoy.Test.Id);

    private static byte ChannelsOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver, byte sensorId) =>
        SensorsOf(tick, receiver).Single(n => n.SensorId == sensorId).Channels;

    // Walks player 1 east from its start by stepCm every client turn, one client turn per server turn, and returns
    // the tick of server turn 5, the first verdict.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> WalkToFirstVerdict(Cell cell, int startX, int stepCm)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> tick = [];
        for (var turn = 1u; turn <= 5; turn++)
        {
            cell.Update(1, new PlayerState(turn, new State(startX + ((int)turn * stepCm), 0, 0)));
            tick = cell.Tick(turn);
        }

        return tick;
    }

    private static Cell OnTheValleyFloor(int startX)
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(startX, 0, 0), "abc");
        return cell;
    }

    [Fact]
    public void AWalkerTwentyMetresFromTheBuoyIsHeardWithinFiveTurns()
    {
        // 33 cm a client turn at 15 a second is 495 cm/s: a walk. Soft ground: heard to 24 m, felt to 11 m.
        var cell = OnTheValleyFloor(BuoyX + 2000);
        Assert.Equal(Pace.Walk, Paces.FromSpeed(Cell.SpeedCmPerSecond(new State(0, 0, 0), new State(33, 0, 0), 1)));

        var tick = WalkToFirstVerdict(cell, BuoyX + 2000, 33);

        Assert.Equal(SoundBit, NoticedOf(tick, 1));
    }

    [Fact]
    public void AWalkerThirtyMetresFromTheBuoyIsNotNoticed()
    {
        var cell = OnTheValleyFloor(BuoyX + 3000);

        Assert.Equal(0, NoticedOf(WalkToFirstVerdict(cell, BuoyX + 3000, 33), 1));
    }

    [Fact]
    public void ARunnerThirtyMetresFromTheBuoyIsHeardAndFelt()
    {
        // 53 cm a client turn is 795 cm/s: a run.
        var cell = OnTheValleyFloor(BuoyX + 3000);

        Assert.Equal(SoundAndVibration, NoticedOf(WalkToFirstVerdict(cell, BuoyX + 3000, 53), 1));
    }

    [Fact]
    public void AMemberThatHasNotMovedIsNotNoticedNearTheBuoy()
    {
        var cell = OnTheValleyFloor(BuoyX + 500);

        Assert.Equal(0, NoticedOf(cell.Tick(5), 1));
    }

    [Fact]
    public void APlayerTeleportedInOneStepIsNotHeardAsARunner()
    {
        // A cell without ground takes every state; 100 m in one client turn is a jump, so still, never a runner.
        var jumped = new Cell();
        jumped.Join(1, new State(BuoyX + 17_000, 0, 0), "abc");
        jumped.Update(1, new PlayerState(1, new State(BuoyX + 17_000, 0, 0)));
        jumped.Update(1, new PlayerState(2, new State(BuoyX + 7000, 0, 0)));

        // The control: a real run to the same place, 70 m from the buoy, is heard (firm ground, a runner is heard to 90 m and felt to 60 m).
        var ran = new Cell();
        ran.Join(1, new State(BuoyX + 6947, 0, 0), "abc");
        ran.Update(1, new PlayerState(1, new State(BuoyX + 6947, 0, 0)));
        ran.Update(1, new PlayerState(2, new State(BuoyX + 7000, 0, 0)));

        Assert.Equal(0, NoticedOf(TickTo(jumped, 5), 1));
        Assert.Equal(SoundBit, NoticedOf(TickTo(ran, 5), 1));
    }

    [Fact]
    public void APutBackTurnDoesNotLightTheBuoyAtSeventyMetres()
    {
        var cell = OnTheValleyFloor(BuoyX + 7000);
        cell.Update(1, new PlayerState(1, new State(BuoyX + 7000, 0, 0)));

        Assert.Equal(UpdateResult.Refused, cell.Update(1, new PlayerState(2, new State(BuoyX + 17_000, 0, 0))));

        Assert.Equal(0, NoticedOf(TickTo(cell, 5), 1));
    }

    [Fact]
    public void AMemberHandedInIsNotHeardAsARunner()
    {
        // 30 m from the buoy a runner is heard and felt; a member adopted in the same tick as the verdict has no
        // earlier state in this cell to measure a speed from, so its first verdict is still.
        var cell = new Cell(Ground.SmallWorld);
        cell.Adopt(new HandOver(1, new State(BuoyX + 3000, 0, 0), 3));

        Assert.Equal(0, NoticedOf(TickTo(cell, 5), 1));
    }

    private static IReadOnlyList<(int PlayerId, WorldState Message)> TickTo(Cell cell, uint last)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> tick = [];
        for (var turn = cell.Turn + 1; turn <= last; turn++)
        {
            tick = cell.Tick(turn);
        }

        return tick;
    }

    [Fact]
    public void EachCellJudgesTheBuoyForItsOwnMembersOnly()
    {
        // Player 2 runs 10 m from the buoy on the other cell; player 1 stands at the buoy on this one.
        var first = new Cell();
        first.Join(1, new State(BuoyX, 0, 0), "abc");
        var second = new Cell();
        second.Join(2, new State(BuoyX + 1000, 0, 0), "abc");
        second.Update(2, new PlayerState(1, new State(BuoyX + 1000, 0, 0)));
        second.Update(2, new PlayerState(2, new State(BuoyX + 1053, 0, 0)));

        var firstTick = TickTo(first, 5);
        var secondTick = TickTo(second, 5);

        Assert.Equal(1, Assert.Single(firstTick).PlayerId);
        Assert.Equal(2, Assert.Single(secondTick).PlayerId);
        Assert.Equal(0, NoticedOf(firstTick, 1));
        Assert.Equal(SoundAndVibration, NoticedOf(secondTick, 2));
    }

    [Fact]
    public void AClientThatJoinsBetweenVerdictsGetsTheBuoyNotNoticedNotNull()
    {
        var cell = new Cell();
        TickTo(cell, 7);
        cell.Join(1, new State(BuoyX + 500, 0, 0), "abc");

        var tick = cell.Tick(8);

        var sensors = SensorsOf(tick, 1);
        Assert.Equal(2, sensors.Length);
        Assert.Equal(new SensorNotice(Buoy.Test.Id, 0), sensors[0]);
        Assert.Equal(new SensorNotice(Buoy.Ridge.Id, 0), sensors[1]);
    }

    [Fact]
    public void ADownedPlayerMakesNoSound()
    {
        var cell = new Cell();
        cell.Join(1, new State(BuoyX, 0, 0), "abc");
        cell.Join(2, new State(BuoyX + 2000, 0, 0), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        cell.Update(2, new PlayerState(1, new State(BuoyX + 2000, 0, 0)));
        cell.Update(2, new PlayerState(2, new State(BuoyX + 2053, 0, 0)));
        var tick = TickTo(cell, 200);
        Assert.Equal(SoundAndVibration, NoticedOf(tick, 2));

        var turn = 200u;
        for (var shot = 0; shot < 5; shot++)
        {
            cell.Fire(1);
            tick = TickTo(cell, turn + 30);
            turn += 30;
        }

        Assert.Equal(2, tick.Single(t => t.PlayerId == 2).Message.You!.Body);
        Assert.Equal(0, NoticedOf(tick, 2));
    }

    private static readonly byte HeatBit = (byte)Channels.Heat;

    private static readonly int RidgeX = Buoy.Ridge.XCm;

    private static byte RidgeOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver = 1) =>
        ChannelsOf(tick, receiver, Buoy.Ridge.Id);

    [Fact]
    public void AWalkerOnThePlainOneHundredFiftyMetresWestOfTheRidgeBuoyIsSeenOnHeat()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(RidgeX - 15_000, 0, 0), "abc");

        Assert.Equal(HeatBit, RidgeOf(TickTo(cell, 5)));
    }

    [Fact]
    public void BehindTheCrestHeatIsKeptTwentyTurnsAndThenGone()
    {
        // Walks east from 150 m west of the ridge buoy over the crest, 33 cm a client turn, one client turn a server
        // turn. At each decision the verdict holds Heat exactly while the line was clear within the last 20 turns.
        var ground = Ground.SmallWorld;
        var cell = new Cell(ground);
        var x = RidgeX - 15_000;
        cell.Join(1, new State(x, 0, 0), "abc");
        uint? lastClear = null;
        var lostAndGone = false;
        for (var turn = 1u; turn <= 4000 && !lostAndGone; turn++)
        {
            x += 33;
            cell.Update(1, new PlayerState(turn, new State(x, 0, 0)));
            var tick = cell.Tick(turn);
            if (turn % Buoy.DecideEveryTurns != 0)
            {
                continue;
            }

            if (Sightline.Clear(ground, Buoy.Ridge.XCm, 0, x, 0))
            {
                lastClear = turn;
            }

            var held = lastClear is { } t && turn - t < SenseMemory.MemoryTurns;
            Assert.Equal(held, (RidgeOf(tick) & HeatBit) != 0);
            lostAndGone = lastClear is { } c && turn - c >= SenseMemory.MemoryTurns;
        }

        Assert.True(lostAndGone, "the walker never left the buoy's sight for 20 turns");
        Assert.True(x > 120_000, "the walker was only lost behind the crest");
    }

    [Fact]
    public void AWalkerBeyondFiveHundredMetresOfTheRidgeBuoyIsNotSeenOnHeat()
    {
        // 500 m is the farthest heat reaches on a clear line, so the blocked line is not asked.
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(RidgeX - 50_001, 0, 0), "abc");

        Assert.Equal(0, RidgeOf(TickTo(cell, 5)));
    }

    [Fact]
    public void ANeverSeenPlayerBehindTheCrestIsNotHeldOnHeat()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(135_000, 0, 0), "abc");

        Assert.Equal(0, RidgeOf(TickTo(cell, 5)) & HeatBit);
        Assert.Equal(0, RidgeOf(TickTo(cell, 25)) & HeatBit);
    }

    [Fact]
    public void ARejoiningPlayerStartsWithEmptyMemory()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(RidgeX - 15_000, 0, 0), "abc");
        Assert.Equal(HeatBit, RidgeOf(TickTo(cell, 5)));

        cell.Leave(1);
        cell.Join(1, new State(135_000, 0, 0), "abc");

        Assert.Equal(0, RidgeOf(TickTo(cell, 10)) & HeatBit);
    }

    [Fact]
    public void AHandedInPlayerStartsWithEmptyMemory()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(RidgeX - 15_000, 0, 0), "abc");
        Assert.Equal(HeatBit, RidgeOf(TickTo(cell, 5)));

        Assert.NotNull(cell.Release(1));
        cell.Adopt(new HandOver(1, new State(135_000, 0, 0), 3));

        Assert.Equal(0, RidgeOf(TickTo(cell, 10)) & HeatBit);
    }

    [Fact]
    public void APlayerThatJoinsBetweenVerdictsGetsTheCurrentVerdictNotAStaleOne()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(2, new State(RidgeX - 15_000, 0, 0), "abc");
        TickTo(cell, 7);

        cell.Join(1, new State(135_000, 0, 0), "abc");

        Assert.Equal(0, RidgeOf(cell.Tick(8), 1));
    }

    [Fact]
    public void ACellWithoutGroundSeesEveryLineAsClear()
    {
        var cell = new Cell();
        cell.Join(1, new State(135_000, 0, 0), "abc");

        Assert.Equal(HeatBit, RidgeOf(TickTo(cell, 5)));
    }

    [Fact]
    public void TheValleyBuoyIsStillJudgedOnItsOwnWhenTheRidgeBuoyIsInSight()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, new State(RidgeX - 15_000, 0, 0), "abc");

        var tick = TickTo(cell, 5);

        Assert.Equal(0, NoticedOf(tick, 1));
        Assert.Equal(HeatBit, RidgeOf(tick));
    }

    [Fact]
    public void AWalkerOnFirmGroundIsToldItsOwnSignatureAfterADecision()
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");

        var tick = WalkToFirstVerdict(cell, 0, 33);

        Assert.Equal(new OwnSignature((byte)Pace.Walk, (byte)GroundKind.Firm, 25, 30, 12, 0), tick.Single(t => t.PlayerId == 1).Message.You!.Signature);
    }

    [Fact]
    public void AMemberJustAddedIsToldItIsStillWithOnlyHeat()
    {
        var cell = new Cell();
        cell.Join(1, new State(0, 0, 0), "abc");

        var signature = cell.Tick(1).Single(t => t.PlayerId == 1).Message.You!.Signature;

        Assert.Equal(new OwnSignature((byte)Pace.Still, (byte)GroundKind.Firm, 20, 0, 0, 0), signature);
    }
}
