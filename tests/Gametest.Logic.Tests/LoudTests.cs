using Gametest.Logic.Work;

namespace Gametest.Logic.Tests;

public class LoudTests
{
    // A shot carries 1.5 km over open ground on a clear day, and half as far in rain.
    [Theory]
    [InlineData(Weather.Clear, 150_000, true)]
    [InlineData(Weather.Clear, 150_001, false)]
    [InlineData(Weather.Rain, 75_000, true)]
    [InlineData(Weather.Rain, 75_001, false)]
    public void AShotIsHeardAsFarAsItCarries(Weather weather, int distanceCm, bool heard) =>
        Assert.Equal(heard, Loud.Hears(LoudKind.Shot, distanceCm, true, Conditions.Of(false, weather)));

    [Fact]
    public void NothingIsNotHeardEvenCloseBy()
    {
        Assert.False(Loud.Hears(LoudKind.None, 0, true, ChannelPercents.Neutral));
        Assert.True(Loud.Hears(LoudKind.Alarm, 0, true, ChannelPercents.Neutral));
    }

    [Fact]
    public void ASiloAlarmIsAsLoudAsTheDisturbancesSay() => Assert.Equal(Disturbances.AlarmSound, Loud.SoundOf(LoudKind.Alarm));
}
