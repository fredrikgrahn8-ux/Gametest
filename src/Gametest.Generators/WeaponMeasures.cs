using System.Globalization;
using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>How far a weapon reaches every way, in millimetres from the receiver's rear on the bore: the least and the most of all its bodies.</summary>
public readonly record struct WeaponBox(double Rear, double Front, double Low, double High, double Left, double Right);

/// <summary>
/// What is measured on a weapon of any mix, unrounded and in millimetres, in the coordinates of <see cref="CarbineTarget"/>: the frame's own measures, what the hands that hold it go by, and how
/// far it reaches. The client's hands read it, and so does the file of frozen measures: all that is held is locked. The surface and the volume are locked too,
/// but the hands do not use them: they make it likelier that a changed small part is seen; one that changes neither, or that is turned or mirrored, may go unseen.
/// </summary>
public sealed record WeaponMeasures
{
    /// <summary>The file's columns: whole millimetres and grams, the lean in tenths of a degree, and last the surface and the volume of all its bodies in whole cm2 and cm3. Where bodies lie in each other both count: these two are to be compared with, and are not what it would displace.</summary>
    public const string Header =
        "name\tlength_mm\tweight_g\tbutt_x\tbutt_y\tgrip_x\tgrip_y\tsupport_x\tsupport_y\tsight_x\tsight_y\t"
        + "lean_tenth_deg\tgrip_lower\tturned\teye_relief\tsight_rear\tbutt_low\tbutt_high\tfeed_x\tfeed_y\tfeed_z\t"
        + "box_rear\tbox_front\tbox_low\tbox_high\tbox_left\tbox_right\tmade_of\tsurface_cm2\tvolume_cm3";

    /// <summary>The measures that come from the frame and the size alone, whatever parts are on it. These are whole numbers already.</summary>
    public required CarbineMeasures OfTheFrame { get; init; }

    /// <summary>How many degrees the grip leans, with its foot to the rear.</summary>
    public required double LeanDeg { get; init; }

    /// <summary>How a body takes hold of it with these parts. Its own lengths are in metres.</summary>
    public required WeaponHandling Handling { get; init; }

    /// <summary>How far down along the grip from the frame's point the palm holds.</summary>
    public double GripLower => Handling.GripLower * 1000.0;

    /// <summary>How near the sight's rear end the eye comes at the nearest.</summary>
    public required double EyeRelief { get; init; }

    /// <summary>The rear end of the sight: how far forward it is.</summary>
    public required double SightRear { get; init; }

    /// <summary>The lower and the upper end of what lies against the shoulder, over the bore; without a stock those of the receiver's rear.</summary>
    public required (double Low, double High) ButtEnds { get; init; }

    /// <summary>The middle of the hand that takes the feed out, where the feed sits.</summary>
    public required Vector3 FeedHand { get; init; }

    /// <summary>How far it reaches.</summary>
    public required WeaponBox Box { get; init; }

    /// <summary>The surface of all its bodies together, in square centimetres, also what is hidden and where they lie in each other: it moves with nearly every change of form, on every side.</summary>
    public required double SurfaceCm2 { get; init; }

    /// <summary>The volumes of all its bodies added, in cubic centimetres; where they lie in each other it counts for each. A body that is turned inside out counts below nought.</summary>
    public required double VolumeCm3 { get; init; }

    /// <summary>What it is made of: the line that makes it again, written out.</summary>
    public required string MadeOf { get; init; }

