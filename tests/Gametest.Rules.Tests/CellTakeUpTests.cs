using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A replacing cell takes each expected player up from its last save: judged as a step over the time since the save.
public class CellTakeUpTests
{
    private static readonly Ground World = Ground.SmallWorld;

    // A point of the small world with a passable run of 5000 cm east of it: the tests' (0, 0).
    private static readonly (int X, int Z) Origin = FindRun();

    private static (int X, int Z) FindRun()
    {
        for (var x = -190_000; x < 190_000; x += 997)
        {
            for (var z = -110_000; z < 190_000; z += 991)
            {
                if (Enumerable.Range(0, 51).All(i => World.Passable(x + (i * 100), z)))
                {
                    return (x, z);
                }
            }
        }

        throw new InvalidOperationException("no passable run in the small world");
    }

    // A state at (x, z) from the run's start.
    private static State At(int x, int z) => new(Origin.X + x, Origin.Z + z, 0);

    // A cell on the small world knowing crate 3, lying 100 cm east of the run's start, ticked to the turn, expecting 7.
    private static Cell Expecting(uint turn)
    {
        var cell = new Cell(World) { GroundThings = [(3, Origin.X + 100, Origin.Z, CrateRecipe.First)] };
        cell.Tick(turn);
        cell.Expect(7);
        return cell;
    }

    // Player 7's save: at (0, 0), last client turn 100, place 2, the sensor helmet, suit 60, standing, no shot.
    private static SavedPlayer Saved(int[]? carried = null, BodyState body = BodyState.Healthy, uint turn = 1000, State? state = null, uint lastTurn = 100) =>
        new(
            new HandOver(7, state ?? At(0, 0), lastTurn, Place: 2, Helmet: (byte)HelmetKind.Sensor, Suit: 60, Body: (byte)body, ShotTurn: 0, Carried: carried ?? []),
            0,
            0,
            0,
            turn);

    [Fact]
    public void TheFiguresAreTheAIsFirst()
    {
        Assert.Equal(10u, Cell.SaveWaitTurns);
        Assert.Equal(100u, Cell.SavedLifetimeTurns);
        Assert.Equal(30u, Cell.TellWaitTurns);
    }

