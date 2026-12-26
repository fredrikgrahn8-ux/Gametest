namespace Gametest.Generators.Tests;

/// <summary>Where the plain or a hill hides the sun nobody has it, and where nothing does everybody has.</summary>
public class LandHorizonTests
{
    private static readonly LandGround Land = LandGroundTests.World;
    private static readonly LandHorizon Horizon = new(Land);

    /// <summary>The silo, the buoys west and east of it, the outpost, the high grass, and two places where people have stood with light under their knees.</summary>
    public static TheoryData<double, double> Places => new() { { -1100, 0 }, { -1200, 0 }, { 1180, 0 }, { -1850, 330 }, { -1100, -350 }, { -1090, -8 }, { -1300, 90 }, { -300, 500 } };

    [Theory]
    [MemberData(nameof(Places))]
    public void TheSunIsLostWhereTheRayToItMeetsTheLand(double x, double z)
    {
        // West, where it goes down: how high the land stands there, looked at step by step.
        foreach (var way in new[] { 262.0, 266, 270 })
        {
            var (east, north) = (Math.Sin(way * Math.PI / 180), Math.Cos(way * Math.PI / 180));
            var here = Land.Drawn(x, z).Height;
            var stands = double.NegativeInfinity;
            for (var far = 100.0; x + (east * far) > Land.Middle - Land.Half + Land.Step; far += 2)
            {
                stands = Math.Max(stands, (Land.Drawn(x + (east * far), z + (north * far)).Height - here) / far);
            }

            Assert.Equal(1, Left(stands + HighlandShade.Soft), 0.12);
            Assert.InRange(Left(stands), 0.2, 0.85);
            Assert.Equal(0, Left(stands - HighlandShade.Soft), 0.12);

            double Left(double rises)
            {
                var length = Math.Sqrt(1 + (rises * rises));
                return Horizon.Leave(x, z, east / length, rises / length, north / length);
            }
        }
    }

    [Fact]
    public void ItIsLeftSoftlyAndNothingJumpsWhenOneWalks()
    {
        const double up = 0.03;
        var level = Math.Sqrt(1 - (up * up));
        double? last = null;
        for (var x = -1_500.0; x < -900; x += 0.5)
        {
            var left = Horizon.Leave(x, 40, -level, up, 0);
            Assert.InRange(left - (last ?? left), -0.08, 0.08);
            last = left;
        }

        last = null;
        for (var degrees = 6.0; degrees > -1; degrees -= 0.05)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var left = Horizon.Leave(-1_100, 0, -cos, sin, 0);
            Assert.InRange(left - (last ?? 1), -0.05, 1e-9);
            last = left;
        }

        Assert.Equal(0, last!.Value, 1e-9);
    }

    /// <summary>What stands near is in the shadow map: there it has an edge, and the sun itself is not to be weakened by it.</summary>
    [Fact]
    public void WhatStandsNearIsLeftToTheShadowMap()
    {
        // West of the buoy a ridge thirty metres off hides the sun long before the plain does.
        var up = Math.Sin(4 * Math.PI / 180);
        Assert.True((Land.Drawn(-1_231, -1).Height - Land.Drawn(-1_201, -1).Height) / 30 > Math.Tan(4 * Math.PI / 180));
        Assert.InRange(Horizon.Leave(-1_201, -1, -Math.Sqrt(1 - (up * up)), up, 0), 0.5, 1);
        // Straight up nothing stands.
        Assert.Equal(1, Horizon.Leave(-1_201, -1, 0, 1, 0));
    }

    /// <summary>
    /// The ground has the sun from its own map, and a person has it from here. A person is not darker than what they stand on; and where they are left with more, it is in the lee of something near, which casts its shadow
    /// on them in the shadow map.
    /// </summary>
    [Fact]
    public void APersonHasAsMuchOfTheSunAsTheGroundThatTheyStandOn()
    {
        var map = Land.Hills();
        var metres = 2 * Land.Half / map.Points;
        var (less, much, all) = (0, 0, 0);
        foreach (var degrees in new[] { 5.0, 3.5, 2.5, 1.5, 0.8, 0.2 })
        {
            var (up, level) = Math.SinCos(degrees * Math.PI / 180);
            var (north, east) = Math.SinCos(-6 * Math.PI / 180);
            var shade = map.Towards(-east * level, up, north * level);
            for (var row = 40; row < map.Points - 40; row += 37)
            {
                for (var column = 40; column < map.Points - 40; column += 37)
                {
                    var (x, z) = (Land.Middle - Land.Half + ((column + 0.5) * metres), Land.Middle - Land.Half + ((row + 0.5) * metres));
                    var ground = shade[(row * map.Points) + column] / 255.0;
                    var person = Horizon.Leave(x, z, -east * level, up, north * level);
                    all++;
                    less += person < ground - 0.15 ? 1 : 0;
                    much += person > ground + 0.5 ? 1 : 0;
                }
            }
        }

        Assert.True(less < 0.02 * all, $"darker than the ground in {less} of {all}");
        Assert.True(much < 0.1 * all, $"lit where the ground is not in {much} of {all}");
    }

    /// <summary>At the places where people meet, minute by minute while the sun goes down.</summary>
    [Theory]
    [InlineData(-1_100, 0)]
    [InlineData(1_180, 0)]
    [InlineData(-300, 500)]
    public void ItGoesOutTogetherWithTheGround(double x, double z)
    {
        var map = Land.Hills();
        var metres = 2 * Land.Half / map.Points;
        var at = ((int)((z - Land.Middle + Land.Half) / metres) * map.Points) + (int)((x - Land.Middle + Land.Half) / metres);
        for (var degrees = 6.0; degrees > -0.5; degrees -= 0.25)
        {
            var (up, level) = Math.SinCos(degrees * Math.PI / 180);
            Assert.Equal(map.Towards(-level, up, 0)[at] / 255.0, Horizon.Leave(x, z, -level, up, 0), 0.2);
        }
    }
}
