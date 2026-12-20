namespace Gametest.Logic.Tests;

public class WorkSiteTests
{
    [Fact]
    public void TheRidgeSiteIsIdOneBeyondTheRidge()
    {
        Assert.Equal(1, WorkSite.Ridge.Id);
        Assert.Equal(145_000, WorkSite.Ridge.XCm);
        Assert.Equal(0, WorkSite.Ridge.ZCm);
    }

    [Fact]
    public void TheRidgeSiteGivesOffHeatSoundAndVibrationButNoLight() =>
        Assert.Equal(new ChannelStrengths(600, 1000, 1500, 0), WorkSite.Ridge.Strengths);

    [Fact]
    public void TheSitesInTheWorldAreTheRidgeSite() => Assert.Equal([WorkSite.Ridge], WorkSite.InWorld);

    [Fact]
    public void FromThePlainTheLineToTheSiteIsBlocked() =>
        Assert.False(Sightline.Clear(Ground.SmallWorld, 20_000, 0, WorkSite.Ridge.XCm, WorkSite.Ridge.ZCm));

    [Fact]
    public void OverTheCrestTheLineToTheSiteIsClear() =>
        Assert.True(Sightline.Clear(Ground.SmallWorld, 121_000, 0, WorkSite.Ridge.XCm, WorkSite.Ridge.ZCm));

    [Fact]
    public void FromThePlainOnAClearDayOnlyTheSoundIsPerceived()
    {
        var site = WorkSite.Ridge;
        var clear = Sightline.Clear(Ground.SmallWorld, 20_000, 0, site.XCm, site.ZCm);
        var distance = 125_000;

        Assert.Equal(distance, site.XCm - 20_000);
        Assert.Equal(Channels.Sound, Perceiving.Perceives(site.Strengths, distance, clear, ChannelPercents.Neutral));
    }
}
