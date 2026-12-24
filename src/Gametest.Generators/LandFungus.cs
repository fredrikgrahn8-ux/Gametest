namespace Gametest.Generators;

/// <summary>The form of something that grows without leaves.</summary>
/// <param name="Mesh">Its form, of size one where nothing else is said: as broad as it is, from its middle out, is about a half.</param>
/// <param name="Colours">Four bytes a point: its colour, and how open that place is to the sky.</param>
/// <param name="High">How high it stands, of the same size.</param>
/// <param name="Wide">How far out from its middle it reaches.</param>
public sealed record LandFungusForm(Mesh Mesh, byte[] Colours, float High, float Wide);

/// <summary>
/// What grows on the highland in the wet and in the lee, in the place of the bushes that an Earth moor has: plates on short feet, fingers in tight bunches, and ruffled crusts that lie flat. They are of the world's own, and dull
/// in colour: wine, slate and bone. None is higher than a hand is long, but for its size.
/// </summary>
public static class LandFungus
{
    /// <summary>How many sorts there are: plates, fingers, crusts.</summary>
    public const int Sorts = 3;

    /// <summary>How many forms there are of each sort.</summary>
    public const int FormsEach = 2;

    private static readonly (double R, double G, double B) Wine = (0.095, 0.04, 0.045);
    private static readonly (double R, double G, double B) Plum = (0.15, 0.09, 0.11);
    private static readonly (double R, double G, double B) Bone = (0.27, 0.225, 0.175);
    private static readonly (double R, double G, double B) Slate = (0.095, 0.12, 0.115);
    private static readonly (double R, double G, double B) Rust = (0.17, 0.09, 0.055);
    private static readonly (double R, double G, double B) Soot = (0.04, 0.02, 0.028);
    private static readonly (double R, double G, double B) Sulphur = (0.3, 0.215, 0.1);

    /// <summary>One of the forms.</summary>
    /// <param name="sort">Which sort.</param>
    /// <param name="form">Which of its forms.</param>
    /// <param name="isFar">Whether it is for some way off, with under half of the triangles.</param>
    public static LandFungusForm Build(int sort, int form, bool isFar = false) => sort switch
    {
        0 => Plates(form, isFar ? 6 : 14),
        1 => Fingers(form, isFar ? 3 : 6),
        _ => Crust(form, isFar ? 9 : 20),
    };

    /// <summary>
    /// A wind comb (<see cref="LandCombs"/>): stiff ribs in a fan across the wind, which goes along z, bellied out by it as a sail is; threads from rib to rib that the fog's drops hang in; and a brim that is
    /// paler, where it grows. From some way off it is one dark leaf with a pale brim.
    /// </summary>
    /// <param name="form">Which of its forms.</param>
    /// <param name="isFar">Whether it is for some way off.</param>
    public static LandFungusForm Comb(int form, bool isFar = false)
    {
        var maker = new Maker();
        const double spread = 1.38;
        const double foot = 0.09;
        double Chance(int row) => HighlandStone.Chance(row, 270 + form);
        double Tall(double turn) => (0.86 + (0.09 * Math.Sin((3 * turn) + (6 * Chance(1))))) * Math.Pow(Math.Cos(0.7 * turn), 0.5);
        Vec At(double turn, double share)
        {
            var out_ = foot + ((Tall(turn) - foot) * share);
            return new Vec(0.92 * out_ * Math.Sin(turn), (out_ * Math.Cos(turn)) - (0.05 * share), 0.3 * share * share * Math.Cos(turn));
        }

        if (isFar)
        {
            for (var i = 0; i < 5; i++)
            {
                var (a, b) = (spread * ((2 * i / 5.0) - 1), spread * ((2 * (i + 1) / 5.0) - 1));
                maker.Leaf(At(a, 0), At(b, 0), At(a, 0.8), At(b, 0.8), Soot, Wine, 0.8);
                maker.Leaf(At(a, 0.8), At(b, 0.8), At(a, 1), At(b, 1), Rust, Sulphur, 1);
            }

            return maker.Done();
        }

        var ribs = 15 + (2 * form);
        for (var i = 0; i < ribs; i++)
        {
            var turn = spread * ((2.0 * i / (ribs - 1)) - 1);
            const int joints = 4;
            for (var k = 0; k < joints; k++)
            {
                var (low, high) = (k / (double)joints, (k + 1) / (double)joints);
                var (thick, thin) = (0.052 * (1 - (0.35 * low)), 0.052 * (1 - (0.35 * high)));
                maker.Leaf(At(turn - thick, low), At(turn + thick, low), At(turn - thin, high), At(turn + thin, high), k == 0 ? Soot : Mixed(Soot, Wine, low), k == joints - 1 ? Sulphur : Mixed(Soot, Wine, high), 0.5 + (0.5 * high));
            }
        }

        foreach (var (share, broad, tone) in new[] { (0.42, 0.02, Wine), (0.6, 0.02, Wine), (0.77, 0.024, Mixed(Wine, Rust, 0.6)), (0.95, 0.05, Sulphur) })
        {
            const int cells = 12;
            for (var i = 0; i < cells; i++)
            {
                var (a, b) = (spread * ((2 * i / (double)cells) - 1), spread * ((2 * (i + 1) / (double)cells) - 1));
                maker.Leaf(At(a, share), At(b, share), At(a, share + broad), At(b, share + broad), tone, tone, 0.4 + (0.6 * share));
            }
        }

        return maker.Done();
    }

