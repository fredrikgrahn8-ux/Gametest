namespace Gametest.Generators;

/// <summary>Flat pieces, each with its own points and its own colour.</summary>
internal sealed class WreckMaker
{
    private readonly MeshBuilder builder = new();
    private readonly List<byte> colours = [];

    /// <summary>A corner of a flat piece.</summary>
    /// <param name="At">Where it is.</param>
    /// <param name="Moves">How much the wind moves it, 0 to 1.</param>
    /// <param name="Looks">Which way it looks, where the piece is a side of something round; else as the piece does.</param>
    private readonly record struct Corner(Vec At, double Moves = 0, Vec? Looks = null);

    /// <summary>A flat piece that looks this way.</summary>
    private void Face(Vec a, Vec b, Vec c, Vec d, Vec outward, (double R, double G, double B) tone) => Lay(new(a), new(b), new(c), new(d), outward, tone);

    private void Lay(Corner a, Corner b, Corner c, Corner d, Vec outward, (double R, double G, double B) tone)
    {
        var square = (c.At - a.At).Cross(d.At - b.At);
        if (square.Dot(square) < 1e-14)
        {
            return;
        }

        var looks = square.Unit();
        if (looks.Dot(outward) < 0)
        {
            (b, d, looks) = (d, b, looks * -1);
        }

        var first = Put(a, looks, tone);
        Put(b, looks, tone);
        Put(c, looks, tone);
        Put(d, looks, tone);
        builder.Triangle(first, first + 1, first + 2);
        builder.Triangle(first, first + 2, first + 3);
    }

    private int Put(Corner corner, Vec looks, (double R, double G, double B) tone)
    {
        var (p, n) = (corner.At, corner.Looks ?? looks);
        colours.AddRange([Byte(tone.R), Byte(tone.G), Byte(tone.B), (byte)Math.Round(255 * corner.Moves)]);
        return builder.Vertex((float)p.X, (float)p.Y, (float)p.Z, (float)n.X, (float)n.Y, (float)n.Z);
    }

    /// <summary>A plate of a hull that is seen from within too, and is dark there.</summary>
    public void Panel(Vec a, Vec b, Vec c, Vec d, (double R, double G, double B) tone, Vec inside)
    {
        var outward = ((a + b + c + d) * 0.25) - inside;
        Face(a, b, c, d, outward, tone);
        var inner = outward.Unit() * -0.35;
        Face(a + inner, b + inner, c + inner, d + inner, outward * -1, LandWrecks.Bright(LandWrecks.Frame, 0.6));
    }

    /// <summary>A thin piece that is seen from both its sides.</summary>
    public void Sheet(Vec a, Vec b, Vec c, Vec d, (double R, double G, double B) tone)
    {
        var looks = (c - a).Cross(d - b);
        Face(a, b, c, d, looks, tone);
        Face(a, b, c, d, looks * -1, LandWrecks.Bright(tone, 0.8));
    }

    /// <summary>A plate on the ground, with its edges down.</summary>
    public void Plate(Vec a, Vec b, Vec c, Vec d, double thick, (double R, double G, double B) tone)
    {
        var up = new Vec(0, 1, 0);
        var middle = (a + b + c + d) * 0.25;
        Face(a, b, c, d, up, tone);
        foreach (var (p, q) in new[] { (a, b), (b, c), (c, d), (d, a) })
        {
            Face(p, q, q - (up * thick), p - (up * thick), ((p + q) * 0.5) - middle, LandWrecks.Bright(tone, 0.55));
        }
    }

