using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

/// <summary>Where a person is drawn with less.</summary>
public class PersonLevelsTests
{
    // client/CameraSettings.cs: how far one notch of the wheel goes, and how near and far the camera can be.
    private const double StepMetres = 0.5;
    private const double NearestMetres = 2;
    private const double FurthestMetres = 12;

    [Fact]
    public void NoLevelEndsWhereTheCameraStands()
    {
        for (var notches = -5; notches <= 16; notches++)
        {
            var out_ = CameraRig.DefaultDistanceMetres + (notches * StepMetres);
            if (out_ is < NearestMetres or > FurthestMetres)
            {
                continue;
            }

            var pose = CameraRig.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, out_, (_, _) => 0, 0.3);
            var away = Math.Sqrt((pose.X * pose.X) + Math.Pow(pose.Y - PersonLevels.MiddleHeight, 2) + (pose.Z * pose.Z));

            Assert.All([PersonLevels.NearMetres, PersonLevels.MiddleMetres], end => Assert.True(Math.Abs(away - end) > 0.15, $"{away} m is too near {end} m, {notches} notches out"));
        }
    }

    [Fact]
    public void EachLevelBeginsWhereTheOneBeforeItEnds()
    {
        Assert.Equal(PersonLevels.Of(0).To, PersonLevels.Of(1).From);
        Assert.Equal(PersonLevels.Of(1).To, PersonLevels.Of(2).From);
        Assert.Equal(0, PersonLevels.Of(0).From);
        Assert.Equal(0, PersonLevels.Of(2).To);
        Assert.Throws<ArgumentOutOfRangeException>(() => PersonLevels.Of(3));
    }
}