    /// <summary>Broad plates over and beside each other, each on a short foot: slate above with a pale brim, and wine-red under it.</summary>
    private static LandFungusForm Plates(int form, int around)
    {
        var maker = new Maker();
        for (var i = 0; i < 6 + form; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 16) + row, 210 + form);
            var (sin, cos) = Math.SinCos((2.4 * i) + Chance(0));
            var away = i == 0 ? 0 : 0.17 + (0.05 * i);
            var broad = 0.24 - (0.022 * i) + (0.05 * Chance(1));
            var high = 0.31 - (0.045 * i) + (0.05 * Chance(2));
            var turn = 6.28 * Chance(3);
            double Waves(double a, double r) => 1 + (r * ((0.09 * Math.Sin((3 * a) + turn)) + (0.05 * Math.Sin((5 * a) + (2 * turn)))));
            maker.Turned(away * cos, away * sin, around, Waves, (0.1 * cos, 0.1 * sin),
            [
                (0.3 * broad, -0.05, Wine, 0.35), (0.2 * broad, 0.45 * high, Wine, 0.45), (0.86 * broad, high - 0.03, Plum, 0.55), (broad, high, Bone, 1),
                (0.8 * broad, high + 0.022, Mixed(Slate, Bone, 0.35), 1), (0.42 * broad, high + 0.008, Slate, 0.95), (0, high - 0.012, Mixed(Slate, Wine, 0.5), 0.85),
            ]);
        }

        return maker.Done();
    }

    /// <summary>A bunch of fingers, each bent its own way: wine-red at the foot and pale at the end.</summary>
    private static LandFungusForm Fingers(int form, int around)
    {
        var maker = new Maker();
        var count = 13 + (4 * form);
        for (var i = 0; i < count; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 16) + row, 230 + form);
            var away = 0.3 * Math.Sqrt((i + 0.4) / count);
            var (sin, cos) = Math.SinCos(2.4 * i);
            var high = (0.52 - (0.75 * away)) * (0.7 + (0.6 * Chance(1)));
            var thick = 0.034 + (0.018 * Chance(2));
            var (leansX, leansZ) = ((0.55 * away * cos) + (0.1 * (Chance(3) - 0.5)), (0.55 * away * sin) + (0.1 * (Chance(4) - 0.5)));
            maker.Turned(away * cos, away * sin, around, (_, _) => 1, (leansX / high, leansZ / high),
            [
                (0.8 * thick, -0.05, Wine, 0.3), (0.95 * thick, 0.3 * high, Mixed(Wine, Rust, 0.5), 0.5), (0.8 * thick, 0.62 * high, Mixed(Rust, Bone, 0.35), 0.8), (1.12 * thick, 0.88 * high, Mixed(Rust, Bone, 0.8), 1),
                (0.72 * thick, 0.99 * high, Bone, 1), (0, 1.01 * high, Bone, 1),
            ]);
        }

        return maker.Done();
    }

    /// <summary>Crusts that have grown out in rings from where they began, and are ruffled at their brims.</summary>
    private static LandFungusForm Crust(int form, int around)
    {
        var maker = new Maker();
        for (var i = 0; i < 4; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 16) + row, 250 + form);
            var (sin, cos) = Math.SinCos((1.9 * i) + (2 * Chance(0)));
            var away = i == 0 ? 0 : 0.3;
            var broad = i == 0 ? 0.36 : 0.14 + (0.1 * Chance(1));
            var turn = 6.28 * Chance(3);
            double Waves(double a, double r) => 1 + (r * ((0.16 * Math.Sin((3 * a) + turn)) + (0.1 * Math.Sin((7 * a) + (2 * turn)))));
            maker.Turned(away * cos, away * sin, around, Waves, (0, 0),
            [
                (0.93 * broad, -0.05, Wine, 0.3), (0.98 * broad, 0.045, Wine, 0.5), (broad, 0.075, Bone, 1), (0.88 * broad, 0.05, Mixed(Rust, Bone, 0.3), 0.8), (0.72 * broad, 0.066, Mixed(Slate, Bone, 0.3), 1),
                (0.5 * broad, 0.045, Slate, 0.85), (0.3 * broad, 0.056, Mixed(Slate, Bone, 0.4), 1), (0, 0.03, Rust, 0.8),
            ], (a, r) => r * r * 0.028 * Math.Sin((11 * a) + turn));
        }

        return maker.Done();
    }

    private static (double R, double G, double B) Mixed((double R, double G, double B) a, (double R, double G, double B) b, double share) =>
        (a.R + ((b.R - a.R) * share), a.G + ((b.G - a.G) * share), a.B + ((b.B - a.B) * share));

    /// <summary>Puts forms together out of rings round an upright line.</summary>
    private sealed class Maker
    {
        private readonly List<Vec> points = [];
        private readonly List<byte> colours = [];
        private readonly List<int> indices = [];

        /// <summary>One more, turned round its own middle.</summary>
        /// <param name="x">Its middle.</param>
        /// <param name="z">Its middle.</param>
        /// <param name="around">How many points each ring has.</param>
        /// <param name="waves">How much farther out it goes one way than another, by that way and by how far out it is, 0 to 1.</param>
        /// <param name="leans">How far it goes along x and z for each length up.</param>
        /// <param name="rings">From the foot up and over to its middle: how far out, how high, the colour, and how open to the sky.</param>
        /// <param name="lifts">How much higher it is one way than another.</param>
        public void Turned(double x, double z, int around, Func<double, double, double> waves, (double X, double Z) leans, (double Out, double Up, (double R, double G, double B) Tone, double Open)[] rings, Func<double, double, double>? lifts = null)
        {
            var (first, broadest) = (points.Count, rings.Max(r => r.Out));
            foreach (var (out_, up, tone, open) in rings)
            {
                for (var i = 0; i < around; i++)
                {
                    var angle = 2 * Math.PI * i / around;
                    var share = out_ / broadest;
                    var far = out_ * waves(angle, share);
                    points.Add(new Vec(x + (leans.X * up) + (far * Math.Cos(angle)), up + (lifts?.Invoke(angle, share) ?? 0), z + (leans.Z * up) + (far * Math.Sin(angle))));
                    colours.AddRange([Byte(tone.R), Byte(tone.G), Byte(tone.B), (byte)Math.Round(255 * open)]);
                }
            }

            for (var ring = 0; ring + 1 < rings.Length; ring++)
            {
                for (var i = 0; i < around; i++)
                {
                    var (a, b) = (first + (ring * around) + i, first + (ring * around) + ((i + 1) % around));
                    var (c, d) = (a + around, b + around);
                    indices.AddRange([a, d, b]);
                    // The last ring is a point.
                    if (rings[ring + 1].Out > 0)
                    {
                        indices.AddRange([a, c, d]);
                    }
                }
            }
        }

        /// <summary>One piece of something thin, which is seen from both sides.</summary>
        public void Leaf(Vec left, Vec right, Vec upLeft, Vec upRight, (double R, double G, double B) low, (double R, double G, double B) high, double open)
        {
            for (var side = 0; side < 2; side++)
            {
                var first = points.Count;
                points.AddRange([left, right, upLeft, upRight]);
                foreach (var tone in new[] { low, low, high, high })
                {
                    colours.AddRange([Byte(tone.R), Byte(tone.G), Byte(tone.B), (byte)Math.Round(255 * open)]);
                }

                indices.AddRange(side == 0 ? [first, first + 1, first + 2, first + 1, first + 3, first + 2] : [first, first + 2, first + 1, first + 1, first + 2, first + 3]);
            }
        }

        public LandFungusForm Done()
        {
            var normals = new Vec[points.Count];
            for (var t = 0; t < indices.Count; t += 3)
            {
                var (a, b, c) = (points[indices[t]], points[indices[t + 1]], points[indices[t + 2]]);
                var square = (b - a).Cross(c - a);
                foreach (var i in indices.GetRange(t, 3))
                {
                    normals[i] += square;
                }
            }

            return new LandFungusForm(
                new Mesh([.. points.SelectMany(p => new[] { (float)p.X, (float)p.Y, (float)p.Z })], [.. normals.Select(n => n.Length() < 1e-12 ? new Vec(0, 1, 0) : n.Unit()).SelectMany(n => new[] { (float)n.X, (float)n.Y, (float)n.Z })], [.. indices]),
                [.. colours], (float)points.Max(p => p.Y), (float)points.Max(p => Math.Sqrt((p.X * p.X) + (p.Z * p.Z))));
        }

        // As a square root, for dark colours have few steps in a byte: the shader takes it back.
        private static byte Byte(double light) => (byte)Math.Round(255 * Math.Sqrt(Math.Clamp(light, 0, 1)));
    }
}
