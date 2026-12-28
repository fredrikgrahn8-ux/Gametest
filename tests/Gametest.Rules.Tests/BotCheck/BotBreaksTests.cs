using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;
using Verdict = Gametest.Rules.BotCheck.Verdict;

namespace Gametest.Rules.Tests.BotCheck;

// The bots that lose their line and come back: when, what is written down of it, and what the bot check holds against it.
public class BotBreaksTests
{
    private const int Bots = 20;

    private static readonly DateTimeOffset T0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly State Out = new(-172_000, 40_000, 18_000);

    [Fact]
    public void TheyBreakAfterTwentyToSixtySecondsAndAreAwayForTwoToFifty()
    {
        var at = Enumerable.Range(0, Bots).Select(BotBreaks.At).ToList();
        var away = Enumerable.Range(0, Bots).Select(BotBreaks.AwayFor).ToList();

        Assert.All(at, t => Assert.InRange(t.TotalSeconds, 20, 60));
        Assert.All(away, t => Assert.InRange(t.TotalSeconds, 2, 50));
        Assert.Equal(Bots, at.Distinct().Count());
        Assert.Equal(Bots, away.Distinct().Count());

        // Before the gateway has noticed, while the body stands, and after it has gone: the last by five seconds and thirty.
        Assert.Contains(away, t => t.TotalSeconds < 5);
        Assert.InRange(away.Count(t => t.TotalSeconds is > 5 and < 35), 5, Bots);
        Assert.InRange(away.Count(t => t.TotalSeconds > 36), 3, Bots);
    }

    [Fact]
    public void ALineBreaksOnceAndTheNextWindowWalksOnFromWhereItIsWelcomed()
    {
        var tally = new BotTally(0, WalkPattern.Town, T0, crates: true);
        Assert.False(tally.IsToBreak(T0 + TimeSpan.FromHours(1)));
        tally.Take(new Welcome(7, 100, Out, "abc"), T0);
        Assert.False(tally.IsToBreak(T0 + BotBreaks.At(0) - TimeSpan.FromMilliseconds(1)));
        var when = T0 + BotBreaks.At(0);
        var place = tally.Next(when)!.State;
        Assert.True(tally.IsToBreak(when));

        var departure = tally.Break(when);

        Assert.Equal(new BotDeparture(7, place, false, when), departure);
        Assert.True(tally.Left);
        Assert.False(tally.IsToBreak(when));
        Assert.Null(BotTally.FailureOf([tally]));

        var next = new BotTally(0, WalkPattern.Town, when, after: departure);
        next.Take(new Welcome(7, 900, place, "abc"), when);
        Assert.Equal(place.XCm, next.Next(when)!.State.XCm);
        Assert.NotEqual(place.XCm, next.Next(when + TimeSpan.FromSeconds(1))!.State.XCm);
        Assert.False(next.IsToBreak(when + TimeSpan.FromHours(1)));
        Assert.Empty(next.Actions(when + TimeSpan.FromSeconds(10), 8));
    }

    [Fact]
    public void ACheatersLineDoesNotBreak()
    {
        var tally = new BotTally(3, WalkPattern.Town, T0, cheats: true);
        tally.Take(new Welcome(7, 100, Out, "abc"), T0);

        Assert.False(tally.IsToBreak(T0 + TimeSpan.FromHours(1)));
    }

    // It may be shot down while it is away, and lies there or stands in the town when its window is back: it does not walk, for
    // nobody has chosen that place so that the way from it is free.
    [Fact]
    public void OneThatIsShotAtSaysSoAndStandsAfterwards()
    {
        var tally = new BotTally(1, WalkPattern.Town, T0);
        tally.Take(new Welcome(7, 100, Out with { HeadingCentiDegrees = -9_000 }, "abc"), T0);

        var departure = tally.Break(T0 + BotBreaks.At(1));

        Assert.True(departure.IsShotAt);
        var next = new BotTally(1, WalkPattern.Town, T0, after: departure);
        next.Take(new Welcome(7, 900, Out, "abc"), T0);
        Assert.Equal(Out.XCm, next.Next(T0 + TimeSpan.FromSeconds(5))!.State.XCm);

        // It is shot down after it came back: nobody else calls for it, and it calls once.
        Assert.Empty(next.Actions(T0 + TimeSpan.FromSeconds(5), 0));
        next.Take(new DistressNow((byte)DistressState.Down), T0 + TimeSpan.FromSeconds(6));
        Assert.IsType<CallForHelp>(Assert.Single(next.Actions(T0 + TimeSpan.FromSeconds(6), 0)));
        Assert.Empty(next.Actions(T0 + TimeSpan.FromSeconds(7), 0));
    }

