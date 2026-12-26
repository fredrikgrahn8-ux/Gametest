using System.Numerics;
using Gametest.Logic;
using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

/// <summary>The camera of one who is down, facing north, where z falls: the body lies from the feet towards the south.</summary>
public class CameraOverFallenTests
{
    private const double Frame = 1 / 60.0;
    private static readonly Vector3 Head = new(0, 1.5f, 0);
    private static readonly CameraAtWalls.Sight Open = (_, _) => 1;

    // Straight back, as on free ground.
    private static readonly FallenBody Body = new(0, 0, 0, FallenBody.WeaponRightMetres, FallenBody.WeaponBackMetres);

    private static CameraPose Usual => CameraRig.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, (_, _) => 0, 0.3);

    private static CameraPose Over => Shoulder.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, 1, Shoulder.AtFirst, (_, _) => 0, 0.3);

    [Fact]
    public void WhoStandsHasTheCameraExactlyWhereItWas()
    {
        var fallen = new CameraOverFallen();

        Assert.Equal((Usual, Head), fallen.Of(Usual, Head, null, Open, Frame));
    }

    [Fact]
    public void AllOfTheBodyLiesInTheMiddleThird()
    {
        var pose = new CameraOverFallen().Of(Usual, Head, Body, Open, 1).Wanted;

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
        var pose = new CameraOverFallen().Of(Over, Head, Body, Open, 1).Wanted;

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
                var at = fallen.Of(Usual, Head, isDown ? Body : null, Open, Frame).Wanted;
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

        Assert.InRange(new CameraOverFallen().Of(Usual, Head, Body, wall, 1).Head.Z, 0, 0.2);
    }

    /// <summary>With the back to a wall the body lies along it, and the camera goes round to where it has room: past the wall's edge it would look straight down.</summary>
    [Fact]
    public void WithAWallCloseBehindItGoesRoundTheBodyToWhereThereIsRoom()
    {
        CameraAtWalls.Sight wall = (from, to) => to.Z <= 0.31f ? 1 : (0.31f - from.Z) / (to.Z - from.Z);
        var along = FallenBody.Of(new State(0, 0, 0), 1, [new Obstacle(-1000, 31, 1000, 1000)]);
        var (fallen, walls) = (new CameraOverFallen(), new CameraAtWalls());
        var (last, at) = ((Vector3?)null, Vector3.Zero);
        var pose = Usual;
        for (var i = 0; i < 120; i++)
        {
            var wanted = CameraRig.Pose(0, 0, 0, fallen.RoundDegreesNow, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, (_, _) => 0, 0.3);
            // It has stood there for a while first.
            (wanted, var over) = fallen.Of(wanted, Head, i < 30 ? null : along, wall, Frame);
            pose = walls.Of(wanted, over, wall, p => p.Z > 0.31f, false, Frame, CameraRig.DefaultPitchDegrees);
            at = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
            Assert.InRange((at - (last ?? at)).Length(), 0, 0.4);
            Assert.InRange(at.Z, -10, 0.31);
            last = at;
        }

        // The whole body in the middle of the picture, seen from the side and not from straight over it, with land beyond.
        var (sin, cos) = Math.SinCos(along.HeadingDegrees * Math.PI / 180);
        foreach (var back in new[] { 0, 0.9, 1.75 })
        {
            var part = new Vector3((float)(along.XMetres - (back * sin)), 0.15f, (float)(along.ZMetres + (back * cos)));
            var seen = CameraPicture.Of(pose, part, 75)!.Value;
            Assert.InRange(seen.Up, -0.4, 0.4);
            Assert.InRange(seen.Right, -0.4, 0.4);
        }

        Assert.InRange(Math.Atan2(pose.Y - pose.LookY, Math.Sqrt(Math.Pow(pose.X - pose.LookX, 2) + Math.Pow(pose.Z - pose.LookZ, 2))) * 180 / Math.PI, 5, 40);
        Assert.InRange(Math.Abs(fallen.RoundDegreesNow), 40, 100);
    }

    [Fact]
    public void WhoWakesSomewhereElseHasTheCameraThereAtOnce()
    {
        var fallen = new CameraOverFallen();
        CameraAtWalls.Sight wall = (from, to) => to.Z <= 0.31f ? 1 : (0.31f - from.Z) / (to.Z - from.Z);
        fallen.Of(Usual, Head, Body, wall, 1);
        Assert.NotEqual(0, fallen.RoundDegreesNow);

        var there = Head + new Vector3(700, 3, 0);
        Assert.Equal((Usual, there), fallen.Of(Usual, there, null, Open, Frame));
        Assert.Equal(0, fallen.RoundDegreesNow);
    }
}
