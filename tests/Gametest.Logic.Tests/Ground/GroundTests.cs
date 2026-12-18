namespace Gametest.Logic.Tests;

public class GroundTests
{
    private const int Edge = CoarseMap.HalfSizeCm;

    private static int CoordinateOf(int index) => (index * CoarseMap.StepCm) - CoarseMap.HalfSizeCm;

    /// <summary>A ground over a map given point by point, without fine unevenness.</summary>
    private static Ground Flat(Func<int, int, int> heightAtGridCm) =>
        new(CoarseMap.FromGrid(heightAtGridCm), 1, 0);

    [Fact]
    public void HeightOnAGridPointIsTheMapsPlusDetail()
    {
        var map = CoarseMap.Bake(PlanetBase.SmallWorld);
        var ground = new Ground(map, 1, 0);
        var points = new SplitMix64(7);
        for (var n = 0; n < 200; n++)
        {
            var i = (int)(points.Next() % CoarseMap.Points);
            var j = (int)(points.Next() % CoarseMap.Points);
            Assert.Equal(map.HeightAtGridCm(i, j), ground.HeightCm(CoordinateOf(i), CoordinateOf(j)));
        }

        Assert.Equal(map.HeightAtGridCm(0, 0), ground.HeightCm(-Edge, -Edge));
        Assert.Equal(map.HeightAtGridCm(500, 0), ground.HeightCm(Edge, -Edge));
        Assert.Equal(map.HeightAtGridCm(0, 500), ground.HeightCm(-Edge, Edge));
        Assert.Equal(map.HeightAtGridCm(500, 500), ground.HeightCm(Edge, Edge));
    }

    [Theory]
    [InlineData(1, 2, 3, 4, 3)]
    [InlineData(-1, -2, -3, -4, -3)]
    [InlineData(1, 2, 3, 5, 3)]
    [InlineData(0, 0, 0, 2, 1)]
    [InlineData(0, 0, 0, 1, 0)]
    [InlineData(0, 0, 0, -2, -1)]
    [InlineData(100, 0, 0, 0, 25)]
    public void HeightBetweenGridPointsIsInterpolatedWithIntegers(int sw, int se, int nw, int ne, int middle)
    {
        var ground = Flat((i, j) => (i, j) switch
        {
            (100, 300) => sw,
            (101, 300) => se,
            (100, 301) => nw,
            (101, 301) => ne,
            _ => 0,
        });
        Assert.Equal(middle, ground.HeightCm(CoordinateOf(100) + 400, CoordinateOf(300) + 400));
    }

    [Fact]
    public void HeightAlongAGridLineIsSharedByTheCellsOnBothSides()
    {
        var ground = Flat((i, j) => (i * 37) + (j * j));
        Assert.Equal((100 * 37) + (300 * 300) + 37, ground.HeightCm(CoordinateOf(100) + 800, CoordinateOf(300)));
        Assert.Equal((100 * 37) + 10, ground.HeightCm(CoordinateOf(100) + 200, CoordinateOf(0) + 600));
        Assert.Equal((500 * 37) + (500 * 500), ground.HeightCm(Edge, Edge));
        Assert.Equal((499 * 37) + 9 + (500 * 500), ground.HeightCm(Edge - 600, Edge));
    }

    [Theory]
    [InlineData(-1, 799)]
    [InlineData(-799, 1)]
    [InlineData(-800, 0)]
    [InlineData(-801, 0)]
    [InlineData(0, 800)]
    [InlineData(1, 799)]
    [InlineData(400, 400)]
    [InlineData(-400, 400)]
    public void NegativeCoordinatesUseTheFloorCell(int cm, int heightCm)
    {
        var alongX = Flat((i, _) => i == 250 ? 800 : 0);
        var alongZ = Flat((_, j) => j == 250 ? 800 : 0);
        Assert.Equal(heightCm, alongX.HeightCm(cm, 12_345));
        Assert.Equal(heightCm, alongZ.HeightCm(-12_345, cm));
    }

    [Fact]
    public void NegativeCoordinatesUseTheFloorCellOfAGradient()
    {
        var ground = Flat((i, j) => (i * i) + (j * j * 2));
        Assert.Equal((249 * 249) + 498 + (250 * 250 * 2), ground.HeightCm(-1, 0));
        Assert.Equal((250 * 250) + (249 * 249 * 2) + 997, ground.HeightCm(0, -1));
    }

    [Fact]
    public void AGroundNeedsAMap() => Assert.Throws<ArgumentNullException>(() => new Ground(null!, 1));

    [Theory]
    [InlineData(-200_000, -200_000)]
    [InlineData(-200_000, 200_000)]
    [InlineData(200_000, -200_000)]
    [InlineData(200_000, 200_000)]
    [InlineData(0, 0)]
    public void CornersAndEdgesOfTheSmallWorldAnswer(int xCm, int zCm)
    {
        _ = Ground.SmallWorld.HeightCm(xCm, zCm);
        _ = Ground.SmallWorld.Passable(xCm, zCm);
    }

