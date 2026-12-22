using System.Numerics;

namespace Gametest.Generators.Tests;

public class HighlandStoneTests
{
    public static TheoryData<int> Shapes => [.. Enumerable.Range(0, HighlandStone.Shapes)];

    private static Mesh[] Of(int shape) =>
        [HighlandStone.Rounded(shape, 1), HighlandStone.Rounded(shape, 2), HighlandStone.Block(shape, new Vector3(0.05f, 0.09f, 0.12f)), HighlandStone.Block(shape + 100, new Vector3(0.02f)), HighlandStone.Crag(shape, new Vector3(1.6f, 1.1f, 1.3f), 5)];

    [Theory]
    [MemberData(nameof(Shapes))]
    public void EachIsClosedAndLooksOutwards(int shape) => Assert.All(Of(shape), mesh =>
    {
        // Corners by their place: every side of a triangle is another's too, turned round, and once only.
        (int, int, int) Place(int i) => ((int)Math.Round(mesh.Positions[3 * i] * 1e4), (int)Math.Round(mesh.Positions[(3 * i) + 1] * 1e4), (int)Math.Round(mesh.Positions[(3 * i) + 2] * 1e4));
        var sides = new HashSet<((int, int, int), (int, int, int))>();
        var volume = 0.0;
        for (var t = 0; t < mesh.Indices.Length; t += 3)
        {
            Vector3 At(int k) => new(mesh.Positions[3 * mesh.Indices[t + k]], mesh.Positions[(3 * mesh.Indices[t + k]) + 1], mesh.Positions[(3 * mesh.Indices[t + k]) + 2]);
            Vector3 Normal(int k) => new(mesh.Normals[3 * mesh.Indices[t + k]], mesh.Normals[(3 * mesh.Indices[t + k]) + 1], mesh.Normals[(3 * mesh.Indices[t + k]) + 2]);
            for (var k = 0; k < 3; k++)
            {
                Assert.True(sides.Add((Place(mesh.Indices[t + k]), Place(mesh.Indices[t + ((k + 1) % 3)]))));
            }

            var face = Vector3.Cross(At(1) - At(0), At(2) - At(0));
            // It is round about its middle, and every triangle is seen from outside.
            Assert.True(Vector3.Dot(face, At(0) + At(1) + At(2)) > 0);
            Assert.True(Vector3.Dot(face, Normal(0) + Normal(1) + Normal(2)) > 0);
            volume += Vector3.Dot(At(0), Vector3.Cross(At(1), At(2))) / 6;
        }

        Assert.All(sides, s => Assert.Contains((s.Item2, s.Item1), sides));
        Assert.InRange(volume, 0.6, 4.2);
    });

    [Theory]
    [MemberData(nameof(Shapes))]
    public void ItsNormalsAreOfLengthOneAndItReachesAboutAMetre(int shape) => Assert.All(Of(shape), mesh =>
    {
        for (var i = 0; i < mesh.Positions.Length; i += 3)
        {
            Assert.InRange(new Vector3(mesh.Normals[i], mesh.Normals[i + 1], mesh.Normals[i + 2]).Length(), 0.999, 1.001);
            Assert.InRange(new Vector3(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]).Length(), 0.35, 1.7);
        }
    });

    [Fact]
    public void NoTwoShapesAreAlikeAndEachIsAlwaysTheSame()
    {
        var forms = Enumerable.Range(0, HighlandStone.Shapes).Select(s => HighlandStone.Rounded(s, 1)).ToArray();
        for (var i = 0; i < forms.Length; i++)
        {
            Assert.Equal(forms[i].Positions, HighlandStone.Rounded(i, 1).Positions);
            for (var k = 0; k < i; k++)
            {
                Assert.True(forms[i].Positions.Zip(forms[k].Positions).Average(p => Math.Abs(p.First - p.Second)) > 0.02);
            }
        }
    }
}
