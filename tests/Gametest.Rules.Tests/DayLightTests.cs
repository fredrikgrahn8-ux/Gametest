using System.Globalization;
using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

public class DayLightTests
{
    private const uint Day = DayClock.DayLengthMs;
    private const uint Minute = Day / (24 * 60);
    private const double Tolerance = 1e-6;

    // Each keyframe of the curve, on the 24-hour face.
    private static readonly string[] Keyframes = ["00:00", "05:00", "05:40", "06:00", "08:00", "12:00", "16:00", "18:00", "18:20", "19:00"];

    private static IEnumerable<uint> Sweep(uint stepMs)
    {
        for (var t = 0u; t < Day; t += stepMs)
        {
            yield return t;
        }
    }

    // The difference of two angles in degrees, the short way round: [0, 180].
    private static double AngleApart(double a, double b)
    {
        var d = Math.Abs(a - b) % 360;
        return d > 180 ? 360 - d : d;
    }

    private static double Apart(SkyLight a, SkyLight b) => new[]
    {
        Math.Abs(a.ElevationDegrees - b.ElevationDegrees),
        AngleApart(a.AzimuthDegrees, b.AzimuthDegrees),
        Math.Abs(a.Sun.Red - b.Sun.Red),
        Math.Abs(a.Sun.Green - b.Sun.Green),
        Math.Abs(a.Sun.Blue - b.Sun.Blue),
        Math.Abs(a.SunEnergy - b.SunEnergy),
        Math.Abs(a.AmbientEnergy - b.AmbientEnergy),
        Math.Abs(a.BackgroundEnergy - b.BackgroundEnergy),
        Math.Abs(a.SkyShare - b.SkyShare),
    }.Max();

    [Fact]
    public void AtT0ItIsTheScenesLight()
    {
        // Exactly Match.tscn's Sun (its direction, energy 2.2, white) and its Environment's ambient energy (the
        // default, 1). Assert.Equal on a float is exact, bit for bit.
        var light = DayLight.At(DayLight.T0Ms);
        Assert.Equal(13.693092f, light.ElevationDegrees);
        Assert.Equal(138.57863f, light.AzimuthDegrees);
        Assert.Equal(1f, light.Sun.Red);
        Assert.Equal(1f, light.Sun.Green);
        Assert.Equal(1f, light.Sun.Blue);
        Assert.Equal(2.2f, light.SunEnergy);
        Assert.Equal(1f, light.AmbientEnergy);
        Assert.Equal(1f, light.BackgroundEnergy);
        Assert.Equal(1f, light.SkyShare);
        Assert.Equal(1f, light.FogEnergy);
        Assert.True(light.SunShines, "the sun at T0 does not keep the scene's shadow");

        // And the turn the client puts on the scene's Sun is exactly none, so its basis stays the scene's.
        Assert.Equal([1, 0, 0, 0, 1, 0, 0, 0, 1], DayLight.SunTurn(light.ElevationDegrees, light.AzimuthDegrees));
    }

    [Fact]
    public void T0IsEightInTheMorningOnTheFace() => Assert.Equal(DayLight.T0Ms, DayClock.Parse("08:00"));

    // The scene Sun's basis, as rows: Godot writes a Transform3D row by row, then the origin.
    private static double[] SceneSunRows()
    {
        var scene = ClientProject.RepoFile("client", "Match.tscn");
        var sun = scene[scene.IndexOf("[node name=\"Sun\"", StringComparison.Ordinal)..];
        sun = sun[..sun.IndexOf("\n\n", StringComparison.Ordinal)];
        return [.. Regex.Match(sun, @"transform = Transform3D\(([^)]*)\)", RegexOptions.None, TimeSpan.FromSeconds(1)).Groups[1].Value
            .Split(',').Take(9).Select(n => double.Parse(n, CultureInfo.InvariantCulture))];
    }

    // Elevation and azimuth, in degrees, of the place the light comes from: the basis's z column.
    private static (double Elevation, double Azimuth) Facing(double[] rows) =>
        (Math.Asin(rows[5]) * 180 / Math.PI, Math.Atan2(rows[2], rows[8]) * 180 / Math.PI);

