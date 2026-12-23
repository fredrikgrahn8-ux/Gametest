using System.Globalization;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// Measurement 6: what the bots on a cell server lost when it was killed (or frozen). Of each bot, its first fall on
/// <paramref name="Server"/> that began within <see cref="Window"/> of the fault counts: <paramref name="LostMs"/> is how long
/// each was away, <paramref name="CarriedBefore"/> and <paramref name="CarriedAfter"/> the crates they carried before and
/// after, <paramref name="ThingsLost"/> the crates carried before and not after, and <paramref name="NotTold"/> the bots that
/// carried something and were not told what they carry again.
/// </summary>
public sealed record MeasurementSix(
    string Fault, int Server, int BotsOnIt, IReadOnlyList<int> LostMs, int CarriedBefore, int CarriedAfter, int ThingsLost, int NotTold)
{
    /// <summary>How far from the fault a fall may begin and still be its fall.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(1);

    /// <summary>No fault was given: nothing was killed.</summary>
    public static MeasurementSix None { get; } = new(string.Empty, 0, 0, [], 0, 0, 0, 0);

    /// <summary>The longest time lost, in ms; 0 with no bot.</summary>
    public int LongestMs => LostMs.Count == 0 ? 0 : LostMs.Max();

    /// <summary>The median time lost (nearest rank), in ms; 0 with no bot.</summary>
    public int MedianMs
    {
        get
        {
            if (LostMs.Count == 0)
            {
                return 0;
            }

            var sorted = LostMs.Order().ToList();
            return sorted[(((50 * sorted.Count) + 99) / 100) - 1];
        }
    }

    /// <summary>Reads the measurement from the bots' records; <paramref name="fault"/> is <c>killed</c> or <c>frozen</c>.</summary>
    public static MeasurementSix Of(IReadOnlyList<BotRecord> bots, string fault, int server, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(bots);
        var falls = new List<Fall>();
        foreach (var bot in bots)
        {
            var fall = bot.Falls.FirstOrDefault(f => f.Server == server && (f.From - at).Duration() <= Window);
            if (fall is not null)
            {
                falls.Add(fall);
            }
        }

        return new MeasurementSix(
            fault,
            server,
            falls.Count,
            falls.Select(f => f.Ms).ToList(),
            falls.Sum(f => f.Before.Count),
            falls.Sum(f => f.After.Count),
            falls.Sum(f => f.Before.Except(f.After).Count()),
            falls.Count(f => f.Before.Count > 0 && !f.Told));
    }

    /// <summary>Milliseconds rounded up to a tenth of a second, written <c>whole.tenth</c>.</summary>
    public static string Tenths(int ms)
    {
        var tenths = (ms + 99) / 100;
        return string.Create(CultureInfo.InvariantCulture, $"{tenths / 10}.{tenths % 10}");
    }
}
