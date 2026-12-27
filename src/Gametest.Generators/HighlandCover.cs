namespace Gametest.Generators;

/// <summary>What covers the highland place at a point.</summary>
/// <param name="Grown">How surely it is grass or moss that is seen there and not earth, gravel or rock, 0 to 1.</param>
/// <param name="Green">How much of what grows there is the green sort, 0 to 1.</param>
/// <param name="Granite">How surely it is bare granite, 0 to 1.</param>
/// <param name="Bright">How bright the ground is there against its surface's own mean.</param>
/// <param name="Stony">How much gravel there is among what is seen there, 0 to 1.</param>
/// <param name="Mark">What has happened there.</param>
/// <param name="Red">How surely it is the red rock, 0 to 1.</param>
public readonly record struct HighlandCovering(double Grown, double Green, double Granite, double Bright, double Stony, HighlandMark Mark, double Red = 0);

/// <summary>
/// Which of its surfaces the highland place's ground shows at a point. It is the same arithmetic as in <c>client/materials/highland_ground.gdshaderinc</c>, with the same
/// chance, so that what grows never stands on what the shader draws as stone: whoever changes one changes the other.
/// </summary>
/// <param name="mesh">The ground as it is drawn.</param>
/// <param name="chance">The fields of chance that the shader has too.</param>
/// <param name="marks">What has happened there.</param>
/// <param name="knollsRise">Whether a knoll of rock is bare only where the ground rises, as in the match (the shader's LAND); without it one can be bare on even ground too.</param>
public sealed class HighlandCover(IHighlandLie mesh, HighlandField chance, IHighlandHappened marks, bool knollsRise = false)
{
    /// <summary>What is seen at a point.</summary>
    public HighlandCovering At(double x, double z)
    {
        var (hollow, steep, red, scree) = mesh.Lie(x, z);
        var broad = chance.At(x / 211, z / 211, 3);
        // The shader's mat2 has its columns first.
        var lump = chance.At(((0.8 * x) - (0.6 * z)) / 23, ((0.6 * x) + (0.8 * z)) / 23);
        var fine = chance.At(((0.28 * x) - (0.96 * z)) / 4.7, ((0.96 * x) + (0.28 * z)) / 4.7);
        var (lx, ly, lz, lw) = (lump.X - 0.5, lump.Y - 0.5, lump.Z - 0.5, lump.W - 0.5);
        var finer = chance.At(z / 1.13, x / 1.13);
        double Fine(double coarse, double small) => coarse - 0.5 + (0.55 * (small - 0.5));
        var (fx, fy, fz, fw) = (Fine(fine.X, finer.X), Fine(fine.Y, finer.Y), Fine(fine.Z, finer.Z), Fine(fine.W, finer.W));
        var mark = marks.At(x, z);
        var worn = mark.Bare + (mark.Bare > 0.02 ? 0.35 * lz : 0);
        // From here to the surfaces' weights a test holds each number to the shader's own: the terms stand in the same order there.
        var bare = lx + (0.75 * fx) + (0.9 * (broad.X - 0.5)) - (0.9 * hollow);
        var grass = 0.62 - (1.7 * steep) + (0.4 * fw) - (0.7 * scree);
        var moss = 0.36 + (1.6 * Math.Min(hollow, 0.3)) + ly + (0.7 * lz) + (0.7 * fy) + (1.0 * (broad.Y - 0.5)) - (4.5 * steep) - (1.5 * red) - (1.2 * worn) + (0.3 * mark.Lush) - (1.1 * scree);
        var earth = 0.2 + (1.15 * bare) + (1.15 * worn) + (1.5 * mark.Burnt) + (1.2 * Ramp(0.04, 0.16, steep)) - (0.5 * Ramp(0.16, 0.3, steep)) + (0.35 * scree);
        var gravel = 0.0 + (1.5 * bare) + (0.25 * worn) - (0.5 * mark.Lush) + (0.5 * lz) + (0.7 * fz) + (0.8 * Ramp(0.06, 0.18, steep)) + (0.9 * scree);
        var knolls = Ramp(0.27, 0.42, lw);
        if (knollsRise)
        {
            knolls *= Ramp(0.02, 0.1, steep);
        }

        var granite = -0.1 + (3.4 * Ramp(0.16, 0.42, steep)) + (1.1 * knolls) + (0.4 * bare) - (4.0 * red) - (2.0 * worn);
        var rock = ((red - 0.22) * 6.0) + lx;
        var most = Math.Max(Math.Max(earth, gravel), Math.Max(granite, rock));
        var grown = Math.Max(grass, moss);
        return new HighlandCovering(
            HighlandGround.Smooth(-0.04, 0.22, grown - most),
            HighlandGround.Smooth(-0.15, 0.15, moss - grass),
            HighlandGround.Smooth(-0.05, 0.1, granite - Math.Max(grown, Math.Max(earth, Math.Max(gravel, rock)))),
            (0.7 + (0.6 * broad.Z)) * (1 + (0.45 * lw)),
            HighlandGround.Smooth(-0.42, 0.12, gravel - Math.Max(grown, Math.Max(earth, Math.Max(granite, rock)))),
            mark,
            HighlandGround.Smooth(-0.05, 0.1, rock - Math.Max(grown, Math.Max(earth, Math.Max(gravel, granite)))));
    }

    private static double Ramp(double from, double to, double x) => Math.Clamp((x - from) / (to - from), 0, 1);
}
