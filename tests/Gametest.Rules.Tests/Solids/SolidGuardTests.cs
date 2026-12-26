using System.Globalization;
using System.Text.RegularExpressions;
using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Solids;

public class SolidGuardTests
{
    private static readonly Obstacle[] Box = [new(-150, -150, 150, 150)];

    private static void At((double X, double Z) expected, (double X, double Z) actual)
    {
        Assert.Equal(expected.X, actual.X, 6);
        Assert.Equal(expected.Z, actual.Z, 6);
    }

    [Fact]
    public void ABodyBesideEverySolidGoesWhereItWould() =>
        At((-181, 40), SolidGuard.Keep(Box, -190, 0, -181, 40));

    [Fact]
    public void WithNoSolidItGoesAnywhere() =>
        At((10, 0), SolidGuard.Keep([], -190, 0, 10, 0));

    [Fact]
    public void AgainstTheSideItSlidesAlong() =>
        At((-182, 8), SolidGuard.Keep(Box, -182, 0, -175, 8));

    [Fact]
    public void AgainstTheOtherSideToo() =>
        At((8, 182), SolidGuard.Keep(Box, 0, 182, 8, 175));

    [Fact]
    public void StraightAtTheSideItStops() =>
        At((-182, 0), SolidGuard.Keep(Box, -182, 0, -175, 0));

    [Fact]
    public void InsideTheSolidItWalksOutAnyWay()
    {
        At((-100, 5), SolidGuard.Keep(Box, 0, 0, -100, 5));
        At((-160, 5), SolidGuard.Keep(Box, -149, 0, -160, 5));
    }

    [Fact]
    public void NearerThanItsRadiusItGoesAlongAndAwayButNotNearer()
    {
        At((-165, 5), SolidGuard.Keep(Box, -165, 0, -165, 5));
        At((-170, 0), SolidGuard.Keep(Box, -165, 0, -170, 0));
        At((-165, 5), SolidGuard.Keep(Box, -165, 0, -160, 5));
        At((-165, 0), SolidGuard.Keep(Box, -165, 0, 0, 0));
    }

    [Fact]
    public void ALongStepDoesNotGoThrough() =>
        At((-200, 0), SolidGuard.Keep(Box, -200, 0, 200, 0));

    // A runner round all four corners: sixty frames a second, a state sent every fourth, one in three of them lost. The
    // server never refuses the line between two states it got, and the body is never stopped.
    [Theory]
    [InlineData(150)]
    [InlineData(500)]
    [InlineData(800)]
    public void AWalkRoundTheSiloIsNeverRefusedByTheServersCheck(int cmPerSecond)
    {
        Obstacle[] silo = [Silo.Solid];
        var step = cmPerSecond / 60.0;
        var (x, z) = (Silo.XCm - 400.0, Silo.ZCm - 100.0);
        var got = ((int)x, (int)z);
        (double X, double Z)[] goals = [(Silo.XCm - 170, Silo.ZCm + 240), (Silo.XCm + 240, Silo.ZCm + 170), (Silo.XCm + 170, Silo.ZCm - 240), (Silo.XCm - 240, Silo.ZCm - 170)];
        var frame = 0;
        foreach (var goal in goals)
        {
            for (var tries = 0; Math.Max(Math.Abs(goal.X - x), Math.Abs(goal.Z - z)) > 60; tries++)
            {
                Assert.True(tries < 60 * 20, "the body does not get round");
                var far = Math.Sqrt(((goal.X - x) * (goal.X - x)) + ((goal.Z - z) * (goal.Z - z)));
                var (nextX, nextZ) = SolidGuard.Keep(silo, x, z, x + ((goal.X - x) / far * step), z + ((goal.Z - z) / far * step));
                Assert.True(Math.Abs(nextX - x) + Math.Abs(nextZ - z) > step / 20, "the body stands still");
                (x, z) = (nextX, nextZ);
                if (++frame % 4 == 0 && frame % 12 != 0)
                {
                    var now = ((int)Math.Round(x), (int)Math.Round(z));
                    Assert.True(StepGuard.Allows(Ground.SmallWorld, got.Item1, got.Item2, now.Item1, now.Item2, silo));
                    got = now;
                }
            }
        }
    }

    [Fact]
    public void TheClientsLineStopsAtTheSilo()
    {
        Obstacle[] silo = [Silo.Solid];
        Assert.False(StepGuard.Allows(Ground.SmallWorld, Silo.XCm - 200, Silo.ZCm, Silo.XCm - 100, Silo.ZCm, silo));
        Assert.True(StepGuard.Allows(Ground.SmallWorld, Silo.XCm - 200, Silo.ZCm, Silo.XCm - 100, Silo.ZCm, []));
        Assert.True(StepGuard.Allows(Ground.SmallWorld, Silo.XCm - 200, Silo.ZCm, Silo.XCm - 180, Silo.ZCm, silo));
    }

    [Fact]
    public void TheRadiusIsTheBodysInTheScene()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        var scene = File.ReadAllText(Path.Combine(dir.FullName, "client", "Match.tscn"));
        var radius = Regex.Match(scene, @"CapsuleShape3D"" id=""capsule""\]\s*radius = ([0-9.]+)").Groups[1].Value;
        Assert.Equal(SolidGuard.BodyRadiusCm, 100 * double.Parse(radius, CultureInfo.InvariantCulture), 6);
    }

    [Fact]
    public void NullSolidsAreRefused() =>
        Assert.Throws<ArgumentNullException>(() => SolidGuard.Keep(null!, 0, 0, 0, 0));
}
