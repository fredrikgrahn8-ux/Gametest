namespace Gametest.Rules.Fights;

/// <summary>
/// The player's own flash and line, as the player's own camera sees them. It stands behind, and the body hides its own muzzle: so they
/// come out past its outline, on the left, for the words of one's own aim are on the right. A round glow and a line that holds on to it:
/// splinters are what strikes oneself (<see cref="OwnSparks"/>). From the side they are where they are, and
/// everybody else sees them there always.
/// </summary>
/// <remarks>The figures are the AI's first, of 29 December 2026, and are for the play evening of part 5 to judge.</remarks>
public static class OwnShot
{
    /// <summary>How far to the left of the middle of the own chest they come out, seen straight from behind, in metres.</summary>
    public const float EdgeMetres = 0.21f;

    // The line is never shorter than this on its way out, so that the very first picture says which way it goes.
    private const float YoungMetres = 4;

    // From behind the body hides the muzzle, which is somewhat to the right of its middle: so it is seen sooner when the shot goes to the right.
    private const float SeenToTheRightDegrees = 11;
    private const float SeenToTheLeftDegrees = 22;

    /// <summary>Where one's own shot is drawn to begin.</summary>
    /// <param name="cameraAside">The angle from the way from the camera to the own chest to the way the shot goes, seen from above, in degrees: more than 0 when the shot goes to the camera's left.</param>
    /// <returns>How far to the camera's left of the middle of the own chest, in metres; null where the camera sees the muzzle, and it is drawn as everybody else's.</returns>
    public static float? Beside(float cameraAside) => MathF.IEEERemainder(cameraAside, 360) is > -SeenToTheRightDegrees and < SeenToTheLeftDegrees ? EdgeMetres : null;

    /// <summary>From where to where of its way the own line is drawn, when it comes out beside the body.</summary>
    /// <param name="length">How long its way is, in metres.</param>
    /// <param name="sinceMs">For how long the round has been fired, in milliseconds.</param>
    /// <returns>Its near and its far end, in metres from where it comes out.</returns>
    public static (float From, float To) Line(float length, long sinceMs)
    {
        var to = Math.Min(length, Math.Max(YoungMetres, length * sinceMs / ShotsShown.FlightMs));
        var gone = Math.Clamp((sinceMs - ShotsShown.FlashMs) / (float)(ShotsShown.FlightMs - ShotsShown.FlashMs), 0, 1);
        return (gone * to, to);
    }
}
