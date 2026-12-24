using System.Numerics;
using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class CameraPictureTests
{
    // From two metres up and four back, level ahead; the picture is as high as the way to what is seen, twice.
    private static readonly CameraPose Level = new(0, 2, 4, 0, 2, -10);

    [Theory]
    [InlineData(0, 2, 0, 0, 0)]
    [InlineData(4, 2, 0, 0.5, 0)]
    [InlineData(-2, 2, 0, -0.25, 0)]
    [InlineData(0, 0, 0, 0, -0.25)]
    [InlineData(4, 4, -4, 0.25, 0.125)]
    public void APlaceIsSoFarFromTheMiddle(float x, float y, float z, double right, double up)
    {
        var at = CameraPicture.Of(Level, new Vector3(x, y, z), 90)!.Value;

        Assert.Equal(right, at.Right, 5);
        Assert.Equal(up, at.Up, 5);
    }

    [Fact]
    public void WhatIsBehindTheCameraOrBesideItIsNowhere()
    {
        Assert.Null(CameraPicture.Of(Level, new Vector3(1, 2, 6), 90));
        Assert.Null(CameraPicture.Of(Level, new Vector3(1, 2, 4), 90));
    }

    [Fact]
    public void OverTheRightShoulderTheFigureIsToTheLeft()
    {
        var chest = new Vector3(0, 1.1f, 0);
        CameraPose Over(double side) => Shoulder.Pose(0, 0, 0, 0, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, side, Shoulder.AtFirst, (_, _) => 0, 0.3);

        Assert.InRange(CameraPicture.Of(Over(1), chest, 75)!.Value.Right, -0.5, -0.1);
        Assert.InRange(CameraPicture.Of(Over(-1), chest, 75)!.Value.Right, 0.1, 0.5);
    }
}
