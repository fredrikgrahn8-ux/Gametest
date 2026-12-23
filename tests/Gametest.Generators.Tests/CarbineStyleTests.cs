using System.Security.Cryptography;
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

    [Fact]
    public void TheChosenFormIsC5()
    {
        Assert.Equal("c5", CarbineStyle.Chosen.Name);
        Assert.Same(CarbineStyle.Named("c5"), CarbineStyle.Chosen);
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheDefaultBuildIsTheChosenForm(int i)
    {
        var a = CarbineForm.Build(Recipe(i));
        var b = CarbineForm.Build(Recipe(i), CarbineStyle.Chosen);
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
        var lowest = bottom.Select(p => p.X).Order().ToArray();
        Assert.Equal(front - 70 + 0.15f * r.MagazineMm, lowest[0], 0.5f);
        Assert.Equal(front + 0.15f * r.MagazineMm, lowest[^1], 0.5f);
    }

    [Fact]
    public void NamedFindsCandidatesOnly()
    {
        Assert.Equal(CarbineStyle.Candidates[3], CarbineStyle.Named("c4"));
        Assert.Null(CarbineStyle.Named("c7"));
        Assert.Null(CarbineStyle.Named(""));
    }

    private static string Hash(IReadOnlyList<Part> parts)
    {
        var bytes = new List<byte>();
        foreach (var part in parts)
        {
            foreach (var f in part.Mesh.Positions) { bytes.AddRange(BitConverter.GetBytes(f)); }
            foreach (var f in part.Mesh.Normals) { bytes.AddRange(BitConverter.GetBytes(f)); }
            foreach (var n in part.Mesh.Indices) { bytes.AddRange(BitConverter.GetBytes(n)); }
        }

        return Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
    }

    [Theory]
    [InlineData(2, "324B46AB136871FCC4DF79ED8C6FF165CBCA19A9DFDE0B53DE1774EBC333D11A")]
    [InlineData(6, "5BBCDE613DF21362E5796F094960FB6E8F8D68512210D8EC02F0496D329911FC")]
    [InlineData(17, "EB6119C5FDCA585F25A5A644AC2416FADD18092FF35A53CCCF8FB678B256BD83")]
    public void PlainMatchesTheFormOfTheBaseCommit(int i, string hash) =>
        Assert.Equal(hash, Hash(CarbineForm.Build(Recipe(i), CarbineStyle.Plain)));

    // The hashes are of the form as it was built at bd2f05f, before a part could have a rim.
    [Theory]
    [InlineData(2, "D95FA6E85F936818D5C5B978A633470FC523AE9D2A83D0F81C97AFAF88E7CD4E")]
    [InlineData(6, "A9D0FA809AAD49B0A77DDA8B9510A461375C8F7C3E5899294967ED6AE39090A6")]
    [InlineData(17, "AD1EDC50CF850AE9A4D178A32CF2D424169FE0E64CA90E6F646C85C42EE75AFE")]
    public void WithoutARimTheChosenFormIsTheApprovedOne(int i, string hash) =>
        Assert.Equal(hash, Hash(CarbineForm.Build(Recipe(i), CarbineStyle.Chosen, rim: 0f)));

    private static bool Has(IEnumerable<(float X, float Y)> v, float x, float y) =>
        v.Any(p => Math.Abs(p.X - x) < 0.01f && Math.Abs(p.Y - y) < 0.01f);

    [Fact]
    public void BevelledCutsAllFourReceiverCorners()
    {
        var r = Recipe(2);
        float rec = r.ReceiverMm;
        var top = r.ReceiverHeightMm / 2f;
        var v = Vertices(CarbineForm.Build(r, CarbineStyle.Candidates[4]).Single(p => p.Name == "receiver").Mesh).ToArray();
        foreach (var sy in new[] { -1f, 1f })
        {
            Assert.True(Has(v, 6, sy * top));
            Assert.True(Has(v, rec - 6, sy * top));
            Assert.True(Has(v, 0, sy * (top - 6)));
            Assert.True(Has(v, rec, sy * (top - 6)));
            Assert.False(Has(v, 0, sy * top));
            Assert.False(Has(v, rec, sy * top));
        }
    }

    [Fact]
    public void StraightStockHasNoDropAtTheButt()
    {
        var r = Recipe(2);
        var top = r.ReceiverHeightMm / 2f;
        var v = Vertices(CarbineForm.Build(r, CarbineStyle.Candidates[2]).Single(p => p.Name == "stock").Mesh).ToArray();
        Assert.DoesNotContain(v, p => p.Y < -top - 0.01f);
        Assert.True(Has(v, -r.StockMm, -top));
        Assert.True(Has(v, -r.StockMm, top));
    }

    [Fact]
    public void TaperedStockDropsAtTheButtAndRisesAtTheComb()
    {
        var r = Recipe(2);
        var top = r.ReceiverHeightMm / 2f;
        var v = Vertices(CarbineForm.Build(r, CarbineStyle.Candidates[3]).Single(p => p.Name == "stock").Mesh).ToArray();
        Assert.True(Has(v, -r.StockMm, -top - 50));
        Assert.True(Has(v, -r.StockMm, top + 10));
    }
}
