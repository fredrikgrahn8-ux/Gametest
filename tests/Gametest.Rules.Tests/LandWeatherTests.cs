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
    public void NobodyIsLostInTheHazeNearerByThanBefore(byte weather)
    {
        var before = WeatherLook.Of(weather).FogDensity;
        Assert.InRange(LandWeather.Of(weather).FogDensity, 0.5f * before, before + Tolerance);
    }

    [Theory]
    [InlineData(1, 0.45)]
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

    [Fact]
    public void ABackTurnedFromTheSunIsGivenMoreLightTheHigherTheSunStands()
    {
        var clear = LandWeather.Of(0);
        var given = new[] { 5f, 14, 25, 42, 60 }.Select(clear.Fill).ToArray();
        Assert.All(given.Zip(given.Skip(1)), g => Assert.True(g.First < g.Second));
        // It is never so much that one no longer sees where the sun is.
        Assert.InRange(given[^1], 0.3f, 0.3f * DayLight.At(DayClock.NoonMs).SunEnergy);
    }

    [Fact]
    public void AtNightNothingIsAddedInAnyWeather()
    {
        foreach (var weather in new byte[] { 0, 1, 2 })
        {
            Assert.Equal(0, LandWeather.Of(weather).Fill(-8), 5);
            Assert.Equal(0, LandWeather.Of(weather).Fill(-40), 5);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhereTheSunIsHiddenNothingCastsAShadowAndItComesAndGoesWithoutAJump(byte closed)
    {
        Assert.Equal(1, LandWeather.Of(0).Shade, 5);
        Assert.Equal(0, LandWeather.Of(closed).Shade, 5);
        foreach (var (from, to) in new[] { ((byte)0, closed), (closed, (byte)0) })
        {
            var weather = LandWeather.Of(from);
            for (var frame = 0; frame < 30 * 12; frame++)
            {
                var next = weather.Towards(LandWeather.Of(to), 1 / 30.0);
                Assert.InRange(Math.Abs(next.Shade - weather.Shade), 0, 0.02f);
                weather = next;
            }

            Assert.Equal(LandWeather.Of(to).Shade, weather.Shade, 5);
        }
    }

    /// <summary>In fog people are seen by being darker than what is behind them: more light would take them away.</summary>
    [Fact]
    public void InFogLessIsAddedThanInRain() => Assert.True(LandWeather.Of(1).Fill(40) < 0.5f * LandWeather.Of(2).Fill(40));
}
