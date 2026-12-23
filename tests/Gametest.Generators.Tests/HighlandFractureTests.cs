namespace Gametest.Generators.Tests;

public class HighlandFractureTests
{
    private static Vec Way(int number, int seed) => new Vec(HighlandStone.Chance(number, seed) - 0.5, HighlandStone.Chance(number + 1, seed) - 0.5, HighlandStone.Chance(number + 2, seed) - 0.5).Unit();

    /// <summary>What a piece holds, by its triangles; a hole or a side turned in would show.</summary>
    private static double Volume(HighlandFracture piece)
    {
        var volume = 0.0;
        piece.AddTo((a, b, c, way) =>
        {
            Assert.True((b - a).Cross(c - a).Dot(way) > -1e-5);
            volume += a.Dot(b.Cross(c)) / 6;
        });
        return volume;
    }

    [Fact]
    public void ABoxHoldsWhatItShould() => Assert.Equal(2 * 3 * 4, Volume(HighlandFracture.Box(new Vec(-1, 0, 2), new Vec(1, 3, 6))), 9);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void TheTwoPiecesOfACutHoldWhatTheOneDidAndAreClosed(int seed)
    {
        var pieces = new List<HighlandFracture> { HighlandFracture.Box(new Vec(-2, -1, -1.5), new Vec(2, 1, 1.5)) };
        for (var cut = 0; cut < 40; cut++)
        {
            var which = cut * 7 % pieces.Count;
            var piece = pieces[which];
            var way = Way(3 * cut, seed);
            var (from, to) = piece.Along(way);
            var at = from + ((to - from) * (0.25 + (0.5 * HighlandStone.Chance(900 + cut, seed))));
            var (one, other) = (piece.Behind(way, at)!, piece.Behind(way * -1, -at)!);
            Assert.Equal(Volume(piece), Volume(one) + Volume(other), 6);
            pieces[which] = one;
            pieces.Add(other);
        }

        Assert.Equal(4 * 2 * 3, pieces.Sum(Volume), 5);
        Assert.All(pieces, p => Assert.True(Volume(p) > 0));
        // Closed: what all sides cover, each by its own way, comes to nothing.
        Assert.All(pieces, p =>
        {
            var sum = new Vec(0, 0, 0);
            p.AddTo((a, b, c, _) => sum += (b - a).Cross(c - a));
            Assert.InRange(sum.Length(), 0, 1e-6);
        });
    }

    [Fact]
    public void ACutBesideItTakesNothingAndOneBeyondItTakesAll()
    {
        var box = HighlandFracture.Box(new Vec(0, 0, 0), new Vec(1, 1, 1));
        Assert.Equal(1, Volume(box.Behind(new Vec(1, 0, 0), 2)!), 9);
        Assert.Null(box.Behind(new Vec(1, 0, 0), -1));
    }
}