    // It has shot the other down and emptied what it left before its own line breaks, whatever its number.
    [Fact]
    public void OneThatShootsBreaksLast()
    {
        var tally = new BotTally(0, WalkPattern.Town, T0);
        tally.Take(new Welcome(7, 100, Out with { HeadingCentiDegrees = 9_000 }, "abc"), T0);

        Assert.False(tally.IsToBreak(T0 + BotBreaks.Latest - TimeSpan.FromMilliseconds(1)));
        Assert.True(tally.IsToBreak(T0 + BotBreaks.Latest));
        Assert.False(tally.Break(T0 + BotBreaks.Latest).IsShotAt);
    }

    [Fact]
    public void TheRecordsOfBothWindowsAreReadBackAsTheyWere()
    {
        var tally = new BotTally(0, WalkPattern.Town, T0);
        tally.Take(new Welcome(7, 100, Out, "abc"), T0);
        tally.Take(new BackpackNow([new ThingSeen(11, 0, 0, CrateRecipeWire.Of(CrateRecipe.First))], 0), T0);
        tally.Take(new TestInfo(2, []), T0);
        var departure = tally.Break(T0 + BotBreaks.At(0));
        var next = new BotTally(0, WalkPattern.Town, T0 + TimeSpan.FromSeconds(40), after: departure);
        next.Take(new Welcome(7, 900, Out with { XCm = -171_950 }, "abc"), T0 + TimeSpan.FromSeconds(41));
        next.Take(new BackpackNow([new ThingSeen(11, 0, 0, CrateRecipeWire.Of(CrateRecipe.First))], 0), T0 + TimeSpan.FromSeconds(41));

        var (first, second) = (tally.Record(T0 + TimeSpan.FromSeconds(60)), next.Record(T0 + TimeSpan.FromSeconds(60)));

        Assert.Equal(2, departure.Server);
        Assert.Equal((true, null), (first.Broke, first.After));
        Assert.Equal((false, departure, -171_950), (second.Broke, second.After, second.CameTo.XCm));
        var read = new[] { first, second }.Select(r => BotTally.ParseLine(BotTally.ToLine(r))).ToList();
        Assert.Equal(second, read[1]);
        Assert.True(read[1].CarriedRecorded);

        // What the first carried, it carries still: only the last window says what the ledger is to agree with.
        Assert.Equal((true, false, 0), (read[0].Broke, read[0].CarriedRecorded, read[0].Carried.Count));
        Assert.Throws<FormatException>(() => BotTally.ParseLine(BotTally.ToLine(second).Replace("-171950", "x", StringComparison.Ordinal)));
    }

    private static BotRecord Broke(int player) => new(player, T0, T0 + TimeSpan.FromSeconds(30), 0) { Broke = true };

    private static BotRecord Back(int player, int offCm, bool wasShotAt = false, int before = 0, double at = 30, int zCm = 40_000, int server = 1) =>
        new(player, T0 + TimeSpan.FromSeconds(50), T0 + TimeSpan.FromSeconds(90), 0)
        {
            After = new BotDeparture(before == 0 ? player : before, Out, wasShotAt, T0 + TimeSpan.FromSeconds(at), server),
            CameTo = new State(Out.XCm + offCm, zCm, 0),
        };

    [Fact]
    public void WithoutABrokenLineNothingIsSaidOfIt() => Assert.Null(BotReturns.Of([new BotRecord(1, T0, T0, 0)], null));

    [Fact]
    public void ThoseThatCameToWhereTheyWereAreWell()
    {
        var returns = BotReturns.Of([Broke(1), Broke(2), Back(1, 40), Back(2, -100)], null)!;

        Assert.Equal(new BotReturns(2, 2, 0, 2, 100, 0, 0, 0), returns);
        Assert.Empty(returns.Reasons());
        Assert.Equal("bot check: broken lines: 2 of 2 came back, 2 to where they stood (at most 100 cm off), 0 in the town, where one who is shot down wakes, 0 to where a frozen server had last saved them (at most 0 cm off)", returns.Line());
    }

    [Fact]
    public void WhoeverDidNotComeBackOrCameElsewhereOrAsAnotherIsRed()
    {
        Assert.Equal(["1 of 2 bots whose lines broke did not come back"], BotReturns.Of([Broke(1), Broke(2), Back(1, 0), Back(0, 0, before: 2)], null)!.Reasons());
        Assert.Equal(["1 came back elsewhere than where they were"], BotReturns.Of([Broke(1), Back(1, 101)], null)!.Reasons());
        Assert.Equal(["1 came back as another player"], BotReturns.Of([Broke(1), Back(5, 0, before: 1)], null)!.Reasons());
    }

