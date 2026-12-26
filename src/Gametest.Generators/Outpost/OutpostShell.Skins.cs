using System.Numerics;

namespace Gametest.Generators;

/// <summary>What is built of plates rather than of boxes: skins over a form, slabs and frames with round corners, a plate that is bent, and what has been painted on it.</summary>
internal sealed partial class OutpostShell
{
    private const int CornerSteps = 5;

    /// <summary>A flat piece that faces away from a point within what it covers; U and V are said for each corner.</summary>
    public void Facet(ReadOnlySpan<Vector3> corners, ReadOnlySpan<Vector2> laidAt, Vector3 within, Vector3 way, OutpostStuff stuff, float chance, float runs = 0)
    {
        var (middle, across, top) = (Vector3.Zero, Vector3.Zero, float.NegativeInfinity);
        for (var i = 0; i < corners.Length; i++)
        {
            middle += corners[i] / corners.Length;
            across += Vector3.Cross(corners[i], corners[(i + 1) % corners.Length]);
            top = Math.Max(top, corners[i].Y);
        }

        if (across.LengthSquared() < 1e-9f)
        {
            return;
        }

        var isTurned = Vector3.Dot(across, middle - within) < 0;
        var normal = Vector3.Normalize(isTurned ? -across : across);
        var u = Vector3.Normalize(way - (Vector3.Dot(way, normal) * normal));
        var first = positions.Count / 3;
        for (var i = 0; i < corners.Length; i++)
        {
            Point(corners[i], normal, u, laidAt[i], stuff, chance, runs + top - corners[i].Y);
        }

        for (var i = 2; i < corners.Length; i++)
        {
            Three(first, first + (isTurned ? i : i - 1), first + (isTurned ? i - 1 : i));
        }
    }

    /// <summary>A skin over a form that is told by its sections, one after the other along x, each with the same number of points. Its U is x, and its V how far it is along the section.</summary>
    /// <param name="sections">The sections, from the first point to the last; they are open.</param>
    /// <param name="within">A point within the form.</param>
    /// <param name="stuffAt">What a piece is made of, by its section and its place in that; null where there is a hole.</param>
    /// <param name="chance">Its number of chance.</param>
    public void Skin(IReadOnlyList<Vector3[]> sections, Vector3 within, Func<int, int, OutpostStuff?> stuffAt, float chance)
    {
        for (var i = 0; i + 1 < sections.Count; i++)
        {
            var gone = 0f;
            for (var k = 0; k + 1 < sections[i].Length; k++)
            {
                var (a, b, c, d) = (sections[i][k], sections[i + 1][k], sections[i + 1][k + 1], sections[i][k + 1]);
                var on = gone + Vector3.Distance(sections[1][k], sections[1][k + 1]);
                if (stuffAt(i, k) is { } stuff)
                {
                    Facet([a, b, c, d], [new(a.X, gone), new(b.X, gone), new(c.X, on), new(d.X, on)], within with { X = (a.X + b.X) / 2 }, Vector3.UnitX, stuff, chance);
                }

                gone = on;
            }
        }
    }

    /// <summary>A slab whose outline has round corners, seen from +z: its front has a broken edge.</summary>
    public void Rounded(Vector3 from, Vector3 to, float radius, OutpostStuff stuff, float edge = Edge, float chance = -1, bool hasBack = false, Matrix4x4? within = null)
    {
        var before = Frame;
        Frame = (within ?? Matrix4x4.Identity) * before;
        var own = chance >= 0 ? chance : Chance();
        bodies++;
        edge = level > 0 ? 0 : edge;
        var (outer, inner) = (Outline(from, to, radius, 0), Outline(from, to, radius, edge));
        var front = to.Z - edge;
        Ring((outer, from.Z), (outer, front), 1, 0, to.Y, stuff, own);
        if (edge > 0)
        {
            Ring((outer, front), (inner, to.Z), 1, 1, to.Y, stuff, own);
        }

        Flat([.. inner.Select(p => p with { Z = to.Z })], stuff, new Vector2(inner[0].X - from.X, inner[0].Y - from.Y), 0, own, Vector3.UnitX);
        if (hasBack)
        {
            Flat([.. outer.Reverse().Select(p => p with { Z = from.Z })], stuff, default, 0, own, -Vector3.UnitX);
        }

        Frame = before;
    }