    [Fact]
    public void TheScenesNumbersAreMatchTscns()
    {
        var scene = ClientProject.RepoFile("client", "Match.tscn");
        var sun = scene[scene.IndexOf("[node name=\"Sun\"", StringComparison.Ordinal)..];
        sun = sun[..sun.IndexOf("\n\n", StringComparison.Ordinal)];
        Assert.Contains("light_energy = 2.2\n", sun, StringComparison.Ordinal);
        Assert.DoesNotContain("light_color", sun, StringComparison.Ordinal);
        Assert.DoesNotContain("ambient_light_energy", scene, StringComparison.Ordinal);
        Assert.Contains("ambient_light_source = 3\n", scene, StringComparison.Ordinal);
        Assert.Contains("shadow_enabled = true\n", sun, StringComparison.Ordinal);
        Assert.Contains("fog_enabled = true\n", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("fog_light_energy", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("fog_light_color", scene, StringComparison.Ordinal);
        Assert.Equal(1f, DayLight.SceneFogEnergy);
        Assert.Equal(DayLight.SceneFogEnergy, DayLight.At(DayLight.T0Ms).FogEnergy);

        var (elevation, azimuth) = Facing(SceneSunRows());
        Assert.Equal(DayLight.SceneElevationDegrees, elevation, 1e-4);
        Assert.Equal(DayLight.SceneAzimuthDegrees, azimuth, 1e-4);
        Assert.Equal(2.2f, DayLight.SceneSunEnergy);
        Assert.Equal(1f, DayLight.SceneAmbientEnergy);
    }

    [Theory]
    [InlineData("00:00")]
    [InlineData("06:00")]
    [InlineData("10:00")]
    [InlineData("12:00")]
    [InlineData("17:40")]
    [InlineData("18:00")]
    [InlineData("21:30")]
    public void TheTurnedSceneSunStandsWhereTheLightSays(string face)
    {
        var light = DayLight.At(DayClock.Parse(face));
        var turn = DayLight.SunTurn(light.ElevationDegrees, light.AzimuthDegrees);

        // The turn applied to the scene Sun's z column (where its light comes from), one row at a time.
        var scene = SceneSunRows();
        double[] from = [scene[2], scene[5], scene[8]];
        var to = new double[3];
        for (var r = 0; r < 3; r++)
        {
            to[r] = (turn[r * 3] * from[0]) + (turn[(r * 3) + 1] * from[1]) + (turn[(r * 3) + 2] * from[2]);
        }

        Assert.Equal(light.ElevationDegrees, Math.Asin(to[1]) * 180 / Math.PI, 1e-3);
        Assert.Equal(0, AngleApart(light.AzimuthDegrees, Math.Atan2(to[0], to[2]) * 180 / Math.PI), 1e-3);

        // Still a rotation: each row is of length 1.
        for (var r = 0; r < 3; r++)
        {
            var length = Math.Sqrt((turn[r * 3] * turn[r * 3]) + (turn[(r * 3) + 1] * turn[(r * 3) + 1]) + (turn[(r * 3) + 2] * turn[(r * 3) + 2]));
            Assert.Equal(1, length, 1e-9);
        }
    }

    [Fact]
    public void TheFramesPresetPinsT0()
    {
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "two-close.json"));
        Assert.Equal(new PresetClock(DayLight.T0Ms, true), preset.Clock);
    }

