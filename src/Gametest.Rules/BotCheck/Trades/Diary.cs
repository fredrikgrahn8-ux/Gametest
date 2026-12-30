using System.Text.Json;
using System.Text.Json.Serialization;
using Gametest.Logic.Work;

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
/// <param name="Way">The way it works at the silo, by the evening's habit.</param>
/// <param name="Began">When it was let in, or gave up waiting for that.</param>
/// <param name="Ended">When its trade ended.</param>
/// <param name="End">Why.</param>
/// <param name="Leg">The leg it ended on.</param>
/// <param name="Detail">What there is to say beside that.</param>
/// <param name="OreLifted">The ore it took out of the silo.</param>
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
    WorkWay Way,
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

/// <summary>What was read of a diary.</summary>
/// <param name="Lines">Each bot's days, in the order they began: the last line of each, before it was begun again.</param>
/// <param name="Unreadable">The numbers in the file, from 1, of the lines that could not be read: an evening may be missing.</param>
/// <param name="Twice">The evenings that were written of again after they had ended, or begun again: only the first of each is in <paramref name="Lines"/>.</param>
public sealed record DiaryRead(IReadOnlyList<DiaryLine> Lines, IReadOnlyList<int> Unreadable, IReadOnlyList<int> Twice);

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
    /// What a diary says of each bot's days. A line that cannot be read, as a program that dies while it writes leaves one, is
    /// told of and the rest is read: with a crash in the middle of a line, the next program's first line stands on the same.
    /// </summary>
    /// <param name="lines">The file's lines; empty ones are nothing.</param>
    public static DiaryRead Read(IEnumerable<string> lines)
    {
        var days = new OrderedDictionary<(int Day, int Bot), DiaryLine>();
        List<int> unreadable = [];
        var twice = new HashSet<(int Day, int Bot)>();
        foreach (var (written, number) in lines.Select((l, i) => (l, i + 1)).Where(l => !string.IsNullOrWhiteSpace(l.l)))
        {
            try
            {
                var line = JsonSerializer.Deserialize<DiaryLine>(written, Json) ?? throw new JsonException("null");
                var day = (line.Day, line.Bot);

                // Each is begun once and ended once. What comes after that is of another run, and may not hide this one.
                if (twice.Contains(day) || (days.TryGetValue(day, out var before) && (before.End is not null || line.End is null)))
                {
                    twice.Add(day);
                }
                else
                {
                    days[day] = line;
                }
            }
            catch (JsonException)
            {
                unreadable.Add(number);
            }
        }

        return new([.. days.Values], unreadable, [.. twice.Select(t => t.Day).Distinct().Order()]);
    }
}
