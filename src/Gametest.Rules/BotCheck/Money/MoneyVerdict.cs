using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>
/// What makes the bots' evenings red. None of it has a figure that can be tuned: a sum holds or it does not, and an expedition
/// came home or it did not. Who got how much, the prices, the minutes and the buoys are only shown.
/// </summary>
public static class MoneyVerdict
{
    private const int MostKeys = 5;

    /// <summary>The reasons, each a sentence; none when the evenings are green.</summary>
    /// <param name="cells">The round of the cells.</param>
    /// <param name="ore">The round of the ore.</param>
    /// <param name="thingsAstray">How many things are in two places or nowhere.</param>
    /// <param name="diary">The bots' diary.</param>
    /// <param name="alone">Whether one bot went alone: then it finds that the lift needs two, and that is no fault.</param>
    /// <param name="unreadable">The numbers of the diary's lines that could not be read.</param>
    /// <param name="language">The language of the sentences.</param>
    /// <returns>The reasons, the sums first.</returns>
    public static IReadOnlyList<string> Reasons(
        MoneyRound cells,
        MoneyRound ore,
        int thingsAstray,
        IReadOnlyList<DiaryLine> diary,
        bool alone,
        IReadOnlyList<int>? unreadable = null,
        string language = MoneyWords.English)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(ore);
        ArgumentNullException.ThrowIfNull(diary);
        List<string> reasons = [.. OfTheSum(cells, LedgerAssets.Cells, language), .. OfTheSum(ore, LedgerAssets.Ore, language)];
        if (thingsAstray > 0)
        {
            reasons.Add(thingsAstray == 1
                ? Say(language, "1 sak finns på två ställen eller ingenstans.", "1 thing is in two places or nowhere.")
                : Text($"{thingsAstray} {Say(language, "saker finns på två ställen eller ingenstans.", "things are in two places or nowhere.")}"));
        }

        reasons.AddRange((unreadable ?? []).Select(n => Say(
            language,
            Text($"Rad {n} i bottarnas dagbok går inte att läsa: här kan en expedition saknas."),
            Text($"Line {n} of the bots' diary cannot be read: an expedition may be missing here."))));
        return [.. reasons, .. OfTheEvenings(MoneyEvening.Of(diary, cells), alone, language)];
    }

    private static IEnumerable<string> OfTheSum(MoneyRound round, string asset, string language)
    {
        if (round.Off != 0 || round.At.Count > 0)
        {
            yield return SumOf(round, asset, language);
        }

        if (round.Unbalanced is { Count: > 0 and var count } keys)
        {
            var named = string.Join(", ", keys.Take(MostKeys)) + (count > MostKeys ? Text($"{Say(language, " och", " and")} {count - MostKeys} {Say(language, "till", "more")}") : string.Empty);
            yield return Text($"{count} {(count == 1 ? Say(language, "bokning", "booking does") : Say(language, "bokningar", "bookings do"))} {Say(language, "går inte ihop", "not balance")}: {named}.");
        }

        foreach (var line in round.WithoutName)
        {
            var amount = MoneyWords.Amount(line.Amount, asset, language);
            yield return line.Way.Length == 0 && MoneyWords.Holds(line.Account, asset, language) is null
                ? Say(language, $"Något ligger där sidan inte har ord för det: {line.Account}, {amount}.", $"Something lies where this page has no words for: {line.Account}, {amount}.")
                : Say(
                    language,
                    $"Något tog en väg som sidan inte har ord för: ”{line.Way}”, {amount} till {MoneyWords.Name(line.Account, language)}.",
                    $"Something went a way that this page has no words for: {line.Way}, {amount} to {MoneyWords.Name(line.Account, language)}.");
        }
    }

    // With one account off by just what the whole is off, that is where it is; else each account is named with its own.
    private static string SumOf(MoneyRound round, string asset, string language)
    {
        var whole = round.Off == 0
            ? Say(language, "Helheten går ihop, men inte konto för konto", "The whole adds up, but not account by account")
            : Say(language, "Summan stämmer inte: ", "The sum does not hold: ") + Differs(round.Off, asset, language);
        if (round.At is [])
        {
            return whole + Say(language, ", och inget konto visar var.", ", and no account shows where.");
        }

        if (round.At is [var only] && only.Entries - only.Stored == round.Off)
        {
            return $"{whole}, {MoneyWords.At(only.Account, language)}.";
        }

        var each = string.Join("; ", round.At.Select(m => $"{Differs(m.Entries - m.Stored, asset, language)} {MoneyWords.At(m.Account, language)}"));
        return round.Off == 0 ? $"{whole}: {each}." : $"{whole}. {Say(language, "Konto för konto", "Account by account")}: {each}.";
    }

    private static string Differs(long missing, string asset, string language)
    {
        var amount = MoneyWords.Amount(Math.Abs(missing), asset, language);
        var isOne = asset != LedgerAssets.Cells || Math.Abs(missing) == Logic.Things.CellThings.WhPerCell;
        return missing > 0
            ? $"{amount} {Say(language, "saknas", isOne ? "is missing" : "are missing")}"
            : $"{amount} {Say(language, "för mycket", "too many")}";
    }

    private static IEnumerable<string> OfTheEvenings(IReadOnlyList<MoneyEvening> evenings, bool alone, string language)
    {
        if (evenings.Count == 0)
        {
            yield return Say(language, "Ingen expedition påbörjades.", "No expedition was begun.");
        }

        MoneyEvening[] failed = [.. evenings.Where(e => !e.CameHome && !(alone && e.Bots.All(b => b.End == EndReason.NoSecondHand)))];
        if (failed.Length > 0)
        {
            yield return Text($"{evenings.Count(e => e.CameHome)} {Say(language, "av", "of")} {evenings.Count} {Say(language, "expeditioner kom hem.", "expeditions came home.")}");
        }

        foreach (var evening in failed)
        {
            yield return evening.Line(language);
        }

        foreach (var evening in evenings.Where(e => !alone && e.Bots.Count < 2))
        {
            yield return Text($"{Say(language, "Kväll", "Evening")} {evening.Day}: {Say(language, "bara en av de två finns i dagboken.", "only one of the two is in the diary.")}");
        }
    }

    private static string Say(string language, string swedish, string english) => MoneyWords.Say(language, swedish, english);

    private static string Text(FormattableString words) => words.ToString(CultureInfo.InvariantCulture);
}
