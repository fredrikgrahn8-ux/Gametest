namespace Gametest.Logic.Tests;

public class GroundSamplesTests
{
    private static readonly Ground Shared = Ground.SmallWorld;

    [Fact]
    public void SizesAreFortyHundredAndOneTwentySixSixtySevenAndSeventeenForty()
    {
        Assert.Equal(4001, GroundSamples.SizeFor(100));
        Assert.Equal(2667, GroundSamples.SizeFor(150));
        Assert.Equal(1740, GroundSamples.SizeFor(230));
        Assert.Equal([100, 150, 230], GroundSamples.Spacings);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(150)]
    [InlineData(230)]
    public void EverySampleIsTheGroundsHeightAtItsPoint(int spacing)
    {
        // Baked here so every mutant in the sampler meets a ground of its own.
        var ground = new Ground(CoarseMap.Bake(PlanetBase.SmallWorld), PlanetBase.SmallWorld.Seed);
        var heights = GroundSamples.HeightsCm(ground, spacing);
        var size = GroundSamples.SizeFor(spacing);
        Assert.Equal(size * size, heights.Length);

        var random = new SplitMix64(0x5EED + (ulong)spacing);
        var checkedCount = 0;
        void Check(int i, int j)
        {
            Assert.Equal(ground.HeightCm(-200000 + (i * spacing), -200000 + (j * spacing)), heights[(j * size) + i]);
            checkedCount++;
        }

        Check(0, 0);
        Check(size - 1, 0);
        Check(0, size - 1);
        Check(size - 1, size - 1);
        Check(1, 0);
        Check(0, 1);
        for (var n = 0; n < 50; n++)
        {
            Check((int)(random.Next() % (ulong)size), (int)(random.Next() % (ulong)size));
        }

        Assert.Equal(56, checkedCount);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(150)]
    [InlineData(230)]
    public void TheLastSampleIsInsideTheWorld(int spacing)
    {
        var size = GroundSamples.SizeFor(spacing);
        var lastCm = -200000 + ((size - 1) * spacing);
        Assert.InRange(lastCm, 200000 - spacing + 1, 200000);
        Assert.Equal(Shared.HeightCm(lastCm, lastCm), GroundSamples.HeightsCm(Shared, spacing)[(size * size) - 1]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(99)]
    [InlineData(101)]
    [InlineData(200)]
    [InlineData(231)]
    public void AnUnknownSpacingIsRefused(int spacing)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GroundSamples.SizeFor(spacing));
        Assert.Throws<ArgumentOutOfRangeException>(() => GroundSamples.HeightsCm(Shared, spacing));
    }

    [Fact]
    public void AMissingGroundIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => GroundSamples.HeightsCm(null!, 230));
    }

    [Fact]
    public void ParallelAndSequentialGiveTheSame()
    {
        const int spacing = 230;
        var size = GroundSamples.SizeFor(spacing);
        var sequential = new int[size * size];
        for (var j = 0; j < size; j++)
        {
            for (var i = 0; i < size; i++)
            {
                sequential[(j * size) + i] = Shared.HeightCm(-200000 + (i * spacing), -200000 + (j * spacing));
            }
        }

        Assert.Equal(sequential, GroundSamples.HeightsCm(Shared, spacing));
    }
}
