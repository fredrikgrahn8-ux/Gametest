using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.BotCheck.Money;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Ledger;

namespace Gametest.Rules.Tests.BotCheck.Money;

// The page the owner reads, and its text for CI: that each word is there in both languages, and that the figures shown add up.
public partial class MoneyPageTests
{
    private static readonly PageStamp Stamp = new(151, "b7cc456bdeadbeef", new(2027, 1, 3, 19, 42, 0, TimeSpan.FromHours(1)), new(0, 10, 48), 1);
    private static readonly BookedBy By = new(1, 10);

    // Each public booking method of the outpost, the things, the open silo and the backpacks, called once.
    private static readonly Dictionary<string, IReadOnlyList<BookRequest>> Bookings = new(StringComparer.Ordinal)
    {
        [nameof(OutpostBookings.BuyersTreasury)] = [OutpostBookings.BuyersTreasury()],
        [nameof(OutpostBookings.HangUpOrder)] = OutpostBookings.HangUpOrder(),
        [nameof(OutpostBookings.AtStart)] = OutpostBookings.AtStart(),
        [nameof(OutpostBookings.Deposit)] = [OutpostBookings.Deposit(90_000, 1_000, 1, 1)],
        [nameof(OutpostBookings.Withdraw)] = [OutpostBookings.Withdraw(90_000, 1_000, 1, 1)],
        [nameof(OutpostBookings.TakeOrder)] = [OutpostBookings.TakeOrder(1, By, 1)],
        [nameof(OutpostBookings.HangUpAgain)] = [OutpostBookings.HangUpAgain(1, By, 1)],
        [nameof(OutpostBookings.Deliver)] = [OutpostBookings.Deliver(1, 100, 8_000, By, 1)],
        [nameof(OutpostBookings.StockLocker)] = OutpostBookings.StockLocker(1),
        [nameof(OutpostBookings.PutInLocker)] = [OutpostBookings.PutInLocker(7, 1, 1)],
        [nameof(OutpostBookings.TakeFromLocker)] = [OutpostBookings.TakeFromLocker(7, 1, 1)],
        [nameof(OutpostBookings.StartOre)] = [OutpostBookings.StartOre(1, 100)],
        [nameof(OutpostBookings.Sell)] = [OutpostBookings.Sell(1, 100, 6_000, 0, By, 1)],
        [nameof(ThingBookings.Charge)] = [ThingBookings.Charge(7, 1_000)],
        [nameof(ThingBookings.Burn)] = [ThingBookings.Burn(7, 10, 1, 1, 1)],
        [nameof(ThingBookings.FillSilo)] = [ThingBookings.FillSilo()],
        [nameof(ThingBookings.LoseOre)] = [ThingBookings.LoseOre(1, 100)],
        [nameof(ThingBookings.FetchOre)] = [ThingBookings.FetchOre(1, 50, 100, By, 1)],
        [nameof(ThingBookings.Place)] = [ThingBookings.Place(7, 0, 0)],
        [nameof(ThingBookings.PickUp)] = [ThingBookings.PickUp(7, 1, 1)],
        [nameof(ThingBookings.PutDown)] = [ThingBookings.PutDown(7, 1, 1, 0, 0)],
        [nameof(ThingBookings.Give)] = [ThingBookings.Give(7, 1, 2, 1)],
        [nameof(BoxBookings.In)] = [BoxBookings.In(1, 7, By, 1)],
        [nameof(BoxBookings.Out)] = [BoxBookings.Out(1, 7, By, 1)],
        [nameof(BoxBookings.OreIn)] = [BoxBookings.OreIn(1, 50, 100, By, 1)],
        [nameof(BoxBookings.ThrowAway)] = [BoxBookings.ThrowAway(1, 7, 1_000, By, 1)],
        [nameof(BoxBookings.ThrowOreAway)] = [BoxBookings.ThrowOreAway(1, 50, By, 1)],
        [nameof(BackpackBookings.First)] = [BackpackBookings.First(1)],
        [nameof(BackpackBookings.Leave)] = [BackpackBookings.Leave(Backpacks.IdOf(1, 1), true, (0, 0), 100, [7], By, 1)],
        [nameof(BackpackBookings.Take)] = [BackpackBookings.Take(Backpacks.IdOf(1, 1), 100, [7], 2, 100, [7], By, 1)],
    };

    [Theory]
    [InlineData("sv")]
    [InlineData("en")]
    public void EveryWayAndEndingHasWords(string language)
    {
        Type[] books = [typeof(OutpostBookings), typeof(ThingBookings), typeof(BoxBookings), typeof(BackpackBookings)];
        var methods = books.SelectMany(b => b.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)).Select(m => m.Name);
        Assert.Equal(methods.Order(StringComparer.Ordinal), Bookings.Keys.Order(StringComparer.Ordinal));

