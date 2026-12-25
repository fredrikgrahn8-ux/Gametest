using System.Numerics;
using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

/// <summary>Where a place is in the picture that a camera draws: for the tests of what the player has in sight.</summary>
public static class CameraPicture
{
    // What is nearer to the camera's own plane than this is nowhere in particular.
    private const double LeastAhead = 0.05;

    /// <summary>How far a place is from the picture's middle, to the right and up, in shares of its height; null for what is behind the camera or beside it.</summary>
    /// <param name="pose">The camera, as it stands: after <see cref="CameraAtWalls"/>.</param>
    /// <param name="at">The place, such as the player's chest.</param>
    /// <param name="highDegrees">How much the camera sees from the picture's lower edge to its upper.</param>
    public static (double Right, double Up)? Of(CameraPose pose, Vector3 at, double highDegrees)
    {
        var from = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
        var ahead = Vector3.Normalize(new Vector3((float)pose.LookX, (float)pose.LookY, (float)pose.LookZ) - from);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var way = at - from;
        var far = Vector3.Dot(way, ahead);
        if (far < LeastAhead)
        {
            return null;
        }

        var high = 2 * far * Math.Tan(highDegrees * Math.PI / 360);
        return (Vector3.Dot(way, right) / high, Vector3.Dot(way, Vector3.Cross(right, ahead)) / high);
    }
}
