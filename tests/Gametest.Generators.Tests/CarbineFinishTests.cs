using System.Numerics;
using System.Text.RegularExpressions;

namespace Gametest.Generators.Tests;

/// <summary>What is asked of every finish in the library, whatever it is and however many there are.</summary>
public partial class CarbineFinishTests
{
    /// <summary>
    /// Every finish's key that has ever been released: see the parts' list in <see cref="CarbinePartsTests"/>. Nothing is ever
    /// taken away from it or changed.
    /// </summary>
    private static readonly string[] Released =
    [
        "finish-green",
        "finish-dark-grey",
        "finish-pale-grey",
        "finish-sand",
    ];

    [Fact]
    public void EveryKeyEverReleasedIsStillAFinish()
    {
        Assert.All(Released, key => Assert.Equal(key, CarbineLibrary.FindFinish(key).Key));
        Assert.All(Released, key => Assert.StartsWith("finish-", key, StringComparison.Ordinal));
        Assert.Equal(CarbineLibrary.AllFinishes.Select(f => f.Key).Order(StringComparer.Ordinal), Released.Order(StringComparer.Ordinal));
        Assert.Throws<ArgumentException>(() => CarbineLibrary.FindFinish("finish-of-nothing"));
    }

    [Fact]
    public void AFinishIsFoundByItsNameOrItsKeyAndNoTwoAreTheSame()
    {
        Assert.Equal(CarbineLibrary.AllFinishes.Count, CarbineLibrary.AllFinishes.Select(f => f.Name).Distinct().Count());
        Assert.DoesNotContain(CarbineLibrary.AllFinishes, f => f.Name.Contains(',', StringComparison.Ordinal) || f.Name.Contains(':', StringComparison.Ordinal));
        Assert.NotEmpty(CarbineLibrary.Finishes);
        Assert.All(CarbineLibrary.Finishes, f => Assert.False(f.IsRetired));
    }

    [Fact]
    public void ItsColoursAndRoughnessesCanBeShown() => Assert.All(CarbineLibrary.AllFinishes, f =>
    {
        Assert.All(new[] { f.Paint.Colour, f.Spine.Colour, f.Paint.Primer, f.Spine.Primer, f.Bare, f.Steel.Colour, f.Polymer, f.Wood.Colour, f.Wood.Ring, f.Wood.Fresh }, c => Assert.Matches(Colour(), c));
        Assert.All(new[] { f.Paint.Roughness, f.Spine.Roughness, f.Steel.Roughness }, r => Assert.InRange(r, 0.05f, 1f));
        Assert.InRange(f.Steel.Share, 0f, 1f);
        // Hands polish a paint, and never make it duller.
        Assert.All(new[] { f.Paint, f.Spine }, coat => Assert.InRange(coat.Polish, 0.05f, 0.95f * coat.Roughness));
        // The spine is told apart from the receiver straight from the side.
        Assert.True(Brightness(f.Spine.Colour) < 0.95f * Brightness(f.Paint.Colour), f.Name);
        Assert.True(Brightness(f.Wood.Ring) < Brightness(f.Wood.Colour) && Brightness(f.Wood.Colour) < Brightness(f.Wood.Fresh), f.Name);
    });

    [Fact]
    public void TheCommonPiecesAreMadeAsTheFinishSaysAndNothingOfTheFormChanges()
    {
        var recipe = CarbineMixes.Listed[0];
        foreach (var example in CarbineLibrary.Examples)
        {
            var usual = CarbineTarget.Build(recipe, example.Parts);
            foreach (var finish in CarbineLibrary.AllFinishes)
            {
                var bodies = CarbineTarget.Build(recipe, example.Parts, finish);
                Treatment Of(string name) => bodies.Single(b => b.Name == name).Treatment;
                Assert.Equal(finish.Bands, Of("stock band"));
                Assert.Equal(finish.Bands, Of("handguard band"));
                // What a part leaves to the finish is as that says, whatever part it is of.
                Assert.All(bodies.Where(b => b.Finished is not (FinishedAs.Itself or FinishedAs.Stock)), b => Assert.Equal(
                    b.Finished switch { FinishedAs.Grip => finish.Grip, FinishedAs.Magazine => finish.Magazine, FinishedAs.MagazineBase => finish.MagazineBase, _ => finish.Bands }, b.Treatment));
                Assert.Equal(usual.Select(b => (b.Name, MeshAssert.Hash(b.Mesh))), bodies.Select(b => (b.Name, MeshAssert.Hash(b.Mesh))));
            }
        }
    }

    [Fact]
    public void TheStandardIsInTheFirstFinishAndMadeAsItWas()
    {
        Assert.Same(CarbineLibrary.Finishes[0], CarbineLibrary.Examples[0].Finish);
        var plain = CarbineTarget.Build(CarbineMixes.Listed[0]);
        Treatment Of(string name) => plain.Single(b => b.Name == name).Treatment;
        Assert.Equal(Treatment.MouldedForTheHand, Of("grip"));
        Assert.Equal(Treatment.MouldedInHalves, Of("magazine"));
        Assert.All((string[])["stock band", "handguard band", "base plate", "trigger guard"], name => Assert.Equal(Treatment.Moulded, Of(name)));
    }

    [Fact]
    public void EveryBodyTellsWhichWayItWasWorked()
    {
        foreach (var body in CarbineLibrary.Examples.SelectMany(e => CarbineTarget.Build(CarbineMixes.Listed[0], e.Parts, e.Finish)))
        {
            Assert.Equal(1f, body.Along.Length(), 1e-5f);
        }

        // The grip's grain follows the grip, which leans.
        var grip = CarbineTarget.Build(CarbineMixes.Listed[0]).Single(b => b.Name == "grip");
        Assert.InRange(Vector3.Dot(grip.Along, -Vector3.UnitY), 0.7f, 1f);
        Assert.Equal(0f, grip.Along.Z, 1e-6f);
    }

    private static float Brightness(string colour)
    {
        var n = Convert.ToInt32(colour[1..], 16);
        return 0.3f * (n >> 16) + 0.6f * (n >> 8 & 255) + 0.1f * (n & 255);
    }

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex Colour();
}
