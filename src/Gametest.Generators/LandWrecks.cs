namespace Gametest.Generators;

/// <summary>Something of people's that lies on the land, in one form: its points are where they are on the ground.</summary>
/// <param name="Name">What it is.</param>
/// <param name="Mesh">Its form.</param>
/// <param name="Colours">Four bytes a point: its colour, and one that nothing uses.</param>
/// <param name="Middle">Where it is, for whoever asks how far off that is.</param>
public sealed record LandWreck(string Name, Mesh Mesh, byte[] Colours, (double X, double Y, double Z) Middle);

/// <summary>
/// What people have left on the land in the time when everything came down from above (the concept's section 1): an arc of a station's ring, a freighter's hull and a lift's leg, half sunk and stripped of all that could be
/// carried, far out beyond the ground that one can walk on; nearer by the skins that came off them, which lie flat; and the marks that the colony's surveyors have set out.
/// </summary>
/// <remarks>The rules know of none of it. So nothing of it that one can come to is high or broad enough for anybody to be hidden by: see <see cref="FlatMetres"/> and <see cref="StakeMetres"/>.</remarks>
public static class LandWrecks
{
    /// <summary>No skin stands higher than this over the ground.</summary>
    public const double FlatMetres = 0.3;

    /// <summary>A surveyor's stake is so broad, and hides nobody.</summary>
    public const double StakeMetres = 0.05;

    /// <summary>And so high.</summary>
    public const double StakeHigh = 1.15;

    private const double Turn = 2 * Math.PI;

    private static readonly (double R, double G, double B) Hull = (0.235, 0.225, 0.205);
    private static readonly (double R, double G, double B) Primer = (0.2, 0.135, 0.09);
    private static readonly (double R, double G, double B) Burnt = (0.055, 0.05, 0.048);
    private static readonly (double R, double G, double B) Frame = (0.15, 0.135, 0.125);
    private static readonly (double R, double G, double B) Rust = (0.2, 0.095, 0.05);
    private static readonly (double R, double G, double B) Paint = (0.42, 0.4, 0.36);
    private static readonly (double R, double G, double B) Signal = (0.42, 0.13, 0.045);

    /// <summary>Those far out, which are seen from almost everywhere.</summary>
    /// <param name="height">How high the ground is at a place.</param>
    public static IReadOnlyList<LandWreck> Far(Func<double, double, double> height) => [Ring(height), Freighter(height), Leg(height)];

    /// <summary>Those on the ground that one walks on: the skins and the surveyors' marks.</summary>
    /// <param name="ground">The ground.</param>
    /// <param name="scars">Its craters, which have been measured.</param>
    /// <param name="places">What is built there.</param>
    public static IReadOnlyList<LandWreck> Near(IHighlandLie ground, LandScars scars, IReadOnlyList<LandPlace> places) => [.. Skins(ground, places), .. Marks(ground, scars, places)];

