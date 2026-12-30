using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>
/// What makes the bots' evenings red. None of it has a figure that can be tuned: a sum holds or it does not, and an expedition
/// came home paid or it did not. Who got how much, the prices, the minutes and the buoys are only shown.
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
    /// <param name="notes">What else there is to say.</param>
    /// <param name="language">The language of the sentences.</param>
    /// <returns>The reasons, the sums first.</returns>
    public static IReadOnlyList<string> Reasons(
        MoneyRound cells,
        MoneyRound ore,
        int thingsAstray,
        IReadOnlyList<DiaryLine> diary,
        bool alone,
        MoneyNotes? notes = null,
        string language = MoneyWords.English)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(ore);
        ArgumentNullException.ThrowIfNull(diary);
        notes ??= new();
        List<string> reasons = [.. OfTheSum(cells, LedgerAssets.Cells, language), .. OfTheSum(ore, LedgerAssets.Ore, language)];
        reasons.AddRange(BelowZero(cells, LedgerAssets.Cells, language).Concat(BelowZero(ore, LedgerAssets.Ore, language)));
        reasons.AddRange(OfTheSameAgain(cells, LedgerAssets.Cells, language).Concat(OfTheSameAgain(ore, LedgerAssets.Ore, language)));
        if (cells.CameIn.Sum(l => l.Amount) == 0)
        {
            reasons.Add(Say(language, "Inga celler kom in: kassaboken är tom, eller så började världen aldrig.", "No cells came in: the ledger is empty, or the world never started."));
        }

        if (thingsAstray > 0)
        {
            reasons.Add(thingsAstray == 1
                ? Say(language, "1 sak finns på två ställen eller ingenstans.", "1 thing is in two places or nowhere.")
                : Text($"{thingsAstray} {Say(language, "saker finns på två ställen eller ingenstans.", "things are in two places or nowhere.")}"));
        }

        reasons.AddRange(OfWhatWasThrownAway(cells, ore, notes, language));
        reasons.AddRange(OfTheThings(notes, language).Concat(notes.Faults.Select(f => WordsOf(f, language))));
        reasons.AddRange(notes.Unreadable.Select(n => Say(
            language,
            Text($"Rad {n} i bottarnas dagbok går inte att läsa: här kan en expedition saknas."),
            Text($"Line {n} of the bots' diary cannot be read: an expedition may be missing here."))));
        reasons.AddRange(notes.Twice.Select(d => Say(
            language,
            Text($"Kväll {d} står mer än en gång i bottarnas dagbok: bara den första visas."),
            Text($"Evening {d} is more than once in the bots' diary: only the first is shown."))));
        return [.. reasons, .. OfTheOreTheBotsTellOf(ore, diary, language), .. OfTheCellsTheWindowsShowed(cells, diary, language), .. OfTheEvenings(MoneyEvening.Of(diary, cells), alone, language)];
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
            if (line.Astray is var (from, to))
            {
                var (words, whence, where) = (MoneyWords.Quoted(line.Way, language), MoneyWords.Whence(from, language), MoneyWords.Whence(to, language));
                yield return Say(
                    language,
                    $"Något är bokfört som {words} men gick en annan väg: {amount} från {whence} till {where}.",
                    $"Something is booked as {words} but went another way: {amount} from {whence} to {where}.");
                continue;
            }

            yield return line.Way.Length == 0 && MoneyWords.Holds(line.Account, asset, language) is null
                ? Say(language, $"Något ligger där sidan inte har ord för det: {line.Account}, {amount}.", $"Something lies where this page has no words for: {line.Account}, {amount}.")
                : Say(
                    language,
                    $"Något tog en väg som sidan inte har ord för: ”{line.Way}”, {amount} till {MoneyWords.Name(line.Account, language)}.",
                    $"Something went a way that this page has no words for: {line.Way}, {amount} to {MoneyWords.Name(line.Account, language)}.");
        }
    }

    // The world gives each its start once: the same again, under a key of its own, is new cells that nobody should have.
    private static IEnumerable<string> OfTheSameAgain(MoneyRound round, string asset, string language) => round.Again.Select(a =>
    {
        var (words, whom, much) = (MoneyWords.Quoted(a.Way, language), MoneyWords.Name(a.To, language), MoneyWords.Amount(a.Amount, asset, language));
        return Say(
            language,
            Text($"{words} är bokfört {a.Times} gånger till {whom}, {much} tillsammans: det ska ske en gång."),
            Text($"{words} is booked {a.Times} times to {whom}, {much} in all: it should be once."));
    });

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

    // The ledger books what it is asked to: a sum that holds does not say that they had what they gave.
    private static IEnumerable<string> BelowZero(MoneyRound round, string asset, string language) => round.OutOfBounds.Select(l =>
    {
        var purse = MoneyWords.Purse(l.Account, asset, language);
        var much = MoneyWords.Amount(Math.Abs(l.Amount), asset, language);
        return !LedgerAccount.TryParse(l.Account, out var account) || account.IsHolder
            ? $"{purse} {Say(language, "är under noll", "is below zero")}: {MoneyWords.Amount(l.Amount, asset, language)}."
            : account.Kind == AccountKind.Source
                ? $"{purse} {Say(language, "har fått tillbaka mer än den gav", "has got back more than it gave")}: {much}."
                : $"{purse} {Say(language, "har gett tillbaka mer än det tog", "has given back more than it took")}: {much}.";
    });

    // It is in no place, and no sum misses it: it went a way that the game has. But no bot goes it.
    private static IEnumerable<string> OfWhatWasThrownAway(MoneyRound cells, MoneyRound ore, MoneyNotes notes, string language)
    {
        long Thrown(MoneyRound round) => round.UsedUp.Where(l => l.Way == MoneyWords.ThrownAway).Sum(l => l.Amount);
        string Reason(string what, bool isOne) => $"{what} {Say(language, "slängdes, och det gör ingen bott.", $"{(isOne ? "was" : "were")} thrown away, which no bot does.")}";
        if (notes.ThingsThrownAway is > 0 and var things)
        {
            yield return Reason(Text($"{things} {(things == 1 ? Say(language, "sak", "thing") : Say(language, "saker", "things"))}"), things == 1);
        }

        if (Thrown(cells) is > 0 and var wh)
        {
            yield return Reason(MoneyWords.Amount(wh, LedgerAssets.Cells, language), wh == Logic.Things.CellThings.WhPerCell);
        }

        if (Thrown(ore) is > 0 and var lumps)
        {
            yield return Reason(MoneyWords.Amount(lumps, LedgerAssets.Ore, language), isOne: true);
        }
    }

    private static IEnumerable<string> OfTheThings(MoneyNotes notes, string language)
    {
        if (notes.PapersAstray is > 0 and var papers)
        {
            yield return Text($"{papers} {Say(language, papers == 1 ? "papper för ett uppdrag" : "papper för uppdrag", papers == 1 ? "paper of an order is" : "papers of orders are")} {Say(language, "finns på två ställen eller ingenstans.", "in two places or nowhere.")}");
        }

        if (notes.ThingBookingsOff is > 0 and var bookings)
        {
            yield return Text($"{bookings} {Say(language, bookings == 1 ? "bokning av saker går inte ihop." : "bokningar av saker går inte ihop.", bookings == 1 ? "booking of things does not balance." : "bookings of things do not balance.")}");
        }

        if (notes.ThingsOffTheirPlaces)
        {
            yield return Say(language, "Saker ligger inte där bokningarna säger.", "Things are not where the bookings say.");
        }

        if (notes.ChargeOff)
        {
            yield return Say(language, "Laddningen i sakerna går inte ihop.", "The charge in the things does not add up.");
        }
    }

    private static string WordsOf(MoneyFault fault, string language) => fault switch
    {
        MoneyFault.SentPast => Say(
            language,
            "Från bottarna skickades mer än de själva hade bestämt: kvällen går inte att lita på.",
            "More was sent from the bots than they had decided themselves: the evening is not to be trusted."),
        MoneyFault.Stopped => Say(language, "Bottarnas program slutade inte som det ska: det stannade eller fick stoppas.", "The bots' program did not end as it should: it broke down or had to be stopped."),
        MoneyFault.NotStill => Say(
            language,
            "Kassaboken stod inte stilla när den lästes, eller gick inte att fråga: något kan fattas här.",
            "The ledger did not stand still when it was read, or could not be asked: something may be missing here."),
        MoneyFault.NothingTaken => Say(language, "En cell skulle tas som prov, men ingen hade någon: provet visar ingenting.", "A cell was to be taken as a trial, but no one had one: the trial shows nothing."),
        _ => fault.ToString(),
    };

    // What each player delivered and sold by the ledger, against what its own window was told. One that was lost or broken off
    // may not have heard of its last; with less in the ledger than it was told of, something is gone.
    private static IEnumerable<string> OfTheOreTheBotsTellOf(MoneyRound ore, IReadOnlyList<DiaryLine> diary, string language)
    {
        var wrote = diary.Where(l => l.Player > 0).ToLookup(l => LedgerAccount.Player(l.Player), StringComparer.Ordinal);
        var players = wrote.Select(w => w.Key).Union(ore.Given.Where(_ => diary.Count > 0).Select(l => l.Account), StringComparer.Ordinal).Order(StringComparer.Ordinal);
        foreach (var (player, way) in players.SelectMany(p => new[] { (p, MoneyWords.OnTheOrder), (p, MoneyWords.AtTheCounter) }))
        {
            var told = wrote[player].Sum(l => (long)(way == MoneyWords.OnTheOrder ? l.OreDelivered : l.OreSold));
            var booked = ore.Given.Where(l => l.Account == player && l.Way == way).Sum(l => l.Amount);
            var given = way == MoneyWords.OnTheOrder ? Say(language, "malm lämnad på uppdraget", "ore delivered on the order") : Say(language, "malm såld till köparen", "ore sold to the buyer");
            var name = MoneyWords.Name(player, language);
            if (booked > 0 && !wrote.Contains(player))
            {
                yield return Text($"{Say(language, "Kassaboken har", "The ledger has")} {booked} {given} {Say(language, "av", "by")} {name}, {Say(language, "som inte finns i dagboken.", "who is not in the diary.")}");
            }
            else if (booked < told || (booked > told && wrote[player].All(l => l.End is not (null or EndReason.Lost))))
            {
                yield return Text($"{char.ToUpperInvariant(name[0])}{name[1..]} {Say(language, "fick besked om", "was told of")} {told} {given}, {Say(language, "men kassaboken har", "but the ledger has")} {booked}.");
            }
        }
    }

    // What each player's window showed when its last evening ended, against what is booked. Less is no fault: another may deliver
    // for it afterwards. It is held against the bookings and not the stored balance: where those two differ is told already.
    private static IEnumerable<string> OfTheCellsTheWindowsShowed(MoneyRound cells, IReadOnlyList<DiaryLine> diary, string language)
    {
        foreach (var last in diary.Where(l => l.Player > 0 && l.End is not null).GroupBy(l => l.Player).OrderBy(g => g.Key).Select(g => g.MaxBy(l => l.Day)!))
        {
            var account = LedgerAccount.Player(last.Player);
            var booked = cells.At.FirstOrDefault(m => m.Account == account)?.Entries ?? cells.Left.FirstOrDefault(l => l.Account == account)?.Amount ?? 0;
            if (last.WhAfter > booked)
            {
                var (name, showed, has) = (MoneyWords.Name(account, language), MoneyWords.Amount(last.WhAfter, LedgerAssets.Cells, language), MoneyWords.Cells(booked, language));
                yield return Say(
                    language,
                    $"{char.ToUpperInvariant(name[0])}{name[1..]}:s fönster visade {showed} när kvällen var slut, men kassaboken har {has}.",
                    $"{char.ToUpperInvariant(name[0])}{name[1..]}'s window showed {showed} at the end, but the ledger has {has}.");
            }
        }
    }

    private static IEnumerable<string> OfTheEvenings(IReadOnlyList<MoneyEvening> evenings, bool alone, string language)
    {
        if (evenings.Count == 0)
        {
            yield return Say(language, "Ingen expedition påbörjades.", "No expedition was begun.");
        }

        MoneyEvening[] failed = [.. evenings.Where(e => !e.CameHomePaid && !(alone && e.Bots.All(b => b.End == EndReason.NoSecondHand)))];
        if (failed.Length > 0)
        {
            yield return Text($"{evenings.Count(e => e.CameHomePaid)} {Say(language, "av", "of")} {evenings.Count} {Say(language, "expeditioner kom hem med betalt.", "expeditions came home paid.")}");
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
