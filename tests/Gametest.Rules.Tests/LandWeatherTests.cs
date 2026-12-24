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

    [Fact]
    public void NobodyFloats()
    {
        // The sun or a lamp may be shut out from where one stands, whatever the hour: there is always some dark at the feet, more by night, and all of it when the sky is closed.
        var (day, night) = (LandWeather.Of(0).Underfoot(0), LandWeather.Of(0).Underfoot(1));
        Assert.InRange(day, 0.3f, 0.6f);
        Assert.InRange(night, day + 0.1f, 0.9f);
        Assert.All(new[] { 0, 0.5f, 1 }, dark => Assert.All(new byte[] { 1, 2 }, closed => Assert.Equal(1, LandWeather.Of(closed).Underfoot(dark), 5)));
        for (var weather = LandWeather.Of(0); weather.Overcast < 1;)
        {
            var next = weather.Towards(LandWeather.Of(2), 1 / 30.0);
            Assert.InRange(next.Underfoot(0) - weather.Underfoot(0), 0, 0.02f);
            weather = next;
        }
    }

    private static readonly (float Red, float Green, float Blue) EveningSun = (1, 0.3f, 0.09f);
    private static readonly (float Red, float Green, float Blue) Skylight = (0.6f, 0.73f, 1);

    private static float Bright((float Red, float Green, float Blue) light) => (0.2126f * light.Red) + (0.7152f * light.Green) + (0.0722f * light.Blue);

    /// <summary>No sun is seen, so nobody's coat may have one colour towards the west and another towards the east.</summary>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(2, 0.9f)]
    public void UnderAClosedSkyAllLightHasOneHueAndAsMuchStrengthAsItHad(byte closed, float low)
    {
        var weather = LandWeather.Of(closed);
        var (west, east) = (weather.Hue(EveningSun, low), weather.Hue(Skylight, low));
        Assert.Equal(west.Red / west.Blue, east.Red / east.Blue, 4);
        Assert.Equal(west.Green / west.Blue, east.Green / east.Blue, 4);
        Assert.Equal(Bright(EveningSun), Bright(west), 4);
        Assert.Equal(Bright(Skylight), Bright(east), 4);
    }

    [Fact]
    public void UnderAnOpenSkyALightKeepsItsColour() => Assert.Equal(EveningSun, LandWeather.Of(0).Hue(EveningSun, 0.9f));

    /// <summary>As the clouds come and go the colour goes one way only, never faster than an eye can follow, and the evening's orange is not back before the clouds have opened as much.</summary>
    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void TheHueTurnsWithTheCloudsAndWithoutAJump(byte from, byte to)
    {
        const float low = 0.9f;
        var weather = LandWeather.Of(from);
        var (open, closed) = (Warm(LandWeather.Of(0)), Warm(LandWeather.Of(2)));
        for (var frame = 0; frame < 30 * 12; frame++)
        {
            var next = weather.Towards(LandWeather.Of(to), 1 / 30.0);
            var turns = Warm(next) - Warm(weather);
            Assert.InRange(from == 0 ? -turns : turns, -1e-5f, 0.01f);
            Assert.Equal(1 - next.Overcast, (Warm(next) - closed) / (open - closed), 3);
            weather = next;
        }

        Assert.Equal(Warm(LandWeather.Of(to)), Warm(weather), 5);

        // How much more red than blue there is in the evening sun's light.
        static float Warm(LandWeather weather)
        {
            var hue = weather.Hue(EveningSun, low);
            return hue.Red - hue.Blue;
        }
    }

    /// <summary>In fog people are seen by being darker than what is behind them: more light would take them away.</summary>
    [Fact]
    public void InFogLessIsAddedThanInRain() => Assert.True(LandWeather.Of(1).Fill(40) < 0.5f * LandWeather.Of(2).Fill(40));
}