    [Fact]
    public void APlayerIsTakenUpFromItsSave()
    {
        var cell = Expecting(1030);

        Assert.Equal(1, cell.TakeSave([Saved([3])]));
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));

        var member = cell.SaveOf(7)!;
        Assert.Equal(At(300, 0), member.State);
        Assert.Equal(145u, member.LastTurn);
        Assert.Equal(2, member.Place);
        Assert.Equal((byte)HelmetKind.Sensor, member.Helmet);
        Assert.Equal(60, member.Suit);
        Assert.Equal([3], cell.CarriedBy(7));
        Assert.DoesNotContain(cell.GroundThings, t => t.Id == 3);
        Assert.Equal(30u, cell.SavedAgeOf(7));
    }

    [Fact]
    public void AStepMayCoverTheSecondsSinceTheSave()
    {
        var cell = Expecting(1090);
        cell.TakeSave([Saved()]);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(235, At(4_500, 0))));
    }

    [Fact]
    public void TheServersClockBoundsTheStep()
    {
        var cell = Expecting(1020);
        cell.TakeSave([Saved()]);

        Assert.Equal(UpdateResult.Refused, cell.Update(7, new PlayerState(235, At(4_500, 0)), out var refusal));
        Assert.Equal(new PutBack(100, At(0, 0)), refusal!.PutBack);
        Assert.Empty(cell.Members);
    }

    [Fact]
    public void AStepIsNeverLongerThanTwentySeconds()
    {
        var cell = Expecting(1400);
        cell.TakeSave([Saved()]);

        Assert.Equal(UpdateResult.Refused, cell.Update(7, new PlayerState(500, At(21_000, 0))));
    }

    [Fact]
    public void AnOlderStateIsIgnored()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved()]);

        Assert.Equal(UpdateResult.Ignored, cell.Update(7, new PlayerState(100, At(0, 0))));
        Assert.Empty(cell.Members);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(101, At(0, 0))));
    }

    [Fact]
    public void ADownedPlayerStaysWhereItFell()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved(body: BodyState.Downed)]);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));

        var member = cell.SaveOf(7)!;
        Assert.Equal(At(0, 0), member.State);
        Assert.Equal(100u, member.LastTurn);
        Assert.Equal((byte)BodyState.Downed, member.Body);
        Assert.Equal(UpdateResult.Ignored, cell.Update(7, new PlayerState(146, At(300, 0))));
    }

    [Fact]
    public void ABridgeWinsForTheStateAndTheSaveAddsWhatItCarries()
    {
        var cell = Expecting(1030);
        cell.SetShadows(2, [new Other(7, At(100, 0))], 1030);
        cell.DropShadowsOf(2);
        cell.TakeSave([Saved([3])]);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(400, 0))));

        Assert.Equal([(7, At(400, 0))], cell.Members);
        Assert.Equal([3], cell.CarriedBy(7));
        Assert.DoesNotContain(cell.GroundThings, t => t.Id == 3);
    }

    [Fact]
    public void ABridgeIsJudgedFromItsOwnStateNotTheSaves()
    {
        // 600 cm from the bridge is too far for a first step of 50 client turns; from the save 30 server turns ago it is not.
        var cell = Expecting(1030);
        cell.SetShadows(2, [new Other(7, At(4_400, 0))], 1030);
        cell.DropShadowsOf(2);
        cell.TakeSave([Saved()]);

        Assert.Equal(UpdateResult.Refused, cell.Update(7, new PlayerState(145, At(300, 0)), out var refusal));
        Assert.Equal(At(4_400, 0), refusal!.PutBack!.State);
    }

    [Fact]
    public void TheTakeUpWaitsForTheSave()
    {
        var cell = Expecting(1030);
        cell.AwaitSave(cell.Turn + Cell.SaveWaitTurns);

        Assert.Equal(UpdateResult.Ignored, cell.Update(7, new PlayerState(145, At(300, 0))));
        cell.TakeSave([Saved()]);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));
        Assert.Equal(30u, cell.SavedAgeOf(7));
    }

    [Fact]
    public void WithoutASaveTheWaitEndsAfterTenTurns()
    {
        var cell = Expecting(1030);
        cell.AwaitSave(cell.Turn + Cell.SaveWaitTurns);
        for (var turn = 1031u; turn <= 1040; turn++)
        {
            cell.Tick(turn);
            Assert.Equal(UpdateResult.Ignored, cell.Update(7, new PlayerState(turn, At(300, 0))));
        }

        cell.Tick(1041);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(1041, At(300, 0))));
        Assert.Equal((byte)HelmetKind.Simple, cell.SaveOf(7)!.Helmet);
        Assert.Null(cell.SavedAgeOf(7));
    }

    [Fact]
    public void ASaveForAMemberIsNotKept()
    {
        var cell = Expecting(1030);
        cell.Join(7, At(200, 0), "abc");

        Assert.Equal(0, cell.TakeSave([Saved()]));
        Assert.Equal([(7, At(200, 0))], cell.Members);
        Assert.Null(cell.SavedAgeOf(7));
    }

    [Fact]
    public void AnOldSaveIsDropped()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved([3])]);
        for (var turn = 1031u; turn <= 1030 + Cell.SavedLifetimeTurns + 1; turn++)
        {
            cell.Tick(turn);
        }

        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));
        Assert.Equal((byte)HelmetKind.Simple, cell.SaveOf(7)!.Helmet);
        Assert.Empty(cell.CarriedBy(7));
        Assert.Null(cell.SavedAgeOf(7));
    }

    [Fact]
    public void ASaveLastsItsLifetime()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved()]);
        cell.Tick(1030 + Cell.SavedLifetimeTurns);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));
        Assert.Equal(Cell.SavedLifetimeTurns + 30, cell.SavedAgeOf(7));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheNewerOfTwoSavesIsKept(bool olderFirst)
    {
        var older = Saved();
        var newer = Saved(turn: 1050, state: At(3_000, 0), lastTurn: 175);
        var cell = Expecting(1060);

        if (olderFirst)
        {
            Assert.Equal(1, cell.TakeSave([older]));
            Assert.Equal(1, cell.TakeSave([newer]));
        }
        else
        {
            Assert.Equal(1, cell.TakeSave([newer]));
            Assert.Equal(0, cell.TakeSave([older]));
        }

        Assert.Equal(UpdateResult.Ignored, cell.Update(7, new PlayerState(150, At(300, 0))));
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(190, At(3_300, 0))));
        Assert.Equal(10u, cell.SavedAgeOf(7));
    }

    [Fact]
    public void ATakenUpMemberLeavesItsAgeBehind()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved()]);
        cell.Update(7, new PlayerState(145, At(300, 0)));

        cell.Leave(7);

        Assert.Null(cell.SavedAgeOf(7));
    }

    [Fact]
    public void AHandOverSentAgainToAMemberIsRefusedAndChangesNothing()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved()]);
        cell.Update(7, new PlayerState(145, At(300, 0)));

        Assert.Throws<InvalidOperationException>(() => cell.Adopt(new HandOver(7, At(100, 0), 120, Carried: [3])));

        var member = Assert.Single(cell.Members);
        Assert.Equal(At(300, 0), member.State);
        Assert.Empty(cell.CarriedBy(7));
        Assert.Contains(cell.GroundThings, t => t.Id == 3);
    }

    [Fact]
    public void AHandOverSentAgainToAnExpectingCellSatisfiesTheExpectation()
    {
        var cell = Expecting(1030);
        cell.AwaitSave(1040);
        cell.TakeSave([Saved()]);

        cell.Adopt(new HandOver(7, At(300, 0), 140, Place: 4, Carried: [3]));

        Assert.Equal(UpdateResult.Updated, cell.Update(7, new PlayerState(145, At(400, 0))));
        Assert.Null(cell.SavedAgeOf(7));
        Assert.Empty(cell.TakeUpBackpacks());
        var member = cell.SaveOf(7)!;
        Assert.Equal(At(400, 0), member.State);
        Assert.Equal(4, member.Place);
        Assert.Equal([3], cell.CarriedBy(7));
    }

    // The ledger's answer that player 7 carries crate 3.
    private static ThingsReply SevenCarriesThree() =>
        new([new ThingOwner(LedgerAssets.Crate(3), "player:7", 0, 0)]);

    // A cell that has taken player 7 up from its save at turn 1030, carrying crate 3.
    private static Cell TakenUpCarryingThree()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved([3])]);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));
        return cell;
    }

    [Fact]
    public void APlayerTakenUpCarryingIsNotHandedOnBeforeItIsTold()
    {
        var cell = TakenUpCarryingThree();

        Assert.True(cell.WaitsForThings(7, 1030));
        cell.Tick(1031);
        Assert.True(cell.WaitsForThings(7, 1031));
    }

    [Fact]
    public void APlayerTakenUpCarryingIsHandedOnOnceItIsTold()
    {
        var cell = TakenUpCarryingThree();
        Assert.True(cell.WaitsForThings(7, 1030));

        cell.Tick(1031);
        var told = cell.TakeThings(SevenCarriesThree(), 1031);
        cell.Tick(1032);

        Assert.Contains(told, t => t.PlayerId == 7);
        Assert.False(cell.WaitsForThings(7, 1032));
        Assert.Equal([3], cell.Release(7)!.Carried);
    }

    [Fact]
    public void APlayerTakenUpCarryingIsHandedOnAfterThirtyTurnsUntold()
    {
        var cell = TakenUpCarryingThree();

        cell.Tick(1030 + Cell.TellWaitTurns - 1);
        Assert.True(cell.WaitsForThings(7, 1030 + Cell.TellWaitTurns - 1));
        cell.Tick(1030 + Cell.TellWaitTurns);
        Assert.False(cell.WaitsForThings(7, 1030 + Cell.TellWaitTurns));

        Assert.NotNull(cell.Release(7));
        cell.Tick(1031 + Cell.TellWaitTurns);
        Assert.DoesNotContain(cell.TakeThings(SevenCarriesThree(), 1031 + Cell.TellWaitTurns), t => t.PlayerId == 7);
    }

    [Fact]
    public void APlayerTakenUpCarryingNothingIsHandedOnAtOnce()
    {
        var cell = Expecting(1030);
        cell.TakeSave([Saved()]);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));

        Assert.False(cell.WaitsForThings(7, 1030));
    }

    [Fact]
    public void APlayerTakenUpWithoutASaveIsHandedOnAtOnce()
    {
        var cell = Expecting(1030);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(7, new PlayerState(145, At(300, 0))));

        Assert.False(cell.WaitsForThings(7, 1030));
    }

    [Fact]
    public void APlayerWaitingToBeToldIsSavedAndLeavesNormally()
    {
        var cell = TakenUpCarryingThree();
        Assert.True(cell.WaitsForThings(7, 1030));

        Assert.Equal([3], Assert.Single(cell.Saves()).Carried);

        cell.Leave(7);
        Assert.False(cell.WaitsForThings(7, 1030));
        Assert.Empty(cell.Members);
        Assert.DoesNotContain(cell.TakeThings(SevenCarriesThree(), 1030), t => t.PlayerId == 7);
    }

    [Fact]
    public void TakingANullSaveThrows() => Assert.Throws<ArgumentNullException>(() => Expecting(1030).TakeSave(null!));
}
