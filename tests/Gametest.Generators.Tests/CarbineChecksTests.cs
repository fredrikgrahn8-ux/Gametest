using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class CarbineChecksTests
{
    private static List<Part> Form() =>
        [.. CarbineForm.Build(CarbineRecipeLine.Parse("barrel-short\t28\t21\t26\t6.5\t24\t17.5\t18\t5\t1").Recipe)];

    private static List<Part> Replace(List<Part> parts, string name, Func<Mesh, Mesh> change) =>
        parts.Select(p => p.Name == name ? p with { Mesh = change(p.Mesh) } : p).ToList();

    private static Mesh Raise(Mesh mesh, float dy)
    {
        var moved = (float[])mesh.Positions.Clone();
        for (var i = 1; i < moved.Length; i += 3)
        {
            moved[i] += dy;
        }

        return mesh with { Positions = moved };
    }

    [Fact]
    public void ARoadmapFormPassesEveryCheck() => Assert.Null(CarbineChecks.FirstFailure(Form()));

    [Fact]
    public void APartWithATriangleMissingIsNotClosed() =>
        Assert.Equal(
            "the grip is not closed",
            CarbineChecks.FirstFailure(Replace(Form(), "grip", m => m with { Indices = m.Indices[..^3] })));

    [Fact]
    public void APartTurnedInsideOutHasNoVolume()
    {
        static Mesh InsideOut(Mesh m)
        {
            var indices = (int[])m.Indices.Clone();
            for (var t = 0; t < indices.Length; t += 3)
            {
                (indices[t + 1], indices[t + 2]) = (indices[t + 2], indices[t + 1]);
            }

            return m with { Indices = indices };
        }

        Assert.Equal("the magazine has no volume", CarbineChecks.FirstFailure(Replace(Form(), "magazine", InsideOut)));
    }

    [Fact]
    public void APartAwayFromTheReceiverDoesNotTouchIt() =>
        Assert.Equal(
            "the stock does not touch the receiver",
            CarbineChecks.FirstFailure(Replace(Form(), "stock", m => Raise(m, 1f))));

    [Fact]
    public void ASightAwayFromItsPostDoesNotTouchIt() =>
        Assert.Equal(
            "the sight does not touch the sight post",
            CarbineChecks.FirstFailure(Replace(Form(), "sight", m => Raise(m, 1f))));

    [Fact]
    public void AFormWithoutItsSevenPartsIsRefusedInWords() =>
        Assert.Equal(
            "the form has no sight post",
            CarbineChecks.FirstFailure(Form().Where(p => p.Name != "sight post").ToList()));

    [Fact]
    public void NullIsRefused() => Assert.Throws<ArgumentNullException>(() => CarbineChecks.FirstFailure(null!));
}
