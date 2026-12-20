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

    private static Sensor Everything(int acuity) => new(9, 0, 0,
    [
        new Sense(Channels.Heat, acuity),
        new Sense(Channels.Sound, acuity),
        new Sense(Channels.Vibration, acuity),
        new Sense(Channels.Light, acuity),
    ]);

    [Fact]
    public void AClearLineIsTheOldBehaviour()
    {
        var strengths = new ChannelStrengths(10, 20, 30, 40);
        foreach (var distance in new[] { 0, 1000, 2000, 3000, 4000, 5000 })
        {
            Assert.Equal(
                Sensing.Notices(Everything(100), strengths, distance),
                Sensing.Notices(Everything(100), strengths, distance, true));
        }
    }

    [Fact]
    public void ABlockedLineDropsHeatAndLightAtAnyDistance()
    {
        var sensor = new Sensor(9, 0, 0, [new Sense(Channels.Heat, 10_000), new Sense(Channels.Light, 10_000)]);
        Assert.Equal(Channels.None, Sensing.Notices(sensor, new ChannelStrengths(50, 0, 0, 50), 0, false));
        Assert.Equal(Channels.None, Sensing.Notices(sensor, new ChannelStrengths(50, 0, 0, 50), 100, false));
    }

    [Fact]
    public void ARunnerOnSoftGroundBehindALineIsHeardTo36MetresAndFeltTo25()
    {
        var strengths = FootSignature.Of(Pace.Run, GroundKind.Soft, 0);
        var ear = new Sensor(9, 0, 0, [new Sense(Channels.Sound, 100), new Sense(Channels.Vibration, 150)]);
        Assert.Equal(Channels.Sound | Channels.Vibration, Sensing.Notices(ear, strengths, 2550, false));
        Assert.Equal(Channels.Sound, Sensing.Notices(ear, strengths, 2551, false));
        Assert.Equal(Channels.Sound, Sensing.Notices(ear, strengths, 3600, false));
        Assert.Equal(Channels.None, Sensing.Notices(ear, strengths, 3601, false));
    }

    [Fact]
    public void ABlockedLineWeakensSoundByHalfAndVibrationBySeventyPercent()
    {
        var ear = new Sensor(9, 0, 0, [new Sense(Channels.Sound, 100), new Sense(Channels.Vibration, 100)]);
        var strengths = new ChannelStrengths(0, 31, 31, 0);
        // 31 * 50 / 100 = 15.5 -> 16; 31 * 70 / 100 = 21.7 -> 22.
        Assert.Equal(Channels.Sound | Channels.Vibration, Sensing.Notices(ear, strengths, 1600, false));
        Assert.Equal(Channels.Vibration, Sensing.Notices(ear, strengths, 1601, false));
        Assert.Equal(Channels.None, Sensing.Notices(ear, strengths, 2201, false));
    }

    [Fact]
    public void ABlockedLineStillRefusesANegativeDistanceAndANullSensor()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sensing.Notices(Ear(100), new ChannelStrengths(0, 30, 0, 0), -1, false));
        Assert.Throws<ArgumentNullException>(() => Sensing.Notices((Sensor)null!, new ChannelStrengths(0, 30, 0, 0), 1, false));
    }

    [Fact]
    public void AListOfSensesNoticesLikeASensorWithThem()
    {
        IReadOnlyList<Sense> senses = [new Sense(Channels.Sound, 100), new Sense(Channels.Heat, 100)];
        var strengths = new ChannelStrengths(20, 30, 0, 0);
        Assert.Equal(Channels.Sound | Channels.Heat, Sensing.Notices(senses, strengths, 2000, true));
        Assert.Equal(Channels.Sound, Sensing.Notices(senses, strengths, 2500, true));
        Assert.Equal(Channels.Sound, Sensing.Notices(senses, strengths, 1000, false));
    }

    [Fact]
    public void AListOfSensesWithANegativeDistanceThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Sensing.Notices([new Sense(Channels.Sound, 100)], new ChannelStrengths(0, 30, 0, 0), -1, true));

    [Fact]
    public void ANullListOfSensesThrows() =>
        Assert.Throws<ArgumentNullException>(() =>
            Sensing.Notices((IReadOnlyList<Sense>)null!, new ChannelStrengths(0, 30, 0, 0), 0, true));
}
