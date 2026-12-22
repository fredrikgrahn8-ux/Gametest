using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What is the rifle's own: that its bolt can be worked, and that it is no carbine.</summary>
public class RifleFrameTests
{
    private const float Millimetre = 0.001f;

    private static readonly WeaponFrame Rifle = CarbineLibrary.FindFrame("frame-rifle");

    private static Dictionary<string, MeshGeometry.Solid> Bodies(WeaponSize size, CarbineParts parts) =>
        Rifle.Assemble(size, parts).ToDictionary(b => b.Name, b => new MeshGeometry.Solid(b.Mesh));

    private static MeshGeometry.Solid Back(TargetPart body, float mm) =>
        new(body.Mesh with { Positions = [.. body.Mesh.Positions.Select((v, i) => i % 3 == 0 ? v - mm * Millimetre : v)] });

    /// <summary>
    /// The bolt with its claw and its handle, all the way back. It is inside the receiver, which is told as a solid body with openings, and round the rod; the handle meets neither. No
    /// stock is in its way, whichever it is.
    /// </summary>
    [Fact]
    public void TheWholeBoltIsPulledBackWithoutMeetingAnything()
    {
        foreach (var size in WeaponSizes.Some(Rifle))
        {
            var bodies = Rifle.Assemble(size, CarbineLibrary.Standard);
            var m = Rifle.Layout(size);
            var others = bodies.Where(b => !Moving.Contains(b.Name)).Concat(CarbineLibrary.In(CarbineSlot.Stock).Skip(1).SelectMany(p => p.Build(m)))
                .Select(b => (b.Name, Solid: new MeshGeometry.Solid(b.Mesh))).ToArray();
            foreach (var body in bodies.Where(b => Moving.Contains(b.Name)))
            {
                string[] round = body.Name == "bolt handle" ? [] : ["receiver", "bolt rod"];
                for (var back = 0; back <= 84; back += 14)
                {
                    var pulled = Back(body, back);
                    Assert.All(others.Where(o => !round.Contains(o.Name)), o =>
                        Assert.False(MeshGeometry.Meet(pulled, o.Solid), $"the {body.Name} meets the {o.Name} {back} mm back: {size}"));
                }
            }

            Assert.True(Back(bodies.Single(b => b.Name == "bolt"), 84).Box.Min.X > 5 * Millimetre, $"the bolt leaves the receiver behind: {size}");
        }
    }

    private static readonly string[] Moving = ["bolt", "bolt claw", "bolt handle"];

    /// <summary>As much ahead of the trigger as the carbine has, 38 mm at 20 mm down and 34 at 26; and from the side the trigger is not behind the knob.</summary>
    [Fact]
    public void AGlovedFingerHasRoomInTheGuardAndTheTriggerIsSeen()
    {
        foreach (var size in WeaponSizes.Some(Rifle))
        {
            var bodies = Bodies(size, CarbineLibrary.Standard);
            foreach (var (down, least) in new[] { (20f, 37.9f), (26f, 34f) })
            {
                var y = -size.ReceiverHeightMm / 2f - down;
                float From(string name, Vector3 from, Vector3 way) => MeshGeometry.Crossings(bodies[name], from * Millimetre, way).DefaultIfEmpty(9).Min() * 1000;
                var trigger = 500 - From("trigger", new Vector3(500, y, 0.2f), -Vector3.UnitX);
                var room = From("trigger guard", new Vector3(trigger + 0.5f, y, 0.2f), Vector3.UnitX) + 0.5f;
                Assert.True(room >= least, $"{room} mm ahead of the trigger {down} mm down: {size}");
                var seen = new Vector3(trigger - 2, y, 300);
                Assert.True(From("trigger", seen, -Vector3.UnitZ) < From("bolt handle", seen, -Vector3.UnitZ), $"the knob hides the trigger: {size}");
            }
        }
    }