    /// <summary>A frame with round corners, seen from +z, so wide from its outer side to its inner.</summary>
    public void Frames(Vector3 from, Vector3 to, float radius, float wide, OutpostStuff stuff, float chance = -1)
    {
        var own = chance >= 0 ? chance : Chance();
        bodies++;
        var (outer, inner) = (Outline(from, to, radius, 0), Outline(from, to, radius, wide));
        Ring((outer, from.Z), (outer, to.Z), 1, 0, to.Y, stuff, own);
        Ring((outer, to.Z), (inner, to.Z), 0, 1, to.Y, stuff, own);
        Ring((inner, to.Z), (inner, from.Z), -1, 0, to.Y, stuff, own);
    }

    /// <summary>A band all round, from one outline to another, each at its own z. Round a corner it is as smooth as the corner is meant: lit flat by flat, and with the hull's plates begun anew on each, it would be splinters.</summary>
    /// <param name="near">The outline it goes from.</param>
    /// <param name="far">The outline it goes to.</param>
    /// <param name="outward">How much it faces out from the middle; less than nothing is in toward it.</param>
    /// <param name="forward">How much it faces toward +z.</param>
    /// <param name="top">How high up the edge is that water runs from.</param>
    /// <param name="stuff">What it is made of.</param>
    /// <param name="own">Its number of chance.</param>
    private void Ring((Vector3[] Line, float Z) near, (Vector3[] Line, float Z) far, float outward, float forward, float top, OutpostStuff stuff, float own)
    {
        var count = near.Line.Length;
        // Each length of it is a body, as it is when it is flat.
        bodies += count;
        var first = positions.Count / 3;
        var (gone, before) = (0f, 0);
        var isSharp = count == 4;
        var points = isSharp ? 2 * count : count + 1;
        for (var i = 0; i < points; i++)
        {
            var (at, turn) = Meets(i, count);
            var (sin, cos) = MathF.SinCos(turn);
            var normal = new Vector3(outward * cos, outward * sin, forward);
            gone += Vector3.Distance(near.Line[at], near.Line[before]);
            before = at;
            foreach (var (line, z) in new[] { near, far })
            {
                var point = line[at] with { Z = z };
                var (way, lies) = forward > 0 ? (Vector3.UnitX, new Vector2(point.X, point.Y)) : (new Vector3(-sin, cos, 0), new Vector2(gone, outward * z));
                Point(point, normal, way, lies, stuff, own, top - point.Y);
            }
        }

        for (var i = 0; i < count; i++)
        {
            var a = first + (2 * i * (isSharp ? 2 : 1));
            Four(a, a + 2, a + 3, a + 1, false);
        }
    }

    // A ring's points one after the other: which of its outline's, and which way it faces there. Sharp corners have a point for each of the two sides that meet there; round ones have one for each step, and the first comes again at the end.
    private static (int At, float Turn) Meets(int i, int count)
    {
        if (count == 4)
        {
            return ((i + 1) / 2 % count, MathF.PI / 2 * ((i / 2) - 1));
        }

        var (at, steps) = (i % count, count / 4);
        return (at, MathF.PI / 2 * ((at / steps) - 1 + (at % steps / (steps - 1f))));
    }

