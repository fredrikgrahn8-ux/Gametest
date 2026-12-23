namespace Gametest.Generators.Tests;

public class LandWayTests
{
    [Fact]
    public void ItGoesPastTheSiloAndNotThroughIt()
    {
        for (var x = -12.0; x <= 12; x += 0.5)
        {
            Assert.InRange(LandWay.Silo.Z - LandWay.At(LandWay.Silo.X + x), 5.5, 9);
        }
    }

    [Fact]
    public void ItNeverTurnsSharplierThanAVehicleDoes()
    {
        for (var x = -1990.0; x < 1990; x += 3)
        {
            Assert.InRange((LandWay.At(x + 3) - LandWay.At(x)) / 3, -0.5, 0.5);
        }
    }

    [Fact]
    public void ItStaysOnGroundThatOneCanWalkOn()
    {
        for (var x = -1990; x <= 1990; x += 5)
        {
            Assert.True(Logic.Ground.SmallWorld.Passable((int)((x + LandWay.Shift) * 100), (int)((LandWay.At(x) + LandWay.Shift) * 100)), $"{x}");
        }
    }

    [Fact]
    public void TwoWheelsHaveWornItAndNotWhatIsBetween()
    {
        const double x = -431;
        Assert.Equal(0, LandWay.Worn(x, LandWay.At(x)));
        Assert.Equal(1, LandWay.Worn(x, LandWay.At(x) + HighlandTracks.HalfGauge));
        Assert.Equal(1, LandWay.Worn(x, LandWay.At(x) - HighlandTracks.HalfGauge));
        Assert.Equal(0, LandWay.Worn(x, LandWay.At(x) + 2));
    }
}