        foreach (var booking in Bookings.Values.SelectMany(b => b))
        {
            foreach (var leg in booking.And.Prepend(new BookLeg(booking.From, booking.To, booking.Amount, booking.Asset)).Where(l => l.Asset is LedgerAssets.Cells or LedgerAssets.Ore))
            {
                Assert.False(string.IsNullOrWhiteSpace(MoneyWords.Way(booking.Reason, language)), $"\"{booking.Reason}\" has no words");
                Assert.True(MoneyGates.IsRight(leg.Asset, booking.Reason, leg.From, leg.To), $"\"{booking.Reason}\" from {leg.From} to {leg.To} is not among the ways in and out");
                foreach (var account in new[] { leg.From, leg.To }.Where(a => LedgerAccount.TryParse(a, out var parsed) && parsed.IsHolder))
                {
                    Assert.False(string.IsNullOrWhiteSpace(MoneyWords.Holds(account, leg.Asset, language)), $"{account} has no words for {leg.Asset}");
                    Assert.False(string.IsNullOrWhiteSpace(MoneyWords.At(account, language)), $"{account} has no words");
                }
            }
        }

        // What the lift gave each hand is in kept ledgers, though no server books it any more.
        var old = OldBookings.TakeOre(1, 100);
        Assert.False(string.IsNullOrWhiteSpace(MoneyWords.Way(old.Reason, language)));
        Assert.True(MoneyGates.IsRight(old.Asset, old.Reason, old.From, old.To));

