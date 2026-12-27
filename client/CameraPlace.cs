using Gametest.Rules.Camera;
using Godot;

namespace Gametest.Client;

/// <summary>What the rule for the camera at walls (<see cref="CameraAtWalls"/>) is told, and the camera that does as it says; the match and the pictures of it share it.</summary>
internal static class CameraPlace
{
    /// <summary>The point over a player's feet that the camera is always to have in sight.</summary>
    public static System.Numerics.Vector3 Head(Vector3 feet) => new(feet.X, feet.Y + CameraSettings.HeadMetres, feet.Z);

    /// <summary>What the highland's look has that is solid; before it is there, and in the old look, only the fallen car.</summary>
    public static CameraAtWalls.Sight Sight(LandView? land) => (from, to) => land?.Free(new Vector3(from.X, from.Y, from.Z), new Vector3(to.X, to.Y, to.Z)) ?? 1;

    /// <summary>Whether a place is inside something of the highland's look, as <see cref="Sight"/>.</summary>
    public static Predicate<System.Numerics.Vector3> IsIn(LandView? land) => at => land?.IsIn(new Vector3(at.X, at.Y, at.Z)) == true;

    /// <summary>Stands the camera at a pose.</summary>
    public static void StandAt(this Camera3D camera, CameraPose pose)
    {
        camera.Position = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
        camera.LookAt(new Vector3((float)pose.LookX, (float)pose.LookY, (float)pose.LookZ), Vector3.Up);
    }
}
