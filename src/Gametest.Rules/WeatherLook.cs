namespace Gametest.Rules;

/// <summary>
/// The look of the weather, the AI's first, plain one, for the owner to judge by playing. Clear is exactly the scene
/// as it stands (fog density 0.0002 in <c>client/Match.tscn</c>, the light unscaled), so a clear frame is unchanged.
/// </summary>
public static class WeatherLook
{
    /// <summary>The scene's own fog density.</summary>
    public const float SceneFogDensity = 0.0002f;

    private static readonly (float FogDensity, float LightScale, bool Rain) Clear = new(SceneFogDensity, 1f, false);
    private static readonly (float FogDensity, float LightScale, bool Rain) Fog = new(0.02f, 0.8f, false);
    private static readonly (float FogDensity, float LightScale, bool Rain) Rain = new(0.002f, 0.6f, true);

    /// <summary>The look of a weather sent as a byte (0 clear, 1 fog, 2 rain); any other value is drawn as clear.</summary>
    /// <param name="weather">The weather as the wire carries it.</param>
    /// <returns>The fog density, the light scale and whether it rains.</returns>
    public static (float FogDensity, float LightScale, bool Rain) Of(byte weather) => weather switch
    {
        1 => Fog,
        2 => Rain,
        _ => Clear,
    };
}
