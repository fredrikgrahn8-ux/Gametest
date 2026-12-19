using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class SensorTextTests
{
    private const int ValleyX = -120_000;
    private const int RidgeX = 118_000;

    private static SensorNotice Notice(byte id, Channels channels) => new(id, (byte)channels);

    [Theory]
    [InlineData(Channels.Heat, "sees you")]
    [InlineData(Channels.Light, "sees you")]
    [InlineData(Channels.Heat | Channels.Sound, "sees you")]
    [InlineData(Channels.Sound | Channels.Light, "sees you")]
    [InlineData(Channels.Sound, "hears you")]
    [InlineData(Channels.Sound | Channels.Vibration, "hears you")]
    [InlineData(Channels.Vibration, "feels you")]
    [InlineData(Channels.None, "does not notice you")]
    public void TheVerbFollowsTheStrongestChannel(Channels noticed, string expected) =>
        Assert.Equal(expected, SensorText.Verb(noticed));

    [Theory]
    [InlineData(1, "the valley buoy")]
    [InlineData(2, "the ridge buoy")]
    [InlineData(7, "buoy 7")]
    public void ABuoyHasAName(byte id, string expected) => Assert.Equal(expected, SensorText.Name(id));

    [Fact]
    public void TheShownRangeIsOneKilometre() => Assert.Equal(100_000, SensorText.ShownWithinCm);

    [Fact]
    public void BesideTheValleyBuoyItHearsYou()
    {
        SensorNotice[] notices = [Notice(1, Channels.Sound)];
        Assert.Equal("The valley buoy hears you", SensorText.Line(notices, ValleyX, 0));
        Assert.True(SensorText.Notices(notices, ValleyX, 0));
    }

    [Fact]
    public void WithNoNoticesTheBuoyDoesNotNoticeYou()
    {
        Assert.Equal("The valley buoy does not notice you", SensorText.Line(null, ValleyX, 0));
        Assert.False(SensorText.Notices(null, ValleyX, 0));
    }

    [Fact]
    public void AnEmptyNoticeListDoesNotNotice() =>
        Assert.Equal("The ridge buoy does not notice you", SensorText.Line([], RidgeX, 0));

    [Fact]
    public void ABuoyMissingFromTheNoticesDoesNotNotice()
    {
        SensorNotice[] notices = [Notice(2, Channels.Heat)];
        Assert.Equal("The valley buoy does not notice you", SensorText.Line(notices, ValleyX, 0));
        Assert.False(SensorText.Notices(notices, ValleyX, 0));
    }

    [Fact]
    public void AtThePlainsMiddleTheLineIsEmpty()
    {
        SensorNotice[] notices = [Notice(1, Channels.Sound), Notice(2, Channels.Heat)];
        Assert.Equal("", SensorText.Line(notices, 0, 0));
        Assert.False(SensorText.Notices(notices, 0, 0));
    }

    [Fact]
    public void ABuoyExactlyOneKilometreAwayIsNamed()
    {
        SensorNotice[] notices = [Notice(1, Channels.Sound)];
        Assert.Equal("The valley buoy hears you", SensorText.Line(notices, ValleyX + 100_000, 0));
        Assert.Equal("The valley buoy hears you", SensorText.Line(notices, ValleyX, 100_000));
    }

    [Fact]
    public void ABuoyOneCentimetreBeyondOneKilometreIsNot()
    {
        SensorNotice[] notices = [Notice(1, Channels.Sound)];
        Assert.Equal("", SensorText.Line(notices, ValleyX + 100_001, 0));
        Assert.Equal("", SensorText.Line(notices, ValleyX, 100_001));
    }

    [Fact]
    public void TheDistanceIsOnTheGroundPlaneRoundedDown()
    {
        // 70 711 on each axis is 100 000.46 cm, which rounds down to 100 000: named.
        Assert.NotEqual("", SensorText.Line(null, ValleyX + 70_711, 70_711));
        // 70 712 on each axis is 100 001.87 cm, which rounds down to 100 001: not named.
        Assert.Equal("", SensorText.Line(null, ValleyX + 70_712, 70_712));
    }

    [Fact]
    public void AnOffsetWhoseSquareIsJustOverTheLimitButRoundsToItIsNamed() =>
        Assert.Equal("The valley buoy does not notice you", SensorText.Line(null, ValleyX + 100_000, 1));

    [Fact]
    public void TheSameWholeCentimetreDistanceFallsToTheLowerId()
    {
        // Ids 1 and 2 at 5000 cm and at 5000.0001 cm: both round down to 5000.
        IReadOnlyList<Sensor> two = [new Sensor(2, 5000, 0, []), new Sensor(1, 5000, 1, [])];
        SensorNotice[] notices = [Notice(1, Channels.Sound), Notice(2, Channels.Sound)];
        Assert.Equal("The valley buoy hears you", SensorText.Line(notices, 0, 0, two));
    }

    private static Sensor At(byte id, int xCm) => new(id, xCm, 0, []);

    [Fact]
    public void NeitherNoticingTheNearerIsNamed()
    {
        IReadOnlyList<Sensor> two = [At(1, 0), At(2, 5000)];
        Assert.Equal("The valley buoy does not notice you", SensorText.Line(null, 1000, 0, two));
        Assert.Equal("The ridge buoy does not notice you", SensorText.Line(null, 4000, 0, two));
    }

    [Fact]
    public void TheStrongerVerbBeatsTheNearer()
    {
        IReadOnlyList<Sensor> two = [At(1, 0), At(2, 50_000)];
        SensorNotice[] notices = [Notice(1, Channels.Sound), Notice(2, Channels.Heat)];
        Assert.Equal("The ridge buoy sees you", SensorText.Line(notices, 0, 0, two));
        Assert.True(SensorText.Notices(notices, 0, 0, two));
    }

    [Fact]
    public void AMoreDistantNoticingBuoyBeatsANearerOneThatDoesNot()
    {
        IReadOnlyList<Sensor> two = [At(1, 0), At(2, 50_000)];
        SensorNotice[] notices = [Notice(2, Channels.Vibration)];
        Assert.Equal("The ridge buoy feels you", SensorText.Line(notices, 0, 0, two));
    }

    [Fact]
    public void EqualVerbAndDistanceTheLowerIdWins()
    {
        IReadOnlyList<Sensor> two = [At(2, 1000), At(1, -1000)];
        SensorNotice[] notices = [Notice(1, Channels.Sound), Notice(2, Channels.Sound)];
        Assert.Equal("The valley buoy hears you", SensorText.Line(notices, 0, 0, two));
    }

    [Fact]
    public void TheNearerWinsAmongEqualVerbs()
    {
        IReadOnlyList<Sensor> two = [At(1, 0), At(2, 5000)];
        SensorNotice[] notices = [Notice(1, Channels.Sound), Notice(2, Channels.Sound)];
        Assert.Equal("The ridge buoy hears you", SensorText.Line(notices, 4000, 0, two));
    }

    [Fact]
    public void ANoticingBuoyBeatsOneThatDoesNot()
    {
        SensorNotice[] notices = [Notice(2, Channels.Sound)];
        Assert.Equal("The ridge buoy hears you", SensorText.Line(notices, RidgeX, 0));
    }

    [Fact]
    public void AnUnknownSensorIdIsIgnored()
    {
        SensorNotice[] notices = [Notice(7, Channels.Heat), Notice(1, Channels.Vibration)];
        Assert.Equal("The valley buoy feels you", SensorText.Line(notices, ValleyX, 0));
        Assert.Equal("", SensorText.Line([Notice(7, Channels.Heat)], 0, 0));
    }

    [Fact]
    public void ANoticeWithNoChannelsDoesNotNotice()
    {
        SensorNotice[] notices = [Notice(1, Channels.None)];
        Assert.Equal("The valley buoy does not notice you", SensorText.Line(notices, ValleyX, 0));
        Assert.False(SensorText.Notices(notices, ValleyX, 0));
    }
}
