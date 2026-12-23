using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class CellChargesTests
{
    private static CellCharges With(int thing, int booked)
    {
        var charges = new CellCharges();
        charges.Set(thing, booked);
        return charges;
    }

    private static void DrawTimes(CellCharges charges, int thing, int times)
    {
        for (var i = 0; i < times; i++)
        {
            Assert.Equal(1, charges.Draw(thing, 1));
        }
    }

    [Fact]
    public void ASetChargeIsShownAndNotBusyAndAnUnknownThingHasNone()
    {
        var charges = With(18, 30);
        Assert.Equal(30, charges.ChargeOf(18));
        Assert.False(charges.IsBusy(18));
        Assert.Equal(0, charges.ChargeOf(99));
        Assert.Equal(0, charges.DrawnOf(99));
        Assert.Equal(0, charges.InFlightOf(99));
        Assert.False(charges.IsBusy(99));
    }

    [Fact]
    public void ThreeDrawsLeaveTwentySevenAndABusyCell()
    {
        var charges = With(18, 30);
        DrawTimes(charges, 18, 3);
        Assert.Equal(27, charges.ChargeOf(18));
        Assert.Equal(3, charges.DrawnOf(18));
        Assert.True(charges.IsBusy(18));
    }

    [Fact]
    public void ADrawNeverTakesTheChargeBelowZero()
    {
        var charges = With(18, 1);
        Assert.Equal(1, charges.Draw(18, 5));
        Assert.Equal(0, charges.ChargeOf(18));
        Assert.Equal(0, charges.Draw(18, 1));
        Assert.Equal(1, charges.DrawnOf(18));
    }

    [Fact]
    public void ADrawOnAnUnknownThingTakesNothing()
    {
        var charges = new CellCharges();
        Assert.Equal(0, charges.Draw(7, 3));
        Assert.Equal(0, charges.DrawnOf(7));
        Assert.False(charges.IsBusy(7));
    }

    [Fact]
    public void TakingLumpsMovesDrawnToInFlightInThingOrder()
    {
        var charges = With(19, 10);
        charges.Set(18, 30);
        DrawTimes(charges, 19, 1);
        DrawTimes(charges, 18, 3);
        Assert.Equal([(18, 3), (19, 1)], charges.TakeLumps(10));
        Assert.Equal(0, charges.DrawnOf(18));
        Assert.Equal(3, charges.InFlightOf(18));
        Assert.Equal(1, charges.InFlightOf(19));
        Assert.Equal(27, charges.ChargeOf(18));
        Assert.True(charges.IsBusy(18));
        Assert.Empty(charges.TakeLumps(10));
    }

    [Fact]
    public void TakingOneLumpTakesTheLowerThingAndLeavesTheOtherDrawn()
    {
        var charges = With(19, 10);
        charges.Set(18, 30);
        DrawTimes(charges, 19, 1);
        DrawTimes(charges, 18, 1);
        Assert.Equal([(18, 1)], charges.TakeLumps(1));
        Assert.Equal(1, charges.DrawnOf(19));
        Assert.Equal(0, charges.InFlightOf(19));
        Assert.Equal([(19, 1)], charges.TakeLumps(1));
    }

    [Fact]
    public void TakingZeroLumpsTakesNone()
    {
        var charges = With(18, 30);
        DrawTimes(charges, 18, 1);
        Assert.Empty(charges.TakeLumps(0));
        Assert.Equal(1, charges.DrawnOf(18));
    }

    [Fact]
    public void SettlingALumpLeavesTheChargeShownWhereItWas()
    {
        var charges = With(18, 30);
        DrawTimes(charges, 18, 3);
        charges.TakeLumps(10);
        charges.Settle(18, 3);
        Assert.Equal(0, charges.InFlightOf(18));
        Assert.Equal(27, charges.ChargeOf(18));
        Assert.False(charges.IsBusy(18));
    }

    [Fact]
    public void SettlingMoreThanIsInFlightIsRefused()
    {
        var charges = With(18, 30);
        DrawTimes(charges, 18, 3);
        charges.TakeLumps(10);
        Assert.Throws<InvalidOperationException>(() => charges.Settle(18, 4));
        Assert.Equal(3, charges.InFlightOf(18));
    }

    [Fact]
    public void ASetWhileDrawnKeepsTheDrawn()
    {
        var charges = With(18, 30);
        DrawTimes(charges, 18, 2);
        charges.Set(18, 40);
        Assert.Equal(38, charges.ChargeOf(18));
        Assert.Equal(2, charges.DrawnOf(18));
    }

    [Fact]
    public void ReleaseHandsOverTheChargeAndTheDrawnAndKeepsWhatIsInFlight()
    {
        var charges = With(18, 30);
        DrawTimes(charges, 18, 3);
        charges.TakeLumps(10);
        DrawTimes(charges, 18, 2);
        Assert.Equal((25, 2), charges.Release(18));
        Assert.Equal(25, charges.ChargeOf(18));
        Assert.Equal(0, charges.DrawnOf(18));
        Assert.Equal(3, charges.InFlightOf(18));
    }

    [Fact]
    public void ReleasingAnUnknownThingHandsOverNothing()
    {
        var charges = new CellCharges();
        Assert.Equal((0, 0), charges.Release(5));
    }

    [Fact]
    public void AdoptingOnAFreshCopyShowsTheChargeAndIsBusy()
    {
        var charges = new CellCharges();
        charges.Adopt(18, 25, 2);
        Assert.Equal(25, charges.ChargeOf(18));
        Assert.Equal(2, charges.DrawnOf(18));
        Assert.True(charges.IsBusy(18));
        Assert.Equal([(18, 2)], charges.TakeLumps(10));
    }

    [Fact]
    public void AdoptingKeepsWhatIsAlreadyInFlight()
    {
        var charges = With(18, 30);
        DrawTimes(charges, 18, 3);
        charges.TakeLumps(10);
        charges.Adopt(18, 25, 0);
        Assert.Equal(25, charges.ChargeOf(18));
        Assert.Equal(3, charges.InFlightOf(18));
        Assert.Equal(0, charges.DrawnOf(18));
    }

    [Fact]
    public void AHandOverAcrossTwoCopiesBooksEveryWattHourOnce()
    {
        var oldCopy = With(18, 30);
        DrawTimes(oldCopy, 18, 5);
        var lumped = oldCopy.TakeLumps(10).Sum(l => l.Wh);
        DrawTimes(oldCopy, 18, 2);
        var (charge, drawn) = oldCopy.Release(18);
        Assert.Equal((23, 2), (charge, drawn));

        var newCopy = new CellCharges();
        newCopy.Adopt(18, charge, drawn);
        DrawTimes(newCopy, 18, 3);
        var newLumps = newCopy.TakeLumps(10);
        Assert.Equal([(18, 5)], newLumps);
        lumped += newLumps.Sum(l => l.Wh);

        oldCopy.Settle(18, 5);
        newCopy.Settle(18, 5);
        Assert.Equal(10, lumped);
        Assert.Equal(20, newCopy.ChargeOf(18));
        Assert.Equal(0, newCopy.InFlightOf(18));
    }

    [Fact]
    public void ABadThingIsRefusedEverywhere()
    {
        var charges = new CellCharges();
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Set(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.ChargeOf(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.DrawnOf(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.InFlightOf(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.IsBusy(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Draw(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Settle(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Release(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Adopt(0, 1, 1));
    }

    [Fact]
    public void BadFiguresAreRefused()
    {
        var charges = With(18, 5);
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Set(18, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Draw(18, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.TakeLumps(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Settle(18, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Adopt(18, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => charges.Adopt(18, 0, -1));
    }
}