    /// <summary>A plate that is bent along x: its line from one end to the other, as z and y, going toward lower z; so thick below that line.</summary>
    public void Bent(IReadOnlyList<Vector2> line, float west, float east, float thick, OutpostStuff stuff, OutpostStuff under, float chance = -1)
    {
        var own = chance >= 0 ? chance : Chance();
        bodies++;
        var low = new Vector2[line.Count];
        for (var i = 0; i < line.Count; i++)
        {
            var goes = Vector2.Normalize(line[Math.Min(i + 1, line.Count - 1)] - line[Math.Max(i - 1, 0)]);
            low[i] = line[i] - (thick * new Vector2(goes.Y, -goes.X));
        }

        var gone = 0f;
        for (var i = 0; i + 1 < line.Count; i++)
        {
            var (a, b, c, d) = (line[i], line[i + 1], low[i + 1], low[i]);
            var within = At((a + b + c + d) / 4, (west + east) / 2);
            var on = gone + Vector2.Distance(a, b);
            Facet([At(a, west), At(a, east), At(b, east), At(b, west)], [new(west, gone), new(east, gone), new(east, on), new(west, on)], within, Vector3.UnitX, stuff, own);
            Facet([At(d, west), At(d, east), At(c, east), At(c, west)], [new(west, gone), new(east, gone), new(east, on), new(west, on)], within, Vector3.UnitX, under, own);
            foreach (var x in new[] { west, east })
            {
                Facet([At(a, x), At(b, x), At(c, x), At(d, x)], [new(gone, 0), new(on, 0), new(on, thick), new(gone, thick)], within, Vector3.UnitZ, stuff, own);
            }

            gone = on;
        }

        foreach (var i in new[] { 0, line.Count - 1 })
        {
            var within = At((line[i == 0 ? 1 : i - 1] + low[i == 0 ? 1 : i - 1]) / 2, (west + east) / 2);
            Facet([At(line[i], west), At(line[i], east), At(low[i], east), At(low[i], west)], [new(west, 0), new(east, 0), new(east, thick), new(west, thick)], within, Vector3.UnitX, stuff, own);
        }

        static Vector3 At(Vector2 p, float x) => new(x, p.Y, p.X);
    }

    /// <summary>A body with the same section, as z and y, all along x: the section bulges nowhere inward.</summary>
    public void Prism(IReadOnlyList<Vector2> section, float west, float east, OutpostStuff stuff, float chance = -1)
    {
        var own = chance >= 0 ? chance : Chance();
        bodies++;
        var middle = section.Aggregate(Vector2.Zero, (sum, p) => sum + p) / section.Count;
        var within = new Vector3((west + east) / 2, middle.Y, middle.X);
        var gone = 0f;
        for (var i = 0; i < section.Count; i++)
        {
            var (a, b) = (section[i], section[(i + 1) % section.Count]);
            var on = gone + Vector2.Distance(a, b);
            Facet([new(west, a.Y, a.X), new(east, a.Y, a.X), new(east, b.Y, b.X), new(west, b.Y, b.X)], [new(west, gone), new(east, gone), new(east, on), new(west, on)], within, Vector3.UnitX, stuff, own);
            gone = on;
        }

        foreach (var x in new[] { west, east })
        {
            Facet([.. section.Select(p => new Vector3(x, p.Y, p.X))], [.. section], within, Vector3.UnitZ, stuff, own);
        }
    }

