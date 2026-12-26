using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>The words on the match's screen about whether the buoy near the own player notices them.</summary>
public static class SensorText
{
    /// <summary>A buoy is named only within this distance on the ground plane, in cm (1 km), by the distance rounded down to whole centimetres.</summary>
    public const int ShownWithinCm = 100_000;

    /// <summary>The buoy's name in lower case: "the valley buoy", "the ridge buoy", "line buoy 3", or "buoy 7" for an unknown id.</summary>
    public static string Name(byte sensorId) => sensorId switch
    {
        1 => "the valley buoy",
        2 => "the ridge buoy",
        _ when Gametest.Logic.Outposts.BuoyLine.NumberOf(sensorId) is var number and > 0 => $"line buoy {number}",
        _ => $"buoy {sensorId}",
    };

    /// <summary>
    /// What a buoy does with the channels it <paramref name="noticed"/>, strongest first: "sees you" for heat or
    /// light, "hears you" for sound, "feels you" for vibration, "does not notice you" for none.
    /// </summary>
    public static string Verb(Channels noticed) => Rank(noticed) switch
    {
        3 => "sees you",
        2 => "hears you",
        1 => "feels you",
        _ => "does not notice you",
    };

    /// <summary>
    /// The line about the buoy nearest the own place, such as "The valley buoy hears you"; an empty string when no
    /// buoy of the world is within <see cref="ShownWithinCm"/>.
    /// </summary>
    public static string Line(SensorNotice[]? notices, int ownXCm, int ownZCm) =>
        Line(notices, ownXCm, ownZCm, Buoy.InWorld);

    /// <summary>As <see cref="Line(SensorNotice[], int, int)"/>, for the given <paramref name="sensors"/>.</summary>
    public static string Line(SensorNotice[]? notices, int ownXCm, int ownZCm, IReadOnlyList<Sensor> sensors)
    {
        var named = Named(notices, ownXCm, ownZCm, sensors);
        if (named is null)
        {
            return "";
        }

        var (id, noticed) = named.Value;
        var text = $"{Name(id)} {Verb(noticed)}";
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    /// <summary>Whether the buoy that <see cref="Line(SensorNotice[], int, int)"/> names notices; false for an empty line.</summary>
    public static bool Notices(SensorNotice[]? notices, int ownXCm, int ownZCm) =>
        Notices(notices, ownXCm, ownZCm, Buoy.InWorld);

    /// <summary>As <see cref="Notices(SensorNotice[], int, int)"/>, for the given <paramref name="sensors"/>.</summary>
    public static bool Notices(SensorNotice[]? notices, int ownXCm, int ownZCm, IReadOnlyList<Sensor> sensors) =>
        Named(notices, ownXCm, ownZCm, sensors) is { } named && Rank(named.Noticed) > 0;

    /// <summary>
    /// The buoy that <see cref="Line(SensorNotice[], int, int)"/> names and what it notices the own player by; a null
    /// buoy when none is within <see cref="ShownWithinCm"/>.
    /// </summary>
    public static (Sensor? Buoy, Channels By) Nearest(SensorNotice[]? notices, int ownXCm, int ownZCm) =>
        Nearest(notices, ownXCm, ownZCm, Buoy.InWorld);

    /// <summary>As <see cref="Nearest(SensorNotice[], int, int)"/>, for the given <paramref name="sensors"/>.</summary>
    public static (Sensor? Buoy, Channels By) Nearest(SensorNotice[]? notices, int ownXCm, int ownZCm, IReadOnlyList<Sensor> sensors) =>
        Named(notices, ownXCm, ownZCm, sensors) is var (id, noticed) ? (sensors.First(b => b.Id == id), noticed) : (null, Channels.None);

    /// <summary>The largest r with r * r at most <paramref name="square"/>, found without trusting the float.</summary>
    private static long FloorSqrt(long square)
    {
        var root = (long)Math.Sqrt(square);
        while (root * root > square)
        {
            root--;
        }

        while ((root + 1) * (root + 1) <= square)
        {
            root++;
        }

        return root;
    }

    private static int Rank(Channels noticed) =>
        (noticed & (Channels.Heat | Channels.Light)) != 0 ? 3
        : (noticed & Channels.Sound) != 0 ? 2
        : (noticed & Channels.Vibration) != 0 ? 1
        : 0;

    private static (byte Id, Channels Noticed)? Named(
        SensorNotice[]? notices, int ownXCm, int ownZCm, IReadOnlyList<Sensor> sensors)
    {
        (byte Id, Channels Noticed)? best = null;
        var bestRank = -1;
        var bestDistance = 0L;
        foreach (var sensor in sensors)
        {
            long dx = sensor.XCm - ownXCm;
            long dz = sensor.ZCm - ownZCm;
            var distance = FloorSqrt((dx * dx) + (dz * dz));
            if (distance > ShownWithinCm)
            {
                continue;
            }

            var noticed = Channels.None;
            foreach (var notice in notices ?? [])
            {
                if (notice.SensorId == sensor.Id)
                {
                    noticed |= (Channels)notice.Channels;
                }
            }

            var rank = Rank(noticed);
            var better = best is null
                || rank > bestRank
                || (rank == bestRank && (distance < bestDistance
                    || (distance == bestDistance && sensor.Id < best.Value.Id)));
            if (better)
            {
                best = (sensor.Id, noticed);
                bestRank = rank;
                bestDistance = distance;
            }
        }

        return best;
    }
}
