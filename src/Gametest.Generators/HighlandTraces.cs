namespace Gametest.Generators;

/// <summary>
/// What those who broke into the silo have left on the ground close by, this week and not years ago: a map of its own, fine enough for a boot. Their steps between the hatch, the two crates
/// and the place where the vehicle stood; two grooves where something heavy was dragged there from the hatch; and soot that the torch threw out from the wall.
/// </summary>
public static class HighlandTraces
{
    /// <summary>Points along each side.</summary>
    public const int Size = 1024;

    /// <summary>Half the side, in metres.</summary>
    public const double HalfMetres = 8;

    private const double Metres = 2 * HalfMetres / Size;
    private const double StepMetres = 0.7;

    // Where they went, and came back: from and to, and how many times.
    private static readonly ((double X, double Z) From, (double X, double Z) To, int Times)[] Ways =
    [
        ((-0.75, -2.3), (0.95, -2.7), 2), ((0.9, -2.9), (1.65, -4.0), 1), ((-0.9, -2.5), (-3.4, -6.9), 2), ((1.5, -4.7), (-2.4, -7.2), 1), ((-1.2, -2.3), (-3.6, -1.3), 1),
    ];

    /// <summary>The ways that they went, from and to: trodden, for the marks' larger map.</summary>
    internal static IEnumerable<((double X, double Z) From, (double X, double Z) To)> Trails => Ways.Select(w => (w.From, w.To));

    // What was dragged stood on two runners, so far apart, and went from the hatch to the wheel tracks.
    internal static readonly (double X, double Z)[] Dragged = [(-0.62, -1.75), (-0.95, -3.4), (-1.9, -5.2), (-3.7, -7.3)];
    internal const double HalfRunners = 0.27;

    /// <summary>Two bytes a point, row by row from the south-west: how deep the ground is pressed, and how black it is of soot.</summary>
    public static byte[] Texture(HighlandField chance, int seed)
    {
        ArgumentNullException.ThrowIfNull(chance);
        var marks = new float[Size * Size * 2];
        Drag(marks, chance);
        Walk(marks, seed);
        Blacken(marks, chance);
        return [.. marks.Select(m => (byte)Math.Round(Math.Clamp(m, 0, 1) * 255))];
    }

    private static void Each(double x, double z, double reach, Action<double, double, int> draw)
    {
        int Clamped(double metres) => Math.Clamp((int)((metres + HalfMetres) / Metres), 0, Size - 1);
        for (var row = Clamped(z - reach); row <= Clamped(z + reach); row++)
        {
            for (var column = Clamped(x - reach); column <= Clamped(x + reach); column++)
            {
                draw(((column + 0.5) * Metres) - HalfMetres, ((row + 0.5) * Metres) - HalfMetres, 2 * ((row * Size) + column));
            }
        }
    }

    private static void Walk(float[] marks, int seed)
    {
        var number = 0;
        double Chance() => HighlandStone.Chance(number++, seed + 555);
        foreach (var (from, to, times) in Ways)
        {
            for (var time = 0; time < 2 * times; time++)
            {
                // There and back again, never quite the same way.
                var (a, b) = time % 2 == 0 ? (from, to) : (to, from);
                var (offA, offB, bow) = ((Chance() - 0.5) * 0.5, (Chance() - 0.5) * 0.5, (Chance() - 0.5) * 0.9);
                var length = Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Z - a.Z, 2));
                var (forthX, forthZ) = ((b.X - a.X) / length, (b.Z - a.Z) / length);
                var steps = (int)(length / StepMetres);
                var start = 0.85 * Chance();
                for (var step = 0; step <= steps; step++)
                {
                    var share = (step + start + (0.15 * Chance())) / Math.Max(steps + 1, 1);
                    var side = (step % 2 == 0 ? 0.1 : -0.1) + (offA * (1 - share)) + (offB * share) + (bow * share * (1 - share));
                    var (x, z) = (a.X + (share * (b.X - a.X)) - (side * forthZ), a.Z + (share * (b.Z - a.Z)) + (side * forthX));
                    var depth = 0.3 + (0.4 * Chance());
                    var (sin, cos) = Math.SinCos(0.3 * (Chance() - 0.5) + (step % 2 == 0 ? 0.12 : -0.12));
                    var (toeX, toeZ) = ((forthX * cos) - (forthZ * sin), (forthX * sin) + (forthZ * cos));
                    Each(x, z, 0.2, (px, pz, at) =>
                    {
                        var (along, across) = (((px - x) * toeX) + ((pz - z) * toeZ), ((px - x) * -toeZ) + ((pz - z) * toeX));
                        // A sole and a heel, with less between them.
                        var sole = Math.Sqrt(Math.Pow((along - 0.05) / 0.095, 2) + Math.Pow(across / 0.05, 2));
                        var heel = Math.Sqrt(Math.Pow((along + 0.1) / 0.045, 2) + Math.Pow(across / 0.04, 2));
                        var pressed = depth * (1 - HighlandGround.Smooth(0.75, 1.15, Math.Min(sole, heel)));
                        marks[at] = Math.Max(marks[at], (float)pressed);
                    });
                }
            }
        }
    }

    private static void Drag(float[] marks, HighlandField chance)
    {
        for (var i = 0; i < 900; i++)
        {
            var share = i / 900.0;
            var ((x, z), (nextX, nextZ)) = (HighlandPath.Between(Dragged, share), HighlandPath.Between(Dragged, share + 0.002));
            var length = Math.Sqrt(Math.Pow(nextX - x, 2) + Math.Pow(nextZ - z, 2));
            var (asideX, asideZ) = (-(nextZ - z) / length, (nextX - x) / length);
            foreach (var side in new[] { -HalfRunners, HalfRunners })
            {
                // It was drawn by jerks, and dug in deeper each time that it stood still.
                var uneven = chance.At(share * 2.3, side).X;
                var depth = 0.35 + (0.6 * uneven);
                var (cx, cz) = (x + (side * asideX) + (0.05 * (uneven - 0.5)), z + (side * asideZ));
                Each(cx, cz, 0.12, (px, pz, at) =>
                {
                    var away = Math.Sqrt(((px - cx) * (px - cx)) + ((pz - cz) * (pz - cz)));
                    marks[at] = Math.Max(marks[at], (float)(depth * (1 - HighlandGround.Smooth(0.045, 0.1, away))));
                });
            }
        }
    }

    /// <summary>The torch blew what it melted out of the cut: a fan from under each hole, thick by the wall, and drops far out.</summary>
    private static void Blacken(float[] marks, HighlandField chance) => Each(0, 0, 4.5, (x, z, at) =>
    {
        var (forth, across) = HighlandStead.Own(x, z);
        var away = Math.Abs(forth) - 1.35;
        if (away < 0)
        {
            return;
        }

        var broad = chance.At(x / 3.7, z / 3.7);
        var small = chance.At(z / 0.9, x / 0.9);
        var fan = 1 - HighlandGround.Smooth(0.3, 1.25, Math.Abs(across) / (0.75 + (0.45 * away)) + (0.5 * (broad.X - 0.5)));
        var fade = 1 - HighlandGround.Smooth(0.15, 1.9, away + (1.1 * (broad.Y - 0.5)) + (0.5 * (small.X - 0.5)));
        var drops = HighlandGround.Smooth(0.74, 0.8, small.Z) * (1 - HighlandGround.Smooth(0.6, 2.9, away));
        marks[at + 1] = (float)(fan * Math.Max(0.95 * fade, 0.8 * drops));
    });
}
