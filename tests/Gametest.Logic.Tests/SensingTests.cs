namespace Gametest.Logic.Tests;

public class SensingTests
{
    private static Sensor Ear(int acuity) => new(9, 0, 0, [new Sense(Channels.Sound, acuity)]);

    [Theory]
    [InlineData(30, 100, 3000)]
    [InlineData(40, 150, 6000)]
    [InlineData(0, 100, 0)]
    public void ReachIsStrengthTimesAcuity(int strength, int acuity, long reach) =>
        Assert.Equal(reach, Sensing.ReachCm(strength, acuity));

    [Fact]
    public void ReachDoesNotOverflow() =>
        Assert.Equal(2_000_000_000L * 200, Sensing.ReachCm(2_000_000_000, 200));

    [Fact]
    public void StrengthZeroIsNeverNoticed() =>
        Assert.Equal(Channels.None, Sensing.Notices(Ear(100), new ChannelStrengths(0, 0, 0, 0), 0));

    [Fact]
    public void NoticedAtTheReachAndNotBeyond()
    {
        var strengths = new ChannelStrengths(0, 30, 0, 0);
        Assert.Equal(Channels.Sound, Sensing.Notices(Ear(100), strengths, 3000));
        Assert.Equal(Channels.None, Sensing.Notices(Ear(100), strengths, 3001));
    }

    [Fact]
    public void ASenseOnlyListensToItsOwnChannel() =>
        Assert.Equal(Channels.None, Sensing.Notices(Ear(100), new ChannelStrengths(50, 0, 50, 50), 0));

    [Fact]
    public void ASensorWithoutSensesNoticesNothing() =>
        Assert.Equal(Channels.None, Sensing.Notices(new Sensor(9, 0, 0, []), new ChannelStrengths(5, 5, 5, 5), 0));

    [Fact]
    public void AnyDistanceBelowTheReachIsNoticed() =>
        Assert.Equal(Channels.Sound, Sensing.Notices(Ear(100), new ChannelStrengths(0, 30, 0, 0), 0));

    [Fact]
    public void ANegativeDistanceThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Sensing.Notices(Ear(100), new ChannelStrengths(0, 30, 0, 0), -1));

    [Fact]
    public void ANullSensorThrows() =>
        Assert.Throws<ArgumentNullException>(() => Sensing.Notices(null!, new ChannelStrengths(0, 30, 0, 0), 0));

    [Fact]
    public void ASenseRefusesASetOfChannels() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sense(Channels.Sound | Channels.Heat, 100));

    [Fact]
    public void ASenseRefusesNoChannel() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sense(Channels.None, 100));

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void ASenseRefusesAcuityOfZeroOrLess(int acuity) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sense(Channels.Sound, acuity));

    [Fact]
    public void ASenseWithAcuityOneIsAllowed() =>
        Assert.Equal(1, new Sense(Channels.Light, 1).AcuityPercent);

    [Fact]
    public void ASensorHoldsItsFields()
    {
        var sensor = new Sensor(3, 4, 5, [new Sense(Channels.Heat, 10)]);
        Assert.Equal(3, sensor.Id);
        Assert.Equal(4, sensor.XCm);
        Assert.Equal(5, sensor.ZCm);
        Assert.Single(sensor.Senses);
    }

    [Theory]
    [InlineData(1050, Channels.Vibration)]
    [InlineData(1051, Channels.None)]
    public void ASoftGroundWalkerIsFeltByTheTestBuoyOutToTenAndAHalfMetres(int distanceCm, Channels expected) =>
        Assert.Equal(expected, Sensing.Notices(Buoy.Test, FootSignature.Of(Pace.Walk, GroundKind.Soft, 0), distanceCm) & Channels.Vibration);
}
