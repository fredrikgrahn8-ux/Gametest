using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

namespace Gametest.Rules.Tests.Saving;

public class SavesTests
{
    private static HandOver Player(int id, int xCm, int zCm) =>
        new(id, new State(xCm, zCm, 0), 40, Place: 2, Helmet: 1, Carried: [3, 18]);

    [Fact]
    public void APlayerIsSavedWithTheLeafItStandsIn()
    {
        var partition = Partition.SplitAtX(0, 1, 2);
        var player = Player(1, -15_000, 0);

        var saved = Saves.Of(player, partition);

        var leaf = partition.LeafOf(-15_000, 0)!.Value;
        Assert.Equal((leaf.Level, leaf.X, leaf.Z), (saved.CellLevel, saved.CellX, saved.CellZ));
        Assert.Equal(new CellKey(0, -1, 0), leaf);
        Assert.Equal(player, saved.Player);
        Assert.Equal((0u, 0L), (saved.Turn, saved.Fence));
        Assert.True(saved.IsValid());
    }

    [Fact]
    public void APlayerInTheDefaultAreaIsSavedWithLevelMinusOne()
    {
        var saved = Saves.Of(Player(1, -15_000, 0), Partition.SingleServer());

        Assert.Equal((-1, 0, 0), (saved.CellLevel, saved.CellX, saved.CellZ));
        Assert.True(saved.IsValid());
    }

    [Fact]
    public void ARequestHoldsEveryPlayerInOrder()
    {
        var partition = Partition.SplitAtX(0, 1, 2);
        var p1 = Player(1, -15_000, 0);
        var p2 = Player(2, 15_000, 0);

        var request = Saves.Request(1, 7, 1025, [p1, p2], partition);

        Assert.True(request.IsValid());
        Assert.Equal((1, 7L, 1025u), (request.Server, request.Fence, request.Turn));
        Assert.Equal([p1, p2], request.Players.Select(p => p.Player));
        Assert.Equal(new CellKey(0, 0, 0), new CellKey(request.Players[1].CellLevel, request.Players[1].CellX, request.Players[1].CellZ));
    }

