using System.Buffers.Binary;
using System.Security.Cryptography;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class HighlandGroundTests
{
    private const double Eye = 1.65;
    private static readonly HighlandGround Ground = new(HighlandGround.TrialSeed);

    /// <summary>The heights every 7 m of the place and every 400 m of what is far, in millimetres.</summary>
    private static int[] Heights(HighlandGround ground) =>
    [
        .. from x in Enumerable.Range(-12, 25) from z in Enumerable.Range(-12, 25) select ground.HeightMm(x * 7_000, z * 7_000),
        .. from x in Enumerable.Range(-12, 25) from z in Enumerable.Range(-12, 25) select ground.HeightMm(x * 400_000, z * 400_000),
    ];

    [Fact]
    public void TheSameSeedGivesTheSameGroundOnEveryMachine()
    {
        var bytes = new byte[2 * 625 * 4];
        foreach (var (height, i) in Heights(new HighlandGround(HighlandGround.TrialSeed)).Select((h, i) => (h, i)))
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4 * i), height);
        }

        Assert.Equal("7FCA450AB9F9F902", Convert.ToHexString(SHA256.HashData(bytes))[..16]);
    }

    [Fact]
    public void AnotherSeedGivesAnotherGround()
    {
        var other = Heights(new HighlandGround(HighlandGround.TrialSeed + 1));
        Assert.True(Heights(Ground).Zip(other).Count(p => p.First != p.Second) > 1000);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(77)]
    public void TheSiloStandsOnFlatGround(int seed)
    {
        var ground = new HighlandGround(seed);
        var under = from x in Enumerable.Range(-8, 17) from z in Enumerable.Range(-8, 17) select ground.HeightMm(x * 200, z * 200);
        Assert.All(under, h => Assert.InRange(h, -5, 5));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(77)]
    public void ThePathIsNoSteeperThanTheGameLetsOneWalk(int seed)
    {
        var ground = new HighlandGround(seed);
        // A path for a person who carries something: well under what the rule bears.
        const int mostCm = Gametest.Logic.Ground.SteepestRiseCm * 6 / 10;
        for (var i = 0; i <= 400; i++)
        {
            var (x, z) = HighlandPath.At(i / 400.0);
            for (var turn = 0; turn < 8; turn++)
            {
                var (sin, cos) = Math.SinCos(turn * Math.PI / 4);
                const double run = Gametest.Logic.Ground.SlopeRunCm / 100.0;
                Assert.InRange(100 * (ground.Height(x + run * sin, z + run * cos) - ground.Height(x, z)), -mostCm, mostCm);
            }
        }
    }

    [Fact]
    public void ThePathGoesFromBehindTheRiseToTheHatch()
    {
        var (fromX, fromZ) = HighlandPath.At(0);
        var (toX, toZ) = HighlandPath.At(1);
        Assert.InRange(Math.Sqrt(fromX * fromX + fromZ * fromZ), 40, 75);
        Assert.InRange(Math.Sqrt(toX * toX + toZ * toZ), 2.6, 5);
        var steps = Enumerable.Range(0, 200).Select(i => (A: HighlandPath.At(i / 200.0), B: HighlandPath.At((i + 1) / 200.0)));
        Assert.All(steps, s => Assert.InRange(Math.Sqrt(Math.Pow(s.A.X - s.B.X, 2) + Math.Pow(s.A.Z - s.B.Z, 2)), 0.15, 0.6));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OneComesOverTheRiseAndThenSeesTheSiloBelow(int seed)
    {
        var ground = new HighlandGround(seed);
        // The hatch is as high as a person's chest, and the top of the silo is seen before.
        Assert.False(Sees(ground, HighlandPath.At(0), 1.2));
        Assert.True(Sees(ground, HighlandPath.At(HighlandPath.TopOfRise), 1.2));
        var (x, z) = HighlandPath.At(HighlandPath.TopOfRise);
        Assert.InRange(ground.Height(x, z), 3.5, 8);

        static bool Sees(HighlandGround ground, (double X, double Z) from, double high)
        {
            var eye = ground.Height(from.X, from.Z) + Eye;
            return Enumerable.Range(1, 199).Select(i => i / 200.0).All(s => ground.Height(from.X * (1 - s), from.Z * (1 - s)) < eye + s * (high - eye));
        }
    }

    [Fact]
    public void TheHorizonIsAPlaceAndNoRuler()
    {
        var (x, z) = HighlandPath.At(HighlandPath.TopOfRise);
        var eye = Ground.Height(x, z) + 2.5;
        var angles = Enumerable.Range(0, 180).Select(i =>
        {
            var (sin, cos) = Math.SinCos(i * Math.PI / 90);
            var highest = double.NegativeInfinity;
            for (var r = 80.0; r < HighlandGround.EndMetres; r *= 1.02)
            {
                highest = Math.Max(highest, (Ground.Height(x + r * sin, z + r * cos) - eye) / r);
            }

            return Math.Atan(highest) * 180 / Math.PI;
        }).ToArray();
        // Ridges stand over the eye nearly all round, nowhere as a wall, and high and low.
        Assert.True(angles.Count(a => a > 0.5) > 150);
        Assert.All(angles, a => Assert.InRange(a, -1, 16));
        Assert.True(angles.Max() - angles.Min() > 5);
    }

    [Fact]
    public void RedRockBreaksThroughOnOneSideOnly()
    {
        var steep = (from x in Enumerable.Range(-70, 141) from z in Enumerable.Range(-70, 141) where HighlandGround.RedRock(x, z) > 0.2 select (x, z)).ToArray();
        Assert.NotEmpty(steep);
        // To the left of the silo for one who comes over the rise, and well away from the path.
        Assert.All(steep, p => Assert.InRange(Math.Atan2(p.x, p.z) * 180 / Math.PI, -14, 120));
        Assert.All(steep, p => Assert.InRange(Math.Sqrt(p.x * p.x + p.z * p.z), 20, 100));
        Assert.True(steep.Max(p => Rise(p.x, p.z)) > 1);

        static double Rise(int x, int z) => Math.Max(Math.Abs(Ground.Height(x + 1, z) - Ground.Height(x, z)), Math.Abs(Ground.Height(x, z + 1) - Ground.Height(x, z)));
    }

    [Fact]
    public void TheTarnFillsItsHollowAndNoMore()
    {
        var (tarnX, tarnZ, halfLong, halfBroad) = HighlandWay.Tarn;
        // From its middle outwards, all round: under water first, then the shore, and from there on dry ground.
        for (var turn = 0; turn < 36; turn++)
        {
            var (sin, cos) = Math.SinCos(turn * Math.PI / 18);
            double Deep(double share) => Ground.TarnLevel - Ground.Height(tarnX + (share * halfBroad * sin), tarnZ + (share * halfLong * cos));
            Assert.InRange(Deep(0), 0.35, 1);
            Assert.True(Deep(0.6) > 0.1);
            // As far out as the sheet of water goes, its corners too.
            var end = 1.6 / Math.Max(Math.Abs(sin), Math.Abs(cos));
            Assert.All(Enumerable.Range(29, 17).Select(i => i * 0.05).Where(s => s < end), s => Assert.True(Deep(s) < -0.15, $"no shore at {10 * turn} degrees"));
            Assert.InRange(Deep(1), -0.3, 0.3);
        }
    }

    [Fact]
    public void ItIsReadOnSeveralThreadsAtOnce()
    {
        var one = Heights(Ground);
        var results = new int[8][];
        Parallel.For(0, results.Length, i => results[i] = Heights(Ground));
        Assert.All(results, r => Assert.Equal(one, r));
    }
}
