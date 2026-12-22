using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>The rules of the form of anything that stands on the ground, asked of its bodies. They know of no body by name.</summary>
internal sealed class ThingRules
{
    private readonly IReadOnlyList<ThingPart> parts;
    private readonly (string Name, MeshGeometry.Solid Solid)[] pieces;

    public ThingRules(IReadOnlyList<ThingPart> parts)
    {
        this.parts = parts;
        pieces = [.. parts.SelectMany(p => MeshGeometry.Pieces(p.Mesh).Select(m => (p.Name, new MeshGeometry.Solid(m))))];
    }

    /// <summary>Fails with all the faults, each on a line, if there are any.</summary>
    public static void None(IEnumerable<string> faults)
    {
        var all = string.Join("\n", faults);
        Assert.True(all.Length == 0, all);
    }

    public int Triangles => parts.Sum(p => p.Mesh.Indices.Length / 3);

    /// <summary>The smallest box round all of it.</summary>
    public (Vector3 Min, Vector3 Max) Box =>
        (pieces.Select(p => p.Solid.Box.Min).Aggregate(Vector3.Min), pieces.Select(p => p.Solid.Box.Max).Aggregate(Vector3.Max));

    /// <summary>Whether a point is inside any piece.</summary>
    public bool Holds(Vector3 point) => pieces.Any(p => MeshGeometry.Inside(p.Solid, point));

    /// <summary>How far one sees from a point along a way, of length 1, and what is met there: at 99 metres, nothing.</summary>
    public (float Distance, string Name) Look(Vector3 from, Vector3 way) => pieces
        .Select(p => (Distance: MeshGeometry.Crossings(p.Solid, from, way).DefaultIfEmpty(99).Min(), p.Name))
        .Append((Distance: 99f, Name: "")).MinBy(h => h.Distance);

    /// <summary>What is wrong with the bodies' surfaces, one by one.</summary>
    public IEnumerable<string> Unsound()
    {
        foreach (var name in parts.CountBy(p => p.Name).Where(n => n.Value > 1))
        {
            yield return $"{name.Value} bodies are called {name.Key}";
        }

        foreach (var part in parts)
        {
            if (!ShapeChecks.IsClosed(part.Mesh))
            {
                yield return $"{part.Name} is not closed";
            }

            if (MeshGeometry.Pieces(part.Mesh).Any(m => !(ShapeChecks.SignedVolume(m) > 0)))
            {
                yield return $"{part.Name} is turned inside out";
            }

            if (MeshAssert.ZeroAreaTriangles(part.Mesh) > 0)
            {
                yield return $"{part.Name} has triangles of no area";
            }

            if (MeshAssert.Normals(part.Mesh).Any(n => MathF.Abs(n.Length() - 1) > 1e-5f))
            {
                yield return $"{part.Name} has normals that are not of length one";
            }
        }
    }

    /// <summary>The pieces that cannot be reached from the first through pieces that really run into each other.</summary>
    public IEnumerable<string> Floating()
    {
        var left = new HashSet<int>(Enumerable.Range(1, pieces.Length - 1));
        var next = new Queue<int>([0]);
        while (next.TryDequeue(out var a))
        {
            foreach (var b in left.Where(b => MeshGeometry.Meet(pieces[a].Solid, pieces[b].Solid)).ToArray())
            {
                left.Remove(b);
                next.Enqueue(b);
            }
        }

        return left.Select(i => $"{pieces[i].Name} floats at {pieces[i].Solid.Box.Min}");
    }

    /// <summary>The pieces that show a face in the same plane at the same place, where it is seen from outside.</summary>
    public IEnumerable<string> Fighting()
    {
        MeshGeometry.Solid[] all = [.. pieces.Select(p => p.Solid)];
        for (var a = 0; a < all.Length; a++)
        {
            for (var b = a + 1; b < all.Length; b++)
            {
                foreach (var (point, normal) in MeshGeometry.Fights(all[a], all[b]).Where(f => MeshGeometry.Seen(f.Point, f.Normal, all)).Take(1))
                {
                    yield return $"{pieces[a].Name} and {pieces[b].Name} have faces in one plane at {point} looking {normal}";
                }
            }
        }
    }

    /// <summary>
    /// What is wrong with the places where it is worn: each must be named for a body and have at least 0.6 of its strength left
    /// where it is nearest that body.
    /// </summary>
    public IEnumerable<string> Misplaced(IEnumerable<WearPlace> places)
    {
        foreach (var place in places)
        {
            var on = pieces.Where(p => p.Name == place.Name).ToArray();
            if (on.Length == 0)
            {
                yield return $"{place.Name} is worn and is not there";
                continue;
            }

            var near = MathF.Min(on.Min(p => MeshGeometry.Nearest(place, p.Solid)) / place.Radius, 1);
            if ((1 - near * near) * (1 - near * near) < 0.6f)
            {
                yield return $"{place.Name} is worn {place.Cause} beside itself, at {place.From}";
            }

            if (!(place.Radius is >= 0.01f and <= 1f && place.Strength is >= 0.1f and <= 1f
                && MathF.Abs(place.Along.Length() - (place.Cause == WearCause.MovingParts ? 1 : 0)) < 1e-6f))
            {
                yield return $"{place.Name} has a radius, a strength or a way that is not as it should be";
            }
        }
    }
}
