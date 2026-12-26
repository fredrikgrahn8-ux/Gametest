namespace Gametest.Rules.Bodies;

/// <summary>Where a foot is over the ground: its place in metres, which way it points in radians, and how high it is lifted while it steps.</summary>
public readonly record struct FootAt(double X, double Z, double Turn, double Lift = 0);

/// <summary>
/// The two feet of one who stands. A foot that is set down stays where it is, whatever the body over it does; when the body has turned or moved too far from it, it is
/// lifted and set down where it should be, one foot at a time. So nobody slides on the spot, turns like a figure on a plate, or lands from a walk with both feet at once.
/// </summary>
/// <remarks>It is only what is drawn: where one is and which way one faces is the rules'.</remarks>
public sealed class StandingFeet
{
    /// <summary>How long a step on the spot takes, in seconds, and how high the foot is lifted.</summary>
    public const double StepSeconds = 0.26;
    public const double StepMetres = 0.055;

    /// <summary>A foot farther than this from where it should be, in metres or radians, steps at once; one that is a little off does it after a while.</summary>
    public const double FarMetres = 0.13;
    public const double FarTurn = 0.6;
    private const double OffMetres = 0.035;
    private const double OffTurn = 0.16;
    private const double PatienceSeconds = 0.7;

    // Farther than this a body has not moved but been put.
    private const double PutMetres = 0.8;

    // A foot never points more than this away from the body: it is then drawn along, as when one is spun round.
    private const double MostTurn = 1.25;

    // How soon the feet are back in the walk's own places when one starts.
    private const double LeavesSeconds = 0.09;

    private readonly Foot[] feet = [new(), new()];
    private double still;
    private bool stood;
    private bool isPlaced;

    /// <summary>How far each side the weight is, from -1 on the left foot to 1 on the right: the foot that does not step carries.</summary>
    public double Weight { get; private set; }

    /// <summary>The next moment.</summary>
    /// <param name="seconds">The time since the last.</param>
    /// <param name="stands">Whether one stands, and not walks.</param>
    /// <param name="wanted">Where the movement has the left and the right foot; and there comes where they are.</param>
    public void Next(double seconds, bool stands, Span<FootAt> wanted)
    {
        if (!isPlaced || feet.Zip(wanted.ToArray(), (f, w) => Away(f.At, w)).Max() > PutMetres)
        {
            Put(wanted);
        }

        if (!stands)
        {
            Walk(seconds, wanted);
            stood = false;
            Weight = Toward(Weight, 0, seconds / LeavesSeconds);
            return;
        }

        if (!stood)
        {
            foreach (var foot in feet)
            {
                (foot.From, foot.Gone) = (foot.At, 1);
            }

            (stood, still) = (true, 0);
        }

        still += seconds;
        Step(seconds, wanted);
        for (var i = 0; i < 2; i++)
        {
            var at = feet[i].At;
            wanted[i] = feet[i].At = at with { Turn = wanted[i].Turn + Math.Clamp(Angle(at.Turn - wanted[i].Turn), -MostTurn, MostTurn) };
        }

        var carries = feet[0].Gone < 1 ? 1 : feet[1].Gone < 1 ? -1 : 0;
        Weight = Toward(Weight, carries, seconds / 0.08);
    }

    private void Put(ReadOnlySpan<FootAt> at)
    {
        for (var i = 0; i < 2; i++)
        {
            (feet[i].At, feet[i].From, feet[i].Gone) = (at[i], at[i], 1);
        }

        (isPlaced, still) = (true, 0);
    }

    /// <summary>The walk has the feet; what they were off is let go of.</summary>
    private void Walk(double seconds, Span<FootAt> wanted)
    {
        for (var i = 0; i < 2; i++)
        {
            var foot = feet[i];
            if (stood)
            {
                foot.Off = new FootAt(foot.At.X - wanted[i].X, foot.At.Z - wanted[i].Z, Angle(foot.At.Turn - wanted[i].Turn), foot.At.Lift);
            }

            var left = Math.Exp(-seconds / LeavesSeconds);
            foot.Off = new FootAt(foot.Off.X * left, foot.Off.Z * left, foot.Off.Turn * left, foot.Off.Lift * left);
            foot.At = wanted[i] = new FootAt(wanted[i].X + foot.Off.X, wanted[i].Z + foot.Off.Z, wanted[i].Turn + foot.Off.Turn, foot.Off.Lift);
        }
    }

    private void Step(double seconds, ReadOnlySpan<FootAt> wanted)
    {
        var steps = -1;
        for (var i = 0; i < 2; i++)
        {
            if (feet[i].Gone < 1)
            {
                steps = i;
            }
        }

        if (steps < 0)
        {
            var patient = still < PatienceSeconds;
            var most = 1.0;
            for (var i = 0; i < 2; i++)
            {
                var off = Math.Max(Away(feet[i].At, wanted[i]) / (patient ? FarMetres : OffMetres), Math.Abs(Angle(feet[i].At.Turn - wanted[i].Turn)) / (patient ? FarTurn : OffTurn));
                if (off > most)
                {
                    (steps, most) = (i, off);
                }
            }

            if (steps < 0)
            {
                return;
            }

            (feet[steps].From, feet[steps].Gone) = (feet[steps].At, 0);
        }

        var one = feet[steps];
        one.Gone = Math.Min(one.Gone + (seconds / StepSeconds), 1);
        var (part, to) = (one.Gone * one.Gone * (3 - (2 * one.Gone)), wanted[steps]);
        one.At = new FootAt(
            one.From.X + ((to.X - one.From.X) * part), one.From.Z + ((to.Z - one.From.Z) * part), one.From.Turn + (Angle(to.Turn - one.From.Turn) * part),
            one.Gone < 1 ? StepMetres * Math.Sin(Math.PI * one.Gone) : 0);
        if (one.Gone >= 1 && Math.Max(Away(feet[1 - steps].At, wanted[1 - steps]) / OffMetres, Math.Abs(Angle(feet[1 - steps].At.Turn - wanted[1 - steps].Turn)) / OffTurn) <= 1)
        {
            // Both are right: patience begins anew.
            still = 0;
        }
        else if (one.Gone >= 1)
        {
            // The other follows at once.
            still = PatienceSeconds;
        }
    }

    private static double Away(in FootAt one, in FootAt other) => Math.Sqrt(((one.X - other.X) * (one.X - other.X)) + ((one.Z - other.Z) * (one.Z - other.Z)));

    private static double Angle(double turn) => Math.IEEERemainder(turn, 2 * Math.PI);

    private static double Toward(double from, double to, double part) => from + ((to - from) * (1 - Math.Exp(-part)));

    private sealed class Foot
    {
        public FootAt At;
        public FootAt From;
        public FootAt Off;
        public double Gone = 1;
    }
}
