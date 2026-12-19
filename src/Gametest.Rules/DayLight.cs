namespace Gametest.Rules;

/// <summary>The sun's colour, linear red, green and blue from 0 to 1, as Godot's <c>light_color</c> takes it.</summary>
public readonly record struct SunColour(float Red, float Green, float Blue);

/// <summary>
/// The light of one time of day. <paramref name="ElevationDegrees"/> is the sun's height over the horizon;
/// <paramref name="AzimuthDegrees"/> is where it stands round the horizon, in (-180, 180]: 0 puts it at +Z, 90 at +X
/// (east), 180 at -Z, -90 at -X (west). The light shines from there. <paramref name="SunEnergy"/> is the Sun's <c>light_energy</c> and
/// <paramref name="AmbientEnergy"/> the Environment's <c>ambient_light_energy</c>.
/// </summary>
public readonly record struct SkyLight(float ElevationDegrees, float AzimuthDegrees, SunColour Sun, float SunEnergy, float AmbientEnergy);

/// <summary>
/// The light of the four-hour day, from smooth keyframes for night, dawn, day and dusk. One point of the curve,
/// <see cref="T0Ms"/>, is exactly today's scene light (<c>client/Match.tscn</c>), so a preset pinned there draws the
/// frames as they were. The look is the AI's first, plain one, for the owner to judge by playing.
/// </summary>
/// <remarks>
/// The client does not build the Sun's rotation from angles: it turns the scene's own Sun by <see cref="SunTurn"/>,
/// which is exactly the identity at the scene's angles. So at T0 the Sun's basis is the scene's, bit for bit (its
/// transform has a roll of about 11.8 degrees about the light's direction that no pitch and yaw would give).
/// </remarks>
public static class DayLight
{
    /// <summary>
    /// The scene Sun's height: the asin of the y of its transform's z column (0.236721), in degrees.
    /// </summary>
    public const float SceneElevationDegrees = 13.693092f;

    /// <summary>The scene Sun's place round the horizon: atan2(0.642788, -0.728552) of its z column, in degrees.</summary>
    public const float SceneAzimuthDegrees = 138.57863f;

    /// <summary>The scene Sun's <c>light_energy</c>.</summary>
    public const float SceneSunEnergy = 2.2f;

    /// <summary>The scene Environment's <c>ambient_light_energy</c>: not set, so Godot's default.</summary>
    public const float SceneAmbientEnergy = 1f;

    /// <summary>
    /// The time of day whose light is exactly the scene's: 08:00 on the 24-hour face, a morning sun low in the east.
    /// </summary>
    public const uint T0Ms = DayClock.DayLengthMs / 24 * 8;

    private const uint Hour = DayClock.DayLengthMs / 24;
    private const float FullCircle = 360f;
    private const float HalfCircle = 180f;

    private static readonly SunColour White = new(1f, 1f, 1f);
    private static readonly SunColour Low = new(1f, 0.55f, 0.3f);
    private static readonly SunColour Moon = new(0.55f, 0.62f, 0.85f);

    // The keyframes, by time of day. The azimuth runs on without wrapping (0 to 360) so that it is interpolated the
    // short way; At wraps it into (-180, 180]. The last keyframe is the first one a day later.
    private static readonly (uint AtMs, SkyLight Light)[] Keys =
    [
        (0, new SkyLight(-40f, 0f, Moon, 0f, 0.18f)),
        (5 * Hour, new SkyLight(-10f, 75f, Low, 0f, 0.22f)),
        (DayClock.SunriseMs, new SkyLight(0f, 90f, Low, 0.4f, 0.45f)),
        (T0Ms, new SkyLight(SceneElevationDegrees, SceneAzimuthDegrees, White, SceneSunEnergy, SceneAmbientEnergy)),
        (DayClock.NoonMs, new SkyLight(60f, 180f, White, 2.6f, 1.1f)),
        (16 * Hour, new SkyLight(25f, 235f, new SunColour(1f, 0.9f, 0.8f), 1.8f, 0.85f)),
        (DayClock.SunsetMs, new SkyLight(0f, 270f, Low, 0.4f, 0.45f)),
        (19 * Hour, new SkyLight(-10f, 285f, Low, 0f, 0.22f)),
        (DayClock.DayLengthMs, new SkyLight(-40f, FullCircle, Moon, 0f, 0.18f)),
    ];

