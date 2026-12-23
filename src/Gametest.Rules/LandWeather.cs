namespace Gametest.Rules;

/// <summary>
/// How the rules' weather looks on the highland: what is worked out here is drawn by the client. The haze that lies between the eye and another player is never
/// thicker than <see cref="WeatherLook"/>'s, and thinner in fog: people wear dark clothes here, on ground that is dark too, and whoever the rules let one see is to be seen. Nobody is shown by that whom the rules hide,
/// for the server does not send them. Everything else is seen on the ground and in the air over it.
/// </summary>
/// <param name="FogDensity">How much of what is seen is lost in each metre of the way, as an exponent.</param>
/// <param name="Sun">How much of the sun's own light comes through.</param>
/// <param name="Overcast">How much of the sky a grey layer covers, 0 to 1.</param>
/// <param name="Rain">How hard it rains, 0 to 1.</param>
/// <param name="Wet">How wet all that is out of doors is, 0 to 1.</param>
/// <param name="Mist">How thick mist lies low down in the hollows, 0 to 1.</param>
/// <param name="Wind">How strong the wind is in the grass, where 1 is a clear day's.</param>
public readonly record struct LandWeather(float FogDensity, float Sun, float Overcast, float Rain, float Wet, float Mist, float Wind)
{
    /// <summary>The highest that mist reaches over the ground it lies on, in metres: up to the thigh of one who stands.</summary>
    public const float MistMetres = 0.7f;

    /// <summary>
    /// How far off the sheets of rain begin that are seen in the air, in metres: farther than the rules ever let one person perceive another in rain, so that nobody is seen through them.
    /// </summary>
    public const float VeilMetres = 320;

    // So much of the plain look's fog is between the eye and what it sees.
    private const float FogThins = 0.6f;

    // How long it takes for one weather to become another, in seconds; and for all to be dry again after rain.
    private const float TurnsIn = 9;
    private const float DriesIn = 90;

    /// <summary>The look of a weather sent as a byte (0 clear, 1 fog, 2 rain); any other value is drawn as clear.</summary>
    public static LandWeather Of(byte weather)
    {
        var (density, light, rains) = WeatherLook.Of(weather);
        return weather switch
        {
            1 => new(FogThins * density, 0.35f * light, 1, 0, 0.35f, 1, 0.35f),
            2 => new(density, 0.4f * light, 1, rains ? 1 : 0, 1, 0.3f, 1.7f),
            _ => new(density, light, 0, 0, 0, 0, 1),
        };
    }

    /// <summary>
    /// This weather on its way to another, so many seconds on. The haze between players is that of the rules' weather at once, as it always was; the rest comes gradually, and wet dries slowly.
    /// </summary>
    public LandWeather Towards(LandWeather to, double seconds)
    {
        var step = (float)seconds / TurnsIn;
        return new(
            to.FogDensity,
            Nearer(Sun, to.Sun, step),
            Nearer(Overcast, to.Overcast, step),
            Nearer(Rain, to.Rain, step),
            Nearer(Wet, to.Wet, to.Wet > Wet ? step : (float)seconds / DriesIn),
            Nearer(Mist, to.Mist, step),
            Nearer(Wind, to.Wind, 1.4f * step));
    }

    /// <summary>How much of a person is left to be seen so far off, 0 to 1: the rest is haze.</summary>
    public float Left(double metres) => MathF.Exp(-FogDensity * (float)metres);

    private static float Nearer(float from, float to, float step) => Math.Abs(to - from) <= step ? to : from + (Math.Sign(to - from) * step);
}
