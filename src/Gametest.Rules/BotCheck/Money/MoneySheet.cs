using System.Globalization;
using Gametest.Logic.Ledger;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>One row of the page: what, and how much as it is shown.</summary>
internal sealed record SheetRow(string Label, string Amount);

/// <summary>One row of what was paid for: what was given, who was paid, and how much.</summary>
internal sealed record SheetPay(string What, string Whom, string Amount);

/// <summary>What stands on the page of figures in one language, before it is laid out as a page or as text.</summary>
internal sealed record MoneySheet
{
    private static readonly string[] Months =
    [
        "januari", "februari", "mars", "april", "maj", "juni", "juli", "augusti", "september", "oktober", "november", "december",
    ];

    /// <summary>The verdict: the page's first line.</summary>
    public required string Verdict { get; init; }

    /// <summary>What is wrong, a sentence each; none when the evening is green.</summary>
    public required IReadOnlyList<string> Reasons { get; init; }

    /// <summary>How many evenings.</summary>
    public required string Evenings { get; init; }

    /// <summary>What build, when, and how long it took.</summary>
    public required string Stamp { get; init; }

    /// <summary>That a cell was taken before the page was made; null when none was.</summary>
    public required string? Tampered { get; init; }

    /// <summary>What the bots were sent to do.</summary>
    public required string Sent { get; init; }

    /// <summary>Whose words the expeditions' are.</summary>
    public required string Told { get; init; }

    /// <summary>Where the cells came from, and their sum.</summary>
    public required (IReadOnlyList<SheetRow> Rows, string Sum) CameIn { get; init; }

    /// <summary>Where they are now, what was used up, and the sum of both.</summary>
    public required (IReadOnlyList<SheetRow> Left, IReadOnlyList<SheetRow> UsedUp, string Sum) Now { get; init; }

    /// <summary>What is missing or too many; null when the two sums are alike.</summary>
    public required SheetRow? Off { get; init; }

    /// <summary>What went a way without words.</summary>
    public required IReadOnlyList<SheetRow> WithoutName { get; init; }

    /// <summary>What the cells paid for.</summary>
    public required IReadOnlyList<SheetPay> Paid { get; init; }

    /// <summary>The ore, in one line.</summary>
    public required string Ore { get; init; }

    /// <summary>How many came home paid.</summary>
    public required string Home { get; init; }

    /// <summary>Each evening, and what its bots wrote themselves when they did not come home paid.</summary>
    public required IReadOnlyList<(string Line, IReadOnlyList<string> OwnWords)> Each { get; init; }

