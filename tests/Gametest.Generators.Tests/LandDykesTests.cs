using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Generators.Tests;

public class LandDykesTests
{
    private static readonly LandGround World = LandGroundTests.World;
    private static readonly LandBeyond Beyond = new(World, HighlandGround.TrialSeed);
    private static readonly LandDykes Dykes = new(Beyond, World.Half, HighlandGround.TrialSeed);
    private static readonly IReadOnlyList<HighlandPatch> Mound = LandMound.Build(Beyond, HighlandGround.TrialSeed);

    /// <summary>The rules know nothing of them, so nobody may come to one.</summary>
    [Fact]
    public void TheyStandOutsideTheRulesGround()
    {
        Assert.InRange(Dykes.Patches.Count, 15, 90);
        Assert.All(Dykes.Patches.Append(Dykes.Blocks).Concat(Mound), p =>
        {
            for (var i = 0; i < p.Mesh.Positions.Length; i += 3)
            {
                Assert.True(Math.Max(Math.Abs(p.Mesh.Positions[i]), Math.Abs(p.Mesh.Positions[i + 2])) > World.Half + 5, $"({p.Mesh.Positions[i]}, {p.Mesh.Positions[i + 2]})");
            }

            Assert.Equal(p.Mesh.Positions.Length / 3 * 4, p.Traits.Length);
        });
    }

    /// <summary>They have cracked, and pieces of them have fallen: along each the highest place in one stretch is not that of the next, and somewhere there is next to nothing left.</summary>
    [Fact]
    public void NoWallIsOneThing()
    {
        Assert.All(Dykes.Patches, p =>
        {
            const int columns = 15;
            var rows = p.Mesh.Positions.Length / 3 / columns;
            var tops = Enumerable.Range(0, rows).Select(r => Enumerable.Range(r * columns, columns).Max(i => p.Mesh.Positions[(3 * i) + 1] - Beyond.Drawn(p.Mesh.Positions[3 * i], p.Mesh.Positions[(3 * i) + 2]).Height)).ToArray();
            var middle = tops[(rows / 6)..(rows * 5 / 6)];
            Assert.True(middle.Min() < 0.75 * middle.Max(), $"{middle.Min()} of {middle.Max()}");
        });
        // Six sides with four corners each.
        Assert.InRange(Dykes.Blocks.Mesh.Positions.Length / 3 / 24, 150, 2_500);
    }

    /// <summary>A piece that has fallen lies on the ground that is seen, on three corners at the least, and is not all under it.</summary>
    [Fact]
    public void NoBlockHangsInTheAir()
    {
        var ground = new SeenGround([.. Beyond.Patches.Concat(Dykes.Patches).Append(Mound[0]).Select(p => p.Mesh)]);
        foreach (var blocks in new[] { Dykes.Blocks.Mesh, Mound[1].Mesh })
        {
            for (var first = 0; first < blocks.Positions.Length / 3; first += 24)
            {
                var over = Enumerable.Range(first, 24).Select(i => SeenGround.At(blocks, i)).Distinct().Select(p => p.Y - ground.Height(p.X, p.Z)).Order().ToArray();
                Assert.Equal(8, over.Length);
                Assert.True(over[2] < 0, $"{first / 24}: {over[2]} m over the ground");
                Assert.True(over[7] > 0.5, $"{first / 24}: {over[7]} m of it are seen");
            }
        }
    }

    /// <summary>What the ring threw up is steeper on the side where it was torn off.</summary>
    [Fact]
    public void TheMoundIsSteepestTowardsTheRing()
    {
        double Over(double x) => Enumerable.Range(-6, 13).Average(i =>
        {
            var p = Mound[0].Mesh.Positions;
            var (at, z) = (x - (0.18 * i * 12), 390.0 + (i * 12));
            var k = Enumerable.Range(0, p.Length / 3).MinBy(n => Math.Pow(p[3 * n] - at, 2) + Math.Pow(p[(3 * n) + 2] - z, 2));
            return p[(3 * k) + 1] - Beyond.Drawn(p[3 * k], p[(3 * k) + 2]).Height;
        });
        var (within, crest, outside) = (Over(-2590 + 12), Over(-2590 + 28), Over(-2590 + 44));
        Assert.InRange(crest, 9, 30);
        Assert.True(crest - within > 1.8 * (crest - outside), $"{within} {crest} {outside}");
    }

    [Fact]
    public void AllLookUpAndGoDownIntoTheGroundAtTheirBorders()
    {
        foreach (var p in Dykes.Patches.Append(Mound[0]).Select(d => d.Mesh))
        {
            for (var t = 0; t < p.Indices.Length; t += 3)
            {
                var (a, b, c) = (3 * p.Indices[t], 3 * p.Indices[t + 1], 3 * p.Indices[t + 2]);
                var at = p.Positions;
                Assert.True(((at[b + 2] - at[a + 2]) * (at[c] - at[a])) - ((at[b] - at[a]) * (at[c + 2] - at[a + 2])) > 0, $"{t}");
            }

            Assert.True(p.Positions[1] < Beyond.Drawn(p.Positions[0], p.Positions[2]).Height - 5);
            var highest = Enumerable.Range(0, p.Positions.Length / 3).Max(i => p.Positions[(3 * i) + 1] - Beyond.Drawn(p.Positions[3 * i], p.Positions[(3 * i) + 2]).Height);
            Assert.InRange(highest, 12, 150);
        }
    }

    /// <summary>All of them run across the way to the giant that the sky shows.</summary>
    [Fact]
    public void TheyRunAcrossTheWayToTheGiant()
    {
        var heading = double.Parse(Regex.Match(Read("src/Gametest.Rules/RingedGiant.cs"), @"double Heading = (\d+);").Groups[1].Value, CultureInfo.InvariantCulture) * Math.PI / 180;
        Assert.Equal(0, (LandDykes.Way.X * Math.Sin(heading)) + (LandDykes.Way.Z * Math.Cos(heading)), 1e-9);

        static string Read(string path, [CallerFilePath] string here = "") => File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", path));
    }
}
