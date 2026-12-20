namespace Gametest.Logic.Tests;

public class ConditionsTests
{
    [Theory]
    [InlineData(false, Weather.Clear, 100, 100, 100, 100)]
    [InlineData(false, Weather.Fog, 60, 80, 100, 30)]
    [InlineData(false, Weather.Rain, 50, 50, 100, 60)]
    [InlineData(true, Weather.Clear, 130, 150, 100, 300)]
    [InlineData(true, Weather.Fog, 78, 120, 100, 90)]
    [InlineData(true, Weather.Rain, 65, 75, 100, 180)]
    public void TheTableGivesTheRow(bool night, Weather weather, int heat, int sound, int vibration, int light) =>
        Assert.Equal(new ChannelPercents(heat, sound, vibration, light), Conditions.Of(night, weather));

    [Fact]
    public void NeutralIsHundredEach() =>
        Assert.Equal(new ChannelPercents(100, 100, 100, 100), ChannelPercents.Neutral);

    [Fact]
    public void OfGivesEachChannel()
    {
        var percents = new ChannelPercents(1, 2, 3, 4);
        Assert.Equal(1, percents.Of(Channels.Heat));
        Assert.Equal(2, percents.Of(Channels.Sound));
        Assert.Equal(3, percents.Of(Channels.Vibration));
        Assert.Equal(4, percents.Of(Channels.Light));
    }

    [Theory]
    [InlineData(Channels.None)]
    [InlineData(Channels.Heat | Channels.Sound)]
    public void OfThrowsOnNoneAndOnASet(Channels channel) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ChannelPercents.Neutral.Of(channel));

    [Fact]
    public void AnUnknownWeatherIsClear() =>
        Assert.Equal(ChannelPercents.Neutral, Conditions.Of(false, (Weather)9));

    [Fact]
    public void TheWeatherValuesAreFixed()
    {
        Assert.Equal(0, (byte)Weather.Clear);
        Assert.Equal(1, (byte)Weather.Fog);
        Assert.Equal(2, (byte)Weather.Rain);
    }
}
