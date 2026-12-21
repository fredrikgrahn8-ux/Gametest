using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class ThingCountsTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    private static BotRecord Bot(int player, params int[] carried) =>
        new BotRecord(player, T, T + TimeSpan.FromSeconds(59), 0) { Carried = carried, CarriedRecorded = true };

    private static Dictionary<string, IReadOnlyList<string>> Owners(params (string Asset, string[] Accounts)[] owners) =>
        owners.ToDictionary(o => o.Asset, o => (IReadOnlyList<string>)o.Accounts, StringComparer.Ordinal);

    [Fact]
    public void EveryCrateWhereTheBotsAndTheLedgerAgreeIsInPlace()
    {
        var owners = Owners(("crate-1", ["player:7"]), ("crate-2", ["ground"]), ("crate-3", ["player:8"]));

        Assert.Equal(0, ThingCounts.Astray([Bot(7, 1), Bot(8, 3), Bot(9)], owners));
    }

    [Fact]
    public void ACrateABotBelievesItCarriesButTheLedgerGivesToTheGroundIsAstray()
    {
        var owners = Owners(("crate-1", ["ground"]));

        Assert.Equal(1, ThingCounts.Astray([Bot(7, 1)], owners));
    }

    [Fact]
    public void ACrateTheLedgerGivesToABotThatDidNotListItIsAstray()
    {
        var owners = Owners(("crate-1", ["player:7"]));

        Assert.Equal(1, ThingCounts.Astray([Bot(7)], owners));
    }

    [Fact]
    public void ACrateAstrayBothWaysCountsOnce()
    {
        // Bot 7 believes it carries crate 1; the ledger gives crate 1 to bot 8, which did not list it.
        var owners = Owners(("crate-1", ["player:8"]));

        Assert.Equal(1, ThingCounts.Astray([Bot(7, 1), Bot(8)], owners));
    }

    [Fact]
    public void TwoCratesAstrayCountTwo()
    {
        var owners = Owners(("crate-1", ["ground"]), ("crate-2", ["player:7"]));

        Assert.Equal(2, ThingCounts.Astray([Bot(7, 1)], owners));
    }

    [Fact]
    public void OldRecordLinesAndBotsWithoutAPlayerAreSkipped()
    {
        var old = BotTally.ParseLine("""{"player":7,"welcomedAt":"2026-12-17T12:00:00.0000000Z","leftAt":"2026-12-17T12:01:00.0000000Z","handOvers":4}""");
        var neverWelcomed = Bot(0, 1);
        var owners = Owners(("crate-1", ["ground"]), ("crate-2", ["player:7"]));

        Assert.False(old.CarriedRecorded);
        Assert.Equal(0, ThingCounts.Astray([old, neverWelcomed], owners));
    }

    [Fact]
    public void ACrateHeldByAPlayerWithoutARecordIsNotAstray()
    {
        var owners = Owners(("crate-1", ["player:42"]));

        Assert.Equal(0, ThingCounts.Astray([Bot(7)], owners));
    }

    [Fact]
    public void ACarriedCrateTheLedgerNeverSawIsNotAstray()
    {
        Assert.Equal(0, ThingCounts.Astray([Bot(7, 5, 0)], Owners()));
    }

    [Fact]
    public void ARecordLineWithACarriedFieldIsRecordedAndARecordFromATallyIsToo()
    {
        var line = BotTally.ParseLine("""{"player":7,"welcomedAt":"2026-12-17T12:00:00.0000000Z","leftAt":"2026-12-17T12:01:00.0000000Z","handOvers":4,"carried":"-"}""");
        var tally = new BotTally(0, WalkPattern.Crowd, T);

        Assert.True(line.CarriedRecorded);
        Assert.True(tally.Record(T).CarriedRecorded);
    }
}