    /// <summary>The light at <paramref name="dayMs"/> milliseconds into the day (a later day is the same day again).</summary>
    public static SkyLight At(uint dayMs)
    {
        var t = dayMs % DayClock.DayLengthMs;
        var i = 0;
        while (Keys[i + 1].AtMs <= t)
        {
            i++;
        }

        var (fromMs, from) = Keys[i];
        var (toMs, to) = Keys[i + 1];
        var s = (double)(t - fromMs) / (toMs - fromMs);
        var eased = (float)(s * s * (3 - (2 * s)));
        var azimuth = Mix(from.AzimuthDegrees, to.AzimuthDegrees, eased);
        return new SkyLight(
            Mix(from.ElevationDegrees, to.ElevationDegrees, eased),
            azimuth > HalfCircle ? azimuth - FullCircle : azimuth,
            new SunColour(
                Mix(from.Sun.Red, to.Sun.Red, eased),
                Mix(from.Sun.Green, to.Sun.Green, eased),
                Mix(from.Sun.Blue, to.Sun.Blue, eased)),
            Mix(from.SunEnergy, to.SunEnergy, eased),
            Mix(from.AmbientEnergy, to.AmbientEnergy, eased));
    }

    /// <summary>
    /// The rotation, as three rows of three, that turns the scene's Sun to stand at <paramref name="elevationDegrees"/>
    /// and <paramref name="azimuthDegrees"/>: first a tilt about the horizontal axis across the scene Sun's azimuth,
    /// then a spin about the vertical. Multiplied on the left of the scene Sun's basis. At the scene's own angles both
    /// turns are by exactly 0, and the result is exactly the identity.
    /// </summary>
    public static double[] SunTurn(float elevationDegrees, float azimuthDegrees)
    {
        var tilt = -((double)elevationDegrees - SceneElevationDegrees) * Math.PI / HalfCircle;
        var spin = ((double)azimuthDegrees - SceneAzimuthDegrees) * Math.PI / HalfCircle;
        var across = (double)SceneAzimuthDegrees * Math.PI / HalfCircle;
        return Product(AxisAngle(0, 1, 0, spin), AxisAngle(Math.Cos(across), 0, -Math.Sin(across), tilt));
    }

    // Rodrigues' rotation about the unit axis (x, y, z): cos I + sin K + (1 - cos) k k^T, as rows. At an angle of
    // exactly 0 it is exactly the identity.
    private static double[] AxisAngle(double x, double y, double z, double angle)
    {
        var c = Math.Cos(angle);
        var s = Math.Sin(angle);
        var t = 1 - c;
        return
        [
            c + (t * x * x), (t * x * y) - (s * z), (t * x * z) + (s * y),
            (t * x * y) + (s * z), c + (t * y * y), (t * y * z) - (s * x),
            (t * x * z) - (s * y), (t * y * z) + (s * x), c + (t * z * z),
        ];
    }

    private static double[] Product(double[] a, double[] b)
    {
        var rows = new double[9];
        for (var r = 0; r < 3; r++)
        {
            for (var c = 0; c < 3; c++)
            {
                rows[(r * 3) + c] = (a[r * 3] * b[c]) + (a[(r * 3) + 1] * b[3 + c]) + (a[(r * 3) + 2] * b[6 + c]);
            }
        }

        return rows;
    }

    // At a keyframe the eased fraction is exactly 0, so the keyframe's own numbers come back bit for bit.
    private static float Mix(float from, float to, float eased) => from + ((to - from) * eased);
}
