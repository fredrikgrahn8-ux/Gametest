using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What is the rifle's own: that its bolt can be worked, and that it is no carbine.</summary>
public class RifleFrameTests
{
    private const float Millimetre = 0.001f;

    private static readonly WeaponFrame Rifle = CarbineLibrary.FindFrame("frame-rifle");

    private static Dictionary<string, MeshGeometry.Solid> Bodies(WeaponSize size, CarbineParts parts) =>
        Rifle.Assemble(size, parts).ToDictionary(b => b.Name, b => new MeshGeometry.Solid(b.Mesh));

    /// <summary>The parts leave the room that the frame asks for, which the rules see to; this is the way through the frame's own bodies.</summary>
    [Fact]
    public void TheBoltsHandleIsPulledBackAllTheWayWithoutMeetingAnything()
    {
        foreach (var size in WeaponSizes.Some(Rifle))
        {
            var handle = Rifle.Assemble(size, CarbineLibrary.Standard).Single(b => b.Name == "bolt handle").Mesh;
            var others = Bodies(size, CarbineLibrary.Standard).Where(b => b.Key is not ("bolt handle" or "bolt")).ToArray();
            for (var back = 0; back <= 84; back += 14)
            {
                var pulled = new MeshGeometry.Solid(handle with { Positions = [.. handle.Positions.Select((v, i) => i % 3 == 0 ? v - back * Millimetre : v)] });
                Assert.All(others, b => Assert.False(MeshGeometry.Meet(pulled, b.Value), $"the handle meets the {b.Key} {back} mm back: {size}"));
            }
        }
    }

    [Fact]
    public void TheBoltIsSeenInThePortAndFillsIt()
    {
        foreach (var size in WeaponSizes.Some(Rifle))
        {
            var bodies = Bodies(size, CarbineLibrary.Standard);
            for (var x = 126f; x < 198; x += 8)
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
