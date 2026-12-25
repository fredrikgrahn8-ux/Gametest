namespace Gametest.Generators.Tests;

/// <summary>The ground as it is seen beyond the rules': the highest of all triangles over a place, looked up from the meshes themselves.</summary>
internal sealed class SeenGround
{
    private const double Side = 100;
    private readonly Dictionary<(int, int), List<(Vec A, Vec B, Vec C)>> triangles = [];

    public SeenGround(IEnumerable<Mesh> meshes)
    {
        foreach (var mesh in meshes)
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var (a, b, c) = (At(mesh, mesh.Indices[i]), At(mesh, mesh.Indices[i + 1]), At(mesh, mesh.Indices[i + 2]));
                for (var x = Cell(Math.Min(a.X, Math.Min(b.X, c.X))); x <= Cell(Math.Max(a.X, Math.Max(b.X, c.X))); x++)
                {
                    for (var z = Cell(Math.Min(a.Z, Math.Min(b.Z, c.Z))); z <= Cell(Math.Max(a.Z, Math.Max(b.Z, c.Z))); z++)
                    {
                        (triangles.TryGetValue((x, z), out var here) ? here : triangles[(x, z)] = []).Add((a, b, c));
                    }
                }
            }
        }
    }

    public static Vec At(Mesh mesh, int point) => new(mesh.Positions[3 * point], mesh.Positions[(3 * point) + 1], mesh.Positions[(3 * point) + 2]);

    /// <summary>How high it is at a place; less than anything where there is nothing.</summary>
    public double Height(double x, double z) => triangles.GetValueOrDefault((Cell(x), Cell(z)), []).Select(t => On(t.A, t.B, t.C, x, z)).DefaultIfEmpty(double.MinValue).Max();

    private static int Cell(double metres) => (int)Math.Floor(metres / Side);

    private static double On(Vec a, Vec b, Vec c, double x, double z)
    {
        // How much of each corner there is in the place: the areas on the other side.
        double Area(Vec p, Vec q) => ((p.X - x) * (q.Z - z)) - ((p.Z - z) * (q.X - x));
        var (ofA, ofB, ofC) = (Area(b, c), Area(c, a), Area(a, b));
        var all = ofA + ofB + ofC;
        var (shareA, shareB, shareC) = (ofA / all, ofB / all, ofC / all);
        return Math.Min(shareA, Math.Min(shareB, shareC)) < -1e-6 ? double.MinValue : (shareA * a.Y) + (shareB * b.Y) + (shareC * c.Y);
    }
}