    /// <summary>An arc of a great ring on its edge, broken off at both ends, with whole stretches where only its ribs are left.</summary>
    private static LandWreck Ring(Func<double, double, double> height)
    {
        const double x = -2590;
        const double z = 390;
        const double radius = 118;
        const double thick = 12;
        const int pieces = 34;
        const int sides = 10;
        var maker = new Maker();
        // It stands across the way that one looks at it from the silo and from the outpost, and leans.
        var (along, up) = (new Vec(-0.18, 0, 1).Unit(), new Vec(0.22, 1, 0.04).Unit());
        var out_ = along.Cross(up).Unit();
        var middle = new Vec(x, height(x, z) + (0.05 * radius), z);
        Vec Spine(double a) => middle + (along * (radius * Math.Cos(a))) + (up * (radius * Math.Sin(a)));
        Vec Skin(double a, double b, double r) => Spine(a) + (((along * Math.Cos(a)) + (up * Math.Sin(a))) * (r * Math.Cos(b))) + (out_ * (r * 0.8 * Math.Sin(b)));
        double A(int i) => (-0.09 + (0.79 * i / pieces)) * Turn / 1.32;
        for (var i = 0; i < pieces; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 32) + row, 311);
            var isBare = i is > 6 and < 11 or > 19 and < 23 or 28 or > 31;
            maker.Hoop([.. Enumerable.Range(0, sides).Select(k => Skin(A(i), Turn * k / sides, thick))], 0.9, Frame);
            for (var k = 0; k < sides; k++)
            {
                var (from, to) = (Turn * k / sides, Turn * (k + 1) / sides);
                if (isBare ? Chance(k) > 0.12 : Chance(k) < 0.1)
                {
                    // The long beams were left where the plates were taken.
                    if (k % 2 == 0)
                    {
                        maker.Beam(Skin(A(i), from, thick - 0.5), Skin(A(i + 1), from, thick - 0.5), 0.7, Frame);
                    }

                    continue;
                }

                var burnt = HighlandGround.Smooth(0.45, 0.9, Math.Cos(from) * Math.Sin(A(i))) * 0.7;
                var tone = Mixed(Mixed(Hull, Primer, Chance(10 + k) > 0.84 ? 0.5 : 0.14 * Chance(20 + k)), Burnt, burnt * Chance(10 + k));
                maker.Panel(Skin(A(i), from, thick), Skin(A(i + 1), from, thick), Skin(A(i + 1), to, thick), Skin(A(i), to, thick), Bright(tone, 0.88 + (0.2 * Chance(20 + k))), Spine(A(i)));
            }
        }

        // Two of its spokes, one to where its hub was.
        maker.Beam(Spine(A(12)), Spine(A(12)) + ((middle - Spine(A(12))) * 0.78), 3.4, Hull);
        maker.Beam(Spine(A(25)), Spine(A(25)) + ((middle - Spine(A(25))) * 0.34), 3.4, Bright(Hull, 0.8));
        return maker.Done("ring", (x, middle.Y, z));
    }

    /// <summary>A long hull that has gone into the slope with its nose, opened from the side.</summary>
    private static LandWreck Freighter(Func<double, double, double> height)
    {
        const double x = -2330;
        const double z = 2010;
        const double length = 190;
        const double thick = 25;
        const int pieces = 19;
        const int sides = 14;
        var maker = new Maker();
        var along = new Vec(-0.8, 0.27, -0.6).Unit();
        var aside = along.Cross(new Vec(0, 1, 0)).Unit();
        var up = aside.Cross(along).Unit();
        var nose = new Vec(x, height(x, z) - 6, z);
        double Wide(double s) => thick * (s < 0.16 ? 0.45 + (0.55 * Math.Sqrt(s / 0.16)) : s > 0.88 ? 0.86 : 1);
        Vec Skin(double s, double b, double less = 0) => nose + (along * (length * s)) + (aside * ((Wide(s) - less) * Math.Cos(b))) + (up * ((Wide(s) - less) * 0.86 * Math.Sin(b)));
        for (var i = 0; i < pieces; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 48) + row, 317);
            var (from, to) = (i / (double)pieces, (i + 1) / (double)pieces);
            maker.Hoop([.. Enumerable.Range(0, sides).Select(k => Skin(from, Turn * k / sides, 0.4))], 0.8, Frame);
            for (var k = 0; k < sides; k++)
            {
                // The side that is turned to the plain has been opened from the middle and aft.
                var isOpen = i is > 6 and < 16 && k is > 8 and < 13;
                if (isOpen || Chance(k) < 0.07)
                {
                    continue;
                }

                var (a, b) = (Turn * k / sides, Turn * (k + 1) / sides);
                var tone = Mixed(Mixed(Hull, Rust, k > 7 ? 0.25 + (0.3 * Chance(16 + k)) : 0.12 * Chance(16 + k)), Burnt, (1 - HighlandGround.Smooth(0.05, 0.4, from)) * 0.75);
                maker.Panel(Skin(from, a), Skin(to, a), Skin(to, b), Skin(from, b), Bright(tone, 0.88 + (0.2 * Chance(32 + k))), nose + (along * (length * from)));
            }
        }

        // Its decks and its bulkheads are seen through the hole, and at its end the bells of its engines.
        foreach (var level in new[] { -0.45, 0.05, 0.5 })
        {
            maker.Slab(nose + (along * (length * 0.36)) + (up * (level * thick)), nose + (along * (length * 0.84)) + (up * (level * thick)), aside, 0.86 * thick * Math.Sqrt(1 - (level * level)), 0.6, Bright(Frame, 0.7));
        }

        foreach (var (a, b) in new[] { (0.5, 0.42), (-0.5, 0.42), (0, -0.42) })
        {
            var foot = nose + (along * length) + (aside * (a * thick)) + (up * (b * thick));
            maker.Bell(foot, along, 3.6, 8.2, 13, Burnt);
        }

        return maker.Done("freighter", (x, nose.Y, z));
    }

    /// <summary>A leg of the lift that once went up from here: a mast of three long beams that leans, and has broken near its top.</summary>
    private static LandWreck Leg(Func<double, double, double> height)
    {
        const double x = -420;
        const double z = -2360;
        var maker = new Maker();
        var foot = new Vec(x, height(x, z) - 4, z);
        var way = new Vec(-0.3, 1, 0.12).Unit();
        var bent = new Vec(-0.93, -0.36, 0.1).Unit();
        Mast(maker, foot, way, 205, 15, 8, 17);
        Mast(maker, foot + (way * 200), bent, 74, 8, 6, 7);
        maker.Slab(foot + (way * 118) + (bent * -14), foot + (way * 118) + (bent * 16), way.Cross(bent).Unit(), 9, 1.6, Bright(Hull, 0.9));
        maker.Slab(foot - (bent * 24), foot + (bent * 24), way.Cross(bent).Unit(), 22, 13, Bright(Hull, 0.62));
        return maker.Done("leg", (x, foot.Y, z));
    }

    private static void Mast(Maker maker, Vec from, Vec way, double length, double wide, double narrow, int bays)
    {
        var aside = way.Cross(new Vec(0.2, 0.1, 1)).Unit();
        var across = way.Cross(aside).Unit();
        Vec Corner(int bay, int k)
        {
            var share = bay / (double)bays;
            var (sin, cos) = Math.SinCos(Turn * k / 3);
            var half = (wide + ((narrow - wide) * share)) / 1.7;
            return from + (way * (length * share)) + (aside * (half * cos)) + (across * (half * sin));
        }

        for (var bay = 0; bay < bays; bay++)
        {
            for (var k = 0; k < 3; k++)
            {
                maker.Beam(Corner(bay, k), Corner(bay + 1, k), 1.5, Mixed(Hull, Primer, 0.4 * ((bay + k) % 3)));
                maker.Beam(Corner(bay, k), Corner(bay, k + 1), 0.8, Frame);
                if (HighlandStone.Chance((bay * 3) + k, 331) > 0.12)
                {
                    maker.Beam(Corner(bay, k), Corner(bay + 1, k + 1), 0.7, Frame);
                }
            }
        }
    }

    /// <summary>Pieces of skin that have come down in the turf along the way and lie there, bent to the ground: some panels, their ribs, and holes where others were cut out.</summary>
    private static IEnumerable<LandWreck> Skins(IHighlandLie ground, IReadOnlyList<LandPlace> places)
    {
        for (var i = 0; i < 26; i++)
        {
            double Chance(int row) => HighlandStone.Chance((i * 64) + row, 337);
            // The first of them where one passes by between the outpost and the silo.
            var x = i < 7 ? -1790 + (96 * i) + (30 * Chance(0)) : -1900 + (3800 * Chance(0));
            var z = i < 7 ? 260 - (40 * i) + (60 * (Chance(1) - 0.5)) : -1900 + (3800 * Chance(1));
            if (ground.Drawn(x, z).Height < 5 || !IsClear(places, x, z, 9) || Math.Sqrt(Math.Pow(x - LandWay.Silo.X, 2) + Math.Pow(z - LandWay.Silo.Z, 2)) < 40 || LandWay.From(x, z) < 8)
            {
                continue;
            }

            var maker = new Maker();
            var (sin, cos) = Math.SinCos(Turn * Chance(2));
            var (wide, deep) = (1.05 + (0.35 * Chance(3)), 0.95 + (0.5 * Chance(4)));
            var (across, along) = (2 + (int)(3 * Chance(5)), 2 + (int)(4 * Chance(6)));
            var curls = 0.13 * Chance(7);
            var tone = Mixed(Hull, Chance(8) > 0.6 ? Primer : Burnt, 0.6 * Chance(9));
            Vec At(double s, double t, double lifts)
            {
                var (dx, dz) = ((s - (across / 2.0)) * wide, (t - (along / 2.0)) * deep);
                var (px, pz) = (x + (dx * cos) - (dz * sin), z + (dx * sin) + (dz * cos));
                // Pressed down in its middle, and its brims have come up a little.
                var brim = Math.Max(Math.Abs((2 * s / across) - 1), Math.Abs((2 * t / along) - 1));
                return new Vec(px, ground.Drawn(px, pz).Height + 0.015 + (curls * brim * brim) + (0.02 * Math.Sin(3.1 * px)) + lifts, pz);
            }

            for (var a = 0; a < across; a++)
            {
                for (var b = 0; b < along; b++)
                {
                    double Own(int row) => HighlandStone.Chance((((i * 64) + (a * 8) + b) * 8) + row, 347);
                    var own = Own(0);
                    if (own < 0.2)
                    {
                        continue;
                    }

                    const double seam = 0.025;
                    maker.Plate(At(a + seam, b + seam, 0.05), At(a + 1 - seam, b + seam, 0.05), At(a + 1 - seam, b + 1 - seam, 0.05), At(a + seam, b + 1 - seam, 0.05), 0.06, Bright(own > 0.9 ? Primer : tone, 0.75 + (0.5 * Own(1))));
                }
            }

            for (var a = 0; a <= across; a++)
            {
                for (var b = 0; b < along; b++)
                {
                    maker.Beam(At(a, b, 0.055), At(a, b + 1, 0.055), 0.07, Frame);
                }
            }

            yield return maker.Done($"skin{i}", (x, ground.Drawn(x, z).Height, z));
        }
    }

    /// <summary>What the surveyors have set out: a stake with bands and a flat plate at its foot, along the way and round the craters; and crosses of plates to be seen from the air.</summary>
    private static IEnumerable<LandWreck> Marks(IHighlandLie ground, LandScars scars, IReadOnlyList<LandPlace> places)
    {
        var at = new List<(double X, double Z, bool IsCross)>();
        for (var x = LandWay.Silo.X - 1040; x < 1900; x += 137)
        {
            at.Add((x, LandWay.At(x) - 2.9, false));
        }

        foreach (var crater in scars.Craters)
        {
            at.Add((crater.X, crater.Z, true));
            for (var k = 0; k < 4; k++)
            {
                var (sin, cos) = Math.SinCos((Turn * k / 4) + crater.Own);
                at.Add((crater.X + (1.06 * crater.Radius * cos), crater.Z + (1.06 * crater.Radius * sin), false));
            }
        }

        var number = 0;
        foreach (var (x, z, isCross) in at)
        {
            number++;
            var height = ground.Drawn(x, z).Height;
            if (height < 2 || !IsClear(places, x, z, 2) || Math.Max(Math.Abs(x), Math.Abs(z)) > 1980)
            {
                continue;
            }

            var maker = new Maker();
            Vec On(double dx, double dz, double lifts) => new(x + dx, ground.Drawn(x + dx, z + dz).Height + lifts, z + dz);
            if (isCross)
            {
                foreach (var (dx, dz) in new[] { (1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0) })
                {
                    var (sx, sz) = (0.16 * Math.Abs(dz), 0.16 * Math.Abs(dx));
                    maker.Plate(On((0.2 * dx) - sx, (0.2 * dz) - sz, 0.05), On((0.2 * dx) + sx, (0.2 * dz) + sz, 0.05), On((1.15 * dx) + sx, (1.15 * dz) + sz, 0.05), On((1.15 * dx) - sx, (1.15 * dz) - sz, 0.05), 0.03, Bright(dz > 0.5 ? Signal : Paint, 0.7));
                }
            }
            else
            {
                const double half = StakeMetres / 2;
                var leans = 0.09 * (HighlandStone.Chance(number, 353) - 0.5);
                foreach (var (low, high, tone) in new[] { (-0.1, 0.78, Bright(Hull, 0.75)), (0.78, 0.9, Signal), (0.9, 1.02, Paint), (1.02, StakeHigh, Signal) })
                {
                    maker.Post(new Vec(x + (leans * low), height + low, z), new Vec(x + (leans * high), height + high, z), half, tone);
                }

                maker.Plate(On(0.1, -0.13, 0.04), On(0.36, -0.13, 0.04), On(0.36, 0.13, 0.04), On(0.1, 0.13, 0.04), 0.03, Bright(Paint, 0.6));
            }

            yield return maker.Done($"mark{number}", (x, height, z));
        }
    }

    private static bool IsClear(IReadOnlyList<LandPlace> places, double x, double z, double reach) => places.All(p => p.HasRoom(x, z, reach));

    private static (double R, double G, double B) Mixed((double R, double G, double B) a, (double R, double G, double B) b, double share) =>
        (a.R + ((b.R - a.R) * share), a.G + ((b.G - a.G) * share), a.B + ((b.B - a.B) * share));

    private static (double R, double G, double B) Bright((double R, double G, double B) a, double by) => (a.R * by, a.G * by, a.B * by);

    /// <summary>Flat pieces, each with its own points and its own colour.</summary>
    private sealed class Maker
    {
        private readonly MeshBuilder builder = new();
        private readonly List<byte> colours = [];

        /// <summary>A flat piece that looks this way.</summary>
        private void Face(Vec a, Vec b, Vec c, Vec d, Vec outward, (double R, double G, double B) tone)
        {
            var square = (c - a).Cross(d - b);
            if (square.Dot(square) < 1e-14)
            {
                return;
            }

            var looks = square.Unit();
            if (looks.Dot(outward) < 0)
            {
                (b, d, looks) = (d, b, looks * -1);
            }

            var first = 0;
            foreach (var (p, i) in new[] { a, b, c, d }.Select((p, i) => (p, i)))
            {
                var at = builder.Vertex((float)p.X, (float)p.Y, (float)p.Z, (float)looks.X, (float)looks.Y, (float)looks.Z);
                first = i == 0 ? at : first;
                colours.AddRange([Byte(tone.R), Byte(tone.G), Byte(tone.B), 255]);
            }

            builder.Triangle(first, first + 1, first + 2);
            builder.Triangle(first, first + 2, first + 3);
        }

        /// <summary>A plate of a hull that is seen from within too, and is dark there.</summary>
        public void Panel(Vec a, Vec b, Vec c, Vec d, (double R, double G, double B) tone, Vec inside)
        {
            var outward = ((a + b + c + d) * 0.25) - inside;
            Face(a, b, c, d, outward, tone);
            var inner = outward.Unit() * -0.35;
            Face(a + inner, b + inner, c + inner, d + inner, outward * -1, Bright(Frame, 0.6));
        }

        /// <summary>A plate on the ground, with its edges down.</summary>
        public void Plate(Vec a, Vec b, Vec c, Vec d, double thick, (double R, double G, double B) tone)
        {
            var up = new Vec(0, 1, 0);
            var middle = (a + b + c + d) * 0.25;
            Face(a, b, c, d, up, tone);
            foreach (var (p, q) in new[] { (a, b), (b, c), (c, d), (d, a) })
            {
                Face(p, q, q - (up * thick), p - (up * thick), ((p + q) * 0.5) - middle, Bright(tone, 0.55));
            }
        }

        public void Beam(Vec from, Vec to, double wide, (double R, double G, double B) tone)
        {
            var way = (to - from).Unit();
            var aside = way.Cross(Math.Abs(way.Y) > 0.9 ? new Vec(1, 0, 0) : new Vec(0, 1, 0)).Unit() * (wide / 2);
            var up = aside.Unit().Cross(way) * (wide / 2);
            foreach (var (n, m) in new[] { (aside, up), (up, aside), (aside * -1, up), (up * -1, aside) })
            {
                Face(from + n + m, to + n + m, to + n - m, from + n - m, n, tone);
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
            Face(from + out_ - up, to + out_ - up, to - out_ - up, from - out_ - up, up * -1, Bright(tone, 0.6));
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
                var (sin, cos) = Math.SinCos(Turn * k / sides);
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
}
