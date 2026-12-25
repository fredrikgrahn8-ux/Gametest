using System.Numerics;

namespace Gametest.Rules.Camera;

/// <summary>The camera of one who is down. The body lies on its back from where the feet stood towards the camera, so the camera goes back as far as its middle and looks at that; and back again when the player wakes. What stands in the way of either is for <see cref="CameraAtWalls"/>.</summary>
public sealed class CameraOverFallen
{
    /// <summary>The body's middle is so far behind where the feet stood, in metres.</summary>
    public const double MiddleMetres = 0.9;

    /// <summary>How long the camera takes there and back, in seconds.</summary>
    public const double Seconds = 0.8;

    // The middle lies so far under the point that the camera has in sight.
    private const double UnderMetres = 1.3;

    private double down;

    /// <summary>Where the camera is wanted now, and the point that it is to have in sight.</summary>
    /// <param name="wanted">Where it is wanted for one who stands.</param>
    /// <param name="head">The head of one who stands.</param>
    /// <param name="headingDegrees">Which way the player faces.</param>
    /// <param name="isDown">Whether the player is down.</param>
    /// <param name="sight">What is solid: the point does not go in where a body that is drawn lies through a wall.</param>
    /// <param name="seconds">How long the picture took.</param>
    public (CameraPose Wanted, Vector3 Head) Of(CameraPose wanted, Vector3 head, double headingDegrees, bool isDown, CameraAtWalls.Sight sight, double seconds)
    {
        ArgumentNullException.ThrowIfNull(sight);
        down = isDown ? Math.Min(1, down + (seconds / Seconds)) : Math.Max(0, down - (seconds / Seconds));
        if (down <= 0)
        {
            return (wanted, head);
        }

        var share = down * down * (3 - (2 * down));
        var turn = headingDegrees * Math.PI / 180;
        var back = new Vector3((float)-Math.Sin(turn), 0, (float)Math.Cos(turn)) * (float)(MiddleMetres * share);
        var free = sight(head, head + back);
        var by = free >= 1 ? back : back * (float)(free / 2);
        var over = head + by;
        double To(double from, double to) => from + ((to - from) * share);
        return (new CameraPose(wanted.X + by.X, wanted.Y, wanted.Z + by.Z, To(wanted.LookX, over.X), To(wanted.LookY, over.Y - UnderMetres), To(wanted.LookZ, over.Z)), over);
    }
}
