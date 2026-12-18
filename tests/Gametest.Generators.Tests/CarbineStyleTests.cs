using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class CarbineStyleTests
{
    private static CarbineRecipe Recipe(int i) => CarbineFormTests.Recipe(i);

    public static TheoryData<int> Indexes()
    {
        var data = new TheoryData<int>();
        for (var i = 0; i < CarbineFormTests.Roadmap.Length; i++)
        {
            data.Add(i);
        }

        return data;
    }

    private static bool Same(Mesh a, Mesh b) =>
        a.Positions.SequenceEqual(b.Positions) && a.Normals.SequenceEqual(b.Normals) && a.Indices.SequenceEqual(b.Indices);

    private static IEnumerable<(float X, float Y)> Vertices(Mesh m) =>
        Enumerable.Range(0, m.Positions.Length / 3).Select(v => (m.Positions[v * 3] * 1000f, m.Positions[v * 3 + 1] * 1000f));

    [Theory]
    [MemberData(nameof(Indexes))]
    public void PlainIsTodaysForm(int i)
    {
        var a = CarbineForm.Build(Recipe(i));
        var b = CarbineForm.Build(Recipe(i), CarbineStyle.Plain);
        Assert.Equal(a.Count, b.Count);
        for (var p = 0; p < a.Count; p++)
        {
            Assert.Equal(a[p].Name, b[p].Name);
            Assert.True(Same(a[p].Mesh, b[p].Mesh), a[p].Name + " differs");
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryCandidatePassesTheShapeChecks(int i)
    {
        var r = Recipe(i);
        foreach (var style in CarbineStyle.Candidates)
        {
            var parts = CarbineForm.Build(r, style);
            Assert.Null(CarbineChecks.FirstFailure(parts));
            var (min, max) = ShapeChecks.ExtentX(CarbineForm.Combined(parts));
            Assert.Equal(-r.StockMm / 1000f, min, 1e-4f);
            Assert.Equal((r.ReceiverMm + r.BarrelMm) / 1000f, max, 1e-4f);
        }
    }

    [Fact]
    public void CandidatesAreSixInOrder()
    {
        (string, ReceiverProfile, StockShape, float)[] expected =
        [
            ("c1", ReceiverProfile.Box, StockShape.Wedge, 0f),
            ("c2", ReceiverProfile.Chamfered, StockShape.Wedge, 0.15f),
            ("c3", ReceiverProfile.Box, StockShape.Straight, 0.15f),
            ("c4", ReceiverProfile.Chamfered, StockShape.Tapered, 0f),
            ("c5", ReceiverProfile.Bevelled, StockShape.Tapered, 0.15f),
            ("c6", ReceiverProfile.Bevelled, StockShape.Straight, 0f),
        ];
        Assert.Equal(expected, CarbineStyle.Candidates.Select(c => (c.Name, c.Receiver, c.Stock, c.MagazineRake)).ToArray());
        Assert.Equal(CarbineStyle.Candidates[0], CarbineStyle.Plain);
    }

    [Fact]
    public void ChamferedCutsTheTopCorners()
    {
        var r = Recipe(2);
        var top = r.ReceiverHeightMm / 2f;
        var receiver = CarbineForm.Build(r, CarbineStyle.Candidates[1]).Single(p => p.Name == "receiver").Mesh;
        var v = Vertices(receiver).ToArray();
        Assert.DoesNotContain(v, p => Math.Abs(p.X) < 0.01f && Math.Abs(p.Y - top) < 0.01f);
        Assert.DoesNotContain(v, p => Math.Abs(p.X - r.ReceiverMm) < 0.01f && Math.Abs(p.Y - top) < 0.01f);
        Assert.Contains(v, p => Math.Abs(p.X - 12f) < 0.01f && Math.Abs(p.Y - top) < 0.01f);
    }

    [Fact]
    public void RakedMagazineLeansForward()
    {
        var r = Recipe(2);
        var top = r.ReceiverHeightMm / 2f;
        var front = 0.85f * r.ReceiverMm;
        var magazine = CarbineForm.Build(r, CarbineStyle.Candidates[1]).Single(p => p.Name == "magazine").Mesh;
        var bottom = Vertices(magazine).Where(p => p.Y < -top - r.MagazineMm + 0.5f).ToArray();
        Assert.NotEmpty(bottom);
        Assert.All(bottom, p => Assert.True(p.X >= front - 70 + 0.15f * r.MagazineMm - 0.5f));
    }

    [Fact]
    public void NamedFindsCandidatesOnly()
    {
        Assert.Equal(CarbineStyle.Candidates[3], CarbineStyle.Named("c4"));
        Assert.Null(CarbineStyle.Named("c7"));
        Assert.Null(CarbineStyle.Named(""));
    }
}
