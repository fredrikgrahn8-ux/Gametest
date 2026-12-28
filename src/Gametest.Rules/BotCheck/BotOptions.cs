using System.Globalization;
using System.Net;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// The arguments of a run of bots. <see cref="Address"/> is the gateway's address, or null to find the cluster on the
/// home network; <see cref="Report"/> is where the bots' records go, or null for none; <see cref="Crates"/> whether the
/// bots act on crates by <see cref="CrateSchedule"/>; <see cref="Breaks"/> whether each has a key of its own, loses its line
/// once and comes back (<see cref="BotBreaks"/>).
/// </summary>
public sealed record BotOptions(IPAddress? Address, int Count, int Seconds, string? Report, Walk Walk = Walk.Border, int Cheaters = 0, bool Crates = false, bool Breaks = false)
{
    /// <summary>The line printed when the arguments are refused.</summary>
    public const string Usage = "usage: Gametest.Bot [--address <ip>] --count <n> --seconds <s> [--report <path>] [--walk border|corner|crowd|town] [--cheat <n>] [--crates yes|no] [--breaks yes|no]";

    /// <summary>The most bots one run may send.</summary>
    private const int MostBots = 300;

    /// <summary>
    /// Reads the flags <c>--address</c>, <c>--count</c>, <c>--seconds</c>, <c>--report</c> and <c>--walk</c> (border, corner, crowd or town) and <c>--cheat</c> (how many of the last bots claim 3 times their pace, 0 to the count) and <c>--crates</c> and <c>--breaks</c> (yes or no), each with a value. Null for an
    /// odd number of arguments, an unknown or repeated flag, a bad address, a count outside 1 to 300, seconds that are
    /// not a positive whole number, or an empty report path; <c>--count</c> and <c>--seconds</c> are required.
    /// </summary>
    public static BotOptions? Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Count % 2 != 0)
        {
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Count; i += 2)
        {
            var flag = args[i];
            if (flag is not ("--address" or "--count" or "--seconds" or "--report" or "--walk" or "--cheat" or "--crates" or "--breaks") || !values.TryAdd(flag, args[i + 1]))
            {
                return null;
            }
        }

        IPAddress? address = null;
        if (values.TryGetValue("--address", out var addressText) && (!IPAddress.TryParse(addressText, out address) || address.ToString() != addressText))
        {
            return null;
        }

        if (!values.TryGetValue("--count", out var countText)
            || !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || count is < 1 or > MostBots
            || !values.TryGetValue("--seconds", out var secondsText)
            || !int.TryParse(secondsText, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || seconds <= 0)
        {
            return null;
        }

        var walk = Walk.Border;
        if (values.TryGetValue("--walk", out var walkText))
        {
            switch (walkText)
            {
                case "border":
                    break;
                case "corner":
                    walk = Walk.Corner;
                    break;
                case "crowd":
                    walk = Walk.Crowd;
                    break;
                case "town":
                    walk = Walk.Town;
                    break;
                default:
                    return null;
            }
        }

        var cheaters = 0;
        if (values.TryGetValue("--cheat", out var cheatText)
            && (!int.TryParse(cheatText, NumberStyles.None, CultureInfo.InvariantCulture, out cheaters) || cheaters > count))
        {
            return null;
        }

        if (YesOrNo(values, "--crates") is not { } crates || YesOrNo(values, "--breaks") is not { } breaks)
        {
            return null;
        }

        values.TryGetValue("--report", out var report);
        return report is { Length: 0 } ? null : new BotOptions(address, count, seconds, report, walk, cheaters, crates, breaks);
    }

    // No when it is not given; null for anything else than yes or no.
    private static bool? YesOrNo(Dictionary<string, string> values, string flag) => values.GetValueOrDefault(flag, "no") switch
    {
        "yes" => true,
        "no" => false,
        _ => null,
    };
}
