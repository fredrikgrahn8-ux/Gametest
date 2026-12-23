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

    /// <summary>The pieces that cannot be reached from those that stand or lie on the ground, through pieces that really run into each other.</summary>
    public IEnumerable<string> Floating()
    {
        var next = new Queue<int>(Enumerable.Range(0, pieces.Length).Where(i => pieces[i].Solid.Box.Min.Y < 0.0005f));
        var left = Enumerable.Range(0, pieces.Length).Except(next).ToHashSet();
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

    /// <summary>
    /// What is wrong with how the loose pieces lie, those that nothing fastens. Each must rest at its foot, within four centimetres of its
    /// lowest point, and in a second place at least so far from there; or it lies, and then rests on either side of its middle. It may touch what it rests on
    /// but not go through it.
    /// </summary>
    /// <param name="loose">Which pieces: by the body's name and the piece's box.</param>
    /// <param name="with">The bodies that go with them, which are no support.</param>
    public IEnumerable<string> Unsupported(Func<string, (Vector3 Min, Vector3 Max), bool> loose, params string[] with)
    {
        const float foot = 0.04f;
        var others = pieces.Where(p => !loose(p.Name, p.Solid.Box) && !with.Contains(p.Name)).ToArray();
        foreach (var (name, solid) in pieces.Where(p => loose(p.Name, p.Solid.Box)))
        {
            var low = solid.Box.Min.Y;
            var touched = others.SelectMany(o => Contacts(solid, o.Solid)).ToArray();
            var feet = touched.Where(t => t.Y < low + foot).ToArray();
            if (feet.Length == 0)
            {
                yield return $"{name} stands on nothing at {solid.Box.Min}";
            }
            else if (!touched.Any(t => feet.All(f => Vector3.Distance(f, t) > 2 * foot) && t.Y > low + foot) && !Lies(solid, feet))
            {
                yield return $"{name} leans on nothing at {solid.Box.Min}";
            }

            foreach (var fault in Through(name, solid, others))
            {
                yield return fault;
            }
        }
    }

    /// <summary>The pieces that another goes through, where from the middle of the one nearly out to its corners there should be only itself.</summary>
    private static IEnumerable<string> Through(string name, MeshGeometry.Solid solid, (string Name, MeshGeometry.Solid Solid)[] others)
    {
        var corners = solid.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Distinct().ToArray();
        var middle = corners.Aggregate((a, b) => a + b) / corners.Length;
        return others.Where(o => corners.Any(c => MeshGeometry.Crossings(o.Solid, middle, Vector3.Normalize(c - middle)).Any(d => d < 0.9f * Vector3.Distance(c, middle))))
            .Select(o => o.Name).Distinct().Select(other => $"{name} goes through the {other} at {solid.Box.Min}");
    }

    /// <summary>The pairs of pieces that meet though they must not.</summary>
    /// <param name="ones">The bodies whose pieces must be clear.</param>
    /// <param name="with">The bodies that go with them or hold them, and may meet them.</param>
    public IEnumerable<string> Meeting(string[] ones, params string[] with) =>
        from one in pieces where ones.Contains(one.Name)
        from other in pieces where !ones.Contains(other.Name) && !with.Contains(other.Name) && MeshGeometry.Meet(one.Solid, other.Solid)
        select $"the {one.Name} goes through the {other.Name} at {Vector3.Max(one.Solid.Box.Min, other.Solid.Box.Min)}";

    /// <summary>Whether something lies on where it is touched: seen from above, its middle is on the line between two of those points, or nearly.</summary>
    private static bool Lies(MeshGeometry.Solid solid, Vector3[] feet)
    {
        static Vector2 Above(Vector3 p) => new(p.X, p.Z);
        var middle = Above((solid.Box.Min + solid.Box.Max) / 2);
        return feet.Any(f => feet.Any(g => Vector2.Dot(Vector2.Normalize(Above(f) - middle), Vector2.Normalize(Above(g) - middle)) < -0.9f));
    }

    /// <summary>Where the edges of either of two surfaces go through the other.</summary>
    private static IEnumerable<Vector3> Contacts(MeshGeometry.Solid a, MeshGeometry.Solid b) => Through(a, b).Concat(Through(b, a));

    private static IEnumerable<Vector3> Through(MeshGeometry.Solid edges, MeshGeometry.Solid faces) =>
        from t in edges.Within(faces.Box, 0)
        from side in new[] { (From: t.A, To: t.B), (From: t.B, To: t.C), (From: t.C, To: t.A) }
        let way = Vector3.Normalize(side.To - side.From)
        from d in MeshGeometry.Crossings(faces, side.From, way)
        where d < Vector3.Distance(side.From, side.To)
        select side.From + d * way;

    /// <summary>
    /// What is seen from a point that looks level towards the thing's middle: the name of the body at each place of a grid that stands
    /// upright through the middle, and an empty one where there is nothing.
    /// </summary>
    /// <param name="eye">Where it is seen from.</param>
    /// <param name="half">Half the grid's width.</param>
    /// <param name="height">Its height from the ground.</param>
    /// <param name="step">The grid's step.</param>
    public string[] Picture(Vector3 eye, float half, float height, float step)
    {
        var away = Vector3.Normalize(new Vector3(eye.X, 0, eye.Z));
        var right = Vector3.Cross(Vector3.UnitY, away);
        var (columns, rows) = ((int)(2 * half / step), (int)(height / step));
        var (names, nearest) = (new string[columns * rows], new float[columns * rows]);
        Array.Fill(names, "");
        Array.Fill(nearest, float.PositiveInfinity);
        (float U, float Up) OnGrid(Vector3 p)
        {
            var on = eye + (p - eye) * (Vector3.Dot(eye, away) / Vector3.Dot(eye - p, away));
            return ((Vector3.Dot(on, right) + half) / step, on.Y / step);
        }

        foreach (var (name, solid) in pieces)
        {
            foreach (var t in solid.Triangles.Where(t => Vector3.Dot(t.Normal, eye - t.A) > 0))
            {
                var (a, b, c) = (OnGrid(t.A), OnGrid(t.B), OnGrid(t.C));
                for (var row = Math.Max(0, (int)MathF.Min(a.Up, MathF.Min(b.Up, c.Up))); row < rows && row <= MathF.Max(a.Up, MathF.Max(b.Up, c.Up)); row++)
                {
                    for (var column = Math.Max(0, (int)MathF.Min(a.U, MathF.Min(b.U, c.U))); column < columns && column <= MathF.Max(a.U, MathF.Max(b.U, c.U)); column++)
                    {
                        var (u, v) = (column + 0.5f, row + 0.5f);
                        float Turn((float U, float Up) p, (float U, float Up) q) => (q.U - p.U) * (v - p.Up) - (q.Up - p.Up) * (u - p.U);
                        var (one, two, three) = (Turn(a, b), Turn(b, c), Turn(c, a));
                        if ((one < 0 || two < 0 || three < 0) && (one > 0 || two > 0 || three > 0))
                        {
                            continue;
                        }

                        var way = Vector3.Normalize((u * step - half) * right + v * step * Vector3.UnitY - eye);
                        var distance = Vector3.Dot(t.A - eye, t.Normal) / Vector3.Dot(way, t.Normal);
                        ref var least = ref nearest[row * columns + column];
                        if (distance < least)
                        {
                            (least, names[row * columns + column]) = (distance, name);
                        }
                    }
                }
            }
        }

        return names;
    }

    /// <summary>The pieces that show a face in the same plane at the same place, where it is seen from outside.</summary>
    public IEnumerable<string> Fighting()
    {
        MeshGeometry.Solid[] all = [.. pieces.Select(p => p.Solid)];
        for (var a = 0; a < all.Length; a++)
        {
            for (var b = a + 1; b < all.Length; b++)
            {
                foreach (var (point, normal) in MeshGeometry.Fights(all[a], all[b]).Where(f => !LooksIntoTheGround(f) && MeshGeometry.Seen(f.Point, f.Normal, all)).Take(1))
                {
                    yield return $"{pieces[a].Name} and {pieces[b].Name} have faces in one plane at {point} looking {normal}";
                }
            }
        }
    }

    private static bool LooksIntoTheGround((Vector3 Point, Vector3 Normal) face) => face.Point.Y < 0.0005f && face.Normal.Y < -0.99f;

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
