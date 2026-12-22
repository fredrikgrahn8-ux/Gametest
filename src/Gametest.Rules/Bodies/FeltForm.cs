using System.Collections;
using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// Triangles as a hand feels for them, three points each. Each has a ball round it, so that how far a point is from the form can
/// be told without looking closely at more than the few that are near: the answer is the same as when all are looked at.
/// </summary>
public sealed class FeltForm : IReadOnlyList<Vector3>
{
    // What a ball is larger than it has to be, for the rounding.
    private const float Spare = 1e-5f;

    private readonly Vector3[] corners;
    private readonly (Vector3 Middle, float Radius)[] balls;

    /// <summary>The form of these triangles.</summary>
    public FeltForm(IEnumerable<Vector3> triangles)
    {
        corners = [.. triangles];
        balls = new (Vector3, float)[corners.Length / 3];
        for (var i = 0; i < balls.Length; i++)
        {
            var (a, b, c) = (corners[3 * i], corners[(3 * i) + 1], corners[(3 * i) + 2]);
            // Round the box's middle: a long thin triangle's ball is then no longer than it is.
            var middle = (Vector3.Min(Vector3.Min(a, b), c) + Vector3.Max(Vector3.Max(a, b), c)) / 2;
            balls[i] = (middle, Math.Max(Vector3.Distance(middle, a), Math.Max(Vector3.Distance(middle, b), Vector3.Distance(middle, c))) + Spare);
        }
    }

    /// <summary>How many points there are, three for each triangle.</summary>
    public int Count => corners.Length;

    /// <inheritdoc/>
    public Vector3 this[int index] => corners[index];

    /// <summary>The distance from the point to the nearest triangle; infinite when there is none.</summary>
    public float Distance(Vector3 point)
    {
        var least = float.PositiveInfinity;
        for (var i = 0; i < balls.Length; i++)
        {
            var reach = least + balls[i].Radius;
            if (Vector3.DistanceSquared(balls[i].Middle, point) < reach * reach)
            {
                least = Math.Min(least, Vector3.Distance(HandClosing.Closest(point, corners[3 * i], corners[(3 * i) + 1], corners[(3 * i) + 2]), point));
            }
        }

        return least;
    }

    /// <inheritdoc/>
    public IEnumerator<Vector3> GetEnumerator() => ((IEnumerable<Vector3>)corners).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => corners.GetEnumerator();
}
