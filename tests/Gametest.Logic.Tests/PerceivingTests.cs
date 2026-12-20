namespace Gametest.Logic.Tests;

public class PerceivingTests
{
    private static ChannelStrengths On(Pace pace, GroundKind ground = GroundKind.Firm) =>
        FootSignature.Of(pace, ground, 0);

    [Fact]
    public void ThePersonHasTheFourSensesWithTheirAcuities()
    {
        Assert.Equal(4, Perceiving.Person.Count);
        Assert.Equal(400, AcuityOf(Channels.Heat));
        Assert.Equal(300, AcuityOf(Channels.Sound));
        Assert.Equal(100, AcuityOf(Channels.Vibration));
        Assert.Equal(100, AcuityOf(Channels.Light));
    }

    private static int AcuityOf(Channels channel) =>
        Perceiving.Person.Single(sense => sense.Channel == channel).AcuityPercent;

    [Fact]
    public void NearIsTenMetres() => Assert.Equal(1000, Perceiving.NearCm);

    [Fact]
    public void StandingIsPerceivedAtEightyMetresAndNotBeyond()
    {
        Assert.Equal(Channels.Heat, Perceiving.Perceives(On(Pace.Still), 8000, true));
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Still), 8001, true));
    }

    [Fact]
    public void CreepingIsPerceivedAtEightyEightMetresAndNotBeyond()
    {
        Assert.Equal(Channels.Heat, Perceiving.Perceives(On(Pace.Creep), 8800, true));
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Creep), 8801, true));
    }

    [Fact]
    public void WalkingIsPerceivedByHeatToAHundredMetresAndBySoundToNinety()
    {
        Assert.Equal(Channels.Heat | Channels.Sound, Perceiving.Perceives(On(Pace.Walk), 9000, true));
        Assert.Equal(Channels.Heat, Perceiving.Perceives(On(Pace.Walk), 9001, true));
        Assert.Equal(Channels.Heat, Perceiving.Perceives(On(Pace.Walk), 10000, true));
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Walk), 10001, true));
    }

    [Fact]
    public void RunningOnFirmGroundIsPerceivedBySoundToTwoHundredSeventyMetres()
    {
        Assert.Equal(Channels.Sound, Perceiving.Perceives(On(Pace.Run), 27000, true) & Channels.Sound);
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Run), 27001, true));
    }

    [Fact]
    public void ACreeperTwoHundredMetresAwayIsNotPerceived() =>
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Creep), 20000, true));

    [Fact]
    public void ARunnerTwoHundredMetresAwayIsPerceived() =>
        Assert.NotEqual(Channels.None, Perceiving.Perceives(On(Pace.Run), 20000, true));

    [Fact]
    public void NearAtExactlyTenMetresIsPerceivedWithNoStrengthAndABlockedLine() =>
        Assert.Equal(Channels.Heat, Perceiving.Perceives(new ChannelStrengths(0, 0, 0, 0), 1000, false));

    [Fact]
    public void JustBeyondTenMetresAStillOtherBehindABlockedLineIsNotPerceived()
    {
        Assert.Equal(Channels.Heat, Perceiving.Perceives(On(Pace.Still), 1000, false));
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Still), 1001, false));
    }

    [Fact]
    public void ACreeperBehindABlockedLineIsHeardOnlyToTwelveMetres()
    {
        // Creep sound 8 halved is 4, times 300 percent is 12 m.
        Assert.Equal(Channels.Sound, Perceiving.Perceives(On(Pace.Creep), 1200, false));
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Creep), 1201, false));
    }

    [Fact]
    public void ABlockedLineLosesHeat()
    {
        Assert.Equal(Channels.Heat, Perceiving.Perceives(On(Pace.Still), 5000, true));
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Still), 5000, false));
    }

    [Fact]
    public void ABlockedLineKeepsHalfTheSound()
    {
        // Run sound 90 halved is 45, times 300 percent is 135 m.
        Assert.Equal(Channels.Sound, Perceiving.Perceives(On(Pace.Run), 13500, false));
        Assert.Equal(Channels.None, Perceiving.Perceives(On(Pace.Run), 13501, false));
    }

    [Fact]
    public void ANegativeDistanceThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Perceiving.Perceives(On(Pace.Run), -1, true));

    [Theory]
    [InlineData(Weather.Clear)]
    [InlineData(Weather.Fog)]
    [InlineData(Weather.Rain)]
    public void WithinTenMetresIsPerceivedInAnyWeather(Weather weather)
    {
        Assert.NotEqual(
            Channels.None,
            Perceiving.Perceives(new ChannelStrengths(0, 0, 0, 0), Perceiving.NearCm, true, Conditions.Of(true, weather)));
        Assert.Equal(
            Channels.None,
            Perceiving.Perceives(new ChannelStrengths(0, 0, 0, 0), Perceiving.NearCm + 1, true, Conditions.Of(false, weather)));
    }

    [Fact]
    public void AStandingPersonAtNinetyMetresIsPerceivedOnAClearNightAndNotByAClearDay()
    {
        var standing = new ChannelStrengths(20, 0, 0, 0);
        Assert.Equal(Channels.Heat, Perceiving.Perceives(standing, 9000, true, Conditions.Of(true, Weather.Clear)));
        Assert.Equal(Channels.Heat, Perceiving.Perceives(standing, 10_400, true, Conditions.Of(true, Weather.Clear)));
        Assert.Equal(Channels.None, Perceiving.Perceives(standing, 10_401, true, Conditions.Of(true, Weather.Clear)));
        Assert.Equal(Channels.None, Perceiving.Perceives(standing, 9000, true, Conditions.Of(false, Weather.Clear)));
        Assert.Equal(Channels.None, Perceiving.Perceives(standing, 9000, true));
    }
}
