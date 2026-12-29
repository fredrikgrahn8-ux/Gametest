using System.Numerics;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Xunit;

namespace Gametest.Generators.Tests;

/// <summary>What one points at in the outpost is what is drawn there, and no wall of the houses is in the way of it from where it is used.</summary>
public class PointedTownTests
{
    private static readonly OutpostForm Form = OutpostForm.Build(OutpostSlope.Height, OutpostForm.Levels - 1);
    private static readonly OutpostSight Town = OutpostSight.Of(Form);
    private static readonly IReadOnlyList<PointedBox> Boxes = PointedTown.Boxes(OnGround);

    // The camera over the shoulder of one who stands there, and the eyes.
    [Theory]
    [InlineData(OutpostPlace.Board)]
    [InlineData(OutpostPlace.Counter)]
    [InlineData(OutpostPlace.Locker)]
    [InlineData(OutpostPlace.Bank)]
    public void ItIsPointedAtFromWhereItIsUsed(OutpostPlace place)
    {
        var spot = Outpost.Of(place);
        var eyes = OnGround(spot.XCm, spot.ZCm) + (1.7f * Vector3.UnitY);
        Assert.Contains(Boxes, b => b.What.Id == (int)place);
        foreach (var box in Boxes.Where(b => b.What.Id == (int)place))
        {
            Assert.True(Pointing.At(eyes, box.Middle - eyes, 0.0024f, Boxes, Ground, Town.Free, b => Pointing.IsSeenFrom(eyes, b.What, Boxes, Ground, Town.Free)) == box.What, $"{place}: {box}");
        }
    }

    // From the house's other side there is a wall between.
    [Fact]
    public void ThroughTheHousesNothingIsPointedAt()
    {
        foreach (var (place, x, z) in new[] { (OutpostPlace.Counter, -5f, 28f), (OutpostPlace.Locker, -32f, -19.5f), (OutpostPlace.Bank, 10f, 38f) })
        {
            var eyes = OnGround(Outpost.XCm + (int)(x * 100), Outpost.ZCm + (int)(z * 100)) + (1.7f * Vector3.UnitY);
            var low = Boxes.First(b => b.What.Id == (int)place);
            Assert.Equal(default, Pointing.At(eyes, low.Middle - eyes, 0.0024f, [low], Ground, Town.Free, _ => true));
        }
    }

    // Each box has something of the outpost's form in it, on every side of its middle.
    [Fact]
    public void EachBoxIsRoundSomethingThatIsDrawn()
    {
        Assert.Equal(8, Boxes.Count);
        foreach (var box in Boxes)
        {
            var half = new Vector3(box.WideMetres, box.HighMetres, box.DeepMetres) / 2;
            var points = Form.Pieces.SelectMany(p => Enumerable.Range(0, p.Mesh.Mesh.Positions.Length / 3).Select(i => new Vector3(p.Mesh.Mesh.Positions[3 * i], p.Mesh.Mesh.Positions[(3 * i) + 1], p.Mesh.Mesh.Positions[(3 * i) + 2])))
                .Where(at => Vector3.Abs(at - box.Middle) is var away && away.X <= half.X + 0.05f && away.Y <= half.Y + 0.05f && away.Z <= half.Z + 0.05f).ToList();
            Assert.True(points.Count > 7, $"{(OutpostPlace)box.What.Id} at {box.Foot}: {points.Count} points");
        }
    }

    // The pointer's line knows the ground and the walls, and nothing of what grows or lies about, for the rules know nothing of it either. So nothing of that may be high enough to hide a
    // body, not even one who lies there, nor the name that stands over it: the pointer would say what the screen does not show. This one is of persons.
    [Fact]
    public void NothingThatStandsOnTheOpenGroundHidesABody()
    {
        var lying = GuiPointed.Lying(2, Vector3.Zero, default, (_, _) => 0);
        Assert.InRange(LandGrowth.HighestMetres, 0, lying.HighMetres - 0.1);
        Assert.InRange(LandWrecks.FlatMetres, 0, lying.HighMetres - 0.1);
        Assert.InRange(LandWrecks.StakeMetres, 0, lying.WideMetres / 10);
    }

    // Things are lower than what grows, and it can hide all of one. What it cannot hide is the name over it, and no farther off than that is drawn is the thing pointed at (ClientWiringTests).
    [Fact]
    public void NothingThatStandsOnTheOpenGroundHidesTheNameOverAThing()
    {
        // The lowest that a recipe can be.
        var low = GuiPointed.Thing(41, new CrateRecipe(100, 100, 80, 6, 300, 1), Vector3.Zero);
        Assert.True(low.HighMetres < LandGrowth.HighestMetres);
        Assert.InRange(LandGrowth.HighestMetres, 0, low.HighMetres + GuiPointed.NameOverMetres - 0.05);
        Assert.InRange(LandWrecks.FlatMetres, 0, low.HighMetres + GuiPointed.NameOverMetres - 0.05);
    }

    // In the form's own metres, from the town's middle.
    private static Vector3 OnGround(int xCm, int zCm)
    {
        var (x, z) = ((xCm - Outpost.XCm) / 100f, (zCm - Outpost.ZCm) / 100f);
        return new(x, Ground(x, z), z);
    }

    private static float Ground(float x, float z) => (float)OutpostSlope.Height(x, z);
}
