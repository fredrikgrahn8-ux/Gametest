namespace Gametest.Rules.Bodies;

/// <summary>One foot at one moment of a walk, in world space, in metres.</summary>
/// <param name="X">The ankle's horizontal position across the walk.</param>
/// <param name="Z">The ankle's horizontal position along the walk.</param>
/// <param name="Heel">The ankle's height.</param>
/// <param name="Toe">The toes' height.</param>
public readonly record struct FootSample(double X, double Z, double Heel, double Toe);

/// <summary>How far a foot slid while planted, the worst of its planted spans.</summary>
/// <param name="Metres">The largest horizontal distance the ankle got from where a span began.</param>
/// <param name="Spans">How many planted spans there were.</param>
public readonly record struct DriftMeasured(double Metres, int Spans)
{
    /// <summary>Whether the foot was planted at least twice and never slid <see cref="FootDrift.MaxMetres"/> or more.</summary>
    public bool Holds => Spans >= 2 && Metres < FootDrift.MaxMetres;
}

/// <summary>
/// Whether a planted foot stays put. The body is moved along at the speed the gait says it moves, so a foot the movement
/// plants truly stays put in world space; how far it slides instead is its drift.
/// <para>
/// A foot is planted while it is flat on the ground: its ankle within <see cref="PlantedBand"/> of the ankle's lowest,
/// and its toes within the band of the toes' lowest, the lowest taken over all the samples. The ankle alone is not
/// enough: at heel strike the ankle is already low while the foot still swings forward, and at heel-off it is still low
/// while the foot rolls over its toes.
/// </para>
/// </summary>
public static class FootDrift
{
    /// <summary>How far above its lowest, in metres, a point of the foot still counts as on the ground.</summary>
    public const double PlantedBand = 0.03;

    /// <summary>The fewest samples a planted span has; a foot that only brushes the ground on its way is not planted.</summary>
    public const int MinSpanSamples = 3;

    /// <summary>The drift a foot must stay under, in metres.</summary>
    public const double MaxMetres = 0.03;

    /// <summary>The worst drift over the samples' planted spans. Give them in time order, over at least two steps.</summary>
    public static DriftMeasured Measure(IReadOnlyList<FootSample> samples)
    {
        if (samples.Count == 0)
        {
            return new DriftMeasured(0, 0);
        }

        var lowestHeel = samples.Min(s => s.Heel);
        var lowestToe = samples.Min(s => s.Toe);
        var worst = 0.0;
        var spans = 0;
        FootSample? start = null;
        var length = 0;
        var spanWorst = 0.0;
        foreach (var s in samples)
        {
            if (s.Heel > lowestHeel + PlantedBand || s.Toe > lowestToe + PlantedBand)
            {
                End();
                continue;
            }

            if (start is not { } from)
            {
                start = s;
                length = 1;
                spanWorst = 0;
                continue;
            }

            length++;
            spanWorst = Math.Max(spanWorst, Math.Sqrt(((s.X - from.X) * (s.X - from.X)) + ((s.Z - from.Z) * (s.Z - from.Z))));
        }

        End();
        return new DriftMeasured(worst, spans);

        // A span counts once it has ended, and only if the foot stayed down for at least MinSpanSamples samples.
        void End()
        {
            if (start is not null && length >= MinSpanSamples)
            {
                spans++;
                worst = Math.Max(worst, spanWorst);
            }

            start = null;
        }
    }
}