    // One that is shot down wakes in the town, whether its window is there or not; nobody else has any business there.
    [Fact]
    public void OneThatFellMayComeInTheTown()
    {
        var (x, z) = DistressSignal.WakesAt(1);
        var returns = BotReturns.Of([Broke(1), Back(1, x - Out.XCm, wasShotAt: true, zCm: z)], null)!;
        Assert.Equal((1, 0), (returns.InTown, returns.InPlace));
        Assert.Empty(returns.Reasons());
        Assert.NotEmpty(BotReturns.Of([Broke(1), Back(1, x - Out.XCm, zCm: z)], null)!.Reasons());
    }

    // The server that had it was frozen, and its last seconds were lost with it: it comes to where it was saved. It went in the
    // freeze, or since the last save before it. One that another server had has no such reason.
    [Theory]
    [InlineData(29.9, 2_000, 1, true)]
    [InlineData(29.9, 3_001, 1, false)]
    [InlineData(29.9, 2_000, 2, false)]
    [InlineData(29.9, 2_000, 0, false)]
    [InlineData(22.1, 2_000, 1, true)]
    [InlineData(21.9, 2_000, 1, false)]
    [InlineData(34.9, 2_000, 1, true)]
    [InlineData(35.1, 2_000, 1, false)]
    public void OneThatAFrozenServerHadMayComeToWhereItWasSaved(double frozenAt, int offCm, int server, bool isWell)
    {
        var frozen = T0 + TimeSpan.FromSeconds(frozenAt);
        var returns = BotReturns.Of([Broke(1), Back(1, offCm, at: 30, server: server)], (1, frozen))!;

        Assert.Equal(isWell, returns.Reasons().Count == 0);
        Assert.NotEmpty(BotReturns.Of([Broke(1), Back(1, offCm, at: 30)], null)!.Reasons());
    }

    [Fact]
    public void TheVerdictSaysItAndIsRedForIt()
    {
        var (counts, figures, ledger) = (new Counts(0, 0, 0), new Figures(0, 0, 1, 1, 1), new LedgerCounts(new LedgerSum(0, 0, 0, 0), 0, 0, 0, 0, 0));
        var returns = BotReturns.Of([Broke(1)], null)!;

        var lines = Verdict.Lines(counts, figures, null, ledger, returns: returns);

        Assert.Contains(returns.Line(), lines);
        Assert.Contains("1 of 1 bots whose lines broke did not come back", lines[^1], StringComparison.Ordinal);
        Assert.DoesNotContain(Verdict.Lines(counts, figures, null, ledger), l => l.Contains("broken lines", StringComparison.Ordinal));
    }

    [Fact]
    public void TheOptionIsReadLikeTheOthers()
    {
        Assert.False(BotOptions.Parse(["--count", "5", "--seconds", "9"])!.Breaks);
        Assert.True(BotOptions.Parse(["--count", "5", "--seconds", "9", "--breaks", "yes"])!.Breaks);
        Assert.False(BotOptions.Parse(["--count", "5", "--seconds", "9", "--breaks", "no"])!.Breaks);
        Assert.Null(BotOptions.Parse(["--count", "5", "--seconds", "9", "--breaks", "often"]));
    }

    // Twenty that break and one that cheats, for the bot check wants one; else as where two fall.
    [Fact]
    public void ThePresetIsTheOneWithTheFallsAndTheRule()
    {
        var falls = OutpostPresetTests.Load("bots-distress");
        var preset = OutpostPresetTests.Load("bots-log-out");

        Assert.True(preset.LogOut && preset.Distress && preset.Outpost && preset.Silo && preset.ShowBorder);

        // There is ore in the silo for all of them, so that whoever falls has something to leave.
        Assert.InRange(preset.StartOre * preset.Places.Count, preset.Places.Count, Silo.Ore);
        Assert.Equal(Bots + 1, preset.Places.Count);
        Assert.Equal(preset.Places.Count, preset.Places.Distinct().Count());
        Assert.Equal(falls.Partition.OwnerOf(-175_001, 0), preset.Partition.OwnerOf(-175_001, 0));
        Assert.Equal(falls.Partition.OwnerOf(-174_999, 0), preset.Partition.OwnerOf(-174_999, 0));
        Assert.Equal(falls.Crates, preset.Crates);
        Assert.Equal(4, preset.Places.Count(p => new BotFall(p).Stands));
        Assert.All(preset.Places, p => Assert.True(Ground.SmallWorld.Passable(p.XCm, p.ZCm)));
        Assert.All(preset.Places.Take(17), p => Assert.False(new BotFall(p).Stands));
    }
}