    /// <summary>A straight piece with four sides.</summary>
    /// <param name="moves">How much the wind moves it where it begins and where it ends, 0 to 1.</param>
    /// <param name="isRound">Whether its points look away from its middle, as a cord's: a shader can draw it broader then.</param>
    public void Beam(Vec from, Vec to, double wide, (double R, double G, double B) tone, (double From, double To) moves = default, bool isRound = false)
    {
        var way = (to - from).Unit();
        var aside = way.Cross(Math.Abs(way.Y) > 0.9 ? new Vec(1, 0, 0) : new Vec(0, 1, 0)).Unit() * (wide / 2);
        var up = aside.Unit().Cross(way) * (wide / 2);
        foreach (var (n, m) in new[] { (aside, up), (up, aside), (aside * -1, up), (up * -1, aside) })
        {
            var (first, last) = isRound ? ((Vec?)(n + m).Unit(), (Vec?)(n - m).Unit()) : (null, null);
            Lay(new(from + n + m, moves.From, first), new(to + n + m, moves.To, first), new(to + n - m, moves.To, last), new(from + n - m, moves.From, last), n, tone);
        }
    }

    /// <summary>An upright post with a lid.</summary>
    public void Post(Vec from, Vec to, double half, (double R, double G, double B) tone)
    {
        Vec[] corners = [new(half, 0, half), new(-half, 0, half), new(-half, 0, -half), new(half, 0, -half)];
        for (var i = 0; i < 4; i++)
        {
            var (p, q) = (corners[i], corners[(i + 1) % 4]);
            Face(from + p, from + q, to + q, to + p, p + q, tone);
        }

        Face(to + corners[0], to + corners[1], to + corners[2], to + corners[3], new Vec(0, 1, 0), tone);
    }

    public void Hoop(IReadOnlyList<Vec> corners, double wide, (double R, double G, double B) tone)
    {
        for (var i = 0; i < corners.Count; i++)
        {
            Beam(corners[i], corners[(i + 1) % corners.Count], wide, tone);
        }
    }

    public void Slab(Vec from, Vec to, Vec aside, double half, double thick, (double R, double G, double B) tone)
    {
        var way = (to - from).Unit();
        var up = aside.Cross(way).Unit() * (thick / 2);
        var out_ = aside.Unit() * half;
        Vec[] ends = [from, to];
        Face(from + out_ + up, to + out_ + up, to - out_ + up, from - out_ + up, up, tone);
        Face(from + out_ - up, to + out_ - up, to - out_ - up, from - out_ - up, up * -1, LandWrecks.Bright(tone, 0.6));
        Face(from + out_ + up, to + out_ + up, to + out_ - up, from + out_ - up, out_, tone);
        Face(from - out_ + up, to - out_ + up, to - out_ - up, from - out_ - up, out_ * -1, tone);
        foreach (var (end, i) in ends.Select((e, i) => (e, i)))
        {
            Face(end + out_ + up, end - out_ + up, end - out_ - up, end + out_ - up, way * (i == 0 ? -1 : 1), tone);
        }
    }

    /// <summary>An engine's bell, open at its end.</summary>
    public void Bell(Vec foot, Vec way, double narrow, double wide, double length, (double R, double G, double B) tone)
    {
        const int sides = 12;
        var aside = way.Cross(new Vec(0, 1, 0)).Unit();
        var up = aside.Cross(way).Unit();
        Vec At(double s, int k)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * k / sides);
            var r = narrow + ((wide - narrow) * Math.Sqrt(s));
            return foot + (way * (length * s)) + (aside * (r * cos)) + (up * (r * sin));
        }

        foreach (var (from, to) in new[] { (0.0, 0.3), (0.3, 1.0) })
        {
            for (var k = 0; k < sides; k++)
            {
                Panel(At(from, k), At(to, k), At(to, k + 1), At(from, k + 1), tone, foot + (way * (length * from)));
            }
        }
    }

    public LandWreck Done(string name, (double X, double Y, double Z) middle) => new(name, builder.Build(), [.. colours], middle);

    // As the eye sees it: Godot's vertex colours are told to be so.
    private static byte Byte(double light)
    {
        var l = Math.Clamp(light, 0, 1);
        return (byte)Math.Round(255 * (l <= 0.0031308 ? 12.92 * l : (1.055 * Math.Pow(l, 1 / 2.4)) - 0.055));
    }
}
