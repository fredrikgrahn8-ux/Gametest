namespace Gametest.Generators.Tests;

public class WearNoiseTests
{
    private static readonly byte[] Cells = WearNoise.Volume();

    [Fact]
    public void EveryChannelIsEvenlySpread()
    {
        Assert.Equal(WearNoise.Size * WearNoise.Size * WearNoise.Size * 4, Cells.Length);
        for (var channel = 0; channel < 4; channel++)
        {
            var values = Cells.Where((_, i) => i % 4 == channel).Select(b => (double)b).ToArray();
            Assert.InRange(values.Average(), 126, 129);
            Assert.All(values.GroupBy(v => (int)v / 32), g => Assert.InRange(g.Count() * 8.0 / values.Length, 0.95, 1.05));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(WearNoise.Size)]
    [InlineData(WearNoise.Size * WearNoise.Size)]
    public void NeighboursHaveNothingToDoWithEachOther(int step)
    {
        var pairs = Enumerable.Range(0, Cells.Length / 4 - step).Select(i => (Cells[4 * i] - 127.5) * (Cells[4 * (i + step)] - 127.5));
        // The even spread's own square is 5461.
        Assert.InRange(pairs.Average() / 5461, -0.02, 0.02);
    }

    [Fact]
    public void ItIsAlwaysTheSame() => Assert.True(Cells.AsSpan().SequenceEqual(WearNoise.Volume()));
}