    [Fact]
    public void TheDuskPresetStartsBeforeSunsetAndRuns()
    {
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "dusk.json"));
        Assert.Equal(new PresetClock(DayClock.Parse("17:40"), false), preset.Clock);
    }

    [Fact]
    public void TheNightPresetStartsBeforeMidnightAndRuns()
    {
        var preset = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "night.json"));
        Assert.Equal(new PresetClock(DayClock.Parse("23:40"), false), preset.Clock);
        Assert.Equal(Preset.Parse(ClientProject.RepoFile("cluster", "presets", "dusk.json")).Places, preset.Places);
    }

    [Fact]
    public void NightIsDarkButPlayable()
    {
        var midnight = DayLight.At(0);
        Assert.Equal(0f, midnight.SunEnergy);
        Assert.False(midnight.SunShines, "the sun under the horizon at midnight still casts a shadow");

        // The fog dims with the sky, so the far ground is no day-bright band at night; by day it is the scene's 1.
        Assert.InRange(midnight.FogEnergy, 0.05f, 0.15f);
        Assert.Equal(1f, DayLight.At(DayClock.NoonMs).FogEnergy);
        Assert.Equal(1f, DayLight.At(DayClock.Parse("14:00")).FogEnergy);
        Assert.True(DayLight.At(DayClock.Parse("18:10")).SunShines, "the low glow after sunset gives no light");

        // The sky is dark at night, and full by day: exactly 1 (the Environment's default) at T0, at noon and between.
        Assert.InRange(midnight.BackgroundEnergy, 0.05f, 0.15f);
        Assert.Equal(1f, DayLight.At(DayLight.T0Ms).BackgroundEnergy);
        Assert.Equal(1f, DayLight.At(DayClock.NoonMs).BackgroundEnergy);
        Assert.Equal(1f, DayLight.At(DayClock.Parse("14:00")).BackgroundEnergy);

        // Playable: under the dark sky most of the ambient light is the night colour, at an energy of at least 0.15.
        Assert.InRange(midnight.SkyShare, 0f, 0.5f);
        Assert.InRange(midnight.AmbientEnergy, 0.3f, 1f);
        Assert.True(DayLight.AmbientColour.Blue > DayLight.AmbientColour.Red, "the night colour is not cool");
        foreach (var t in Sweep(Minute))
        {
            var light = DayLight.At(t);
            Assert.True(light.AmbientEnergy >= 0.15f, $"the ambient energy at {t} ms is under 0.15");
            if (t < DayClock.SunriseMs - (DayClock.DayLengthMs / 24) || t > DayClock.SunsetMs + (DayClock.DayLengthMs / 24))
            {
                Assert.True(light.BackgroundEnergy <= 0.3f, $"the sky at {t} ms is not dark");
                Assert.True(light.SkyShare <= 0.5f, $"the dark sky at {t} ms is still most of the ambient light");
                Assert.True(light.FogEnergy <= 0.3f, $"the fog at {t} ms is not dark");
                Assert.False(light.SunShines, $"the sun at {t} ms still shines at night");
            }
        }

        // By day the sky is all of the ambient light, as in the scene.
        Assert.Equal(1f, DayLight.At(DayClock.NoonMs).SkyShare);
        Assert.Equal(1f, DayLight.At(DayClock.Parse("14:00")).SkyShare);
    }

    [Fact]
    public void DuskKeepsALowGlowJustAfterSunset()
    {
        // Ten minutes on the face after sunset the sun is under the horizon but still gives a little light, and the
        // sky has not gone dark yet; by 19:00 the glow is gone.
        var glow = DayLight.At(DayClock.Parse("18:10"));
        Assert.True(glow.ElevationDegrees < 0);
        Assert.InRange(glow.SunEnergy, 0.1f, 0.6f);
        Assert.True(glow.BackgroundEnergy > 0.3f);
        Assert.Equal(0f, DayLight.At(DayClock.Parse("19:00")).SunEnergy);
    }

    [Fact]
    public void NoonIsTheBrightest()
    {
        var noon = DayLight.At(DayClock.NoonMs);
        foreach (var t in Sweep(Minute))
        {
            var light = DayLight.At(t);
            Assert.True(light.SunEnergy <= noon.SunEnergy, $"the sun at {t} ms is brighter than at noon");
            Assert.True(light.BackgroundEnergy <= noon.BackgroundEnergy, $"the sky at {t} ms is brighter than at noon");
            Assert.True(light.ElevationDegrees <= noon.ElevationDegrees, $"the sun at {t} ms is higher than at noon");
        }

        Assert.True(noon.SunEnergy > DayLight.At(DayLight.T0Ms).SunEnergy);
    }

    [Fact]
    public void TheCurveIsContinuousAtEveryKeyframe()
    {
        foreach (var key in Keyframes.Select(DayClock.Parse))
        {
            var before = DayLight.At((key + Day - 1) % Day);
            var at = DayLight.At(key);
            var after = DayLight.At(key + 1);
            Assert.True(Apart(before, at) < 0.001, $"the light jumps just before {key} ms");
            Assert.True(Apart(at, after) < 0.001, $"the light jumps just after {key} ms");
        }

        // No step anywhere in the day, a second at a time, is larger than a smooth curve allows.
        var previous = DayLight.At(Day - 1_000);
        foreach (var t in Sweep(1_000))
        {
            var light = DayLight.At(t);
            Assert.True(Apart(previous, light) < 0.1, $"the light jumps at {t} ms");
            previous = light;
        }
    }

    [Fact]
    public void TheSunIsBelowTheHorizonAtNight()
    {
        foreach (var t in Sweep(Minute))
        {
            var light = DayLight.At(t);
            var night = t < DayClock.SunriseMs || t > DayClock.SunsetMs;
            if (night)
            {
                Assert.True(light.ElevationDegrees < 0, $"the sun is above the horizon at {t} ms");
            }
            else
            {
                Assert.True(light.ElevationDegrees >= 0, $"the sun is below the horizon at {t} ms");
            }
        }

        Assert.Equal(0f, DayLight.At(DayClock.SunriseMs).ElevationDegrees);
        Assert.Equal(0f, DayLight.At(DayClock.SunsetMs).ElevationDegrees);
    }

    [Fact]
    public void TheSunRisesInTheEastPassesNorthAtNoonAndSetsInTheWest()
    {
        // The azimuth is the Sun node's yaw: 90 puts the sun at +X (east), 180 at -Z, -90 at -X (west).
        Assert.Equal(90f, DayLight.At(DayClock.SunriseMs).AzimuthDegrees);
        Assert.Equal(180f, DayLight.At(DayClock.NoonMs).AzimuthDegrees);
        Assert.Equal(-90f, DayLight.At(DayClock.SunsetMs).AzimuthDegrees);
        Assert.Equal(0f, DayLight.At(0).AzimuthDegrees);
        foreach (var t in Sweep(Minute))
        {
            Assert.InRange(DayLight.At(t).AzimuthDegrees, -180f, 180f);
        }
    }

    [Fact]
    public void BetweenKeyframesTheLightEasesInAndOut()
    {
        // From noon (60 degrees) to 16:00 (25 degrees): smoothstep, so a quarter of the way is 0.15625 of the change,
        // half way is half of it, and three quarters is 0.84375 of it.
        var noon = DayClock.NoonMs;
        var span = DayClock.Parse("16:00") - noon;
        Assert.Equal(60 - (35 * 0.15625), DayLight.At(noon + (span / 4)).ElevationDegrees, 1e-4);
        Assert.Equal(60 - (35 * 0.5), DayLight.At(noon + (span / 2)).ElevationDegrees, 1e-4);
        Assert.Equal(60 - (35 * 0.84375), DayLight.At(noon + (span / 4 * 3)).ElevationDegrees, 1e-4);
        Assert.Equal(2.6 - (0.8 * 0.5), DayLight.At(noon + (span / 2)).SunEnergy, 1e-5);
        Assert.Equal(0.95, DayLight.At(noon + (span / 2)).Sun.Green, 1e-5);
        Assert.Equal(1f, DayLight.At(noon + (span / 2)).AmbientEnergy);
        Assert.Equal(1f, DayLight.At(noon + (span / 2)).BackgroundEnergy);
        Assert.Equal(207.5 - 360, DayLight.At(noon + (span / 2)).AzimuthDegrees, 1e-4);
    }

    [Fact]
    public void ADayLaterIsTheSameLight()
    {
        Assert.Equal(DayLight.At(1_234_567), DayLight.At(1_234_567 + Day));
        Assert.Equal(DayLight.At(0), DayLight.At(Day));
    }
}
