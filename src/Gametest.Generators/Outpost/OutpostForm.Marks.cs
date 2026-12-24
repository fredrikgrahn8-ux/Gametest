using System.Numerics;

namespace Gametest.Generators;

public sealed partial class OutpostForm
{
    /// <summary>How a mark of the company that founded the place has come down to us.</summary>
    private enum Left
    {
        /// <summary>In its own blue, that weather has taken at.</summary>
        Worn,

        /// <summary>Under the grey that was rolled over it, and seen where that has let go.</summary>
        Under,

        /// <summary>Raised in a cast plate, that nobody has cared to grind off.</summary>
        Cast,
    }

    // Hollin Reach's letters, on a net four high: broad, with their corners cut, as they were drawn once for hulls. Each is lines through the middle of its strokes; what it takes of the line is its width.
    private const float StrokeWide = 0.7f;
    private const float LetterGap = 0.75f;
    private const string CompanyName = "HOLLIN REACH";

    private static readonly Vector2[] Post = [new(0.35f, 0), new(0.35f, 4)];

    private static readonly Dictionary<char, (float Wide, Vector2[][] Lines)> CompanyLetters = new()
    {
        ['H'] = (2.8f, [Post, [new(2.45f, 0), new(2.45f, 4)], [new(0.7f, 2), new(2.1f, 2)]]),
        ['O'] = (2.8f, [[new(1.4f, 0.35f), new(0.95f, 0.35f), new(0.35f, 0.95f), new(0.35f, 3.05f), new(0.95f, 3.65f), new(1.85f, 3.65f), new(2.45f, 3.05f), new(2.45f, 0.95f), new(1.85f, 0.35f), new(1.4f, 0.35f)]]),
        ['L'] = (2.4f, [Post, [new(0.7f, 0.35f), new(2.4f, 0.35f)]]),
        ['I'] = (0.7f, [Post]),
        ['N'] = (2.8f, [Post, [new(2.45f, 0), new(2.45f, 4)], [new(0.62f, 3.5f), new(2.18f, 0.5f)]]),
        ['R'] = (2.8f, [Post, [new(0.7f, 3.65f), new(1.85f, 3.65f), new(2.45f, 3.05f), new(2.45f, 2.35f), new(1.85f, 1.75f), new(0.7f, 1.75f)], [new(1.45f, 1.4f), new(2.35f, 0.08f)]]),
        ['E'] = (2.4f, [Post, [new(0.7f, 0.35f), new(2.4f, 0.35f)], [new(0.7f, 2), new(2.1f, 2)], [new(0.7f, 3.65f), new(2.4f, 3.65f)]]),
        ['A'] = (2.8f, [[new(0.35f, 0), new(0.35f, 3.05f), new(0.95f, 3.65f), new(1.85f, 3.65f), new(2.45f, 3.05f), new(2.45f, 0)], [new(0.7f, 1.5f), new(2.1f, 1.5f)]]),
        ['C'] = (2.8f, [[new(2.45f, 2.75f), new(2.45f, 3.05f), new(1.85f, 3.65f), new(0.95f, 3.65f), new(0.35f, 3.05f), new(0.35f, 0.95f), new(0.95f, 0.35f), new(1.85f, 0.35f), new(2.45f, 0.95f), new(2.45f, 1.25f)]]),
        [' '] = (1.5f, []),
    };

    // Its sign: the H whose bar goes on past its second post, out to where nobody had been. And how wide it is; it is as high as a letter.
    private static readonly Vector2[][] CompanySign = [Post, [new(2.45f, 0), new(2.45f, 4)], [new(0.7f, 2), new(2.1f, 2)], [new(2.8f, 2), new(5.6f, 2)]];
    private const float CompanySignWide = 5.6f;

    // What is cast was painted dark with all round it, and the paint is gone from what stands out.
    private const float CastPaint = 0.9f;
    private const float CastWorn = 0.55f;

    /// <summary>The company's name, that begins at a point and stands on it, so high.</summary>
    private static void CompanyWord(OutpostShell s, Vector3 at, float high, Left left, float chance = -1)
    {
        if (s.Level > 1)
        {
            return;
        }

        var unit = high / 4;
        for (var i = 0; i < CompanyName.Length; i++)
        {
            var (wide, lines) = CompanyLetters[CompanyName[i]];
            // Who has never heard it has to make it out from its beginning: that is what the paint has let go of first.
            Strokes(s, lines, at, unit, left, chance, i / (CompanyName.Length - 1f));
            at.X += (wide + LetterGap) * unit;
        }
    }

    /// <summary>How long the company's name is when it is so high.</summary>
    private static float CompanyWordLong(float high) => high / 4 * (CompanyName.Sum(c => CompanyLetters[c].Wide + LetterGap) - LetterGap);

