namespace Gametest.Logic.Tests;

public class CoarseMapTests
{
    // Baked per test, not held in a static field: Stryker runs many mutants in one test process, and a map baked
    // once would hide every mutant after the first.
    private readonly CoarseMap smallWorld = CoarseMap.Bake(PlanetBase.SmallWorld);

    private static readonly int[] RowsInTheNorthHalf = [250, 300, 375, 450, 500];

    private static int IndexOf(int cm) => (cm + CoarseMap.HalfSizeCm) / CoarseMap.StepCm;

    private static int CoordinateOf(int index) => (index * CoarseMap.StepCm) - CoarseMap.HalfSizeCm;

    [Fact]
    public void TheSmallWorldHasSeedOne() => Assert.Equal(1, PlanetBase.SmallWorld.Seed);

    [Fact]
    public void MapHas501By501Points()
    {
        Assert.Equal(800, CoarseMap.StepCm);
        Assert.Equal(200_000, CoarseMap.HalfSizeCm);
        Assert.Equal(501, CoarseMap.Points);
        _ = smallWorld.HeightAtGridCm(0, 0);
        _ = smallWorld.HeightAtGridCm(500, 500);
        _ = smallWorld.HeightAtGridCm(0, 500);
        _ = smallWorld.HeightAtGridCm(500, 0);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(501, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 501)]
    public void IndicesOutsideTheMapThrow(int i, int j) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => smallWorld.HeightAtGridCm(i, j));

    [Fact]
    public void SameSeedSameMap()
    {
        var again = CoarseMap.Bake(PlanetBase.SmallWorld);
        for (var i = 0; i < CoarseMap.Points; i++)
        {
            for (var j = 0; j < CoarseMap.Points; j++)
            {
                Assert.Equal(smallWorld.HeightAtGridCm(i, j), again.HeightAtGridCm(i, j));
            }
        }
    }

    [Fact]
    public void OtherSeedOtherMap()
    {
        var other = CoarseMap.Bake(new PlanetBase(2));
        var differ = 0;
        for (var i = 0; i < CoarseMap.Points; i++)
        {
            for (var j = 0; j < CoarseMap.Points; j++)
            {
                if (smallWorld.HeightAtGridCm(i, j) != other.HeightAtGridCm(i, j))
                {
                    differ++;
                }
            }
        }

        Assert.True(differ > CoarseMap.Points * CoarseMap.Points / 2, $"only {differ} points differ");
    }

    [Fact]
    public void RidgeCrestStandsBetween180And220Metres()
    {
        var i = IndexOf(120_000);
        var highest = Enumerable.Range(0, CoarseMap.Points).Max(j => smallWorld.HeightAtGridCm(i, j));
        Assert.InRange(highest, 18_000, 22_000);
    }

    [Fact]
    public void RidgeCrestIsTheHighestAcrossTheEastHalf()
    {
        var crest = IndexOf(120_000);
        for (var j = 0; j < CoarseMap.Points; j += 50)
        {
            var top = smallWorld.HeightAtGridCm(crest, j);
            Assert.True(top > smallWorld.HeightAtGridCm(IndexOf(60_000), j), $"west of the crest at j={j}");
            Assert.True(top > smallWorld.HeightAtGridCm(IndexOf(180_000), j), $"east of the crest at j={j}");
        }
    }

    [Fact]
    public void ValleyFloorLiesBetween20And40Metres()
    {
        // The north half of the column is well outside the fjord's arm, which comes in from the south-west.
        var i = IndexOf(-120_000);
        var lowest = Enumerable.Range(IndexOf(0), CoarseMap.Points - IndexOf(0))
            .Min(j => smallWorld.HeightAtGridCm(i, j));
        Assert.InRange(lowest, 2_000, 4_000);
    }

    [Fact]
    public void ValleyFloorIsTheLowestAcrossTheWestHalf()
    {
        var floor = IndexOf(-120_000);
        for (var j = IndexOf(0); j < CoarseMap.Points; j += 50)
        {
            var bottom = smallWorld.HeightAtGridCm(floor, j);
            Assert.True(bottom < smallWorld.HeightAtGridCm(IndexOf(-60_000), j), $"east of the floor at j={j}");
            Assert.True(bottom < smallWorld.HeightAtGridCm(IndexOf(-180_000), j), $"west of the floor at j={j}");
        }
    }

    [Fact]
    public void FjordArmIsWaterInTheSouthWestCorner()
    {
        const long radius = 30_000;
        var checkedPoints = 0;
        for (var i = 0; i < CoarseMap.Points; i++)
        {
            for (var j = 0; j < CoarseMap.Points; j++)
            {
                long dx = CoordinateOf(i) + CoarseMap.HalfSizeCm;
                long dz = CoordinateOf(j) + CoarseMap.HalfSizeCm;
                if ((dx * dx) + (dz * dz) <= radius * radius)
                {
                    checkedPoints++;
                    Assert.True(smallWorld.HeightAtGridCm(i, j) <= 0, $"dry at i={i} j={j}");
                }
            }
        }

        Assert.True(checkedPoints > 1000, $"only {checkedPoints} points checked");
    }

    [Fact]
    public void TheNorthEastCornerIsDry() =>
        Assert.True(smallWorld.HeightAtGridCm(CoarseMap.Points - 1, CoarseMap.Points - 1) > 0);

    [Fact]
    public void TheBorderLiesOnThePlainBetweenValleyAndRidge()
    {
        var border = IndexOf(0);
        for (var j = 0; j < CoarseMap.Points; j += 50)
        {
            Assert.Equal(CoarseMap.PlainCm, smallWorld.HeightAtGridCm(border, j));
        }
    }

    [Theory]
    [InlineData(400, 0, 19_040)]
    [InlineData(400, 125, 20_148)]
    [InlineData(400, 500, 19_674)]
    [InlineData(100, 250, 3_023)]
    [InlineData(100, 375, 2_991)]
    [InlineData(100, 500, 3_304)]
    [InlineData(0, 0, -4_130)]
    public void TheSmallWorldKeepsItsKnownHeights(int i, int j, int heightCm) =>
        Assert.Equal(heightCm, smallWorld.HeightAtGridCm(i, j));

    [Fact]
    public void TheCrestRisesAndFallsAlongItsLength()
    {
        var crest = Enumerable.Range(0, CoarseMap.Points).Select(j => smallWorld.HeightAtGridCm(IndexOf(120_000), j))
            .ToList();
        Assert.InRange(crest.Min(), 18_500, 19_999);
        Assert.InRange(crest.Max(), 20_001, 21_500);
    }

    [Fact]
    public void TheRidgeSlopesFallEvenlyToThePlain()
    {
        foreach (var j in RowsInTheNorthHalf)
        {
            var full = smallWorld.HeightAtGridCm(IndexOf(120_000), j) - CoarseMap.PlainCm;
            Assert.Equal(CoarseMap.PlainCm + (full / 2), smallWorld.HeightAtGridCm(IndexOf(60_000), j));
            Assert.Equal(CoarseMap.PlainCm + (full / 2), smallWorld.HeightAtGridCm(IndexOf(180_000), j));
            Assert.Equal(CoarseMap.PlainCm + (full / 3), smallWorld.HeightAtGridCm(IndexOf(200_000), j));
        }
    }

    [Fact]
    public void TheValleySlopesRiseEvenlyToThePlain()
    {
        foreach (var j in RowsInTheNorthHalf)
        {
            var full = CoarseMap.PlainCm - smallWorld.HeightAtGridCm(IndexOf(-120_000), j);
            Assert.Equal(CoarseMap.PlainCm - (full / 2), smallWorld.HeightAtGridCm(IndexOf(-60_000), j));
            Assert.Equal(CoarseMap.PlainCm - (full / 2), smallWorld.HeightAtGridCm(IndexOf(-180_000), j));
            Assert.Equal(CoarseMap.PlainCm - (full / 3), smallWorld.HeightAtGridCm(IndexOf(-200_000), j));
        }
    }

    [Fact]
    public void TheFjordDeepensTowardsItsMiddleLineAndItsShoreRisesToTheLand()
    {
        var water = 0;
        var shore = 0;
        var land = 0;
        for (var i = 0; i <= IndexOf(0); i += 2)
        {
            for (var j = 0; j <= IndexOf(0); j += 2)
            {
                var height = smallWorld.HeightAtGridCm(i, j);
                var distance = DistanceToFjordLineCm(CoordinateOf(i), CoordinateOf(j));
                if (distance < 44_990)
                {
                    water++;
                    Assert.InRange(height, -100 - ((45_000 - distance) / 10) - 2, -100 - ((45_000 - distance) / 10) + 2);
                }
                else if (distance > 45_010 && distance < 64_990)
                {
                    // The land behind the shore lies between the valley's lowest floor and the plain.
                    shore++;
                    var risen = (distance - 45_000) / 20_000;
                    Assert.InRange(height, (2_200 * risen) - 2, (CoarseMap.PlainCm * risen) + 2);
                }
                else if (distance > 65_010)
                {
                    land++;
                    Assert.InRange(height, 2_200, CoarseMap.PlainCm);
                }
            }
        }

        Assert.True(water > 1000 && shore > 1000 && land > 1000, $"water {water}, shore {shore}, land {land}");
    }

    /// <summary>The fjord's middle line, worked out here in floating point as a check on the map's integers.</summary>
    private static double DistanceToFjordLineCm(double x, double z)
    {
        const double startX = -240_000;
        const double startZ = -240_000;
        const double lineX = -130_000 - startX;
        const double lineZ = -110_000 - startZ;
        var along = Math.Clamp((((x - startX) * lineX) + ((z - startZ) * lineZ)) / ((lineX * lineX) + (lineZ * lineZ)), 0, 1);
        var dx = x - startX - (lineX * along);
        var dz = z - startZ - (lineZ * along);
        return Math.Sqrt((dx * dx) + (dz * dz));
    }
}