    /// <summary>
    /// The hand is as broad as on the carbine, and the guard deeper: so it is drawn up over the middle finger, and between its rear and the grip's foot there is
    /// room for the three fingers that hold.
    /// </summary>
    [Fact]
    public void ThreeFingersHoldBetweenTheGuardAndTheGripsFoot()
    {
        foreach (var size in WeaponSizes.Some(Rifle))
        {
            var bodies = Bodies(size, CarbineLibrary.Standard);
            // Where the middle finger goes round the front of the grip, close under the guard.
            var front = 500 - MeshGeometry.Crossings(bodies["grip"], new Vector3(500, bodies["trigger guard"].Box.Min.Y * 1000, 0.2f) * Millimetre, -Vector3.UnitX).Min() * 1000;
            var guard = Enumerable.Range(1, 3).Min(step =>
                MeshGeometry.Crossings(bodies["trigger guard"], new Vector3(front + 4 * step, -500, 0.2f) * Millimetre, Vector3.UnitY).DefaultIfEmpty(9).Min() * 1000 - 500);
            var room = guard - bodies["grip"].Box.Min.Y * 1000;
            Assert.True(room >= 67, $"{room} mm for three fingers: {size}");
        }
    }

    /// <summary>What a body needs to know of the weapon is told by the weapon: only the rifle asks for more than the carbine, and into a telescope one looks from further off.</summary>
    [Fact]
    public void TheWeaponTellsHowItIsHeld()
    {
        Assert.Equal(WeaponHandling.Usual, CarbineTarget.Frame.Handling);
        Assert.NotEqual(WeaponHandling.Usual, Rifle.Handling);
        var telescope = CarbineLibrary.Find("sight-telescope");
        Assert.All(CarbineLibrary.In(CarbineSlot.Sight), sight => Assert.InRange(sight.EyeRelief, 50, sight == telescope ? 100 : telescope.EyeRelief - 10));
    }

    /// <summary>From below, over all the chassis' length and breadth, it is the chassis or what hangs under it that is seen, and never the round receiver.</summary>
    [Fact]
    public void TheReceiverDoesNotComeOutThroughTheChassis()
    {
        foreach (var size in WeaponSizes.All(Rifle))
        {
            var (receiver, chassis) = (Bodies(size, CarbineLibrary.Standard)["receiver"], Bodies(size, CarbineLibrary.Standard)["chassis"]);
            for (var x = 2f; x < size.ReceiverMm - 2; x += x < 40 ? 3 : 25)
            {
                foreach (var z in new[] { 0.2f, 5f, -5f, 9f, -9f })
                {
                    float First(MeshGeometry.Solid solid) => MeshGeometry.Crossings(solid, new Vector3(x, -500, z) * Millimetre, Vector3.UnitY).DefaultIfEmpty(9).Min();
                    Assert.True(First(chassis) < First(receiver), $"the receiver is seen from below at {x}, {z} mm: {size}");
                }
            }
        }
    }

    [Fact]
    public void TheBoltIsSeenInThePortAndFillsIt()
    {
        foreach (var size in WeaponSizes.Some(Rifle))
        {
            var bodies = Bodies(size, CarbineLibrary.Standard);
            for (var x = 144f; x < 216; x += 8)
            {
                var from = new Vector3(x, 3, 200) * Millimetre;
                float First(string name) => MeshGeometry.Crossings(bodies[name], from, -Vector3.UnitZ).DefaultIfEmpty(9).Min();
                Assert.True(First("bolt") < First("receiver"), $"the bolt is not seen at {x} mm: {size}");
                Assert.True(bodies.Keys.All(name => name == "bolt" || First(name) > First("bolt")), $"something hides the bolt at {x} mm: {size}");
            }
        }
    }

    [Fact]
    public void ItIsLongerAndSlimmerToTheFrontThanAnyCarbineAndItsMagazineIsShort()
    {
        var (longest, least) = (CarbineTarget.Frame.Range.Most, Rifle.Range.Least);
        Assert.True(least.StockMm + least.ReceiverMm + least.BarrelMm > longest.StockMm + longest.ReceiverMm + longest.BarrelMm);
        Assert.True(Rifle.Range.Most.MagazineMm < CarbineTarget.Frame.Range.Least.MagazineMm);
        Assert.All(WeaponSizes.All(Rifle), size =>
        {
            var m = Rifle.Layout(size);
            Assert.True(m.MuzzleRadius < m.BarrelRadius - 2 && m.NarrowsTo > m.NarrowsFrom + 100, $"the barrel hardly narrows: {size}");
        });
    }
}
