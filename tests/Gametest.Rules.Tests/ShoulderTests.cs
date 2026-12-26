using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class ShoulderTests
{
    private const double Tolerance = 1e-9;
    private static readonly ShoulderPlace Place = Shoulder.AtFirst;
    private static readonly Func<double, double, double> Deep = (_, _) => -100;

    private static CameraPose At(double side, double heading = 0, double yaw = 0, double pitch = 20, Func<double, double, double>? ground = null, double? usual = null, double? metres = null) =>
        Shoulder.Pose(0, 0, 0, heading, yaw, pitch, usual ?? CameraRig.DefaultDistanceMetres, side, Place with { DistanceMetres = metres ?? Place.DistanceMetres }, ground ?? Deep, 0.3);

    // How far to the side of the body's own line of sight the camera is, for a body that faces along -z.
    private static double Aside(CameraPose p) => Math.Abs(p.X);

    private static (double X, double Y, double Z) Way(CameraPose p)
    {
        var (x, y, z) = (p.LookX - p.X, p.LookY - p.Y, p.LookZ - p.Z);
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        return (x / length, y / length, z / length);
    }

    [Fact]
    public void ItIsOnTheSideThatIsSaid()
    {
        // Facing -z, the right hand is towards +x.
        Assert.Equal(Place.AsideMetres, At(1).X, Tolerance);
        Assert.Equal(-Place.AsideMetres, At(-1).X, Tolerance);
        Assert.True(At(1).Z > 0, "it is behind");
    }

    // The usual camera is zoomed from 2 m to 12.
    [Theory]
    [InlineData(-5, null)]
    [InlineData(20, null)]
    [InlineData(60, null)]
    [InlineData(20, 2.0)]
    [InlineData(20, 12.0)]
    [InlineData(60, 12.0)]
    public void ItLooksTheSameWayAsTheUsualCamera(double pitch, double? metres)
    {
        var usual = Way(CameraRig.Pose(0, 0, 0, 40, 10, pitch, metres ?? CameraRig.DefaultDistanceMetres, Deep, 0));
        var own = Way(At(1, 40, 10, pitch, usual: metres));
        Assert.Equal(usual.X, own.X, Tolerance);
        Assert.Equal(usual.Y, own.Y, Tolerance);
        Assert.Equal(usual.Z, own.Z, Tolerance);
    }

    [Fact]
    public void ItIsNearerThanTheUsualCamera()
    {
        var usual = CameraRig.Pose(0, 0, 0, 0, 0, 20, CameraRig.DefaultDistanceMetres, Deep, 0);
        Assert.True(At(1).Z < usual.Z / 1.5);
    }

    [Fact]
    public void ItIsLiftedOverTheGroundUnderIt() => Assert.Equal(5.3, At(1, ground: (_, _) => 5).Y, Tolerance);

    // The usual camera can be turned round the body with the mouse, and is then farther aside than this one ever is.
    [Theory]
    [InlineData(Shoulder.NearestMetres, 0.4)]
    [InlineData(1.9, 0.5)]
    [InlineData(Shoulder.FarthestMetres, 0.8)]
    public void ItNeverSeesFartherRoundACornerThanTheUsualOneCanBeTurnedTo(double metres, double share)
    {
        var usual = 0.0;
        var own = 0.0;
        for (var yaw = -180; yaw <= 180; yaw += 5)
        {
            usual = Math.Max(usual, Aside(CameraRig.Pose(0, 0, 0, 0, yaw, 20, CameraRig.DefaultDistanceMetres, Deep, 0)));
            own = Math.Max(own, Math.Max(Aside(At(1, 0, yaw, metres: metres)), Aside(At(-1, 0, yaw, metres: metres))));
        }

        Assert.True(own < usual * share, $"{own} against {usual} metres");
    }

    [Fact]
    public void BetweenGoesFromTheOneToTheOther()
    {
        Assert.Equal(At(1), Shoulder.Between(At(1), At(-1), 0));
        Assert.Equal(0, Shoulder.Between(At(1), At(-1), 0.5).X, Tolerance);
        Assert.Equal(At(-1).X, Shoulder.Between(At(1), At(-1), 1).X, Tolerance);
    }

    [Fact]
    public void ATapGoesOverAndBack()
    {
        var key = new ShoulderKey(default);
        Assert.False(key.Look(true, 0));
        Assert.True(key.Look(false, 100));
        Assert.Equal(new ShoulderChoice(true, false), key.Choice);
        key.Look(true, 1_000);
        Assert.True(key.Look(false, 1_100));
        Assert.Equal(new ShoulderChoice(false, false), key.Choice);
    }

    [Fact]
    public void HeldItChangesTheShoulderOnce()
    {
        var key = new ShoulderKey(new ShoulderChoice(true, false));
        key.Look(true, 0);
        Assert.False(key.Look(true, Shoulder.HeldMs - 1));
        Assert.True(key.Look(true, Shoulder.HeldMs));
        Assert.False(key.Look(true, 5_000));
        Assert.False(key.Look(false, 5_100));
        Assert.Equal(new ShoulderChoice(true, true), key.Choice);
    }

    [Fact]
    public void TheShoulderIsRememberedWhileTheUsualCameraIsOn()
    {
        var key = new ShoulderKey(new ShoulderChoice(true, true));
        key.Look(true, 0);
        key.Look(false, 50);
        Assert.Equal(new ShoulderChoice(false, true), key.Choice);
        key.Look(true, 1_000);
        key.Look(true, 1_000 + Shoulder.HeldMs);
        Assert.Equal(new ShoulderChoice(true, true), key.Choice);
    }

    [Fact]
    public void AKeyThatWasLetGoOfElsewhereDoesNothing()
    {
        var key = new ShoulderKey(default);
        key.Look(true, 0);
        key.Forget();
        Assert.False(key.Look(false, 100));
        Assert.Equal(default, key.Choice);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AChoiceIsReadAsItWasWritten(bool isOn, bool isLeft) =>
        Assert.Equal(new ShoulderChoice(isOn, isLeft), ShoulderChoice.Of(new ShoulderChoice(isOn, isLeft).Word));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sideways")]
    public void AnyOtherWordIsTheUsualCamera(string? word) => Assert.Equal(default, ShoulderChoice.Of(word));

    [Fact]
    public void TheKeyIsVAndNoOtherActionHasIt()
    {
        var with = ClientProject.InputActions().Where(a => a.Value.Contains("\"physical_keycode\":86,", StringComparison.Ordinal)).Select(a => a.Key);
        Assert.Equal(["shoulder"], with);
    }
}