    /// <summary>Puts the figures into words.</summary>
    public static MoneySheet Of(MoneyRound cells, MoneyRound ore, IReadOnlyList<DiaryLine> diary, IReadOnlyList<string> reasons, PageStamp stamp, string language)
    {
        string Say(string swedish, string english) => MoneyWords.Say(language, swedish, english);
        string Cells(long wh) => MoneyWords.Cells(wh, language);
        var names = new Players(cells, language);
        var evenings = MoneyEvening.Of(diary, cells);
        var (cameIn, usedUp) = (Rows(cells.CameIn, WayName), Rows(cells.UsedUp, WayName));
        var left = Rows(cells.Left.OrderBy(l => names.PlaceOf(l.Account)), l => names.Holds(l.Account));
        return new()
        {
            Verdict = (cells.Holds && ore.Holds, reasons.Count == 0) switch
            {
                (false, _) => Say("Summan stämmer inte.", "THE SUM DOES NOT HOLD."),
                (true, true) => Say("Summan stämmer.", "THE SUM HOLDS."),
                _ => Say("Summan stämmer, men kvällen är inte som den ska.", "THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT."),
            },
            Reasons = reasons,
            Evenings = stamp.Evenings switch
            {
                0 => Say("Ingen kväll", "No evening"),
                1 => Say("En kväll, inte en vecka ännu", "One evening, not yet a week"),
                _ => $"{stamp.Evenings} {Say("kvällar", "evenings")}",
            },
            Stamp = StampOf(stamp, language),
            Tampered = stamp.IsTampered
                ? Say("Det här är ett prov: 1,000 cell togs ur kassaboken innan sidan gjordes.", "A TRIAL: 1.000 cell was taken from the ledger before this page was made.")
                : null,
            Sent = stamp.IsAlone
                ? Say(
                    "En bott skickades ensam genom de riktiga servrarna, för att ta uppdraget på tavlan och gå till silon, där lyftet kräver två.",
                    "One bot was sent alone through the real servers, to take the order on the board and go to the silo, where the lift takes two.")
                : Say(
                    "Två bottar skickades genom de riktiga servrarna, för att ta uppdraget på tavlan, hämta malmen och få betalt.",
                    "Two bots were sent through the real servers, to take the order on the board, fetch the ore and be paid."),
            Told = Say("Hur det gick är hämtat ur bottarnas egen dagbok. Att någon fick betalt är läst ur kassaboken.", "How it went is from the bots' own diary; that someone was paid is from the ledger."),
            CameIn = ([.. cameIn.OrderByDescending(r => r.Amount).Select(Show)], Cells(cameIn.Sum(r => r.Amount))),
            Now = ([.. left.Select(Show)], [.. usedUp.Select(Show)], Cells(left.Sum(r => r.Amount) + usedUp.Sum(r => r.Amount))),
            Off = cells.Off == 0 ? null : new(cells.Off > 0 ? Say("Saknas", "Missing") : Say("För mycket", "Too many"), Cells(Math.Abs(cells.Off))),
            WithoutName =
            [
                .. new[] { (Round: cells, Asset: LedgerAssets.Cells), (Round: ore, Asset: LedgerAssets.Ore) }.SelectMany(r => r.Round.WithoutName.Where(l => l.Way.Length > 0)
                    .Select(l => new SheetRow(AstrayName(l), MoneyWords.Amount(l.Amount, r.Asset, language)))),
            ],
            Paid = PaidOf(cells, ore, names, language),
            Ore = OreOf(ore, language),
            Home = $"{evenings.Count(e => e.CameHomePaid)} {Say("av", "of")} {evenings.Count} {Say("kom hem med betalt", "came home paid")}",
            Each =
            [
                .. evenings.Select(e => (
                    $"{e.Line(language)}{e.Noticed(language)}"
                        + (!e.CameHomePaid && reasons.Count == 0 ? Say(" Det var väntat: en ensam bott kan inte lyfta.", " It was to be expected: one bot alone cannot lift.") : string.Empty),
                    (IReadOnlyList<string>)[.. e.OwnWords(language)])),
            ],
        };

        SheetRow Show((string Label, long Amount) row) => new(row.Label, Cells(row.Amount));
        string WayName(MoneyLine line) => line.Astray switch
        {
            var (from, to) => $"{MoneyWords.Quoted(line.Way, language)}, "
                + (from == line.Account ? $"{Say("men till", "but to")} {MoneyWords.Whence(to, language)}" : $"{Say("men från", "but from")} {MoneyWords.Whence(from, language)}"),
            _ => MoneyWords.Way(line.Way, language) ?? $"{MoneyWords.Quoted(line.Way, language)}, {Say("som sidan inte har ord för", "which this page has no words for")}",
        };
        string AstrayName(MoneyLine line) => line.Astray is var (from, to)
            ? $"{MoneyWords.Quoted(line.Way, language)}, {Say("från", "from")} {MoneyWords.Whence(from, language)} {Say("till", "to")} {MoneyWords.Whence(to, language)}"
            : $"{MoneyWords.Quoted(line.Way, language)}, {Say("till", "to")} {MoneyWords.Name(line.Account, language)}";
    }

    // One row for all that is called the same, such as the two's cell packs, in the order they come.
    private static List<(string Label, long Amount)> Rows(IEnumerable<MoneyLine> lines, Func<MoneyLine, string> name) =>
        [.. lines.GroupBy(name, StringComparer.Ordinal).Select(g => (g.Key, g.Sum(l => l.Amount)))];

    private static string StampOf(PageStamp stamp, string language)
    {
        string Say(string swedish, string english) => MoneyWords.Say(language, swedish, english);
        var at = stamp.At;
        var when = Say(
            Text($"{at.Day} {Months[at.Month - 1]} {at.Year} klockan {at:HH.mm}{(stamp.IsUtc ? " UTC" : string.Empty)}"),
            Text($"{at:d MMMM yyyy, HH:mm} {(stamp.IsUtc ? "UTC" : "Swedish time")}"));
        List<string> parts =
        [
            stamp.PullRequest > 0 ? Text($"Pull request {stamp.PullRequest}") : Say("Eget bygge", "A local build"),
            when,
            $"{Say("tog", "took")} {MoneyWords.Time(stamp.Took)}",
        ];
        if (stamp.Commit.Length > 0)
        {
            parts.Add($"commit {stamp.Commit[..Math.Min(7, stamp.Commit.Length)]}");
        }

        return string.Join(" · ", parts);
    }

