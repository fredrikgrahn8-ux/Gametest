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

    // What people and things get of light from the open land, as a light's energy: with the sun low, high, in fog and in rain; and between which heights of the sun it comes.
    private const float LowFill = 0.24f;
    private const float NoonFill = 0.76f;
    private const float FogFill = 0.1f;
    private const float RainFill = 0.65f;
    private const float NoFillDegrees = -8;
    private const float AllFillDegrees = 4;
    private const float NoonDegrees = 60;

    // The dark at people's feet when the sun shines, and in a clear night.
    private const float AlwaysUnderfoot = 0.55f;
    private const float NightUnderfoot = 0.8f;

    // How long it takes for one weather to become another, in seconds; and for all to be dry again after rain.
    private const float TurnsIn = 9;
    private const float DriesIn = 90;

    // What comes through a closed sky, as light and not as a screen's numbers: a little teal by day, as this world's air is, and warmer towards the evening.
    private static readonly (float Red, float Green, float Blue) ClosedSky = (0.807f, 0.966f, 1);
    private static readonly (float Red, float Green, float Blue) ClosedEvening = (1, 0.912f, 0.787f);

    /// <summary>How dark the sun's shadows are, 0 to 1. Under a closed sky the light comes from all of it and nothing casts one: they pale away as the clouds come, and are not drawn when none is left.</summary>
    public float Shade => 1 - Overcast;

    /// <summary>
    /// How much is seen of the dark that a body makes on the ground by its own feet, 0 to 1. All of it under a closed sky, where nothing else is dark there; more by night than by day, for lamps cast no shadow; and always
    /// some, for a roof may keep the sun off, and nobody is to float.
    /// </summary>
    /// <param name="night">How far into the night it is, 0 to 1.</param>
    public float Underfoot(float night) => Math.Max(AlwaysUnderfoot + ((NightUnderfoot - AlwaysUnderfoot) * Math.Clamp(night, 0, 1)), Overcast);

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

    /// <summary>
    /// What a light's colour becomes as the sky closes: the clouds' own, the same from every side, and as strong as it was. Else a coat would be of one colour where it is turned to the evening's sun and of another on its
    /// other side, though no sun is seen.
    /// </summary>
    /// <param name="light">The light's own colour, as light and not as a screen's numbers.</param>
    /// <param name="low">How low the sun is, 0 by day and 1 at the horizon; and 0 again at night.</param>
    public (float Red, float Green, float Blue) Hue((float Red, float Green, float Blue) light, float low)
    {
        var cloud = Between(ClosedSky, ClosedEvening, low);
        var strong = Bright(light) / Bright(cloud);
        return Between(light, (cloud.Red * strong, cloud.Green * strong, cloud.Blue * strong), Overcast);
    }

    /// <summary>
    /// How much light people and things are given on the side that is turned from the sun, as a light's energy. The engine reckons with the sky alone; but one who stands on open land has bright ground all round him, and
    /// the higher the sun is the brighter; and under rain's grey sky all of it gives light. Without it a back turned from the sun is black, and that is what a player sees of himself.
    /// </summary>
    /// <param name="sunDegrees">How high the sun stands.</param>
    public float Fill(float sunDegrees)
    {
        var day = Math.Clamp((sunDegrees - NoFillDegrees) / (AllFillDegrees - NoFillDegrees), 0, 1);
        var open = LowFill + ((NoonFill - LowFill) * Math.Clamp(sunDegrees / NoonDegrees, 0, 1));
        var closed = FogFill + ((RainFill - FogFill) * Rain);
        return day * (open + ((closed - open) * Overcast));
    }

    /// <summary>How much of a person is left to be seen so far off, 0 to 1: the rest is haze.</summary>
    public float Left(double metres) => MathF.Exp(-FogDensity * (float)metres);

    private static float Bright((float Red, float Green, float Blue) light) => (0.2126f * light.Red) + (0.7152f * light.Green) + (0.0722f * light.Blue);

    private static (float Red, float Green, float Blue) Between((float Red, float Green, float Blue) from, (float Red, float Green, float Blue) to, float share) =>
        (from.Red + ((to.Red - from.Red) * share), from.Green + ((to.Green - from.Green) * share), from.Blue + ((to.Blue - from.Blue) * share));

    private static float Nearer(float from, float to, float step) => Math.Abs(to - from) <= step ? to : from + (Math.Sign(to - from) * step);
}
