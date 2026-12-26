using System.Globalization;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// The bots that lose their line without a word and come back with the same key (step E6): when each does, by its index alone. The
/// times are chosen so that some are back before the gateway knows that they went, some while the body stands, and some after it
/// has gone.
/// </summary>
public static class BotBreaks
{
    /// <summary>When the last lines break, which are those of the bots that shoot another down (<see cref="BotFall"/>): what the other left is emptied then.</summary>
    public static readonly TimeSpan Latest = TimeSpan.FromSeconds(60);

    /// <summary>When the bot's line breaks, counted from its first <c>Welcome</c>: 20 to 60 seconds.</summary>
    /// <param name="index">The bot.</param>
    /// <returns>The time.</returns>
    public static TimeSpan At(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return TimeSpan.FromSeconds(20 + (index * 17 % 41));
    }

    /// <summary>How long after that it comes back: 2 to 50 seconds.</summary>
    /// <param name="index">The bot.</param>
    /// <returns>The time.</returns>
    public static TimeSpan AwayFor(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return TimeSpan.FromSeconds(2 + (index * 23 % 49));
    }
}

/// <summary>A bot as it was when its line broke.</summary>
/// <param name="Player">Its player.</param>
/// <param name="Place">The last place it claimed, or where it was put back to since.</param>
/// <param name="IsShotAt">Whether another shoots it down, before its line breaks or after: then it lies where it was, or wakes in the town.</param>
/// <param name="At">When.</param>
/// <param name="Server">The cell server that had it, as it was last told; 0 when it was not.</param>
public sealed record BotDeparture(int Player, State Place, bool IsShotAt, DateTimeOffset At, int Server = 0);

/// <summary>How many of the bots that broke their lines came back, and to where.</summary>
/// <param name="Broke">Those whose lines broke.</param>
/// <param name="Back">Those that were welcomed again.</param>
/// <param name="Strangers">Those that were welcomed as another player.</param>
/// <param name="FurthestCm">The furthest that any of <paramref name="InPlace"/> came from where it was.</param>
/// <param name="InPlace">Those that came to within <see cref="NearCm"/> of where they were.</param>
/// <param name="InTown">Those that were shot down, and came in the town.</param>
/// <param name="InFreeze">Those that a cell server had which was frozen as they went or just after, and that came to where it had last saved or shown them.</param>
/// <param name="FurthestInFreezeCm">The furthest that any of <paramref name="InFreeze"/> came from where it was.</param>
public sealed record BotReturns(int Broke, int Back, int Strangers, int InPlace, long FurthestCm, int InTown, int InFreeze, long FurthestInFreezeCm)
{
    /// <summary>One comes back within a metre of where it was: between two states it walks half of that.</summary>
    public const int NearCm = 100;

    /// <summary>
    /// What a frozen server had not saved is lost with it: a save is at most <see cref="SaveIsOld"/> old when it freezes, and a bot
    /// walks five metres a second. One second more for the line that broke in the middle of it.
    /// </summary>
    public const int NearInFreezeCm = 6 * BotWalk.SpeedCmPerSecond;

    /// <summary>How long after the freeze a bot may have gone without the server that takes over having heard of it.</summary>
    public static readonly TimeSpan FreezeLasts = TimeSpan.FromSeconds(8);

    /// <summary>How old the last save may be when the server freezes: one that went so long before may still come from an older one.</summary>
    public static readonly TimeSpan SaveIsOld = TimeSpan.FromSeconds(5);

    /// <summary>Counts them.</summary>
    /// <param name="records">The bots' records, one for each window.</param>
    /// <param name="frozen">Which cell server was frozen, and when; null when none was.</param>
    /// <returns>The figures; null when no line broke.</returns>
    public static BotReturns? Of(IReadOnlyList<BotRecord> records, (int Server, DateTimeOffset At)? frozen)
    {
        ArgumentNullException.ThrowIfNull(records);
        var broke = records.Count(r => r.Broke);
        if (broke == 0)
        {
            return null;
        }

        var (inPlace, furthest, inTown, inFreeze, furthestInFreeze) = (0, 0L, 0, 0, 0L);
        var back = records.Where(r => r.After is not null && r.Player != 0).ToList();
        foreach (var record in back)
        {
            var (from, to) = (record.After!, record.CameTo);
            var off = Cell.DistanceCm(from.Place, to);
            if (off <= NearCm)
            {
                inPlace++;
                furthest = Math.Max(furthest, off);
            }
            else if (from.IsShotAt && Outpost.ZoneAt(to.XCm, to.ZCm) == Zone.Town)
            {
                inTown++;
            }
            else if (off <= NearInFreezeCm && frozen is { } it && from.Server == it.Server && from.At >= it.At - SaveIsOld && from.At <= it.At + FreezeLasts)
            {
                inFreeze++;
                furthestInFreeze = Math.Max(furthestInFreeze, off);
            }
        }

        return new BotReturns(broke, back.Count, back.Count(r => r.Player != r.After!.Player), inPlace, furthest, inTown, inFreeze, furthestInFreeze);
    }

    /// <summary>What the bot check says of it.</summary>
    /// <returns>The line.</returns>
    public string Line() => string.Create(
        CultureInfo.InvariantCulture,
        $"bot check: broken lines: {Back} of {Broke} came back, {InPlace} to where they stood (at most {FurthestCm} cm off), {InTown} in the town, where one who is shot down wakes, {InFreeze} to where a frozen server had last saved them (at most {FurthestInFreezeCm} cm off)");

    /// <summary>Why the run is red for it; none when all came back to where they were.</summary>
    /// <returns>The reasons.</returns>
    public IReadOnlyList<string> Reasons()
    {
        List<string> reasons = [];
        if (Back < Broke)
        {
            reasons.Add(string.Create(CultureInfo.InvariantCulture, $"{Broke - Back} of {Broke} bots whose lines broke did not come back"));
        }

        if (Strangers > 0)
        {
            reasons.Add(string.Create(CultureInfo.InvariantCulture, $"{Strangers} came back as another player"));
        }

        var astray = Back - InPlace - InTown - InFreeze;
        if (astray > 0)
        {
            reasons.Add(string.Create(CultureInfo.InvariantCulture, $"{astray} came back elsewhere than where they were"));
        }

        return reasons;
    }
}