    private static List<SheetPay> PaidOf(MoneyRound cells, MoneyRound ore, Players names, string language)
    {
        List<SheetPay> paid = [];
        var before = string.Empty;
        foreach (var line in cells.Paid.OrderBy(l => l.Way, StringComparer.Ordinal).ThenBy(l => names.PlaceOf(l.Account)))
        {
            var given = ore.Paid.Where(o => o.Way == line.Way).ToList();
            var what = given.Count == 0
                ? MoneyWords.Way(line.Way, language) ?? line.Way
                : Text($"{given.Sum(o => o.Amount)} {MoneyWords.Say(language, "malm till", "ore to")} {MoneyWords.Name(given[0].Account, language)}");
            paid.Add(new(what == before ? MoneyWords.Say(language, "för samma malm", "for the same ore") : what, names.Name(line.Account), MoneyWords.Cells(line.Amount, language)));
            before = what;
        }

        return paid;
    }

    private static string OreOf(MoneyRound ore, string language)
    {
        string Say(string swedish, string english) => MoneyWords.Say(language, swedish, english);
        var places = Rows(ore.Left.Where(l => l.Amount != 0), l => MoneyWords.Holds(l.Account, LedgerAssets.Ore, language) ?? l.Account).OrderByDescending(r => r.Amount).ToList();
        var isLeft = places.Exists(p => p.Label == MoneyWords.Holds(LedgerAccount.Thing(Logic.Work.Silo.ThingId), LedgerAssets.Ore, language));
        var from = isLeft ? Say("malm fanns i silon från början", "ore was in the silo at first") : Say("malm ur silon", "out of the silo");
        var sum = places.Count == 0 ? "0" : string.Join(" + ", places.Select(p => $"{MoneyWords.Ore(p.Amount, language)} {p.Label}"));
        var off = ore.Off switch
        {
            0 => string.Empty,
            > 0 => Text($" {Say("Saknas", "Missing")}: {ore.Off}."),
            _ => Text($" {Say("För mycket", "Too many")}: {-ore.Off}."),
        };
        return Text($"{ore.CameIn.Sum(l => l.Amount)} {from} = {sum}. {Say("Förlorad", "Lost")}: {ore.UsedUp.Sum(l => l.Amount)}.{off}");
    }

    private static string Text(FormattableString words) => words.ToString(CultureInfo.InvariantCulture);

    // The players by what they did: the one the order paid took it, and of two the second is the other. It is read from the
    // ledger, as a part agreed before the evening says nothing of what became of it; when it cannot be told, they have numbers.
    private sealed class Players
    {
        private readonly string? taker;
        private readonly string language;
        private readonly bool areTwo;

        public Players(MoneyRound cells, string language)
        {
            this.language = language;
            string[] paid = [.. cells.Paid.Where(l => l.Way == MoneyWords.OnTheOrder && IsPlayer(l.Account)).Select(l => l.Account).Distinct(StringComparer.Ordinal)];
            taker = paid is [var one] ? one : null;
            areTwo = cells.Left.Concat(cells.Paid).Select(l => l.Account).Where(IsPlayer).Distinct(StringComparer.Ordinal).Count() == 2;
        }

        public string Name(string account) => (IsPlayer(account), account == taker, taker is not null && areTwo) switch
        {
            (true, true, _) => $"{MoneyWords.Say(language, "den som tog uppdraget", "the one who took the order")} ({MoneyWords.Name(account, language)})",
            (true, _, true) => $"{MoneyWords.Say(language, "den andra", "the other")} ({MoneyWords.Name(account, language)})",
            _ => MoneyWords.Name(account, language),
        };

        public string Holds(string account) => IsPlayer(account)
            ? $"{MoneyWords.Say(language, "Hos", "With")} {Name(account)}"
            : MoneyWords.Holds(account, LedgerAssets.Cells, language) ?? account;

        // The taker, the other players, the cell packs, and then the outpost's.
        public int PlaceOf(string account) => account == taker ? 0
            : !LedgerAccount.TryParse(account, out var parsed) ? 5
            : parsed.Kind switch { AccountKind.Holder => 1, AccountKind.Thing => 2, AccountKind.Actor => 3, AccountKind.Order => 4, _ => 5 };

        private static bool IsPlayer(string account) => account.StartsWith("player:", StringComparison.Ordinal);
    }
}
