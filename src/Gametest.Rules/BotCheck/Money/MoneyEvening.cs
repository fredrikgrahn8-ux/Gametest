using System.Globalization;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>One evening's expedition, of all the bots that are in the diary for it.</summary>
/// <param name="Day">The evening, from 1.</param>
/// <param name="Bots">Each bot's line.</param>
/// <param name="HasPay">Whether the ledger has a pay to a player.</param>
internal sealed record MoneyEvening(int Day, IReadOnlyList<DiaryLine> Bots, bool HasPay)
{
    /// <summary>Whether all of them came home paid, and there is pay: how the bots call their ending is not enough.</summary>
    public bool CameHomePaid => HasPay && Bots.All(b => b.End == EndReason.Paid);

    private bool IsBrokenOff => Bots.Any(b => b.End is null);

    /// <summary>The diary's evenings, in order.</summary>
    /// <param name="diary">The diary.</param>
    /// <param name="cells">The round of the cells.</param>
    public static IReadOnlyList<MoneyEvening> Of(IReadOnlyList<DiaryLine> diary, MoneyRound cells)
    {
        var hasPay = cells.Paid.Any(l => l.Account.StartsWith("player:", StringComparison.Ordinal));
        return [.. diary.GroupBy(l => l.Day).OrderBy(g => g.Key).Select(g => new MoneyEvening(g.Key, [.. g.OrderBy(l => l.Bot)], hasPay))];
    }

    /// <summary>How it went, in a line that begins with the evening's number.</summary>
    /// <param name="language">The language.</param>
    public string Line(string language) => $"{Say(language, "Kväll", "Evening")} {Day}: " + (CameHomePaid, IsBrokenOff) switch
    {
        (true, _) => HomeLine(language),
        (_, true) => Say(language, "avbruten. ", "broken off. ")
            + string.Join(Say(language, " och ", " and "), Bots.Where(b => b.End is null).Select((b, i) => NameOf(b, language, isFirst: i == 0)))
            + Say(language, " har inget slut i dagboken.", Bots.Count(b => b.End is null) > 1 ? " have no ending in the diary." : " has no ending in the diary."),
        _ when Bots.All(b => b.End == EndReason.Paid) => Say(
            language,
            "bottarna säger att de fick betalt, men ingen betalning finns i kassaboken.",
            "the bots say that they were paid, but the ledger has no pay."),
        _ => Say(language, "gick inte hela vägen till betalning. ", "did not get all the way to its pay. ") + string.Join(' ', Bots.Select(b => EndingOf(b, language))),
    };

    /// <summary>What the buoys and the server had to do with it, after a space; nothing of an evening that was broken off, whose first lines do not know.</summary>
    /// <param name="language">The language.</param>
    public string Noticed(string language)
    {
        if (IsBrokenOff)
        {
            return string.Empty;
        }

        int[] heard = [.. Bots.Select(b => b.Heard).Distinct()];
        var them = Bots.Count > 1 ? Say(language, "dem", "them") : Say(language, "den", "it");
        var buoys = heard switch
        {
            [0] => Say(language, $"Bojarna hörde {them} inte.", "Not heard by the buoys."),
            [var each] => Say(language, $"Bojarna hörde {them} {Times(each, language)}", $"Heard by the buoys {Times(each, language)}") + (Bots.Count > 1 ? Say(language, " var.", " each.") : "."),
            _ => Say(language, $"Bojarna hörde {them} {string.Join(" och ", Bots.Select(b => b.Heard))} gånger.", $"Heard by the buoys {string.Join(" and ", Bots.Select(b => b.Heard))} times."),
        };
        var putBacks = Bots.Sum(b => b.PutBacks);
        return putBacks == 0 ? $" {buoys}" : $" {buoys} " + Say(
            language,
            $"Servern flyttade tillbaka {them} {Times(putBacks, language)}, och det ska den aldrig behöva.",
            $"The server put {them} back {Times(putBacks, language)}, which it should never have to.");
    }

    /// <summary>What a bot that did not come home paid wrote itself, in English in both languages.</summary>
    /// <param name="language">The language.</param>
    public IEnumerable<string> OwnWords(string language) => Bots.Where(b => b.End is not (null or EndReason.Paid) && b.Detail.Length > 0)
        .Select(b => $"{NameOf(b, language, isFirst: true)}{Say(language, ", med egna ord på engelska: ", ", in its own words: ")}{b.Detail}");

    private string HomeLine(string language) =>
        Say(language, $"uppdraget togs, silon öppnades {MoneyWords.OpenedBy(Bots[0].Way, language)}, hemma på ", $"order taken, silo opened {MoneyWords.OpenedBy(Bots[0].Way, language)}, home in ")
        + $"{MoneyWords.Time(Bots.Max(b => b.Ended ?? b.Began) - Bots.Min(b => b.Began))}.";

    // At the silo the place goes without saying, and so it does for one who is home.
    private static string EndingOf(DiaryLine bot, string language)
    {
        var place = bot is { End: EndReason.Paid or EndReason.NoSecondHand or EndReason.WorkStopped or EndReason.NotLetIn or EndReason.SiloIsEmpty or EndReason.NobodyBuys } or { Leg: null }
            ? string.Empty : $", {MoneyWords.Leg(bot.Leg.Value, language)}";
        return $"{NameOf(bot, language, isFirst: true)} {MoneyWords.Ending(bot.End!.Value, language)}{place}.";
    }

    // One that was never let in is no player.
    private static string NameOf(DiaryLine bot, string language, bool isFirst)
    {
        var name = bot.Player > 0 ? Say(language, "spelare", "player") : Say(language, "bott", "bot");
        return string.Create(CultureInfo.InvariantCulture, $"{(isFirst ? char.ToUpperInvariant(name[0]) : name[0])}{name[1..]} {(bot.Player > 0 ? bot.Player : bot.Bot)}");
    }

    private static string Times(int count, string language) => count == 1 ? Say(language, "1 gång", "1 time") : string.Create(CultureInfo.InvariantCulture, $"{count} {Say(language, "gånger", "times")}");

    private static string Say(string language, string swedish, string english) => MoneyWords.Say(language, swedish, english);
}