    /// <summary>A hole in a wall of layers, seen from outside: its corners are filled out round, and its sides go in as deep as it is said.</summary>
    /// <param name="corner">Its lower left corner.</param>
    /// <param name="way">Which way the wall goes.</param>
    /// <param name="out_">Out of the wall.</param>
    /// <param name="size">How wide and how high it is.</param>
    /// <param name="round">How round its corners are.</param>
    /// <param name="deep">How far in its sides go.</param>
    /// <param name="stuff">What the wall is made of.</param>
    public void Hollow(Vector3 corner, Vector3 way, Vector3 out_, Vector2 size, float round, float deep, OutpostStuff stuff)
    {
        var before = Frame;
        Frame = new Matrix4x4(way.X, way.Y, way.Z, 0, 0, 1, 0, 0, out_.X, out_.Y, out_.Z, 0, corner.X, corner.Y, corner.Z, 1) * before;
        var own = Chance(3);
        // A door's hole goes down to its floor, and has no round corners there.
        var line = Outline(Vector3.Zero, new Vector3(size, 0), round, 0);
        Vector3[] corners = [new(size.X, 0, 0), new(size, 0), new(0, size.Y, 0), Vector3.Zero];
        for (var i = 0; i < line.Length; i++)
        {
            var (a, b) = (line[i], line[(i + 1) % line.Length]);
            var in_ = new Vector3(0, 0, -deep);
            Flat([a, b, b + in_, a + in_], stuff, new Vector2(a.X, a.Y), 0.5f, own);
            var filled = corners[i / (line.Length / 4)];
            if (level < 2 && i % (line.Length / 4) < (line.Length / 4) - 1)
            {
                Flat([filled, b, a], stuff, new Vector2(filled.X, filled.Y), 0.5f, own, Vector3.UnitX);
            }
        }

        Frame = before;
    }

    /// <summary>The round corner between a wall and the one that begins where it ends.</summary>
    public void RoundCorner(Vector3 corner, (Vector3 Way, Vector3 Next) ways, float round, (float Low, float High) goes, OutpostStuff stuff, float start = 0)
    {
        var (way, next) = ways;
        var chance = Coat < 0 ? Chance() : Coat;
        var steps = level switch { 0 => 9, 1 => 4, _ => 1 };
        var middle = corner - (way * round) + (next * round);
        var (out_, nextOut) = (Vector3.Cross(way, Vector3.UnitY), Vector3.Cross(next, Vector3.UnitY));
        var first = positions.Count / 3;
        for (var i = 0; i <= steps; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.PI / 2 * i / steps);
            var (outward, along_) = ((cos * out_) + (sin * nextOut), (cos * way) + (sin * next));
            foreach (var y in new[] { goes.Low, goes.High })
            {
                Point(middle + (round * outward) + (Vector3.UnitY * y), outward, along_, new Vector2(start + (round * MathF.PI / 2 * i / steps), y - goes.Low), stuff, chance, goes.High - y);
            }
        }

