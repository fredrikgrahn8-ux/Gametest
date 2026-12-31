using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>
/// One bot's seat for one evening: what its connection is told goes to its window, what its trade answers goes out on its
/// wire, and what came of it is written in the diary, first when it is let in and then when it has ended. A connection that is
/// refused or lost ends the evening for good: nothing that comes after is heard, and nothing is tried again. Not thread-safe;
/// it reads no clock.
/// </summary>
public sealed class TradeSeat
{
    private readonly int day;
    private readonly int bot;
    private readonly Part part;
    private readonly Habit habit;
    private readonly BotWindow window = new();
    private readonly SiloTrade trade;
    private readonly TradeBot player;
    private readonly TradeWire wire;
    private readonly Action<DiaryLine> write;
    private readonly Action<string> say;

    private DateTimeOffset? began;
    private long whBefore;

    /// <summary>Seats a bot.</summary>
    /// <param name="bot">Which of the bots, from 1: the first is the taker on odd days, the second on even.</param>
    /// <param name="options">The run's; its count says whether the bot is alone, and then it is the taker each day.</param>
    /// <param name="wire">Where its messages go.</param>
    /// <param name="write">Writes a line in the diary.</param>
    /// <param name="say">Says what has no place in the diary.</param>
    public TradeSeat(int bot, BotOptions options, TradeWire wire, Action<DiaryLine> write, Action<string> say)
    {
        ArgumentNullException.ThrowIfNull(options);
        var isAlone = options.Count == 1;
        (this.bot, day, this.wire, this.write, this.say) = (bot, options.Day, wire, write, say);
        part = isAlone || (bot + day) % 2 == 0 ? Part.Taker : Part.Helper;
        habit = Habits.Of(day, options.HabitName);
        trade = new SiloTrade(part, habit, isAlone);
        player = new TradeBot(window, trade);
    }

    /// <summary>Whether its ending is written: the seat may be left. Until then the other may still deliver to its order.</summary>
    public bool IsOver { get; private set; }

    /// <summary>Takes a message from the server.</summary>
    /// <param name="message">The message.</param>
    /// <param name="at">When it came.</param>
    public void Take(IMessage message, DateTimeOffset at)
    {
        if (!player.IsGone)
        {
            window.Take(message, at);
            whBefore = trade.Leg == Leg.Town ? window.Bag?.CellsWh ?? 0 : whBefore;
        }
    }

    /// <summary>The gateway refused the connection.</summary>
    /// <param name="why">Its words.</param>
    public void Refuse(string why) => player.Refuse($"the gateway refused it: {why}");

    /// <summary>The connection was lost, or never came up. One that has its ending keeps it, and the loss is said beside it.</summary>
    /// <param name="why">Why.</param>
    public void Lose(string why)
    {
        if (IsOver)
        {
            say($"bots: bot {bot} lost its connection after its ending, {trade.Ended!.Reason}: {why}");
        }

        player.Lose($"the connection was lost: {why}");
    }

    /// <summary>The program's own time is out: a trade that has not ended ends here.</summary>
    /// <param name="now">The time.</param>
    /// <param name="why">What to say of it.</param>
    public void Stop(DateTimeOffset now, string why)
    {
        trade.Finish(EndReason.OutOfTime, why);
        WriteDiary(now);
    }

    /// <summary>One step, some ten a second: sends what the bot does now, and writes in the diary when there is something to write.</summary>
    /// <param name="now">The time, never less than before.</param>
    public void Step(DateTimeOffset now)
    {
        foreach (var message in player.Step(now))
        {
            wire.Post(message);
        }

        WriteDiary(now);
    }

    // One that is never let in has its first line too, so that no evening is missing.
    private void WriteDiary(DateTimeOffset now)
    {
        if (began is null && (window.Welcome is not null || trade.Ended is not null))
        {
            began = now;
            write(LineOf(null, null));
        }

        if (trade.Ended is { } ending && !IsOver)
        {
            IsOver = true;
            write(LineOf(now, ending));
        }
    }

    private DiaryLine LineOf(DateTimeOffset? ended, Ending? ending) => new(
        day,
        bot,
        window.Welcome?.PlayerId ?? 0,
        trade.Name,
        part,
        habit.Way,
        began!.Value,
        ended,
        ending?.Reason,
        ending?.Leg,
        ending?.Detail ?? string.Empty,
        trade.OreLifted,
        trade.OreDelivered,
        trade.OreSold,
        whBefore,
        window.Bag?.CellsWh ?? 0,
        window.Heard,
        window.PutBacks);
}
