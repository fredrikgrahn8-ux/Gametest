namespace Gametest.Rules;

/// <summary>Where the plain label of a coarse marker is drawn, the AI's first, plain look for the owner to judge by playing.</summary>
public static class CoarseLook
{
    /// <summary>How far from the own feet the label stands, in metres.</summary>
    public const float DistanceMetres = 100f;

    /// <summary>How high over the own feet the label stands, in metres.</summary>
    public const float HeightMetres = 10f;

    /// <summary>
    /// The ground offset in metres from the own feet to the label: <see cref="DistanceMetres"/> along the bearing, in the
    /// heading convention of the game (heading h faces (sin h, -cos h): 0 faces -z, 9000 faces +x).
    /// </summary>
    /// <param name="bearingCentiDegrees">The marker's bearing in hundredths of a degree.</param>
    /// <returns>The (x, z) offset in metres.</returns>
    public static (float X, float Z) Offset(short bearingCentiDegrees)
    {
        var radians = bearingCentiDegrees / 100.0 * Math.PI / 180.0;
        return ((float)(DistanceMetres * Math.Sin(radians)), (float)(-DistanceMetres * Math.Cos(radians)));
    }
}