        for (var i = 0; i < steps; i++)
        {
            var at = first + (2 * i);
            Four(at, at + 2, at + 3, at + 1, false);
        }
    }

    /// <summary>Signs painted through a stencil on what is in the frame's xy plane: digits, a dash. They begin at x and stand on y.</summary>
    public void Stencil(string text, float x, float y, float high, float chance, float z = 0)
    {
        if (level > 1)
        {
            return;
        }

        var (unit, wide) = (high / 4, 0.62f * high / 4);
        foreach (var sign in text)
        {
            foreach (var line in Strokes(sign))
            {
                for (var i = 0; i + 1 < line.Length; i++)
                {
                    var (a, b) = (line[i] * unit, line[i + 1] * unit);
                    var way = Vector2.Normalize(b - a);
                    var side = new Vector2(way.Y, -way.X) * wide / 2;
                    // A little longer than its line, so that two meet in a corner.
                    (a, b) = (a - (way * wide * 0.2f), b + (way * wide * 0.2f));
                    Flat([On(a + side), On(b + side), On(b - side), On(a - side)], OutpostStuff.Mark, new Vector2(x + a.X, y + a.Y), 0, chance);
                }
            }

            x += (sign == '-' ? 2.2f : 3.1f) * unit;
        }

        Vector3 On(Vector2 p) => new(x + p.X, y + p.Y, z);
    }

    // A sign's strokes on a grid two wide and four high, with the gaps that a stencil has.
    private static Vector2[][] Strokes(char sign) => sign switch
    {
        '0' => [[new(0.85f, 0), new(0.5f, 0), new(0, 0.5f), new(0, 3.5f), new(0.5f, 4), new(0.85f, 4)], [new(1.15f, 4), new(1.5f, 4), new(2, 3.5f), new(2, 0.5f), new(1.5f, 0), new(1.15f, 0)]],
        '1' => [[new(0.4f, 3.4f), new(1, 4), new(1, 0)]],
        '2' => [[new(0, 3.3f), new(0.5f, 4), new(1.5f, 4), new(2, 3.5f), new(2, 2.7f), new(0, 0.5f)], [new(0, 0), new(2, 0)]],
        '3' => [[new(0, 3.5f), new(0.5f, 4), new(1.5f, 4), new(2, 3.5f), new(2, 2.5f), new(1.5f, 2.05f)], [new(0.7f, 2.05f), new(1.5f, 2.05f), new(2, 1.6f), new(2, 0.5f), new(1.5f, 0), new(0.5f, 0), new(0, 0.5f)]],
        '4' => [[new(1.2f, 4), new(0, 1.3f), new(1.2f, 1.3f)], [new(1.6f, 2.6f), new(1.6f, 0)], [new(1.75f, 1.3f), new(2.1f, 1.3f)]],
        '7' => [[new(0, 4), new(2, 4), new(1.2f, 2.2f)], [new(1.1f, 1.8f), new(0.6f, 0)]],
        '8' => [[new(0.8f, 0), new(0.5f, 0), new(0, 0.5f), new(0, 1.6f), new(0.45f, 2.05f), new(0, 2.5f), new(0, 3.5f), new(0.5f, 4), new(0.8f, 4)], [new(1.2f, 4), new(1.5f, 4), new(2, 3.5f), new(2, 2.5f), new(1.55f, 2.05f), new(2, 1.6f), new(2, 0.5f), new(1.5f, 0), new(1.2f, 0)]],
        'V' => [[new(0, 4), new(0.9f, 0)], [new(1.1f, 0), new(2, 4)]],
        'L' => [[new(0, 4), new(0, 0.3f)], [new(0.3f, 0), new(1.8f, 0)]],
        '-' => [[new(0.1f, 2), new(1.3f, 2)]],
        _ => [],
    };

    /// <summary>The outline of a rectangle with round corners, counter-clockwise from +z, drawn in so far.</summary>
    private Vector3[] Outline(Vector3 from, Vector3 to, float radius, float @in)
    {
        var steps = level switch { 0 => CornerSteps, 1 => 2, _ => 0 };
        // A little of each side is left straight: two corners that met would leave an edge with no length, and so no direction.
        var most = 0.49f * Math.Min(to.X - from.X, to.Y - from.Y);
        var round = Math.Min(radius, most);
        var own = Math.Max(round - @in, 0.001f);
        Vector2[] middles = [new(to.X - round, from.Y + round), new(to.X - round, to.Y - round), new(from.X + round, to.Y - round), new(from.X + round, from.Y + round)];
        if (steps == 0)
        {
            return [new(from.X + @in, from.Y + @in, 0), new(to.X - @in, from.Y + @in, 0), new(to.X - @in, to.Y - @in, 0), new(from.X + @in, to.Y - @in, 0)];
        }

        // Where it is drawn in further than its corners are round, the corners are nearly sharp, further in.
        var more = Math.Max(@in - round, 0);
        var points = new Vector3[4 * (steps + 1)];
        for (var i = 0; i < points.Length; i++)
        {
            var (corner, step) = (i / (steps + 1), i % (steps + 1));
            var (sin, cos) = MathF.SinCos((MathF.PI / 2 * (corner - 1)) + (MathF.PI / 2 * step / steps));
            var inward = more * new Vector2(corner < 2 ? -1 : 1, corner is 1 or 2 ? -1 : 1);
            var at = middles[corner] + inward + (own * new Vector2(cos, sin));
            points[i] = new Vector3(at, 0);
        }

        return points;
    }
}
