using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What makes the library's own feeds and grips what they are, on both weapons and in all sizes that are asked; that they fit and come out is asked of every feed in <see cref="CarbineRules"/>.</summary>
public class FeedAndGripPartsTests
{
    private const float Millimetre = 0.001f;

    private static readonly (WeaponFrame Frame, WeaponSize Size)[] Asked =
        [.. CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size)))];

    private static Dictionary<string, TargetPart> Bodies(WeaponFrame frame, WeaponSize size, params string[] keys) =>
        frame.Assemble(size, CarbineParts.Stored(keys)).ToDictionary(b => b.Name);

    private static MeshGeometry.Solid Solid(TargetPart body) => new(body.Mesh);

    private static MeshGeometry.Solid Moved(MeshGeometry.Solid solid, Vector3 by) =>
        new(solid.Triangles.Select(t => new MeshGeometry.Triangle(t.A + by, t.B + by, t.C + by)));

    /// <summary>In the usual size every one of them goes with every other part, on both weapons, but for what the outlines already said.</summary>
    [Fact]
    public void EachFitsEveryPartInTheUsualSize()
    {
        foreach (var frame in CarbineLibrary.AllFrames)
        {
            var fit = new CarbineFit(frame, frame.Range.Usual);
            foreach (var part in CarbineLibrary.All.Where(p => p.Slot is CarbineSlot.Feed or CarbineSlot.Grip))
            {
                Assert.All(CarbineLibrary.All.Where(p => p.Slot != part.Slot), other => Assert.Null(fit.WhyNot(CarbineLibrary.Standard.With(part).With(other))));
            }
        }
    }

    /// <summary>The guard round the trigger has no end that is seen, whatever grip it ends in and however far that leans.</summary>
    [Fact]
    public void TheTriggerGuardEndsInsideEveryGrip()
    {
        foreach (var (frame, size) in CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Ends(frame).Select(size => (frame, size))))
        {
            foreach (var grip in CarbineLibrary.In(CarbineSlot.Grip))
            {
                var bodies = Bodies(frame, size, grip.Key);
                var end = Solid(bodies["trigger guard"]).Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Distinct().OrderBy(p => p.X).Take(4).ToArray();
                var inside = grip.Build(frame.Layout(size)).SelectMany(b => MeshGeometry.Pieces(b.Mesh)).Select(p => new MeshGeometry.Solid(p)).ToArray();
                Assert.All(end, p => Assert.True(inside.Any(solid => MeshGeometry.Inside(solid, p)), $"the guard's end is outside the {grip.Name} on the {frame.Name}: {size}"));
            }
        }
    }

    /// <summary>Of the two magazines side by side each comes out by itself, along its own way, past everything but the mouth it sits in, and past the other.</summary>
    [Fact]
    public void EachOfThePairIsDrawnOutAlongItsOwnWay()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-pair");
            string[] moving = ["pair magazines", "pair soles"];
            var pieces = moving.SelectMany(name => MeshGeometry.Pieces(bodies[name].Mesh)).Select(p => new MeshGeometry.Solid(p)).ToArray();
            var still = bodies.Values.Where(b => !moving.Contains(b.Name)).Select(b => (b.Name, Solid: Solid(b))).ToArray();
            foreach (var side in new[] { -1, 1 })
            {
                bool Own(MeshGeometry.Solid piece) => side * (piece.Box.Min.Z + piece.Box.Max.Z) > 0;
                var (mine, others) = (pieces.Where(Own).ToArray(), pieces.Where(p => !Own(p)).ToArray());
                Assert.Equal(4, mine.Length);
                for (var far = 6; far <= 60; far += 6)
                {
                    var drawn = mine.Select(p => Moved(p, CarbinePair.Way(side).ToVector3() * far * Millimetre)).ToArray();
                    Assert.All(drawn, p => Assert.All(others, o => Assert.False(MeshGeometry.Meet(p, o), $"they meet {far} mm out: {size}")));
                    Assert.All(still, o => Assert.True(
                        (o.Name is "magazine well" or "pair catches" && far < 48) || drawn.All(p => !MeshGeometry.Meet(p, o.Solid)), $"the {o.Name} is in the way {far} mm out on side {side}: {size}"));
                }
            }
        }
    }

    /// <summary>It is as thick as the cartridges are long and no more, so that it lies flat against the body; but for the wing that winds it.</summary>
    [Fact]
    public void TheDrumIsThinAndItsWingIsOnTheLeft()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-drum");
            var (drum, key) = (Solid(bodies["drum"]).Box, Solid(bodies["drum key"]).Box);
            Assert.InRange((drum.Max.Z - drum.Min.Z) * 1000, 54, 60);
            Assert.True(key.Min.Z < drum.Min.Z - 7 * Millimetre && key.Max.Z < drum.Max.Z + 4 * Millimetre);
        }
    }

    /// <summary>Straight from the side every cartridge in the rack is seen, between the channel and the rail and ahead of that.</summary>
    [Fact]
    public void TheCartridgesInTheRackAreSeen()
    {
        foreach (var (frame, size) in Asked)
        {
            var bodies = Bodies(frame, size, "feed-rack").ToDictionary(b => b.Key, b => Solid(b.Value));
            foreach (var name in new[] { "rack cartridges", "rack bullets" })
            {
                foreach (var one in MeshGeometry.Pieces(Bodies(frame, size, "feed-rack")[name].Mesh).Select(p => new MeshGeometry.Solid(p)))
                {
                    // Somewhere along it, from both sides.
                    Assert.All(new[] { 1f, -1f }, side => Assert.Contains(Enumerable.Range(1, 9), step =>
                    {
                        var at = Vector3.Lerp(one.Box.Min, one.Box.Max, step / 10f) with { Y = (one.Box.Min.Y + one.Box.Max.Y) / 2, Z = side };
                        float First(MeshGeometry.Solid solid) => MeshGeometry.Crossings(solid, at, -side * Vector3.UnitZ).DefaultIfEmpty(9).Min();
                        var own = First(one);
                        return own < 9 && bodies.All(b => b.Key == name || First(b.Value) > own);
                    }));
                }
            }
        }
    }

    /// <summary>From the left the magazine rises over the arm, and under the receiver there is nothing but the cover.</summary>
    [Fact]
    public void TheMagazineFromTheLeftRisesAndLeavesTheUndersideFree()
    {
        foreach (var (frame, size) in Asked)
        {
            var side = Solid(Bodies(frame, size, "feed-side")["side magazine"]).Box;
            Assert.True(side.Max.Z < -20 * Millimetre);
            Assert.True(side.Min.Y > -size.ReceiverHeightMm / 2f * Millimetre, $"it hangs under the receiver: {size}");
            Assert.True(side.Max.Y > 45 * Millimetre);
        }
    }

    /// <summary>A gloved finger is some 25 mm thick, and has room ahead of the grip inside the strap also on the shortest receiver.</summary>
    [Fact]
    public void TheStrapLeavesRoomForAGlove()
    {
        foreach (var (frame, size) in Asked)
        {
            var (bodies, hand) = (Bodies(frame, size, "grip-guarded"), frame.Layout(size).Measures.GripHand);
            var from = new Vector3(hand.X, hand.Y - 8, 0.3f) * Millimetre;
            var grip = MeshGeometry.Crossings(Solid(bodies["grip"]), from, Vector3.UnitX)[0];
            var strap = MeshGeometry.Crossings(Solid(bodies["knuckle strap"]), from, Vector3.UnitX)[0];
            Assert.True(strap - grip > 34 * Millimetre, $"{(strap - grip) * 1000} mm: {size}");
        }
    }

    /// <summary>The bench's slider for the magazine does something with every feed but those that say that they keep their length.</summary>
    [Fact]
    public void ALongerMagazineIsAskedOfEveryFeedThatDoesNotKeepItsLength() => Assert.All(
        from frame in CarbineLibrary.AllFrames from feed in CarbineLibrary.In(CarbineSlot.Feed) select (frame, feed), asked =>
        {
            string Form(int length) => string.Join(' ', asked.feed.Build(asked.frame.Layout(asked.frame.Range.Usual with { MagazineMm = length })).Select(b => MeshAssert.Hash(b.Mesh)));
            var (least, usual, most) = (Form(asked.frame.Range.Least.MagazineMm), Form(asked.frame.Range.Usual.MagazineMm), Form(asked.frame.Range.Most.MagazineMm));
            Assert.Equal(asked.feed.Feeding!.KeepsItsLength, least == usual);
            Assert.Equal(asked.feed.Feeding.KeepsItsLength, least == most);
        });
}
