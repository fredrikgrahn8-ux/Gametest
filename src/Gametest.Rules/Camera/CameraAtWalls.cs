using System.Numerics;

namespace Gametest.Rules.Camera;

/// <summary>The camera's place on the player's side of what stands between them; where nothing does, the place that is wanted.</summary>
public sealed class CameraAtWalls
{
    private readonly CameraReach reach = new();

    /// <summary>How much of the way between two places is free, 0 to 1.</summary>
    public delegate double Sight(Vector3 from, Vector3 to);

    /// <summary>Where the camera is now.</summary>
    /// <param name="wanted">Where it would be with nothing in the way.</param>
    /// <param name="head">The player's head, that it is always to have in sight.</param>
    /// <param name="sight">What is solid.</param>
    /// <param name="seconds">How long the picture took.</param>
    public CameraPose Of(CameraPose wanted, Vector3 head, Sight sight, double seconds)
    {
        ArgumentNullException.ThrowIfNull(sight);
        var behind = new Vector3((float)wanted.X, (float)wanted.Y, (float)wanted.Z);
        var way = behind - head;
        var metres = way.Length();
        var far = reach.Of(metres, sight(head, behind), seconds);
        if (far >= metres)
        {
            return wanted;
        }

        var at = head + (way * (float)(far / metres));
        return wanted with { X = at.X, Y = at.Y, Z = at.Z };
    }
}
