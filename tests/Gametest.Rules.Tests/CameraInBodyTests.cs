using System.Numerics;
using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class CameraInBodyTests
{
    private static readonly Vector3 Feet = new(10, 3, -5);

    [Theory]
    [InlineData(0, 1.5, false, true)]
    [InlineData(0.4, 1.5, false, true)]
    [InlineData(0.5, 1.5, false, false)]
    [InlineData(0.5, 1.5, true, true)]
    [InlineData(0.6, 1.5, true, false)]
    [InlineData(0, 2.05, false, false)]
    [InlineData(0, 2.05, true, true)]
    [InlineData(0, 2.3, true, false)]
    [InlineData(0, -1, true, false)]
    public void ItIsInWhoStandsThereAndGoesOutALittleLater(float beside, float up, bool was, bool isIn) =>
        Assert.Equal(isIn, CameraInBody.Is(Feet + new Vector3(0.6f * beside, up, 0.8f * beside), Feet, was));

    [Fact]
    public void OverOnesOwnHeadAtAWallItIsNotIn() =>
        Assert.False(CameraInBody.Is(Feet + new Vector3(0, 1.5f + (float)(CameraAtWalls.EnoughMetres / 2), 0), Feet, false));
}
