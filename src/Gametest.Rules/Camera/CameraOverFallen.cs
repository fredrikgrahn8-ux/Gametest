using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Camera;

/// <summary>
/// The camera of one who is down. The body lies on its back behind where the feet stood (<see cref="FallenBody"/>), so the camera goes as far as its middle and looks at that; and back again when the player wakes. Where something behind it leaves it no room to see the body and the land round it from,
/// it goes round the body to the nearest side that has. What stands in the way after that is for <see cref="CameraAtWalls"/>.
/// </summary>
public sealed class CameraOverFallen
{
    /// <summary>The body's middle is so far behind where the feet stood, in metres.</summary>
    public const double MiddleMetres = 0.9;

    /// <summary>How long the camera takes there and back, in seconds.</summary>
    public const double Seconds = 0.8;

    /// <summary>With so much room, in metres, the camera stays on the side where it is.</summary>
    public const double RoomMetres = 3;

    // The middle lies so far under the point that the camera has in sight.
    private const double UnderMetres = 1.3;

    // How far round it is tried at a time, in degrees, and how much room there is to be beside it, in metres.
    private const int RoundDegrees = 10;
    private const float BesideMetres = 0.3f;

    // What is to be seen of the body from there: this far behind where the feet stood, and as high over the ground as a chest that lies. The point that is the head is so high over the feet.
    private static readonly double[] Parts = [0, MiddleMetres, 1.6];
    private const float PartsMetres = 0.3f;
    private const float HeadMetres = 1.5f;

    // Half of how broad a body is, that a post is not to stand before.
    private const float HalfMetres = 0.25f;

    private double down;
    private double round;
    private Vector3 lies;
    private Vector3? stood;

    /// <summary>How far round the body the camera is to go beside where the player has it, in degrees, towards the right as a heading; for whoever says where it is wanted.</summary>
    public double RoundDegreesNow => round * Smooth(down);

    /// <summary>Where the camera is wanted now, and the point that it is to have in sight.</summary>
    /// <param name="wanted">Where it is wanted for one who stands, <see cref="RoundDegreesNow"/> with it.</param>
    /// <param name="head">The head of one who stands.</param>
    /// <param name="body">How the player lies who is down; null for one who is not.</param>
    /// <param name="sight">What is solid: the point does not go in where a body that is drawn lies through a wall.</param>
    /// <param name="seconds">How long the picture took.</param>
    public (CameraPose Wanted, Vector3 Head) Of(CameraPose wanted, Vector3 head, FallenBody? body, CameraAtWalls.Sight sight, double seconds)
    {
        ArgumentNullException.ThrowIfNull(sight);
        if (stood is { } before && LooseCloth.IsLeap((head - before).Length()))
        {
            // Who wakes does so in another place, and the camera is there at once.
            (down, round) = (0, 0);
        }

        stood = head;
        if (body is { } fallen)
        {
            var (x, z) = fallen.Middle(MiddleMetres);
            lies = new Vector3((float)x, 0, (float)z);
            round = down <= 0 ? Round(wanted, head, fallen, sight) : round;
        }

        down = body is null ? Math.Max(0, down - (seconds / Seconds)) : Math.Min(1, down + (seconds / Seconds));
        if (down <= 0)
        {
            return (wanted, head);
        }

        var share = Smooth(down);
        var by = Free(head, lies * (float)share, sight);
        var over = head + by;
        double To(double from, double to) => from + ((to - from) * share);
        return (new CameraPose(wanted.X + by.X, wanted.Y, wanted.Z + by.Z, To(wanted.LookX, over.X), To(wanted.LookY, over.Y - UnderMetres), To(wanted.LookZ, over.Z)), over);
    }

    private static double Smooth(double share) => share * share * (3 - (2 * share));

    // All of the way to the body's middle; or where something is in it half of what is free.
    private static Vector3 Free(Vector3 head, Vector3 way, CameraAtWalls.Sight sight)
    {
        var free = sight(head, head + way);
        return free >= 1 ? way : way * (float)(free / 2);
    }

    /// <summary>The least that the camera has to go round the body to have room and see all of it, in degrees to the one side or the other; or where it has the most of both.</summary>
    private static double Round(CameraPose wanted, Vector3 head, in FallenBody fallen, CameraAtWalls.Sight sight)
    {
        var (x, z) = fallen.Middle(MiddleMetres);
        var over = head + Free(head, new Vector3((float)x, 0, (float)z), sight);
        var parts = new Vector3[Parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            (x, z) = fallen.Middle(Parts[i]);
            parts[i] = head + new Vector3((float)x, PartsMetres - HeadMetres, (float)z);
        }

        var arm = new Vector3((float)wanted.X, (float)wanted.Y, (float)wanted.Z) - head;
        var (best, most) = (0.0, 0.0);
        for (var turn = 0; turn <= 180 && most < 1; turn += RoundDegrees)
        {
            foreach (var degrees in new[] { turn, -turn })
            {
                if (Room(over, Turned(arm, degrees), parts, sight) is var room && room > most)
                {
                    (best, most) = (degrees, room);
                }
            }
        }

        return best;
    }

    private static Vector3 Turned(Vector3 arm, double degrees)
    {
        var (sin, cos) = MathF.SinCos((float)(degrees * Math.PI / 180));
        return new Vector3((arm.X * cos) - (arm.Z * sin), arm.Y, (arm.Z * cos) + (arm.X * sin));
    }

    // How much there is of the room that it is to have, and of the body that is to be seen: 1 is enough of both.
    private static double Room(Vector3 over, Vector3 way, Vector3[] parts, CameraAtWalls.Sight sight)
    {
        var hidden = 0;
        var side = new Vector3(-way.Z, 0, way.X);
        side *= HalfMetres / Math.Max(side.Length(), 1e-3f);
        foreach (var part in parts)
        {
            hidden += (sight(part, over + way) < 1 ? 1 : 0) + (sight(part + side, over + way) < 1 ? 1 : 0) + (sight(part - side, over + way) < 1 ? 1 : 0);
        }

        way *= (float)Math.Min(1, RoomMetres / Math.Max(way.Length(), 1e-3));
        var beside = side * (BesideMetres / HalfMetres);
        var room = Math.Min(sight(over, over + way), Math.Min(sight(over, over + way + beside), sight(over, over + way - beside)));
        return room * (1 - (0.5 * hidden / (3 * parts.Length)));
    }
}
