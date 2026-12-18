using Gametest.Logic;
using Xunit;

namespace Gametest.Logic.Tests;

public class HelmetTests
{
    [Theory]
    [InlineData(HelmetKind.Simple, 500)]
    [InlineData(HelmetKind.Sensor, 300)]
    public void WarnsAtByKind(HelmetKind kind, int expected) =>
        Assert.Equal(expected, Helmet.WarnsAt(kind));

    [Fact]
    public void WarnsAtRefusesUnknownKind() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Helmet.WarnsAt((HelmetKind)99));

    [Theory]
    [InlineData(HelmetKind.Simple, 299, false)]
    [InlineData(HelmetKind.Simple, 300, false)]
    [InlineData(HelmetKind.Simple, 499, false)]
    [InlineData(HelmetKind.Simple, 500, true)]
    [InlineData(HelmetKind.Simple, 1000, true)]
    [InlineData(HelmetKind.Sensor, 0, false)]
    [InlineData(HelmetKind.Sensor, 299, false)]
    [InlineData(HelmetKind.Sensor, 300, true)]
    [InlineData(HelmetKind.Sensor, 499, true)]
    [InlineData(HelmetKind.Sensor, 500, true)]
    public void WarnsFromThreshold(HelmetKind kind, int quality, bool expected) =>
        Assert.Equal(expected, Helmet.Warns(kind, quality));

    [Theory]
    [InlineData(HelmetKind.Simple, Movement.Still, 5)]
    [InlineData(HelmetKind.Simple, Movement.Walking, 10)]
    [InlineData(HelmetKind.Simple, Movement.Running, 25)]
    [InlineData(HelmetKind.Sensor, Movement.Still, 7)]
    [InlineData(HelmetKind.Sensor, Movement.Walking, 15)]
    [InlineData(HelmetKind.Sensor, Movement.Running, 37)]
    public void RatePerTurnByHelmetAndMovement(HelmetKind kind, Movement m, int expected) =>
        Assert.Equal(expected, Helmet.RatePerTurn(kind, m));

    [Fact]
    public void RatePerTurnRefusesUnknownKind() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Helmet.RatePerTurn((HelmetKind)99, Movement.Still));

    [Theory]
    [InlineData(0, -1000, "north")]
    [InlineData(1000, -1000, "north-east")]
    [InlineData(1000, 0, "east")]
    [InlineData(1000, 1000, "south-east")]
    [InlineData(0, 1000, "south")]
    [InlineData(-1000, 1000, "south-west")]
    [InlineData(-1000, 0, "west")]
    [InlineData(-1000, -1000, "north-west")]
    public void CompassPoints(int dx, int dz, string expected) =>
        Assert.Equal(expected, Helmet.Compass(dx, dz));

    [Fact]
    public void CompassOfZeroOffsetIsNorth() =>
        Assert.Equal("north", Helmet.Compass(0, 0));

    // The boundary at 22.5 degrees is tan = 0.41421356...; irrational, so no integer offset sits on it. 414/1000 is
    // just inside north, 415/1000 just inside north-east. The same in every quadrant, on both sides.
    [Theory]
    [InlineData(414, -1000, "north")]
    [InlineData(415, -1000, "north-east")]
    [InlineData(-414, -1000, "north")]
    [InlineData(-415, -1000, "north-west")]
    [InlineData(414, 1000, "south")]
    [InlineData(415, 1000, "south-east")]
    [InlineData(-414, 1000, "south")]
    [InlineData(-415, 1000, "south-west")]
    [InlineData(1000, -414, "east")]
    [InlineData(1000, -415, "north-east")]
    [InlineData(1000, 414, "east")]
    [InlineData(1000, 415, "south-east")]
    [InlineData(-1000, -414, "west")]
    [InlineData(-1000, -415, "north-west")]
    [InlineData(-1000, 414, "west")]
    [InlineData(-1000, 415, "south-west")]
    public void CompassBoundariesAt22Point5Degrees(int dx, int dz, string expected) =>
        Assert.Equal(expected, Helmet.Compass(dx, dz));

    // The boundary at 67.5 degrees is the same line seen from the other axis: 2414/1000 is just inside north-east,
    // 2415/1000 just inside east.
    [Theory]
    [InlineData(2414, -1000, "north-east")]
    [InlineData(2415, -1000, "east")]
    [InlineData(1000, -2414, "north-east")]
    [InlineData(1000, -2415, "north")]
    [InlineData(-2414, 1000, "south-west")]
    [InlineData(-2415, 1000, "west")]
    [InlineData(-1000, 2414, "south-west")]
    [InlineData(-1000, 2415, "south")]
    public void CompassBoundariesAt67Point5Degrees(int dx, int dz, string expected) =>
        Assert.Equal(expected, Helmet.Compass(dx, dz));

    [Fact]
    public void CompassHandlesLargeOffsetsWithoutOverflow() =>
        Assert.Equal("north-east", Helmet.Compass(int.MaxValue, int.MinValue + 1));

    [Fact]
    public void SensorLockStepWithSimpleHelmetMatchesTheThreeArgumentStep() =>
        Assert.Equal(SensorLock.Step(100, Movement.Walking, 5000), SensorLock.Step(100, Movement.Walking, 5000, HelmetKind.Simple));

    [Theory]
    [InlineData(0, Movement.Still, 2000, 7)]
    [InlineData(0, Movement.Walking, 2000, 15)]
    [InlineData(0, Movement.Running, 2000, 37)]
    [InlineData(695, Movement.Walking, 10000, 700)]
    [InlineData(398, Movement.Still, 10000, 400)]
    [InlineData(990, Movement.Running, 2000, 1000)]
    [InlineData(1000, Movement.Still, 10000, 993)]
    public void SensorLockStepWithSensorHelmetUsesTheFasterRate(int quality, Movement m, int distanceCm, int expected) =>
        Assert.Equal(expected, SensorLock.Step(quality, m, distanceCm, HelmetKind.Sensor));
}
