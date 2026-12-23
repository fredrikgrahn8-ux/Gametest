using Gametest.Logic;

namespace Gametest.Rules.Tests;

public class LandWeatherTests
{
    private const float Tolerance = 1e-6f;
    private static readonly bool[] DayAndNight = [false, true];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(200)]
    public void APersonIsLostInTheHazeAsFarOffAsBefore(byte weather)
    {
        var before = WeatherLook.Of(weather).FogDensity;
        Assert.InRange(LandWeather.Of(weather).FogDensity, before - Tolerance, before + Tolerance);
    }

    [Theory]
    [InlineData(1, 0.25)]
    [InlineData(2, 0.8)]
    [InlineData(0, 0.95)]
    public void WhomTheRulesLetOneSeeIsToBeSeenThroughTheHaze(byte weather, double atLeast)
    {
        // As far off as a person who walks is perceived by their warmth, by day.
        var conditions = Conditions.Of(false, (Weather)weather);
        var walks = FootSignature.Of(Pace.Walk, GroundKind.Soft, 0);
        var far = Enumerable.Range(11, 400).Last(m => Perceiving.Perceives(walks, m * 100, true, conditions).HasFlag(Channels.Heat));
        Assert.InRange(far, 40, 120);
        Assert.True(LandWeather.Of(weather).Left(far) > atLeast, $"{far} m: {LandWeather.Of(weather).Left(far)}");
    }

    [Fact]
    public void TheHazeTurnsAtOnceAndTheRestComesGradually()
    {
        var (clear, rain) = (LandWeather.Of(0), LandWeather.Of(2));
        var soon = clear.Towards(rain, 0.1);
        Assert.InRange(soon.FogDensity, rain.FogDensity - Tolerance, rain.FogDensity + Tolerance);
        Assert.InRange(soon.Rain, 0.005f, 0.05f);
        Assert.Equal(rain, clear.Towards(rain, 60));
    }

    [Fact]
    public void WhatIsWetDriesSlowly()
    {
        var after = LandWeather.Of(2).Towards(LandWeather.Of(0), 20);
        Assert.InRange(after.Rain, 0, Tolerance);
        Assert.InRange(after.Wet, 0.6f, 0.95f);
    }

    [Fact]
    public void NobodyIsSeenThroughTheSheetsOfRain()
    {
        var farthest = (from night in DayAndNight
                        from pace in Enum.GetValues<Pace>()
                        from ground in Enum.GetValues<GroundKind>()
                        from metres in Enumerable.Range(11, 900)
                        where Perceiving.Perceives(FootSignature.Of(pace, ground, 0), metres * 100, true, Conditions.Of(night, Weather.Rain)) != Channels.None
                        select metres).Max();
        Assert.InRange(farthest, 100, LandWeather.VeilMetres);
    }

    [Fact]
    public void MistReachesNobodysChest() => Assert.InRange(LandWeather.MistMetres, 0.1f, 0.8f);
}