    // Lines of a mark, each stroke by itself; where a line goes on in another way the two are cut to meet.
    private static void Strokes(OutpostShell s, Vector2[][] lines, Vector3 at, float unit, Left left, float chance, float covered = 0.5f)
    {
        // Half the corner's angle, that is an eighth of a turn at all of them.
        const float cut = 0.2071f * StrokeWide;
        var before = s.Worn;
        s.Worn = left switch { Left.Worn => 0.3f, Left.Under => 0.5f + (0.35f * covered), _ => before };
        foreach (var line in lines)
        {
            for (var i = 0; i + 1 < line.Length; i++)
            {
                var way = Vector2.Normalize(line[i + 1] - line[i]);
                var (a, b) = (line[i] - (i > 0 ? cut * way : default), line[i + 1] + (i + 2 < line.Length ? cut * way : default));
                if (left == Left.Cast)
                {
                    s.Beam(On(a), On(b), StrokeWide * unit, 0.5f * unit, OutpostStuff.Hull, 0, Vector3.UnitZ, CastWorn);
                    continue;
                }

                var side = new Vector2(way.Y, -way.X) * StrokeWide / 2;
                var from = On(a + side);
                s.Flat([from, On(b + side), On(b - side), On(a - side)], OutpostStuff.Mark, new(from.X, from.Y), 0, chance, Vector3.UnitX);
            }
        }

        s.Worn = before;

        Vector3 On(Vector2 p) => at + new Vector3(unit * p, 0);
    }

    /// <summary>
    /// The name over the lander's bay, as long as there is room between its engines' covers. Two men rolled it out with grey when the company was gone; the grey was meant for the inside of a hold, and where the sun lies on it the name comes back. A lid was cut through it later.
    /// </summary>
    /// <param name="s">The lander's shell, in the frame of the number that stands under the name.</param>
    private static void LanderName(OutpostShell s)
    {
        const float grey = 0.5f;
        const float high = 0.6f;
        s.Rounded(V(-0.12f, 2.32f, 0), V(3.0f, 3.1f, 0.006f), 0.03f, OutpostStuff.Hull, 0, grey);
        s.Rounded(V(2.9f, 2.27f, 0), V(5.95f, 3.05f, 0.0075f), 0.03f, OutpostStuff.Hull, 0, grey);
        // It begins over the number, a letter's half over that; and one of the hull's hoops goes where its two words part.
        CompanyWord(s, V(0.12f, 2.4f, 0.0095f), high, Left.Under, grey);
    }

    /// <summary>Whose the bank is now: Meridian's own mark, a ring with one line from pole to pole, on a plate no larger than a hand. It is the only thing here that is new, and somebody comes to change it before it is not.</summary>
    /// <param name="s">The bank's shell, in the frame of the plate's middle.</param>
    private static void MeridianPlate(OutpostShell s)
    {
        s.Rounded(V(-0.095f, -0.095f, 0), V(0.095f, 0.095f, 0.008f), 0.018f, OutpostStuff.Steel, 0.002f);
        if (!s.IsFine)
        {
            return;
        }

        const int steps = 32;
        for (var i = 0; i < steps; i++)
        {
            var (a, b) = (MathF.Tau * i / steps, MathF.Tau * (i + 1) / steps);
            s.Flat([Round(a, 0.069f, 0.069f), Round(b, 0.069f, 0.069f), Round(b, 0.056f, 0.056f), Round(a, 0.056f, 0.056f)], OutpostStuff.Black, chance: 0.5f);
            // The line bends out to the right, as it does on a globe that has turned a little.
            if (a >= MathF.PI)
            {
                continue;
            }

            s.Flat([Round(a - (MathF.PI / 2), 0.036f, 0.0575f), Round(b - (MathF.PI / 2), 0.036f, 0.0575f), Round(b - (MathF.PI / 2), 0.023f, 0.0575f), Round(a - (MathF.PI / 2), 0.023f, 0.0575f)], OutpostStuff.Black, chance: 0.5f);
        }

        foreach (var (x, y) in new[] { (-0.082f, -0.082f), (0.082f, -0.082f), (0.082f, 0.082f), (-0.082f, 0.082f) })
        {
            s.Rod(V(x, y, 0.007f), V(x, y, 0.0105f), 0.0055f, OutpostStuff.Zinc, 6);
        }

        static Vector3 Round(float turn, float wide, float high) => V(wide * MathF.Cos(turn), high * MathF.Sin(turn), 0.0092f);
    }

    /// <summary>A plate that was cast with the part it sits on, along a leg and so read from the side. No paint ever held on it, and nobody grinds steel for the sake of a name.</summary>
    /// <param name="s">The leg's shell: z out from the hull, y up, from its foot.</param>
    private static void CastPlate(OutpostShell s)
    {
        const float high = 0.05f;
        var long_ = CompanyWordLong(high);
        s.Box(V(-0.045f, 2.1f, 0.12f), V(0.045f, 2.16f + long_, 0.172f), OutpostStuff.Hull, 0.006f, 1, CastPaint);
        if (!s.IsFine)
        {
            return;
        }

        OutpostKit.In(s, Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateTranslation(high / 2, 2.13f, 0.173f) * s.Frame, () => CompanyWord(s, default, high, Left.Cast));
    }
}
