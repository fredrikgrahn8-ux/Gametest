using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What makes the telescope, the precise stock, the free handguard and the chambered brake what they are, on both weapons and in all sizes that are asked.</summary>
public class LongRangePartsTests
{
    private const float Millimetre = 0.001f;

    private static readonly (WeaponFrame Frame, WeaponSize Size)[] Asked =
        [.. CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size)))];

    /// <summary>A part's closed pieces, body by body.</summary>
    private static Dictionary<string, MeshGeometry.Solid[]> Pieces(string key, CarbineLayout m) =>
        CarbineLibrary.Find(key).Build(m).ToDictionary(b => b.Name, b => MeshGeometry.Pieces(b.Mesh).Select(p => new MeshGeometry.Solid(p)).ToArray());

    private static MeshGeometry.Solid Turned(MeshGeometry.Solid solid, Vector3 about, Vector3 axis, float degrees)
    {
        var turn = Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180);
        Vector3 To(Vector3 p) => about + Vector3.Transform(p - about, turn);
        return new(solid.Triangles.Select(t => new MeshGeometry.Triangle(To(t.A), To(t.B), To(t.C))));
    }

    private static void AssertClear(IEnumerable<MeshGeometry.Solid> pieces, IEnumerable<KeyValuePair<string, MeshGeometry.Solid[]>> others, string what) => Assert.All(
        others.SelectMany(o => o.Value.Select(solid => (o.Key, solid))), o => Assert.All(pieces, p => Assert.False(MeshGeometry.Meet(p, o.solid), $"{what} meets {o.Key}")));

    /// <summary>Along the line of sight, and a little to each side, there is nothing in the telescope but its two lenses: each is gone into and out of.</summary>
    [Fact]
    public void NothingButTwoLensesIsInTheWayThroughTheTelescope()
    {
        foreach (var (frame, size) in Asked)
        {
            var m = frame.Layout(size);
            var bodies = CarbineLibrary.Find("sight-telescope").Build(m).ToDictionary(b => b.Name, b => new MeshGeometry.Solid(b.Mesh));
            foreach (var (up, right) in new[] { (0.3, 0.2), (9, 0.2), (-9, 0.3), (0.3, 9), (0.2, -9) })
            {
                var from = new Vector3(-1, (float)((m.SightAxis + up) / 1000), (float)(right / 1000));
                Assert.All(bodies, b => Assert.Equal(b.Key == "telescope lenses" ? 4 : 0, MeshGeometry.Crossings(b.Value, from, Vector3.UnitX).Length));
            }
        }
    }

    [Fact]
    public void TheTelescopesWheelsTurnFreeOfItsClampsAndItsCaps()
    {
        foreach (var (frame, size) in Asked)
        {
            var m = frame.Layout(size);
            var bodies = Pieces("sight-telescope", m);
            var others = bodies.Where(b => b.Key is not ("telescope wheels" or "telescope"));
            foreach (var wheel in bodies["telescope wheels"])
            {
                var middle = (wheel.Box.Min + wheel.Box.Max) / 2;
                var axis = middle.Y > (m.SightAxis + 5) / 1000 ? Vector3.UnitY : Vector3.UnitZ;
                AssertClear([wheel, Turned(wheel, middle, axis, 12), Turned(wheel, middle, axis, 24)], others, $"a wheel of the telescope, {size},");
            }
        }
    }

    /// <summary>Folded up, the caps touch neither lens, and nothing of them is before the glass.</summary>
    [Fact]
    public void TheCapsAreClearOfTheGlass()
    {
        foreach (var (frame, size) in Asked)
        {
            var m = frame.Layout(size);
            var bodies = Pieces("sight-telescope", m);
            AssertClear(bodies["telescope caps"], bodies.Where(b => b.Key == "telescope lenses"), $"a cap, {size},");
            var ahead = bodies["telescope lenses"].MaxBy(p => p.Box.Max.X)!;
            foreach (var (lens, way) in bodies["telescope lenses"].Select(lens => (lens, lens == ahead ? Vector3.UnitX : -Vector3.UnitX)))
            {
                // Out from the glass, along the bore, over all but its edge.
                var (middle, radius) = ((lens.Box.Min + lens.Box.Max) / 2, (lens.Box.Max.Y - lens.Box.Min.Y) / 2);
                for (var i = 0; i < 24; i++)
                {
                    var (sin, cos) = MathF.SinCos(i * MathF.PI / 12);
                    var from = middle + 0.85f * radius * new Vector3(0, sin, cos);
                    Assert.All(bodies["telescope caps"], cap => Assert.Empty(MeshGeometry.Crossings(cap, from, way)));
                }
            }
        }
    }

    [Fact]
    public void EachPillarOfThePreciseStockGoesFromItsCollarIntoTheCheekPiece()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Pieces("stock-precise", frame.Layout(size));
            Assert.Equal(bodies["cheek collars"].Length, bodies["cheek pillars"].Length);
            Assert.All(bodies["cheek pillars"], pillar =>
            {
                Assert.True(MeshGeometry.Meet(pillar, bodies["cheek piece"][0]), $"a pillar does not reach the cheek piece: {size}");
                Assert.Single(bodies["cheek collars"], collar => MeshGeometry.Meet(pillar, collar));
            });
            // And there is daylight between the cheek piece and all that is under it but the pillars.
            AssertClear(bodies["cheek piece"], bodies.Where(b => b.Key is not ("cheek piece" or "cheek pillars")), $"the cheek piece, {size},");
        }
    }

    /// <summary>What is set by hand on the stock turns and slides: the wheels meet only what they are screwed into, and the collars, the block and the butt are apart, also on the shortest.</summary>
    [Fact]
    public void ThePreciseStocksWheelsTurnAndItsPiecesAreApart()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Pieces("stock-precise", frame.Layout(size));
            foreach (var (name, axis, sits) in new[] { ("butt wheel", Vector3.UnitX, new[] { "stock block" }), ("cheek wheel", Vector3.UnitZ, ["cheek collars", "stock beam"]) })
            {
                var others = bodies.Where(b => b.Key != name && !sits.Contains(b.Key)).ToArray();
                foreach (var wheel in bodies[name])
                {
                    AssertClear([wheel, Turned(wheel, (wheel.Box.Min + wheel.Box.Max) / 2, axis, 18)], others, $"the {name}, {size},");
                }
            }

            AssertClear(bodies["cheek collars"], bodies.Where(b => b.Key is "stock block" or "butt plate" or "butt rods"), $"a collar, {size},");
            Assert.False(MeshGeometry.Meet(bodies["cheek collars"][0], bodies["cheek collars"][1]), $"the collars meet: {size}");
            AssertClear(bodies["butt plate"], bodies.Where(b => b.Key is "stock block" or "butt wheel"), $"the butt plate, {size},");
        }
    }

    /// <summary>The support is a thing of its own: folded, its legs and feet lie clear of the handguard; and they swing down about their axle past everything.</summary>
    [Fact]
    public void TheSupportsLegsAreFreeAndCanBeUnfolded()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Pieces("handguard-free", frame.Layout(size));
            var others = bodies.Where(b => b.Key is not ("support legs" or "support feet" or "support axle")).ToArray();
            var band = frame.Assemble(size, CarbineLibrary.Standard).Single(b => b.Name == "handguard band").Mesh;
            var axle = (bodies["support axle"][0].Box.Min + bodies["support axle"][0].Box.Max) / 2;
            MeshGeometry.Solid[] legs = [.. bodies["support legs"], .. bodies["support feet"]];
            foreach (var down in new[] { 0, 8, 20, 45, 80 })
            {
                AssertClear(legs.Select(leg => Turned(leg, axle, Vector3.UnitZ, down)), others.Append(new("the band", [new(band)])), $"a leg {down} degrees down, {size},");
            }

            Assert.All(legs, leg => Assert.True(leg.Box.Min.Z > 0 || leg.Box.Max.Z < 0));
            Assert.Equal(2, bodies["support legs"].Count(leg => MeshGeometry.Meet(leg, bodies["support axle"][0])));
        }
    }

    /// <summary>The gas is turned out and back, which is what pulls against the kick: each wall is further back at its outer end than beside the bore, by most of what it goes out.</summary>
    [Fact]
    public void TheBrakesWallsSlantBack()
    {
        foreach (var (frame, size) in Asked)
        {
            // The collar, the front and the straps go over the middle; only the walls are on one side of it.
            var walls = Pieces("muzzle-chambers", frame.Layout(size))["muzzle brake"].Where(p => p.Box.Min.Z > 0 || p.Box.Max.Z < 0).ToArray();
            Assert.Equal(4, walls.Length);
            Assert.All(walls, wall =>
            {
                var points = wall.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).ToArray();
                var (least, most) = (points.Min(p => MathF.Abs(p.Z)), points.Max(p => MathF.Abs(p.Z)));
                var inner = points.Where(p => MathF.Abs(p.Z) < least + 1e-5f).Average(p => p.X);
                var outer = points.Where(p => MathF.Abs(p.Z) > most - 1e-5f).Average(p => p.X);
                Assert.True(inner - outer > 0.7f * (most - least), $"a wall goes back {(inner - outer) * 1000} mm: {size}");
            });
        }
    }
}
