using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>
/// One bot's evening in the diary, from what its own window was told. It is written twice: when the bot is let in, without an
/// end, and when its trade has ended. One with no end is an evening that was broken off.
/// </summary>
/// <param name="Day">The evening, from 1.</param>
/// <param name="Bot">Which of the bots, from 1.</param>
/// <param name="Player">The player it was let in as; 0 for one never let in.</param>
/// <param name="Trade">The trade's name (<see cref="ITrade.Name"/>).</param>
/// <param name="Part">Its part of the two.</param>
/// <param name="Began">When it was let in, or gave up waiting for that.</param>
/// <param name="Ended">When its trade ended.</param>
/// <param name="End">Why.</param>
/// <param name="Leg">The leg it ended on.</param>
/// <param name="Detail">What there is to say beside that.</param>
/// <param name="OreLifted">The ore it got at the lift.</param>
/// <param name="OreDelivered">The ore it delivered on the order.</param>
/// <param name="OreSold">The ore the buyer took.</param>
/// <param name="WhBefore">Its cells when it left town, in Wh.</param>
/// <param name="WhAfter">Its cells when its trade ended: without what another then delivers on its order. What was paid is read from the ledger.</param>
/// <param name="Heard">How many times a buoy heard it.</param>
/// <param name="PutBacks">How many times the server put it back; an honest bot never is.</param>
public sealed record DiaryLine(
    int Day,
    int Bot,
    int Player,
    string Trade,
    Part Part,
    DateTimeOffset Began,
    DateTimeOffset? Ended,
    EndReason? End,
    Leg? Leg,
    string Detail,
    int OreLifted,
    int OreDelivered,
    int OreSold,
    long WhBefore,
    long WhAfter,
    int Heard,
    int PutBacks);

/// <summary>The bots' diary: a file of lines, each a <see cref="DiaryLine"/> as JSON.</summary>
public static class Diary
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    /// <summary>A line of the diary, as JSON on one line.</summary>
    /// <param name="line">The line.</param>
    public static string Line(DiaryLine line) => JsonSerializer.Serialize(line, Json);

    /// <summary>
    /// What a diary says of each bot's days, in the order they began: the last line of each. A last line that was not written to
    /// its end is passed over, as the program died while it wrote; the day it is of has its first line.
    /// </summary>
    /// <param name="lines">The file's lines; empty ones are nothing.</param>
    /// <exception cref="FormatException">A line before the last cannot be read: an evening may be missing.</exception>
    public static IReadOnlyList<DiaryLine> Read(IEnumerable<string> lines)
    {
        string[] written = [.. lines.Where(l => !string.IsNullOrWhiteSpace(l))];
        var days = new OrderedDictionary<(int Day, int Bot), DiaryLine>();
        for (var i = 0; i < written.Length; i++)
        {
            try
            {
                var line = JsonSerializer.Deserialize<DiaryLine>(written[i], Json) ?? throw new JsonException("null");
                days[(line.Day, line.Bot)] = line;
            }
            catch (JsonException) when (i == written.Length - 1)
            {
                break;
            }
            catch (JsonException broken)
            {
                throw new FormatException($"line {i + 1} of the diary cannot be read", broken);
            }
        }

        return [.. days.Values];
    }
}
