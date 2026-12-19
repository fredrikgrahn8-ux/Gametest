using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class CameraRigTests
{
    private const double Tolerance = 1e-9;
    private static readonly Func<double, double, double> Deep = (_, _) => -100;

    private static CameraPose Default(double heading, double yaw, Func<double, double, double> ground, double clearance = 0.3) =>
        CameraRig.Pose(10, 3, -7, heading, yaw, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, ground, clearance);

    private static void Near(double expected, double actual) => Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(-135)]
    [InlineData(179.99)]
    public void DefaultPoseIsTodaysCamera(double heading)
    {
        var h = heading * Math.PI / 180;
        var fx = Math.Sin(h);
        var fz = -Math.Cos(h);
        var pose = Default(heading, 0, Deep);
        Near(10 - fx * 4, pose.X);
        Near(3 + 2, pose.Y);
        Near(-7 - fz * 4, pose.Z);
        Near(10 + fx * 2, pose.LookX);
        Near(3 + 1.2, pose.LookY);
        Near(-7 + fz * 2, pose.LookZ);
    }

    [Fact]
    public void YawOffsetTurnsCameraNotHeading()
    {
        Assert.Equal(Default(90, 0, Deep).X, Default(0, 90, Deep).X, Tolerance);
        Assert.Equal(Default(90, 0, Deep).Z, Default(0, 90, Deep).Z, Tolerance);
        Assert.Equal(Default(90, 0, Deep).LookZ, Default(0, 90, Deep).LookZ, Tolerance);
    }

    private static double Gap(CameraPose p) =>
        Math.Sqrt(Math.Pow(p.X - p.LookX, 2) + Math.Pow(p.Y - p.LookY, 2) + Math.Pow(p.Z - p.LookZ, 2));

    [Fact]
    public void LongerDistanceMovesCameraAway()
    {
        var near = CameraRig.Pose(0, 0, 0, 0, 0, 20, 3, Deep, 0.3);
        var far = CameraRig.Pose(0, 0, 0, 0, 0, 20, 8, Deep, 0.3);
        Assert.True(Gap(far) > Gap(near));
    }

    [Fact]
    public void HigherPitchRaisesCamera()
    {
        var low = CameraRig.Pose(0, 0, 0, 0, 0, 10, 5, Deep, 0.3);
        var high = CameraRig.Pose(0, 0, 0, 0, 0, 50, 5, Deep, 0.3);
        Assert.True(high.Y > low.Y);
    }

    [Fact]
    public void CameraIsLiftedAboveGround()
    {
        var free = Default(0, 0, Deep);
        var lifted = Default(0, 0, (_, _) => 50);
        Assert.True(lifted.Y >= 50.3 - Tolerance);
        Assert.Equal(free.LookX, lifted.LookX, Tolerance);
        Assert.Equal(free.LookY, lifted.LookY, Tolerance);
        Assert.Equal(free.LookZ, lifted.LookZ, Tolerance);
    }

    [Fact]
    public void LiftLeavesCameraXAndZUnchanged()
    {
        var free = Default(30, 10, Deep);
        var lifted = Default(30, 10, (_, _) => 50);
        Assert.Equal(free.X, lifted.X, Tolerance);
        Assert.Equal(free.Z, lifted.Z, Tolerance);
    }

    [Fact]
    public void GroundIsAskedAtTheCamerasOwnPlaceNotTheFeet()
    {
        var asked = new List<(double X, double Z)>();
        var pose = Default(30, 10, (x, z) =>
        {
            asked.Add((x, z));
            return -100;
        });
        var only = Assert.Single(asked);
        Assert.NotEqual((10.0, -7.0), only);
        Near(pose.X, only.X);
        Near(pose.Z, only.Z);
    }

    [Fact]
    public void GroundHighOnlyUnderTheCameraLiftsIt()
    {
        var expected = Default(0, 0, Deep);
        var pose = Default(0, 0, (x, z) => Math.Abs(x - expected.X) < 0.01 && Math.Abs(z - expected.Z) < 0.01 ? 50 : -100);
        Assert.True(pose.Y >= 50.3 - Tolerance);
    }

    [Fact]
    public void CameraAboveGroundIsNotMoved()
    {
        var pose = Default(30, 10, Deep);
        Near(3 + CameraRig.DefaultDistanceMetres * Math.Sin(CameraRig.DefaultPitchDegrees * Math.PI / 180), pose.Y);
    }

    [Theory]
    [InlineData(-5, -1)]
    [InlineData(-1, -1)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(5, 1)]
    public void ClampHoldsAtLimits(double value, double expected) =>
        Assert.Equal(expected, CameraRig.Clamp(value, -1, 1), Tolerance);

    [Theory]
    [InlineData(30, 0.05, 12)]
    [InlineData(30, 1, 0)]
    [InlineData(-30, 0.05, -12)]
    [InlineData(-30, 1, 0)]
    public void ReturnTowardZeroStopsAtZero(double from, double seconds, double expected) =>
        Assert.Equal(expected, CameraRig.ReturnTowardZero(from, 360, seconds), Tolerance);
}
