using System.Numerics;

namespace Gametest.Generators.Tests;

public class CarbineTelescopeTests
{
    /// <summary>Along the line of sight, and a little to each side, there is nothing in the telescope but its two lenses: each is gone into and out of.</summary>
    [Fact]
    public void NothingButTwoLensesIsInTheWayThroughIt()
    {
        var part = CarbineLibrary.Find("sight-telescope");
        foreach (var (frame, size) in CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size))))
        {
            var m = frame.Layout(size);
            var bodies = part.Build(m).ToDictionary(b => b.Name, b => new MeshGeometry.Solid(b.Mesh));
            foreach (var (up, right) in new[] { (0.3, 0.2), (9, 0.2), (-9, 0.3), (0.3, 9), (0.2, -9) })
            {
                var from = new Vector3(-1, (float)((m.SightAxis + up) / 1000), (float)(right / 1000));
                Assert.All(bodies, b => Assert.Equal(b.Key == "telescope lenses" ? 4 : 0, MeshGeometry.Crossings(b.Value, from, Vector3.UnitX).Length));
            }
        }
    }
}
