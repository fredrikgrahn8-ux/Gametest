using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// A place on a thing where one cause of wear is at work, in the thing's own coordinates and in metres: everything
/// within a radius of a line from one point to another, most near the line.
/// </summary>
/// <param name="Name">What is there, such as <c>grip hand</c>; there can be two with one name, one to each side.</param>
/// <param name="Cause">What wears there.</param>
/// <param name="From">The line's one end.</param>
/// <param name="To">Its other end, which may be the same point.</param>
/// <param name="Radius">How far from the line it reaches.</param>
/// <param name="Strength">How much it wears on the line, over 0 and at most 1.</param>
/// <param name="Along">The way that something slides there, of length 1; nought where nothing slides.</param>
public sealed record WearPlace(
    string Name, WearCause Cause, Vector3 From, Vector3 To, float Radius, float Strength, Vector3 Along = default)
{
    /// <summary>How far a point is from the line.</summary>
    public float Distance(Vector3 point)
    {
        var line = To - From;
        var length = line.LengthSquared();
        var t = length > 0 ? Math.Clamp(Vector3.Dot(point - From, line) / length, 0f, 1f) : 0f;
        return Vector3.Distance(point, From + t * line);
    }

    /// <summary>
    /// Whether it may reach a mesh: whether the box round it meets the box round any of the mesh's triangles, which is
    /// nearly the same and never says no wrongly.
    /// </summary>
    public bool MayReach(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var reach = new Vector3(Radius);
        var (low, high) = (Vector3.Min(From, To) - reach, Vector3.Max(From, To) + reach);
        Vector3 Point(int corner)
        {
            var i = 3 * mesh.Indices[corner];
            return new Vector3(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]);
        }

        for (var t = 0; t + 2 < mesh.Indices.Length; t += 3)
        {
            var (a, b, c) = (Point(t), Point(t + 1), Point(t + 2));
            var (min, max) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
            if (low.X < max.X && low.Y < max.Y && low.Z < max.Z && high.X > min.X && high.Y > min.Y && high.Z > min.Z)
            {
                return true;
            }
        }

        return false;
    }
}