    /// <summary>Measures a weapon.</summary>
    /// <param name="mix">What it is made of.</param>
    /// <param name="recipe">Its size, as the bench asks for it.</param>
    /// <param name="bodies">Its bodies, by who has built them already; else they are built here.</param>
    public static WeaponMeasures Of(CarbineMix mix, CarbineRecipe recipe, IReadOnlyList<TargetPart>? bodies = null)
    {
        ArgumentNullException.ThrowIfNull(mix);
        ArgumentNullException.ThrowIfNull(recipe);
        var size = mix.Frame.Range.As(recipe);
        var layout = mix.Frame.Layout(size);
        // The line that is aimed along is the sight's own where it has one, for the hands to lift the weapon to.
        var sight = mix.Parts[CarbineSlot.Sight];
        var frames = sight.LowLine is null ? layout.Measures : layout.Measures with { SightLine = new(layout.Measures.SightLine.X, Whole(sight.SightAxis(layout))) };
        var grip = mix.Parts[CarbineSlot.Grip];
        var held = new CarbineFit(mix.Frame, size).Held(mix.Parts);

        // Read off the form, so that a stock or a sight that nobody has thought of yet is met where it is.
        const float plate = 0.012f;
        const float beside = 0.012f;
        var (buttEnd, line) = (frames.Butt.X / 1000f, (X: frames.SightLine.X / 1000f, Y: frames.SightLine.Y / 1000f));
        bodies ??= mix.Frame.Assemble(size, mix.Parts, mix.Finish);
        var points = bodies
            .SelectMany(b => b.Mesh.Positions.Chunk(3).Select(at => new Vector3(at[0], at[1], at[2]))).ToList();
        var butt = points.Where(p => p.X < buttEnd + plate).Select(p => p.Y).DefaultIfEmpty(0).ToList();
        var (least, most) = (points.Aggregate(Vector3.Min), points.Aggregate(Vector3.Max));

        // A float in metres is a double in millimetres to the last bit, and the same float again when it is turned back.
        static double Mm(float metres) => metres * 1000.0;
        return new()
        {
            OfTheFrame = frames,
            LeanDeg = grip.Leans?.Invoke(layout) ?? size.GripAngleTenthDeg / 10.0,
            Handling = held with { GripLower = held.GripLower + ((float)grip.HeldLower / 1000) },
            EyeRelief = sight.EyeRelief,
            SightRear = Mm(points.Where(p => p.Y > line.Y - beside).Select(p => p.X).DefaultIfEmpty(line.X).Min()),
            // The grip and the sight may go as far back as the receiver, and are no butt.
            ButtEnds = mix.Parts.Has(CarbineSlot.Stock) ? (Mm(butt.Min()), Mm(butt.Max())) : (-layout.Top, layout.Top),
            FeedHand = mix.Parts.Feeding.Removal(layout).Hand,
            Box = new(Mm(least.X), Mm(most.X), Mm(least.Y), Mm(most.Y), Mm(least.Z), Mm(most.Z)),
            SurfaceCm2 = bodies.Sum(b => ShapeChecks.Surface(b.Mesh)) * 1e4,
            VolumeCm3 = bodies.Sum(b => ShapeChecks.SignedVolume(b.Mesh)) * 1e6,
            MadeOf = new CarbineLine(mix, recipe, null, null).Write(),
        };
    }

    /// <summary>One line of the file, in the columns of <see cref="Header"/>.</summary>
    public string ToLine(string name)
    {
        double[] own =
        [
            LeanDeg * 10, GripLower, Handling.IsTurned ? 1 : 0, EyeRelief, SightRear, ButtEnds.Low, ButtEnds.High,
            FeedHand.X, FeedHand.Y, FeedHand.Z, Box.Rear, Box.Front, Box.Low, Box.High, Box.Left, Box.Right,
        ];
        return string.Join('\t', [OfTheFrame.ToLine(name), .. own.Select(Text), MadeOf, Text(SurfaceCm2), Text(VolumeCm3)]);

        static string Text(double value) => Whole(value).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The whole file: the header and a line for each weapon, with the same line ends on every machine. What a list's line tells beside the weapon's form, such as how used it is, stands in it too.</summary>
    public static string File(IEnumerable<(string Name, CarbineLine Line)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return string.Concat(rows.Select(row => (Of(row.Line.Mix, row.Line.Recipe) with { MadeOf = row.Line.Write() }).ToLine(row.Name)).Prepend(Header).Select(line => line + "\n"));
    }

    /// <summary>To the nearest whole number, and halves away from zero. The noise of the reckoning is first taken off, so that a half is a half on every machine.</summary>
    private static int Whole(double value) => (int)Math.Round(Math.Round(value, 3), MidpointRounding.AwayFromZero);
}
