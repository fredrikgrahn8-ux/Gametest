using System.Numerics;
using Gametest.Rules.Gui;
using Xunit;

namespace Gametest.Generators.Tests;

/// <summary>The silo is pointed at where it is drawn, and whoever is seen between its legs is pointed at and not the silo.</summary>
public class PointedSiloTests
{
    private const float Pixel = 0.0024f;

    private static readonly IReadOnlyList<PointedBox> Silo = GuiPointed.Silo(Vector3.Zero, hasLegs: true);
    private static readonly Pointed Somebody = new(PointedKind.Player, 7);
    private static readonly Pointed TheSilo = new(PointedKind.Silo);

    public static TheoryData<string> States => [.. SiloState.Named.Select(s => s.Name)];

    // A low camera far off, as when one looks along the ground, and one who stands on the silo's other side: from north and south, east and west.
    [Theory]
    [MemberData(nameof(States))]
    public void WhoIsSeenBetweenTheLegsIsPointedAt(string state)
    {
        var sight = SightOf(state);
        foreach (var way in new Vector3[] { new(0, 0, 1), new(0, 0, -1), new(1, 0, 0), new(-1, 0, 0) })
        {
            // A little to the side: clear of the hopper in the middle, and of the pieces that have been cut out and lean on the worked sides.
            var aside = new Vector3(way.Z, 0, way.X) * 0.45f;
            var (camera, behind) = ((way * -14) + aside + (0.6f * Vector3.UnitY), (way * 3.5f) + aside);
            PointedBox[] both = [.. Silo, GuiPointed.Standing(7, behind)];
            var shin = behind + (0.35f * Vector3.UnitY);
            Assert.True(At(camera, shin, both, sight) == Somebody, $"{state}, towards {way}: {At(camera, shin, both, sight)}");
            Assert.True(Pointing.IsSeenFrom((way * -14) + aside + (1.7f * Vector3.UnitY), Somebody, both, Level, sight.Free), $"{state}, towards {way}, from the eyes");

            // Higher up he is behind the casing, and it is the silo; a leg is the silo too, and between them with nobody there is nothing.
            Assert.Equal(TheSilo, At(camera, behind + (1.6f * Vector3.UnitY), both, sight));
            Assert.Equal(default, At(camera, shin, Silo, sight));
        }

        Assert.Equal(TheSilo, At(new(1.37f, 0.6f, -14), new(1.37f, 0.4f, -1.4f), Silo, sight));
    }

    // Close by, the casing hides whoever stands behind it from the eyes, and the camera behind them sees no more.
    [Fact]
    public void WhoIsHiddenByTheCasingIsNotSeen()
    {
        var sight = SightOf("closed");
        PointedBox[] both = [.. Silo, GuiPointed.Standing(7, new(0.75f, 0, 2.3f))];
        Assert.False(Pointing.IsSeenFrom(new(0.75f, 1.7f, -3), Somebody, both, Level, sight.Free));
    }

    // The boxes are where the form is: all that is drawn of any height is in one of them, but for what is small under the casing.
    [Fact]
    public void TheBoxesAreRoundTheForm()
    {
        var (casing, legs) = (Silo.MaxBy(b => b.HighMetres)!, Silo.Where(b => b.HighMetres < 1).ToList());
        Assert.Equal(4, legs.Count);
        var points = SiloForm.Build(SiloState.Closed).Single(p => p.Name == "frame").Mesh.Positions is var at ? Enumerable.Range(0, at.Length / 3).Select(i => new Vector3(at[3 * i], at[(3 * i) + 1], at[(3 * i) + 2])).ToList() : [];
        Assert.Equal(casing.Foot.Y, points.Where(p => p.Y > 0.7f && Math.Abs(p.X) > 1.2f && Math.Abs(p.Z) > 1.2f).Min(p => p.Y), 2);
        foreach (var leg in legs)
        {
            Assert.Contains(points, p => p.Y < 0.1f && Math.Abs(p.X - leg.Foot.X) <= leg.WideMetres / 2 && Math.Abs(p.Z - leg.Foot.Z) <= leg.DeepMetres / 2);
        }
    }

    private static OutpostSight SightOf(string state) => OutpostSight.Of(SiloForm.Build(SiloState.Named.Single(s => s.Name == state).State).Select(p => p.Mesh));

    private static Pointed At(Vector3 from, Vector3 to, IReadOnlyList<PointedBox> boxes, OutpostSight sight) =>
        Pointing.At(from, to - from, Pixel, boxes, Level, sight.Free, b => b.What.Kind == PointedKind.Silo || Pointing.IsSeenFrom(from, b.What, boxes, Level, sight.Free));

    private static float Level(float x, float z) => 0;
}
