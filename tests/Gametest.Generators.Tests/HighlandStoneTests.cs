using System.Numerics;

namespace Gametest.Generators.Tests;

public class HighlandStoneTests
{
    public static TheoryData<int> Shapes => [.. Enumerable.Range(0, HighlandStone.Shapes)];

    private static IEnumerable<Mesh> Levels(int shape) =>
        Enumerable.Range(0, shape < HighlandStone.FirstSmall ? HighlandStone.Coarse + 1 : HighlandStone.Coarsest + 1).Select(l => ScannedRock.Stones[$"{(char)('a' + shape)}{l}"]);

    [Theory]
    [MemberData(nameof(Shapes))]
    public void WhatIsKnownOfEachFormHoldsForTheScan(int shape)
    {
        var levels = Levels(shape).ToArray();
        var triangles = levels.Select(l => l.Indices.Length / 3).ToArray();
        Assert.Equal(triangles.OrderDescending(), triangles);
        Assert.InRange(triangles[^1], 12, shape < HighlandStone.FirstSmall ? 800 : 30);
        double Half(int axis) => levels[0].Positions.Where((_, i) => i % 3 == axis).Max(Math.Abs);
        Assert.InRange(Math.Max(Half(0), Half(2)), 0.95, 1.02);
        Assert.InRange(Half(1) - HighlandStone.HalfHeight(shape), -0.03, 0.03);
    }

    /// <summary>What a form holds, by its triangles as they are wound: a side turned in, or one that is lacking, would show.</summary>
    private static double Volume(Mesh mesh)
    {
        var volume = 0.0;
        for (var t = 0; t < mesh.Indices.Length; t += 3)
        {
            Vector3 At(int k) => new(mesh.Positions[3 * mesh.Indices[t + k]], mesh.Positions[(3 * mesh.Indices[t + k]) + 1], mesh.Positions[(3 * mesh.Indices[t + k]) + 2]);
            volume += Vector3.Dot(At(0), Vector3.Cross(At(1), At(2))) / 6;
        }

        return volume;
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void EachLevelHoldsHalfOfTheFinestOrMore(int shape)
    {
        var volumes = Levels(shape).Select(Volume).ToArray();
        Assert.InRange(volumes[0], 0.25, 4);
        Assert.All(volumes, v => Assert.InRange(v / volumes[0], 0.45, 1.1));
    }
}
