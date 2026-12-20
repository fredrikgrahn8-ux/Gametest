namespace Gametest.Logic.Tests;

public class GroundKindTests
{
    private static readonly Ground World = Ground.SmallWorld;

    [Fact]
    public void TheValleyFloorIsSoft()
    {
        var heightCm = World.HeightCm(-120_000, 0);
        Assert.InRange(heightCm, 50, 5_999);
        Assert.Equal(GroundKind.Soft, World.KindAt(-120_000, 0));
    }

    [Fact]
    public void ThePlainAtTheBorderIsFirm()
    {
        var heightCm = World.HeightCm(0, 0);
        Assert.InRange(heightCm, 6_000, 16_000);
        Assert.Equal(GroundKind.Firm, World.KindAt(0, 0));
    }

    [Fact]
    public void TheRidgeCrestIsRock()
    {
        var heightCm = World.HeightCm(120_000, 0);
        Assert.True(heightCm > 16_000);
        Assert.Equal(GroundKind.Rock, World.KindAt(120_000, 0));
    }

    [Fact]
    public void TheFjordsArmIsWater()
    {
        Assert.True(World.HeightCm(-200_000, -200_000) < 50);
        Assert.Equal(GroundKind.Water, World.KindAt(-200_000, -200_000));
    }

    [Fact]
    public void ASteepSlopeIsRockEvenWhereTheHeightIsLow()
    {
        // Heights below the rock line: only the rise over 100 cm decides. A rise of 41 cm is rock, 40 cm is not.
        var steep = new Ground(CoarseMap.FromGrid((i, j) => 1000 + ((i - 250) * 41 * CoarseMap.StepCm / 100)), 1, 0);
        var gentle = new Ground(CoarseMap.FromGrid((i, j) => 1000 + ((i - 250) * 40 * CoarseMap.StepCm / 100)), 1, 0);
        Assert.Equal(GroundKind.Rock, steep.KindAt(0, 0));
        Assert.Equal(GroundKind.Soft, gentle.KindAt(0, 0));
    }

    [Fact]
    public void ASteepSlopeAlongZIsRockToo()
    {
        var steep = new Ground(CoarseMap.FromGrid((i, j) => 1000 + ((j - 250) * 41 * CoarseMap.StepCm / 100)), 1, 0);
        var gentle = new Ground(CoarseMap.FromGrid((i, j) => 1000 + ((j - 250) * 40 * CoarseMap.StepCm / 100)), 1, 0);
        Assert.Equal(GroundKind.Rock, steep.KindAt(0, 0));
        Assert.Equal(GroundKind.Soft, gentle.KindAt(0, 0));
    }

    [Theory]
    [InlineData(49, GroundKind.Water)]
    [InlineData(50, GroundKind.Soft)]
    [InlineData(5_999, GroundKind.Soft)]
    [InlineData(6_000, GroundKind.Firm)]
    [InlineData(16_000, GroundKind.Firm)]
    [InlineData(16_001, GroundKind.Rock)]
    public void TheHeightEdgesPickTheKind(int heightCm, GroundKind expected)
    {
        var flat = new Ground(CoarseMap.FromGrid((i, j) => heightCm), 1, 0);
        Assert.Equal(expected, flat.KindAt(0, 0));
    }

    [Fact]
    public void WaterBeatsRockWhenBothMatch()
    {
        // A cliff into water: steep and low. The first match wins.
        var shore = new Ground(CoarseMap.FromGrid((i, j) => i * 100_000), 1, 0);
        Assert.Equal(GroundKind.Water, shore.KindAt(-CoarseMap.HalfSizeCm, 0));
    }
}
