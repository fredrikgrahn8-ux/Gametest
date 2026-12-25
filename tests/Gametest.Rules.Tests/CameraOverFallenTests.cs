using System.Numerics;
using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

/// <summary>The camera of one who is down, facing north, where z falls: the body lies from the feet towards the south.</summary>
public class CameraOverFallenTests
{
    private const double Frame = 1 / 60.0;
    private static readonly Vector3 Head = new(0, 1.5f, 0);
    private static readonly CameraAtWalls.Sight Open = (_, _) => 1;

    private static CameraPose Usual => CameraRig.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, (_, _) => 0, 0.3);

    private static CameraPose Over => Shoulder.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, 1, Shoulder.AtFirst, (_, _) => 0, 0.3);

    [Fact]
    public void WhoStandsHasTheCameraExactlyWhereItWas()
    {
        var fallen = new CameraOverFallen();

        Assert.Equal((Usual, Head), fallen.Of(Usual, Head, 0, false, Open, Frame));
    }

    [Fact]
    public void AllOfTheBodyLiesInTheMiddleThird()
    {
        var pose = new CameraOverFallen().Of(Usual, Head, 0, true, Open, 1).Wanted;

        // Where the camera is for one who stands, the head of one who lies is under the picture's middle third.
        Assert.InRange(CameraPicture.Of(Usual, new Vector3(0, 0.15f, 1.85f), 75)!.Value.Up, -9, -1 / 6.0);
        foreach (var z in new[] { 0f, 0.9f, 1.85f })
        {
            var at = CameraPicture.Of(pose, new Vector3(0, 0.15f, z), 75)!.Value;
            Assert.InRange(at.Up, -1 / 6.0, 1 / 6.0);
            Assert.InRange(at.Right, -0.01, 0.01);
        }
    }

    [Fact]
    public void OverTheShoulderAllOfItIsInThePictureToo()
    {
        var pose = new CameraOverFallen().Of(Over, Head, 0, true, Open, 1).Wanted;

        foreach (var z in new[] { 0f, 1.85f })
        {
            Assert.InRange(CameraPicture.Of(pose, new Vector3(0, 0.15f, z), 75)!.Value.Up, -0.45, 0.45);
        }
    }

    [Fact]
    public void ItGlidesThereAndBackInUnderASecond()
    {
        var fallen = new CameraOverFallen();
        var last = Usual;
        foreach (var isDown in new[] { true, false })
        {
            for (var i = 0; i < 55; i++)
            {
                var at = fallen.Of(Usual, Head, 0, isDown, Open, Frame).Wanted;
                Assert.InRange(Math.Abs(at.Z - last.Z) + Math.Abs(at.LookZ - last.LookZ), 0, 0.2);
                last = at;
            }

            Assert.Equal(isDown ? Usual.Z + CameraOverFallen.MiddleMetres : Usual.Z, last.Z, 5);
        }

        Assert.Equal(Usual, last);
    }

    [Fact]
    public void WhereAWallIsBehindTheFeetThePointStaysOnThisSideOfIt()
    {
        // A wall 0.31 m behind.
        CameraAtWalls.Sight wall = (from, to) => to.Z <= 0.31f ? 1 : (0.31f - from.Z) / (to.Z - from.Z);

        Assert.InRange(new CameraOverFallen().Of(Usual, Head, 0, true, wall, 1).Head.Z, 0, 0.2);
    }
}
