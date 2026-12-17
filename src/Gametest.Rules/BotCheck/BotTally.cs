using System.Globalization;
using System.Text.Json;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// One bot's own account of its run, without a socket: what it was told (its <c>Welcome</c>, the cell server each
/// <see cref="TestInfo"/> names), the state it sends next, by <see cref="BotWalk"/> from its <c>Welcome</c> place, and
/// its <see cref="BotRecord"/>. A hand-over is a change of the cell server <see cref="TestInfo"/> names.
/// </summary>
public sealed class BotTally(int index, WalkPattern pattern, DateTimeOffset startedAt)
{
    private Welcome? welcome;
    private DateTimeOffset welcomedAt;
    private uint turn;
    private int? cellServer;
    private int handOvers;
    private DateTimeOffset? leftAt;

    /// <summary>Whether the bot has left: refused, lost, or said goodbye.</summary>
    public bool Left => leftAt is not null;

    /// <summary>Takes a message from the gateway at <paramref name="at"/>. Only the first <c>Welcome</c> counts.</summary>
    public void Take(IMessage message, DateTimeOffset at)
    {
        switch (message)
        {
            case Welcome w when welcome is null:
                welcome = w;
                welcomedAt = at;
                turn = w.Turn;
                break;
            case TestInfo info:
                if (cellServer is { } before && before != info.CellServer)
                {
                    handOvers++;
                }

                cellServer = info.CellServer;
                break;
        }
    }

    /// <summary>The state to send at <paramref name="now"/>, with the next turn; none before the <c>Welcome</c> or after leaving.</summary>
    public PlayerState? Next(DateTimeOffset now) =>
        welcome is { } w && leftAt is null
            ? new PlayerState(turn++, BotWalk.At(pattern, index, w.Place, now - welcomedAt))
            : null;

    /// <summary>The bot leaves at <paramref name="at"/>; only the first leaving counts.</summary>
    public void Leave(DateTimeOffset at) => leftAt ??= at;

    /// <summary>The bot's record; one still here leaves at <paramref name="now"/>. A bot never welcomed has player 0 and the time of its try.</summary>
    public BotRecord Record(DateTimeOffset now) => welcome is { } w
        ? new BotRecord(w.PlayerId, welcomedAt, leftAt ?? now, handOvers)
        : new BotRecord(0, startedAt, leftAt ?? now, 0);

    /// <summary>A record as one JSON line: <c>{"player":…,"welcomedAt":"…Z","leftAt":"…Z","handOvers":…}</c>, times in UTC ISO-8601.</summary>
    public static string ToLine(BotRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""{"player":{{record.Player}},"welcomedAt":"{{Utc(record.WelcomedAt)}}","leftAt":"{{Utc(record.LeftAt)}}","handOvers":{{record.HandOvers}}}""");
    }

    /// <summary>Reads a line <see cref="ToLine"/> wrote. A line that is not one throws <see cref="FormatException"/>.</summary>
    public static BotRecord ParseLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            return new BotRecord(
                root.GetProperty("player").GetInt32(),
                Time(root.GetProperty("welcomedAt")),
                Time(root.GetProperty("leftAt")),
                root.GetProperty("handOvers").GetInt32());
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException($"not a bot record line: {line}", e);
        }
    }

    private static string Utc(DateTimeOffset time) => time.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset Time(JsonElement element) =>
        DateTimeOffset.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time)
            ? time
            : throw new FormatException($"not a time: {element}");
}
