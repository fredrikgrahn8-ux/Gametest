namespace Gametest.Generators;

/// <summary>
/// How strong the scene's one sun is where one looks, and what the land's shaders are told of it. People and houses are lit by the sun as it is; the ground, the stones and the grass know the shadows of hills and clouds
/// point by point, and divide by the same share, so that they do not lose the sun twice.
/// </summary>
public readonly record struct SunShare
{
    /// <summary>So much of the sun is left at the least, for the shaders divide by it: nobody sees so little.</summary>
    public const double Least = 0.05;

    private SunShare(double energy, double here, double hills) => (Energy, Here, Hills) = ((float)(energy * here), (float)here, (float)hills);

    /// <summary>The sun's strength in the scene.</summary>
    public float Energy { get; }

    /// <summary>How much of it hills and clouds have left there.</summary>
    public float Here { get; }

    /// <summary>How much of it the hills alone have left.</summary>
    public float Hills { get; }

    /// <summary>What the shaders are told (<c>client/materials/highland.gdshaderinc</c>): the uniforms' names and their values.</summary>
    public (string Name, float Value)[] Told => [("sun_here", Here), ("hills_here", Hills)];

    /// <summary>The engine's haze glows towards the sun by the scene's sun, and the far plain's air is in the light though one stands in the shade: as the mountains' own haze it has all of the sun's strength.</summary>
    /// <param name="scatter">How much of an unweakened sun the haze spreads.</param>
    /// <returns>As much of this one: at the most 1 / <see cref="Least"/> times as large a number.</returns>
    public float Scatters(float scatter) => scatter / Here;

    /// <summary>The sun where one looks.</summary>
    /// <param name="energy">How strong it is at this hour in this weather, with nothing in its way.</param>
    /// <param name="clouds">What the clouds leave there, 0 to 1.</param>
    /// <param name="hills">What the hills leave there, 0 to 1 (<see cref="SunLeft"/>).</param>
    public static SunShare At(double energy, double clouds, double hills) => new(energy, Math.Max(clouds * hills, Least), Math.Max(hills, Least));
}