    // A cell whose silo holds something worth saving: step 0 done, taken from a save.
    private static Cell SiloCell(bool silo = true)
    {
        var cell = new Cell { Silo = silo, Repairs = true };
        if (silo)
        {
            Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new SavedSilo([0], 1000, 70, 100, 0, false, 0, [], [], [])));
        }

        return cell;
    }

    [Fact]
    public void APristineSiloIsNeverSent()
    {
        var partition = Partition.SplitAtX(0, 1, 2);
        var cell = new Cell { Silo = true, Repairs = true };

        Assert.False(cell.SiloWorthSaving);
        Assert.Null(Saves.SiloFor(cell, partition, 1, 25, false));
        Assert.Null(Saves.SiloFor(cell, partition, 1, 30, true));
        Assert.True(SiloCell().SiloWorthSaving);
    }

    [Fact]
    public void ASiloIsNotSentWhileALoadIsAwaited()
    {
        var partition = Partition.SplitAtX(0, 1, 2);
        var cell = SiloCell();

        Assert.Null(Saves.SiloFor(cell, partition, 1, 25, true, loadPending: true));
        Assert.NotNull(Saves.SiloFor(cell, partition, 1, 25, true, loadPending: false));
    }

    [Fact]
    public void OnlyTheOwnerOfTheSilosPlaceSendsIt()
    {
        var partition = Partition.SplitAtX(0, 1, 2);

        Assert.True(Saves.OwnsSilo(partition, 1));
        Assert.False(Saves.OwnsSilo(partition, 2));
        Assert.NotNull(Saves.SiloFor(SiloCell(), partition, 1, 25, false));
        Assert.Null(Saves.SiloFor(SiloCell(), partition, 2, 25, false));
        Assert.Null(Saves.SiloFor(SiloCell(), partition, 2, 30, true));
        Assert.Null(Saves.SiloFor(SiloCell(silo: false), partition, 1, 25, true));
    }

    [Fact]
    public void AFinishedStepIsSentAtOnce()
    {
        var partition = Partition.SplitAtX(0, 1, 2);
        var cell = SiloCell();

        Assert.Null(Saves.SiloFor(cell, partition, 1, 30, false));
        Assert.Equal([(byte)0], Saves.SiloFor(cell, partition, 1, 30, true)!.Done);
        Assert.Equal([(byte)0], Saves.SiloFor(cell, partition, 1, 25, false)!.Done);
        Assert.Equal([(byte)0], Saves.SiloFor(cell, partition, 1, 25, true)!.Done);
        var silo = Saves.SiloFor(cell, partition, 1, 25, false);
        var request = Saves.Request(1, 7, 25, [Player(1, -15_000, 0)], partition, silo);
        Assert.Same(silo, request.Silo);
        Assert.True(request.IsValid());
        Assert.Null(Saves.Request(1, 7, 25, [Player(1, -15_000, 0)], partition).Silo);
    }

    [Fact]
    public void ASiloWithOnlyAHalfStepIsNotWorthSaving()
    {
        var partition = Partition.SplitAtX(0, 1, 2);
        var cell = new Cell { Silo = true, Repairs = true, SiloNumbers = new SiloNumbers(30, 9) };
        cell.Join(1, new State(Silo.XCm, 0, 0), "abc");
        for (uint turn = 1; turn <= 20; turn++)
        {
            cell.Update(1, PlayerState.Of(turn, new State(Silo.XCm, 0, 0), false, true, (byte)WorkWay.Fast));
            cell.Work(turn);
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        Assert.False(cell.SiloWorthSaving);
        Assert.Null(Saves.SiloFor(cell, partition, 1, 25, false));
        Assert.Null(Saves.SiloFor(cell, partition, 1, 30, true));
    }

    // The silo's place is owned by server 2 in one map and by server 1 in the other.
    private static readonly Partition SiloAtTwo = Partition.SplitAtX(0, 2, 1);
    private static readonly Partition SiloAtOne = Partition.SplitAtX(0, 1, 2);

    [Fact]
    public void SiloGainedIsOnlyALiveMove()
    {
        Assert.Equal(2, Saves.SiloGained(SiloAtTwo, SiloAtOne, 1, []));
        Assert.Null(Saves.SiloGained(SiloAtTwo, SiloAtOne, 2, []));
        Assert.Null(Saves.SiloGained(SiloAtTwo, SiloAtOne, 1, [new Move(2, 1)]));
        Assert.Null(Saves.SiloGained(SiloAtOne, SiloAtOne, 1, []));
        Assert.Null(Saves.SiloGained(SiloAtTwo, SiloAtTwo, 1, []));
    }

    [Fact]
    public void SiloLostNamesTheNewOwner()
    {
        Assert.Equal(1, Saves.SiloLost(SiloAtTwo, SiloAtOne, 2));
        Assert.Null(Saves.SiloLost(SiloAtTwo, SiloAtOne, 1));
        Assert.Null(Saves.SiloLost(SiloAtTwo, SiloAtTwo, 2));
        Assert.Null(Saves.SiloLost(SiloAtOne, SiloAtOne, 1));
    }

    // In a kept world the row of the silo is asked for by the silo's own id: another server may have written it last evening.
    [Fact]
    public void ItsOwnSiloIsPassedOverOnlyInAKeptWorld()
    {
        Assert.False(Saves.TakesSiloOf(1, 1, keepsWorld: true));
        Assert.True(Saves.TakesSiloOf(1, 1, keepsWorld: false));
        Assert.True(Saves.TakesSiloOf(2, 1, keepsWorld: true));
        Assert.True(Saves.TakesSiloOf(2, 1, keepsWorld: false));
    }

    // Whoever was in when a server fell was saved by it a few seconds before. A row from last evening says where one stood then, and
    // is of nobody that is in now; but one who lay down and has not woken since lies there still.
    [Fact]
    public void ARowOfLastEveningIsNotATakeoversButOfOneWhoStillLiesDown()
    {
        const uint now = 100_000;
        SavedPlayer Row(int id, uint age, BodyState body = BodyState.Healthy) => new(Player(id, 0, 0) with { Body = (byte)body }, 0, 0, 0, now - age);
        SavedPlayer ahead = Row(5, 0) with { Turn = now + 3 };
        SavedPlayer[] rows = [Row(1, 50), Row(2, Saves.TakeoverRowTurns), Row(3, Saves.TakeoverRowTurns + 1), Row(4, 30_000, BodyState.Downed), ahead, Row(6, 30_000, BodyState.Damaged)];

        Assert.Equal([1, 2, 4, 5], Saves.OfTakeover(rows, now, keepsWorld: true, wakes: true).Select(p => p.Player.PlayerId));
        Assert.Equal(rows, Saves.OfTakeover(rows, now, keepsWorld: false, wakes: true));
        Assert.Equal([1, 4, 6], Saves.OfTakeover([Row(1, 50), Row(4, 60, BodyState.Downed), Row(6, 7)], 40, keepsWorld: true, wakes: true).Select(p => p.Player.PlayerId));
    }

    // Where nobody wakes, whoever lay down last evening begins this one whole, and is not to be put down again for good.
    [Fact]
    public void WhereNobodyWakesOneWhoLayDownLastEveningIsNotTakenUpLyingDown()
    {
        const uint now = 100_000;
        SavedPlayer Down(int id, uint age) => new(Player(id, 0, 0) with { Body = (byte)BodyState.Downed }, 0, 0, 0, now - age);
        SavedPlayer[] rows = [Down(1, 50), Down(2, Saves.TakeoverRowTurns + 1), Down(3, 30_000)];

        Assert.Equal([1], Saves.OfTakeover(rows, now, keepsWorld: true, wakes: false).Select(p => p.Player.PlayerId));
        Assert.Equal(rows, Saves.OfTakeover(rows, now, keepsWorld: false, wakes: false));
    }

    [Fact]
    public void TheSiloIsTakenOverOnlyFromAFallenServer()
    {
        Assert.True(Saves.SiloTakenOver(SiloAtTwo, SiloAtOne, 1, [new Move(2, 1)]));
        Assert.False(Saves.SiloTakenOver(SiloAtTwo, SiloAtOne, 1, []));
        Assert.False(Saves.SiloTakenOver(SiloAtOne, SiloAtOne, 1, [new Move(2, 1)]));
        Assert.False(Saves.SiloTakenOver(SiloAtTwo, SiloAtOne, 2, [new Move(2, 1)]));
    }
}