    [Theory]
    [InlineData(-200_001, 0)]
    [InlineData(200_001, 0)]
    [InlineData(0, -200_001)]
    [InlineData(0, 200_001)]
    [InlineData(int.MinValue, 0)]
    [InlineData(0, int.MaxValue)]
    public void PointsOutsideTheSmallWorldThrow(int xCm, int zCm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ground.SmallWorld.HeightCm(xCm, zCm));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ground.SmallWorld.Passable(xCm, zCm));
    }

    [Fact]
    public void DetailStaysWithinItsAmplitude()
    {
        var map = CoarseMap.Bake(PlanetBase.SmallWorld);
        var ground = new Ground(map, 1);
        var flat = new Ground(map, 1, 0);
        var points = new SplitMix64(11);
        var highest = int.MinValue;
        var lowest = int.MaxValue;
        for (var n = 0; n < 10_000; n++)
        {
            var x = points.NextCoordinateCm();
            var z = points.NextCoordinateCm();
            var detail = ground.HeightCm(x, z) - flat.HeightCm(x, z);
            Assert.InRange(detail, -150, 150);
            highest = Math.Max(highest, detail);
            lowest = Math.Min(lowest, detail);
        }

        // The unevenness is really there, and reaches most of its amplitude both ways.
        Assert.InRange(highest, 100, 150);
        Assert.InRange(lowest, -150, -100);
    }

    [Fact]
    public void DetailIsRoundedToTheNearestCentimetre()
    {
        var map = CoarseMap.FromGrid((_, _) => 5_000);
        var tenfold = new Ground(map, 1, 1_500);
        var ground = new Ground(map, 1, 150);
        var points = new SplitMix64(13);
        for (var n = 0; n < 1_000; n++)
        {
            var x = points.NextCoordinateCm();
            var z = points.NextCoordinateCm();
            var fine = tenfold.HeightCm(x, z) - 5_000;
            Assert.InRange((ground.HeightCm(x, z) - 5_000) * 10, fine - 6, fine + 6);
        }
    }

    [Fact]
    public void SamePointSameAnswerInAnyOrder()
    {
        var ground = new Ground(CoarseMap.Bake(PlanetBase.SmallWorld), 1);
        var points = new SplitMix64(17);
        var asked = Enumerable.Range(0, 500).Select(_ => (X: points.NextCoordinateCm(), Z: points.NextCoordinateCm()))
            .ToList();
        var first = asked.Select(p => (ground.HeightCm(p.X, p.Z), ground.Passable(p.X, p.Z))).ToList();
        var backwards = Enumerable.Reverse(asked).Select(p => (ground.HeightCm(p.X, p.Z), ground.Passable(p.X, p.Z)))
            .Reverse().ToList();
        Assert.Equal(first, backwards);
        Assert.Equal(first, asked.Select(p => (Ground.SmallWorld.HeightCm(p.X, p.Z), Ground.SmallWorld.Passable(p.X, p.Z))));
    }

    [Fact]
    public void OtherSeedOtherDetail()
    {
        var map = CoarseMap.FromGrid((_, _) => 5_000);
        var one = new Ground(map, 1);
        var two = new Ground(map, 2);
        var points = new SplitMix64(19);
        var differ = 0;
        for (var n = 0; n < 100; n++)
        {
            var x = points.NextCoordinateCm();
            var z = points.NextCoordinateCm();
            if (one.HeightCm(x, z) != two.HeightCm(x, z))
            {
                differ++;
            }
        }

        Assert.True(differ > 50, $"only {differ} of 100 differ");
    }

    [Theory]
    [InlineData(12_345, -6_789)]
    [InlineData(-199_950, -200_000)]
    [InlineData(200_000, 200_000)]
    [InlineData(199_950, 199_950)]
    public void SlopeOfExactly45DegreesIsPassable(int xCm, int zCm)
    {
        Assert.True(Flat((i, _) => 1_000 + (i * 800)).Passable(xCm, zCm), "rising along x");
        Assert.True(Flat((i, _) => 1_000 + ((500 - i) * 800)).Passable(xCm, zCm), "falling along x");
        Assert.True(Flat((_, j) => 1_000 + (j * 800)).Passable(xCm, zCm), "rising along z");
        Assert.True(Flat((_, j) => 1_000 + ((500 - j) * 800)).Passable(xCm, zCm), "falling along z");
        Assert.True(Flat((i, j) => 1_000 + ((i + j) * 800)).Passable(xCm, zCm), "rising along both");
    }

    [Theory]
    [InlineData(12_345, -6_789)]
    [InlineData(-199_950, -200_000)]
    [InlineData(200_000, 200_000)]
    [InlineData(199_950, 199_950)]
    public void SlopeJustOver45IsNot(int xCm, int zCm)
    {
        Assert.False(Flat((i, _) => 1_000 + (i * 808)).Passable(xCm, zCm), "rising along x");
        Assert.False(Flat((i, _) => 1_000 + ((500 - i) * 808)).Passable(xCm, zCm), "falling along x");
        Assert.False(Flat((_, j) => 1_000 + (j * 808)).Passable(xCm, zCm), "rising along z");
        Assert.False(Flat((_, j) => 1_000 + ((500 - j) * 808)).Passable(xCm, zCm), "falling along z");
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(-5_000, false)]
    [InlineData(1, true)]
    public void WaterIsNotPassableOnFoot(int heightCm, bool passable) =>
        Assert.Equal(passable, Flat((_, _) => heightCm).Passable(1_234, -5_678));

    [Fact]
    public void TheFjordArmIsWaterAndNotPassable()
    {
        // 150 m from the south-west corner, well inside the arm: deeper than the unevenness reaches.
        Assert.True(Ground.SmallWorld.HeightCm(-185_000, -185_000) < -150);
        Assert.False(Ground.SmallWorld.Passable(-185_000, -185_000));
    }

    [Fact]
    public void MostOfTheDryGroundIsPassable()
    {
        var points = new SplitMix64(23);
        var dry = 0;
        var passable = 0;
        for (var n = 0; n < 2_000; n++)
        {
            var x = points.NextCoordinateCm();
            var z = points.NextCoordinateCm();
            if (Ground.SmallWorld.HeightCm(x, z) > 0)
            {
                dry++;
                passable += Ground.SmallWorld.Passable(x, z) ? 1 : 0;
            }
        }

        Assert.True(passable * 10 > dry * 9, $"{passable} of {dry} dry points passable");
    }
}
