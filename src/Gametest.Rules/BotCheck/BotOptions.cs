using System.Globalization;
using System.Net;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// The arguments of a run of bots. <see cref="Address"/> is the gateway's address, or null to find the cluster on the
/// home network; <see cref="Report"/> is where the bots' records go, or null for none; <see cref="Crates"/> whether the
/// bots act on crates by <see cref="CrateSchedule"/>; <see cref="Breaks"/> whether each has a key of its own, loses its line
/// once and comes back (<see cref="BotBreaks"/>). With a <see cref="Trade"/> the one or two bots live by it
/// (<c>Trades.SiloTrade</c>) and <see cref="Seconds"/> is only a ceiling: <see cref="Diary"/> is where their diary goes, or
/// null for none; <see cref="Day"/> which evening it is; <see cref="Keys"/> where the keys that make them the same players
/// each evening are kept, or null for new players; <see cref="HabitName"/> how the evening is played, or null for the day's own way.
/// </summary>
public sealed record BotOptions(
    IPAddress? Address,
    int Count,
    int Seconds,
    string? Report,
    Walk Walk = Walk.Border,
    int Cheaters = 0,
    bool Crates = false,
    bool Breaks = false,
    string? Trade = null,
    string? Diary = null,
    int Day = 1,
    string? Keys = null,
    string? HabitName = null)
{
    /// <summary>The lines printed when the arguments are refused.</summary>
    public const string Usage = "usage: Gametest.Bot [--address <ip>] --count <n> --seconds <s> [--report <path>] [--walk border|corner|crowd|town] [--cheat <n>] [--crates yes|no] [--breaks yes|no]\n"
        + "       Gametest.Bot [--address <ip>] --trade silo --count 1|2 [--seconds <s>] [--diary <path>] [--day 1..28] [--habit safe|fast|quiet] [--keys <path>]";

    /// <summary>The most bots one run may send.</summary>
    private const int MostBots = 300;

    /// <summary>The ceiling of a run with a trade, in seconds: an evening is 20 minutes at most, and ends by itself.</summary>
    private const int TradeSeconds = 1500;

    // What only a run with a trade takes, and what only a run of walking bots takes.
    private static readonly string[] OfATrade = ["--trade", "--diary", "--day", "--keys", "--habit"];
    private static readonly string[] OfAWalk = ["--report", "--walk", "--cheat", "--crates", "--breaks"];

    /// <summary>
    /// Reads the flags <c>--address</c>, <c>--count</c>, <c>--seconds</c>, <c>--report</c> and <c>--walk</c> (border, corner, crowd or town) and <c>--cheat</c> (how many of the last bots claim 3 times their pace, 0 to the count) and <c>--crates</c> and <c>--breaks</c> (yes or no), each with a value. Null for an
    /// odd number of arguments, an unknown or repeated flag, a bad address, a count outside 1 to 300, seconds that are
    /// not a positive whole number, or an empty path; <c>--count</c> and <c>--seconds</c> are required. With <c>--trade</c>
    /// (silo) come <c>--diary</c>, <c>--day</c> (1 to 28), <c>--keys</c> and <c>--habit</c> (safe, fast or quiet), and none of
    /// <c>--report</c>, <c>--walk</c>, <c>--cheat</c>, <c>--crates</c> and <c>--breaks</c>; the count is 1 or 2, and the seconds are 1500 unless given.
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
            if ((flag is not ("--address" or "--count" or "--seconds") && !OfATrade.Contains(flag) && !OfAWalk.Contains(flag)) || !values.TryAdd(flag, args[i + 1]))
            {
                return null;
            }
        }

        var isTrade = values.ContainsKey("--trade");
        if ((isTrade ? OfAWalk : OfATrade).Any(values.ContainsKey))
        {
            return null;
        }

        IPAddress? address = null;
        if (values.TryGetValue("--address", out var addressText) && (!IPAddress.TryParse(addressText, out address) || address.ToString() != addressText))
        {
            return null;
        }

        if (!values.TryGetValue("--count", out var countText)
            || !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || count < 1
            || count > (isTrade ? 2 : MostBots)
            || (values.GetValueOrDefault("--seconds") ?? (isTrade ? TradeSeconds.ToString(CultureInfo.InvariantCulture) : null)) is not { } secondsText
            || !int.TryParse(secondsText, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || seconds <= 0)
        {
            return null;
        }

        if (isTrade)
        {
            return TradeOf(values, new BotOptions(address, count, seconds, null));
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

    private static BotOptions? TradeOf(Dictionary<string, string> values, BotOptions options)
    {
        var day = 1;
        if (values["--trade"] != "silo"
            || (values.TryGetValue("--day", out var dayText) && !int.TryParse(dayText, NumberStyles.None, CultureInfo.InvariantCulture, out day))
            || day is < 1 or > 28
            || values.GetValueOrDefault("--habit") is not (null or "safe" or "fast" or "quiet")
            || values.GetValueOrDefault("--diary") is { Length: 0 }
            || values.GetValueOrDefault("--keys") is { Length: 0 })
        {
            return null;
        }

        return options with
        {
            Trade = "silo",
            Diary = values.GetValueOrDefault("--diary"),
            Day = day,
            Keys = values.GetValueOrDefault("--keys"),
            HabitName = values.GetValueOrDefault("--habit"),
        };
    }

    // No when it is not given; null for anything else than yes or no.
    private static bool? YesOrNo(Dictionary<string, string> values, string flag) => values.GetValueOrDefault(flag, "no") switch
    {
        "yes" => true,
        "no" => false,
        _ => null,
    };
}
