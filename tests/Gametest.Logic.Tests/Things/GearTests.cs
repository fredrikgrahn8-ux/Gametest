using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class GearTests
{
    private const int Tps = 10;

    private static Gear ToolInHand()
    {
        var gear = new Gear();
        Assert.True(gear.Set(5, ThingKind.Tool, GearPlace.Tool));
        return gear;
    }

    [Fact]
    public void TakingAToolInHandTakesThirtyTurns()
    {
        var gear = new Gear();

        Assert.Equal(GearRefusal.None, gear.Start(5, ThingKind.Tool, GearPlace.Tool, 100, Tps));
        Assert.Equal(new GearMove(5, GearPlace.None, GearPlace.Tool, 130), gear.Moving);
        Assert.Null(gear.Finish(129));
        Assert.Equal(GearPlace.None, gear.PlaceOf(5));
        Assert.Equal(new GearMove(5, GearPlace.None, GearPlace.Tool, 130), gear.Finish(130));
        Assert.Equal(GearPlace.Tool, gear.PlaceOf(5));
        Assert.Equal(5, gear.In(GearPlace.Tool));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void PuttingItBackTakesThirtyTurnsToo()
    {
        var gear = ToolInHand();

        Assert.Equal(GearRefusal.None, gear.Start(5, ThingKind.Tool, GearPlace.None, 200, Tps));
        Assert.Equal(230u, gear.Moving!.Value.DoneAt);
        Assert.NotNull(gear.Finish(230));
        Assert.Equal(GearPlace.None, gear.PlaceOf(5));
        Assert.Equal(0, gear.In(GearPlace.Tool));
    }

    [Fact]
    public void PuttingOnTheSuitTakesAHundredTurns()
    {
        var gear = new Gear();

        Assert.Equal(GearRefusal.None, gear.Start(6, ThingKind.Suit, GearPlace.ChestPlate, 0, Tps));
        Assert.Equal(100u, gear.Moving!.Value.DoneAt);
    }

    [Fact]
    public void ASecondMoveIsBusy()
    {
        var gear = new Gear();
        gear.Start(5, ThingKind.Tool, GearPlace.Tool, 100, Tps);

        Assert.Equal(GearRefusal.Busy, gear.Start(6, ThingKind.Suit, GearPlace.ChestPlate, 101, Tps));
        Assert.Equal(GearRefusal.Busy, gear.Start(5, ThingKind.Tool, GearPlace.Tool, 101, Tps));
        Assert.Equal(130u, gear.Moving!.Value.DoneAt);
    }

    [Fact]
    public void AThingGoesOnlyWhereItsKindGoes()
    {
        var gear = new Gear();

        Assert.Equal(GearRefusal.DoesNotGoThere, gear.Start(5, ThingKind.Tool, GearPlace.MainWeapon, 0, Tps));
        Assert.Null(gear.Moving);
        Assert.Equal(GearRefusal.DoesNotGoThere, gear.Start(7, ThingKind.Crate, GearPlace.Belt, 0, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void AFullPlaceIsTaken()
    {
        var gear = ToolInHand();

        Assert.Equal(GearRefusal.PlaceTaken, gear.Start(8, ThingKind.Tool, GearPlace.Tool, 0, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void WhereItAlreadyIsIsNoMove()
    {
        var gear = new Gear();

        Assert.Equal(GearRefusal.None, gear.Start(5, ThingKind.Tool, GearPlace.None, 0, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void WhereItAlreadyIsInAPlaceIsNoMoveEither()
    {
        var gear = ToolInHand();

        Assert.Equal(GearRefusal.None, gear.Start(5, ThingKind.Tool, GearPlace.Tool, 0, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void BusyComesBeforeEveryOtherRefusal()
    {
        var gear = ToolInHand();
        gear.Start(5, ThingKind.Tool, GearPlace.None, 0, Tps);

        Assert.Equal(GearRefusal.Busy, gear.Start(5, ThingKind.Tool, GearPlace.Tool, 0, Tps));
        Assert.Equal(GearRefusal.Busy, gear.Start(7, ThingKind.Crate, GearPlace.Belt, 0, Tps));
    }

    [Fact]
    public void ForgettingAThingEmptiesItsPlaceAndItsMove()
    {
        var gear = ToolInHand();
        gear.Start(6, ThingKind.Suit, GearPlace.ChestPlate, 0, Tps);

        gear.Forget(6);
        Assert.Null(gear.Moving);
        Assert.Null(gear.Finish(1000));
        Assert.Equal(GearPlace.None, gear.PlaceOf(6));
        gear.Forget(5);
        Assert.Equal(0, gear.In(GearPlace.Tool));
        Assert.Equal(GearPlace.None, gear.PlaceOf(5));
    }

    [Fact]
    public void ForgettingAnotherThingKeepsTheMove()
    {
        var gear = ToolInHand();
        gear.Start(6, ThingKind.Suit, GearPlace.ChestPlate, 0, Tps);

        gear.Forget(5);

        Assert.NotNull(gear.Moving);
    }

    [Fact]
    public void CancelDropsTheMove()
    {
        var gear = new Gear();
        gear.Start(6, ThingKind.Suit, GearPlace.ChestPlate, 0, Tps);

        gear.Cancel();

        Assert.Null(gear.Moving);
        Assert.Null(gear.Finish(1000));
    }

    [Fact]
    public void SetRefusesWhatDoesNotGoOrFit()
    {
        var gear = new Gear();

        Assert.True(gear.Set(5, ThingKind.Tool, GearPlace.Tool));
        Assert.False(gear.Set(8, ThingKind.Tool, GearPlace.Tool));
        Assert.Equal(GearPlace.None, gear.PlaceOf(8));
        Assert.False(gear.Set(7, ThingKind.Crate, GearPlace.Belt));
        Assert.Equal(GearPlace.Tool, gear.PlaceOf(5));
    }

    [Fact]
    public void SetToNoneTakesTheThingOutOfItsPlace()
    {
        var gear = ToolInHand();

        Assert.True(gear.Set(5, ThingKind.Tool, GearPlace.None));
        Assert.Equal(0, gear.In(GearPlace.Tool));
    }

    [Fact]
    public void SetAgainAfterAFailureLeavesTheThingInNoPlace()
    {
        var gear = ToolInHand();

        Assert.False(gear.Set(5, ThingKind.Tool, GearPlace.MainWeapon));
        Assert.Equal(GearPlace.None, gear.PlaceOf(5));
        Assert.Equal(0, gear.In(GearPlace.Tool));
    }

    [Fact]
    public void PlacedIsInPlaceOrder()
    {
        var gear = new Gear();
        gear.Set(5, ThingKind.Tool, GearPlace.Tool);
        gear.Set(6, ThingKind.Suit, GearPlace.ChestPlate);

        Assert.Equal([(6, GearPlace.ChestPlate), (5, GearPlace.Tool)], gear.Placed);
    }

    [Fact]
    public void FinishAppliesTheMoveOnceOnly()
    {
        var gear = new Gear();
        gear.Start(6, ThingKind.Suit, GearPlace.ChestPlate, 0, Tps);

        Assert.NotNull(gear.Finish(100));
        Assert.Null(gear.Finish(101));
        Assert.Equal(6, gear.In(GearPlace.ChestPlate));
    }

    [Fact]
    public void BadArgumentsThrow()
    {
        var gear = new Gear();

        Assert.Throws<ArgumentOutOfRangeException>(() => gear.Start(0, ThingKind.Tool, GearPlace.Tool, 0, Tps));
        Assert.Throws<ArgumentOutOfRangeException>(() => gear.Start(5, ThingKind.Tool, (GearPlace)18, 0, Tps));
        Assert.Throws<ArgumentOutOfRangeException>(() => gear.Set(0, ThingKind.Tool, GearPlace.Tool));
        Assert.Throws<ArgumentOutOfRangeException>(() => gear.Set(5, ThingKind.Tool, (GearPlace)18));
        Assert.Throws<ArgumentOutOfRangeException>(() => gear.PlaceOf(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => gear.In((GearPlace)18));
    }

    private static Gear ToolAndTorch()
    {
        var gear = new Gear();
        Assert.True(gear.Set(7, ThingKind.Tool, GearPlace.Tool));
        return gear;
    }

    [Fact]
    public void ASwapStartsWithOnePress()
    {
        var gear = ToolAndTorch();

        Assert.Equal(GearRefusal.None, gear.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps));
        Assert.Equal(new GearMove(8, GearPlace.None, GearPlace.Tool, 140, 7), gear.Moving);
        Assert.True(gear.Moving!.Value.IsSwap);
    }

    [Fact]
    public void ASwapEndsWithBothMoved()
    {
        var gear = ToolAndTorch();
        gear.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps);

        Assert.Null(gear.Finish(139));
        Assert.Equal(GearPlace.Tool, gear.PlaceOf(7));
        Assert.Equal(GearPlace.None, gear.PlaceOf(8));
        Assert.Equal(new GearMove(8, GearPlace.None, GearPlace.Tool, 140, 7), gear.Finish(140));
        Assert.Equal(GearPlace.Tool, gear.PlaceOf(8));
        Assert.Equal(GearPlace.None, gear.PlaceOf(7));
        Assert.Equal(8, gear.In(GearPlace.Tool));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void ASwapNeedsAFullHand()
    {
        var gear = new Gear();

        Assert.Equal(GearRefusal.DoesNotGoThere, gear.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void ASwapIsIntoAHandOnly()
    {
        var gear = new Gear();
        Assert.True(gear.Set(6, ThingKind.Suit, GearPlace.ChestPlate));

        Assert.Equal(GearRefusal.DoesNotGoThere, gear.StartSwap(9, ThingKind.Suit, GearPlace.ChestPlate, 100, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void ASwapIsOfAKindThatGoesThere()
    {
        var gear = ToolAndTorch();

        Assert.Equal(GearRefusal.DoesNotGoThere, gear.StartSwap(9, ThingKind.Crate, GearPlace.Tool, 100, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void ASwapIsFromTheBackpackOnly()
    {
        var gear = ToolAndTorch();
        Assert.True(gear.Set(8, ThingKind.Suit, GearPlace.ChestPlate));

        Assert.Equal(GearRefusal.DoesNotGoThere, gear.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps));
        Assert.Null(gear.Moving);
    }

    [Fact]
    public void ASwapWaitsForAMove()
    {
        var gear = ToolAndTorch();
        gear.Start(7, ThingKind.Tool, GearPlace.None, 100, Tps);

        Assert.Equal(GearRefusal.Busy, gear.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 101, Tps));

        var other = ToolAndTorch();
        other.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps);

        Assert.Equal(GearRefusal.Busy, other.Start(7, ThingKind.Tool, GearPlace.None, 101, Tps));
    }

    [Fact]
    public void ForgettingEitherDropsTheSwap()
    {
        var gear = ToolAndTorch();
        gear.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps);
        gear.Forget(7);

        Assert.Null(gear.Moving);
        Assert.Equal(0, gear.In(GearPlace.Tool));
        Assert.Equal(GearPlace.None, gear.PlaceOf(8));

        var afresh = ToolAndTorch();
        afresh.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps);
        afresh.Forget(8);

        Assert.Null(afresh.Moving);
        Assert.Equal(GearPlace.Tool, afresh.PlaceOf(7));
    }

    [Fact]
    public void CancelDropsTheSwap()
    {
        var gear = ToolAndTorch();
        gear.StartSwap(8, ThingKind.Torch, GearPlace.Tool, 100, Tps);
        gear.Cancel();

        Assert.Null(gear.Moving);
        Assert.Equal(GearPlace.Tool, gear.PlaceOf(7));
        Assert.Equal(GearPlace.None, gear.PlaceOf(8));
    }

    [Fact]
    public void ASwapOfNoThingThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Gear().StartSwap(0, ThingKind.Torch, GearPlace.Tool, 0, Tps));
    }
}
