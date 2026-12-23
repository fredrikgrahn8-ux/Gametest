namespace Gametest.Generators.Tests;

public class HighlandNoiseTests
{
    private const int Size = HighlandNoise.Size;
    private static readonly byte[] Points = HighlandNoise.Texture(1);

    private static int At(int x, int y, int channel) => Points[(4 * ((Size * (y & (Size - 1))) + (x & (Size - 1)))) + channel];

    [Fact]
    public void ItGoesOnWithoutASeamWhereItRepeats()
    {
        // From one point to the next it steps no more across the border than anywhere else.
        for (var channel = 0; channel < 4; channel++)
        {
            var inside = Enumerable.Range(0, Size).SelectMany(y => Enumerable.Range(0, Size - 1).Select(x => Math.Abs(At(x, y, channel) - At(x + 1, y, channel)))).Max();
            for (var i = 0; i < Size; i++)
            {
                Assert.InRange(Math.Abs(At(Size - 1, i, channel) - At(Size, i, channel)), 0, inside);
                Assert.InRange(Math.Abs(At(i, Size - 1, channel) - At(i, Size, channel)), 0, inside);
            }
        }
    }

    [Fact]
    public void EachChannelUsesTheWholeOfItsRange()
    {
        for (var channel = 0; channel < 4; channel++)
        {
            var values = Enumerable.Range(0, Size * Size).Select(i => (double)Points[(4 * i) + channel]).ToArray();
            Assert.InRange(values.Average(), 110, 145);
            Assert.InRange(values.Min(), 0, 25);
            Assert.InRange(values.Max(), 230, 255);
        }
    }

    [Fact]
    public void TheSeedDecidesAndNothingElse()
    {
        Assert.Equal(Points, HighlandNoise.Texture(1));
        Assert.NotEqual(Points, HighlandNoise.Texture(2));
        Assert.True(Enumerable.Range(0, Size * Size).Count(i => Points[4 * i] == Points[(4 * i) + 1]) < Size * Size / 20);
    }
}