        AssertDifferentWords(Enum.GetValues<EndReason>().Select(e => MoneyWords.Ending(e, language)));
        AssertDifferentWords(Enum.GetValues<Leg>().Select(l => MoneyWords.Leg(l, language)));
        AssertDifferentWords(Enum.GetValues<Logic.Work.WorkWay>().Select(w => MoneyWords.OpenedBy(w, language)));
    }

    [Fact]
    public void AWayOrAnAccountTheGameDoesNotHaveHasNoWords()
    {
        Assert.Null(MoneyWords.Way("gift", "sv"));
        Assert.Null(MoneyWords.Holds("actor:smith", "cells", "sv"));
        Assert.Equal(("actor:smith", "hos actor:smith"), (MoneyWords.Name("actor:smith", "sv"), MoneyWords.At("actor:smith", "sv")));
    }

    [Theory]
    [InlineData("starting capital")]
    [InlineData("trial grant")]
    public void TheTrialsWaysHaveNoWordsAsAnEveningIsPlayedWithoutThem(string way) =>
        Assert.Equal(way.StartsWith("trial", StringComparison.Ordinal), MoneyWords.Way(way, "en") is null);

    [Fact]
    public void TheVerdictIsTheFirstLineAndTheRowsAddUpAsShown()
    {
        foreach (var rows in new[] { MoneyRows.Evening, MoneyRows.Evening.Stored("player:1", -1_000), MoneyRows.Evening.Stored("actor:buyer", 12_345) })
        {
            var holds = ReferenceEquals(rows, MoneyRows.Evening);
            var text = Text(rows, MoneyRows.Diary).Split('\n');
            Assert.StartsWith(holds ? "THE SUM HOLDS." : "THE SUM DOES NOT HOLD.", text[0], StringComparison.Ordinal);
            AssertTextAddsUp(text);

            var page = XDocument.Parse(Html(rows, MoneyRows.Diary));
            Assert.Equal(holds ? "Summan stämmer." : "Summan stämmer inte.", page.Descendants("body").Single().DescendantNodes().OfType<XText>().First(t => t.Value.Trim().Length > 0).Value);
            var tables = page.Descendants("table").Where(t => t.Element("tfoot") is not null).ToList();
            Assert.Equal(2, tables.Count);
            Assert.All(tables, t => Assert.Equal(Shown(t.Element("tfoot")!.Elements("tr").First()), t.Elements("tbody").Elements("tr").Where(r => r.Element("td") is not null).Sum(Shown)));
            Assert.Equal(holds ? 1 : 2, tables[1].Element("tfoot")!.Elements("tr").Count());
        }
    }

    [Fact]
    public void AFaultIsShownBeneathTheSumsAndNamedAtTheTop()
    {
        var page = Html(MoneyRows.Evening.Stored("player:1", -1_000), MoneyRows.Diary);

        Assert.Contains("Summan stämmer inte: 1,000 cell saknas, hos spelare 1.", page, StringComparison.Ordinal);
        Assert.Contains("<tr class=\"off\"><td>Saknas</td><td>1,000</td></tr>", page, StringComparison.Ordinal);
        Assert.Contains("<td>Hos den som tog uppdraget (spelare 1)</td><td>47,000</td>", page, StringComparison.Ordinal);
        Assert.Contains("Too many", Text(MoneyRows.Evening.Stored("player:1", 1_000), MoneyRows.Diary), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSwedishPageSaysWhereTheCellsWent()
    {
        var page = Html(MoneyRows.Evening, MoneyRows.Diary);

        foreach (var words in new[]
        {
            "En kväll, inte en vecka ännu", "Pull request 151", "3 januari 2027 klockan 19.42 · ", "tog 10 min 48 s", "commit b7cc456",
            "<td>Gjuteriet lade undan till uppdraget</td><td>48,000</td>", "<td>Köparens kassa</td><td>20,000</td>",
            "<td>Hos den som tog uppdraget (spelare 1)</td><td>48,000</td>", "<td>Hos den andra (spelare 2)</td><td>19,965</td>",
            "<td>600 malm till gjuteriet</td><td>den som tog uppdraget (spelare 1)</td><td>48,000</td>",
            "<td>377 malm till köparen</td><td>den andra (spelare 2)</td><td>19,965</td>",
            "1000 malm ur silon = 600 hos gjuteriet + 377 hos köparen + 23 i en ryggsäck. Förlorad: 0.",
            "1 av 1 kom hem med betalt", "Kväll 1: uppdraget togs, silon öppnades på det säkra sättet, hemma på 9 min 42 s. Bojarna hörde dem 2 gånger var.",
        })
        {
            Assert.Contains(words, page, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("flyttade", page, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEnglishTextSaysTheSame()
    {
        var text = Text(MoneyRows.Evening, MoneyRows.Diary);

        foreach (var words in new[]
        {
            "One evening, not yet a week", "Pull request 151 · 3 January 2027, 19:42 Swedish time · took 10 min 48 s", "WHERE THE CELLS CAME FROM", "WHERE THEY ARE NOW", "USED UP",
            "600 ore to the foundry", "377 ore to the buyer",
            "1000 out of the silo = 600 with the foundry + 377 with the buyer + 23 in a backpack. Lost: 0.", "1 of 1 came home paid",
            "Evening 1: order taken, silo opened the safe way, home in 9 min 42 s. Heard by the buoys 2 times each.",
        })
        {
            Assert.Contains(words, text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain('\r', text);
        Assert.All(text.Split('\n'), l => Assert.True(l.Length <= 130 && !l.EndsWith(' '), l));
    }

    [Fact]
    public void AWayWithoutANameHasItsOwnRow()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("gift-1", "source:gifts", "player:2", 3_000, "gift"));

        Assert.Contains("<td>”gift”, som sidan inte har ord för</td><td>3,000</td>", Html(rows, MoneyRows.Diary), StringComparison.Ordinal);
        Assert.Contains("WAYS THIS PAGE HAS NO WORDS FOR\n\"gift\", to player 2  3.000 cells\n", Text(rows, MoneyRows.Diary), StringComparison.Ordinal);
    }

    [Fact]
    public void AnEveningThatAddsUpButDidNotComeHomeSaysBoth()
    {
        DiaryLine[] diary = [MoneyRows.Diary[0], MoneyRows.Diary[1] with { End = EndReason.Lost, Leg = Leg.Home, Detail = "the connection was lost: <Timeout>", PutBacks = 3 }];
        var (page, text) = (Html(MoneyRows.Evening, diary), Text(MoneyRows.Evening, diary));

        Assert.StartsWith("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.", text, StringComparison.Ordinal);
        Assert.Contains("Summan stämmer, men kvällen är inte som den ska.", page, StringComparison.Ordinal);
        Assert.Contains("0 av 1 kom hem med betalt", page, StringComparison.Ordinal);
        Assert.Contains("Spelare 2 tappade kontakten med servern, på vägen hem.", page, StringComparison.Ordinal);
        Assert.Contains("Servern flyttade tillbaka dem 3 gånger, och det ska den aldrig behöva.", page, StringComparison.Ordinal);
        Assert.Contains("the connection was lost: &lt;Timeout&gt;", page, StringComparison.Ordinal);
        Assert.Contains("The server put them back 3 times, which it should never have to.", text, StringComparison.Ordinal);
    }

    // The first lines of the diary say 0 of everything, and that is not to be read as if no buoy heard them.
    [Fact]
    public void AnEveningBrokenOffSaysNothingOfTheBuoys()
    {
        DiaryLine[] diary = [.. MoneyRows.Diary.Select(l => l with { Ended = null, End = null, Leg = null, Heard = 0 })];

        Assert.Contains("Kväll 1: avbruten.", Html(MoneyRows.Evening, diary), StringComparison.Ordinal);
        Assert.DoesNotContain("Bojarna", Html(MoneyRows.Evening, diary), StringComparison.Ordinal);
    }

    // Green, and yet it did not come home: the page says that it was to be so.
    [Fact]
    public void OneAloneSaysThatTheLiftNeedsTwo()
    {
        DiaryLine[] diary = [MoneyRows.Diary[0] with { End = EndReason.NoSecondHand, Leg = Leg.Work, OreLifted = 0, OreDelivered = 0, Heard = 1 }];

        var page = MoneyPage.Html(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), diary, [], Stamp with { IsAlone = true });

        Assert.Contains("Summan stämmer.", page, StringComparison.Ordinal);
        Assert.Contains("0 av 1 kom hem med betalt", page, StringComparison.Ordinal);
        Assert.Contains("Kväll 1: gick inte hela vägen till betalning. Spelare 1 stod vid lyftet, som kräver två", page, StringComparison.Ordinal);
        Assert.Contains("gick hem utan malm.", page, StringComparison.Ordinal);
        Assert.DoesNotContain("kom inte hem", page, StringComparison.Ordinal);
        Assert.Contains("<p>En bott skickades ensam genom de riktiga servrarna", page, StringComparison.Ordinal);
        Assert.DoesNotContain("till betalningen.", page, StringComparison.Ordinal);
        Assert.Contains("Det var väntat: en ensam bott kan inte lyfta.", page, StringComparison.Ordinal);
        Assert.Contains("Bojarna hörde den 1 gång.", page, StringComparison.Ordinal);
    }

    // What the page says of itself is true of every evening: it says what the bots were sent to do, and whose words are whose.
    [Fact]
    public void ThePageSaysWhoWasSentAndWhoseWordsItHas()
    {
        var page = Html(MoneyRows.Evening, MoneyRows.Diary);

        Assert.Contains("<p>Två bottar skickades genom de riktiga servrarna", page, StringComparison.Ordinal);
        Assert.Contains("Hur det gick är hämtat ur bottarnas egen dagbok. Att någon fick betalt är läst ur kassaboken.", page, StringComparison.Ordinal);
        Assert.Contains("How it went is from the bots' own diary; that someone was paid is from the ledger.", Text(MoneyRows.Evening, MoneyRows.Diary), StringComparison.Ordinal);
    }

    [Fact]
    public void ATimeInUtcSaysSo()
    {
        var stamp = Stamp with { IsUtc = true };

        Assert.Contains("3 januari 2027 klockan 19.42 UTC · tog", MoneyPage.Html(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), MoneyRows.Diary, [], stamp), StringComparison.Ordinal);
        Assert.Contains("3 January 2027, 19:42 UTC · took", MoneyPage.Text(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), MoneyRows.Diary, [], stamp), StringComparison.Ordinal);
        Assert.DoesNotContain("svensk tid", Html(MoneyRows.Evening, MoneyRows.Diary), StringComparison.OrdinalIgnoreCase);
    }

    // What was played was another evening than the one the ledger now tells of.
    [Fact]
    public void ACellTakenAsATrialIsToldOfAtTheTop()
    {
        var stamp = Stamp with { IsTampered = true };
        var rows = MoneyRows.Evening.Stored("player:1", -1_000);

        Assert.Contains("<p class=\"trial\">Det här är ett prov: 1,000 cell togs ur kassaboken innan sidan gjordes.</p>", MoneyPage.Html(Cells(rows), Ore(rows), MoneyRows.Diary, [], stamp), StringComparison.Ordinal);
        Assert.Equal("A TRIAL: 1.000 cell was taken from the ledger before this page was made.", MoneyPage.Text(Cells(rows), Ore(rows), MoneyRows.Diary, [], stamp).Split('\n')[1]);
        Assert.DoesNotContain("prov", Html(MoneyRows.Evening, MoneyRows.Diary), StringComparison.Ordinal);
        Assert.DoesNotContain("TRIAL", Text(MoneyRows.Evening, MoneyRows.Diary), StringComparison.Ordinal);
    }

    [Fact]
    public void ABalanceBelowZeroIsShownWithItsSign()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("capital-2", "actor:buyer", "player:2", 5_000, "starting capital"));

        Assert.Contains("<td>I köparens kassa</td><td>\u22124,965</td>", Html(rows, MoneyRows.Diary), StringComparison.Ordinal);
        Assert.StartsWith("THE SUM HOLDS, BUT THE EVENING IS NOT RIGHT.", Text(rows, MoneyRows.Diary), StringComparison.Ordinal);
    }

    [Fact]
    public void ThePageStandsAlone()
    {
        var page = Html(MoneyRows.Evening.Booked(new BookRequest("gift-1", "player:1", "player:2", 3_000, "<script>alert(1)</script>")), MoneyRows.Diary);

        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;alert(1)", page, StringComparison.Ordinal);
        Assert.DoesNotMatch(FetchesFromOutside(), page);
        Assert.StartsWith("<!DOCTYPE html>\n<html lang=\"sv\">", page, StringComparison.Ordinal);
        Assert.Contains("<meta charset=\"utf-8\" />", page, StringComparison.Ordinal);
    }

    [GeneratedRegex("https?:|//[a-z]|<link|@import|url\\(|src=", RegexOptions.IgnoreCase)]
    private static partial Regex FetchesFromOutside();

    [Theory]
    [InlineData(0, "", 0, "Eget bygge", "Ingen kväll")]
    [InlineData(0, "0123456789", 2, "Eget bygge", "2 kvällar")]
    [InlineData(7, "", 1, "Pull request 7 · 3 januari", "En kväll, inte en vecka ännu")]
    public void TheStampSaysWhatBuildAndHowManyEvenings(int pull, string commit, int evenings, string build, string count)
    {
        var page = MoneyPage.Html(Cells(MoneyRows.Evening), Ore(MoneyRows.Evening), MoneyRows.Diary, [], Stamp with { PullRequest = pull, Commit = commit, Evenings = evenings });

        Assert.Contains(build, page, StringComparison.Ordinal);
        Assert.Contains(count, page, StringComparison.Ordinal);
        Assert.Equal(commit.Length > 0, page.Contains("commit", StringComparison.Ordinal));
    }

    private static void AssertDifferentWords(IEnumerable<string> words)
    {
        List<string> each = [.. words];
        Assert.DoesNotContain(each, string.IsNullOrWhiteSpace);
        Assert.Equal(each.Count, each.Distinct(StringComparer.Ordinal).Count());
    }

    // The table is two columns wide: each side's three-decimal rows, down to the sums on the last row they share.
    private static void AssertTextAddsUp(string[] text)
    {
        var from = Array.FindIndex(text, l => l.StartsWith("WHERE THE CELLS CAME FROM", StringComparison.Ordinal));
        var sums = Array.FindIndex(text, l => l.StartsWith("Came in", StringComparison.Ordinal));
        var second = text[from].IndexOf("WHERE THEY ARE NOW", StringComparison.Ordinal);
        Assert.InRange(sums, from + 2, from + 20);
        string[] left = [.. text[from..(sums + 1)].Select(l => l[..Math.Min(second, l.Length)])];
        string[] right = [.. text[from..(sums + 1)].Select(l => l.Length > second ? l[second..] : string.Empty)];
        Assert.All(new[] { left, right }, side => Assert.Equal(Number(side[^1]), side[..^1].Sum(l => Number(l) ?? 0)));
    }

    private static decimal? Number(string line) =>
        ThreeDecimalsLast().Match(line.TrimEnd()) is { Success: true } found ? decimal.Parse(found.Value, CultureInfo.InvariantCulture) : null;

    [GeneratedRegex(@"-?[0-9]+\.[0-9]{3}$")]
    private static partial Regex ThreeDecimalsLast();

    private static decimal Shown(XElement row) => decimal.Parse(row.Elements("td").Last().Value.Replace(',', '.').Replace('\u2212', '-'), CultureInfo.InvariantCulture);

    private static MoneyRound Cells(LedgerRows rows) => MoneyRound.Of(rows, LedgerAssets.Cells);

    private static MoneyRound Ore(LedgerRows rows) => MoneyRound.Of(rows, LedgerAssets.Ore);

    private static string Html(LedgerRows rows, IReadOnlyList<DiaryLine> diary) =>
        MoneyPage.Html(Cells(rows), Ore(rows), diary, MoneyVerdict.Reasons(Cells(rows), Ore(rows), 0, diary, alone: false, language: "sv"), Stamp);

    private static string Text(LedgerRows rows, IReadOnlyList<DiaryLine> diary) =>
        MoneyPage.Text(Cells(rows), Ore(rows), diary, MoneyVerdict.Reasons(Cells(rows), Ore(rows), 0, diary, alone: false), Stamp);
}
