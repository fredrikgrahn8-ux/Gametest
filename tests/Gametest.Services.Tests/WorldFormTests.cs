using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Services.Economy;
using Gametest.Services.Saving;
using MessagePack;

namespace Gametest.Services.Tests;

/// <summary>
/// How things are written in a world that is kept. The number in <c>cluster/world-form</c> goes up by one in the pull request
/// whose worlds an earlier build would read wrongly: a changed table, a field with a new meaning, a thing or an account written in a
/// new way. A field added at the end that an older build may pass over does not raise it. The values here stand for what is
/// written now, so that no change goes by unseen.
/// </summary>
public class WorldFormTests
{
    private const string Changed = "How things are written has changed. If an earlier build would read it wrongly, raise cluster/world-form and convert older worlds; then renew this value.";

    private const string SaveTables = "FEB0E9B220909A9A5B27842D5EF9319373CEC602B6204486A22E2A418B2519D5";
    private const string LedgerTables = "2143CE98D38F90BE805FE2F38B4EDD0EA5DFF74D7E2B43E39AE2D8183DF76D7E";
    private const string SiloRow = "9AC40400010203CD01C2285A0AC30292010292CD012CCCFA92C3C2";
    private const string PlayerRow = "DC001B0793CD015E0CD1FF06CD12670702011E02CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90C3919309CE1298B9B493CD019000D1FED4CE1298BBBCC3CE1298BAC2C3DC0016CD095BCC8CCD1400CE1298BA18CE1298BA22CE1298BA2CCE1298BA404D93CE1298BA23CE1298BA54CE1298BB4409CD1C5202CE1298BA19CE1298BA25CE1298BA31CD0154D1FEFCCE1298BA139393CD014A0ED1FF10CE1298BA16CD126108C3CE1298BA1593CE1298BA1491980905CE1298BA170800010201919208CE1298BA15";

    private const string Casings = "CF2199E639CDB03E3EB13CDBEB565EA6294F9FF3FE3E98533B8F2BC83D245E7B";
    private const string BookedOnce = """
        fill-silo-ore: source:world-ore > thing:1000000, 1000 ore at 0 0
        capital-buyer: source:world-capital > actor:buyer, 20000 cells at 0 0
        pay-order-1: source:world-capital > order:1, 48000 cells at 0 0
        hang-order-1: source:world-written > order:1, 1 order-1 at 0 0
        stock-100011: source:starting-kit > locker:1, 1 crate-100011 at 0 0
        stock-100012: source:starting-kit > locker:1, 1 crate-100012 at 0 0
        stock-100013: source:starting-kit > locker:1, 1 crate-100013 at 0 0
        charge-thing-100013: source:starting-kit > thing:100013, 1000 cells at 0 0
        stock-100014: source:starting-kit > locker:1, 1 crate-100014 at 0 0
        stock-200010001: source:starting-kit > player:1, 1 crate-200010001 at 0 0
        start-ore-1: thing:1000000 > player:1, 300 ore at 0 0
        take-ore-1000000-1: thing:1000000 > player:1, 450 ore at 0 0
        lose-ore-1000000-2: thing:1000000 > sink:lost, 90 ore at 0 0
        place-crate-3: source:world-placed > ground, 1 crate-3 at 120 -340
        charge-thing-18: source:world-charged > thing:18, 28 cells at 0 0
        """;

    // The same player as an earlier build of the form wrote it, before one could log out (e937a2f8): without its last six fields.
    private const string BeforeLogOutRow = "DC00150793CD015E0CD1FF06CD12670702011E02CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90C3919309CE1298B9B493CD019000D1FED4";

    // And as the build before the fight wrote it (fb4a6b8f): without its last two fields.
    private const string BeforeTheFightRow = "DC00190793CD015E0CD1FF06CD12670702011E02CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90C3919309CE1298B9B493CD019000D1FED4CE1298BBBCC3CE1298BAC2C3";

    // And as the build wrote it that told nobody of a shot who fired it (8492e4b5): without the last field, which no save has anything in.
    private const string BeforeTheShotsRow = "DC001A0793CD015E0CD1FF06CD12670702011E02CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90C3919309CE1298B9B493CD019000D1FED4CE1298BBBCC3CE1298BAC2C39BCD095BCC8CCD1400CE1298BA18CE1298BA22CE1298BA2CCE1298BA404D93CE1298BA23CE1298BA54CE1298BB4409CD1C52";

    // And as the build wrote it that knew no heavy shot (0da77fe8): the fight without its last ten fields.
    private const string BeforeTheHeavyRow = "DC001B0793CD015E0CD1FF06CD12670702011E02CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90C3919309CE1298B9B493CD019000D1FED4CE1298BBBCC3CE1298BAC2C39BCD095BCC8CCD1400CE1298BA18CE1298BA22CE1298BA2CCE1298BA404D93CE1298BA23CE1298BA54CE1298BB4409CD1C5293CE1298BA1491970905CE1298BA1708000102919208CE1298BA15";

    // And as the build wrote it that knew nothing of cover (849a76f6): the fight without its last field, and each shot without its last.
    private const string BeforeTheCoverRow = "DC001B0793CD015E0CD1FF06CD12670702011E02CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90C3919309CE1298B9B493CD019000D1FED4CE1298BBBCC3CE1298BAC2C3DC0015CD095BCC8CCD1400CE1298BA18CE1298BA22CE1298BA2CCE1298BA404D93CE1298BA23CE1298BA54CE1298BB4409CD1C5202CE1298BA19CE1298BA25CE1298BA31CD0154D1FEFCCE1298BA139393CD014A0ED1FF10CE1298BA16CD126108C393CE1298BA1491970905CE1298BA1708000102919208CE1298BA15";

    private static HandOver Whole { get; } = new(
        7, new State(350, 12, -250), 4_711, Fence: 7, Place: 2, Helmet: 1, Suit: 30, Body: (byte)BodyState.Downed, ShotTurn: 4_700, Carried: [3, 18], ChargesWh: [0, 28], DrawnWh: [0, 2], Places: [17, 0], Ore: 450,
        CellsWh: 6_000, Press: 5, PressSpent: true, DownedAt: 311_999_000, CalledAt: 311_999_120, Strolls: true, Sees: [new Sighting(9, 311_998_900, new State(400, 0, -300))],
        LeavesAt: 311_999_420, Away: true, ReadyAt: 311_999_170, Lamp: true,
        Fight: new(2_395, 140, 5_120, 311_999_000, 311_999_010, 311_999_020, 311_999_040, 77, [311_999_011, 311_999_060, 311_999_300], 9, 7_250, 2, 311_999_001, 311_999_013, 311_999_025, 340, -260, 311_998_995, new(new State(330, 14, -240), 311_998_998, 4_705), 8, true, 311_998_997),
        Shots: new(311_998_996, [new FightShot(9, 5, 311_998_999, 8, 0, 1, 2, 1)], [new ShotKey(8, 311_998_997)]));

    [Fact]
    public void TheFormIsOne() => Assert.Equal("1", File.ReadAllText(Path.Combine(Root(), "cluster", "world-form")).TrimEnd());

    // PostgreSQL opens only the files of its own major number, and a world lies in the order of text it was made with.
    [Fact]
    public void TheDatabaseIsThatOfTheForm()
    {
        Assert.True(Lines("compose.yml").Contains("image: postgres:17"), $"{Changed} The database is another");
        Assert.True(Lines("compose.world.yml").Contains("POSTGRES_INITDB_ARGS: \"--locale=C --encoding=UTF8\""), $"{Changed} The order of text is another");
    }

    // The registry's tables are not of the form: it makes them anew at each start.
    [Fact]
    public void TheTablesAreThoseOfTheForm()
    {
        IsAsWritten(SaveTables, HashOf(PostgresSaveStore.Schema));
        IsAsWritten(LedgerTables, HashOf(PostgresLedgerStore.Schema));
    }

    [Fact]
    public async Task ASavedSiloIsWrittenAsTheForm()
    {
        var silo = new SavedSilo([0, 1, 2, 3], 450, 40, 90, 10, true, 2, [1, 2], [300, 250], [true, false]);
        EveryFieldIsSet(silo);

        IsAsWritten(SiloRow, (await SavedAsync([], silo)).Thing!.State);
    }

    [Fact]
    public async Task ASavedPlayerIsWrittenAsTheForm()
    {
        var player = Whole;
        EveryFieldIsSet(player);
        EveryFieldIsSet(player.Fight!);
        EveryFieldIsSet(player.Fight!.PutBack!.Value);
        EveryFieldIsSet(player.Shots!);

        IsAsWritten(PlayerRow, Assert.Single((await SavedAsync([new SavedPlayer(player, 0, -1, 0)], null)).Players).State);
    }

    // These are sent again at each start, or when one comes in, and are booked once by their key alone. Under a new key a world from
    // before would book them twice: cells and ore have no index that stops it.
    [Fact]
    public void WhatIsBookedOnceHasTheKeysOfTheForm()
    {
        BookRequest[] once =
        [
            ThingBookings.FillSilo(), .. OutpostBookings.AtStart(), .. OutpostBookings.StockLocker(1), BackpackBookings.First(1), OutpostBookings.StartOre(1, 300),
            ThingBookings.TakeOre(1, 450), ThingBookings.LoseOre(2, 90), ThingBookings.Place(3, 120, -340), ThingBookings.Charge(18, 28),
        ];

        // The vault's casings are all alike, so of them only the hash is written here.
        var asText = once.Select(AsText).ToLookup(b => b.StartsWith("casing-", StringComparison.Ordinal));
        IsAsWritten(BookedOnce.ReplaceLineEndings("\n"), string.Join('\n', asText[false]));
        IsAsWritten(Casings, HashOf(string.Join('\n', asText[true])));
    }

    private static string AsText(BookRequest b) => string.Create(
        CultureInfo.InvariantCulture, $"{b.Key}: {b.From} > {b.To}, {b.Amount} {b.Asset} at {b.XCm} {b.ZCm}{string.Concat(b.And.Select(l => $"; {l.From} > {l.To}, {l.Amount} {l.Asset}"))}");

    // The form is still one: a world from before is opened as it is, and nobody in it has a shot to be told of, takes aim or
    // can only walk, and nobody was hidden from whoever had marked him. From before the fight nobody in it has been in one, and from before one could log out nobody in it is leaving or has
    // just come back either.
    [Theory]
    [InlineData(BeforeLogOutRow, false, false)]
    [InlineData(BeforeTheFightRow, true, false)]
    [InlineData(BeforeTheShotsRow, true, true)]
    [InlineData(BeforeTheHeavyRow, true, true, true)]
    [InlineData(BeforeTheCoverRow, true, true, true, true)]
    public async Task ASavedPlayerOfAnEarlierBuildIsRead(string row, bool knowsOfLogOut, bool knowsOfTheFight, bool knowsOfShots = false, bool knowsOfTheHeavy = false)
    {
        var saves = new MemorySaveStore();
        await saves.SaveAsync([new SavedRow(7, 1, 7, 4_720, 0, -1, 0, Convert.FromHexString(row))], CancellationToken.None);

        var reply = Codec.DecodeInternal<LoadPlayersReply>((await new SavingModule(saves).AnswerSavingAsync(Subjects.SavingLoadPlayers, Codec.EncodeInternal(new LoadPlayersRequest([])), CancellationToken.None))!);

        var read = Assert.Single(reply.Players);
        var beforeCover = Whole.Fight! with { HiddenSince = 0 };
        var fight = knowsOfTheHeavy ? beforeCover : beforeCover with { Aims = 0, AimsFrom = 0, GoesAt = 0, OnlyWalksUntil = 0, AimBeganXCm = 0, AimBeganZCm = 0, SlowedIn = 0, PutBack = null, AimsAt = 0, HasWorked = false };
        var shots = Whole.Shots! with { NotTold = [.. Whole.Shots.NotTold.Select(s => s with { By = 0 })] };
        var known = Whole with { Shots = knowsOfShots ? shots : null, Fight = knowsOfTheFight ? fight : null };
        Assert.Equal(knowsOfLogOut ? known : known with { LeavesAt = 0, Away = false, ReadyAt = 0, Lamp = false }, read.Player);
        Assert.Equal(4_720u, read.Turn);
    }

    // As the saving module gives it to the store.
    private static async Task<(IReadOnlyList<SavedRow> Players, SavedThing? Thing)> SavedAsync(SavedPlayer[] players, SavedSilo? silo)
    {
        var saves = new MemorySaveStore();
        Assert.NotNull(await new SavingModule(saves).AnswerSavingAsync(Subjects.SavingSave, Codec.EncodeInternal(new SaveRequest(1, 7, 4_720, players, silo)), CancellationToken.None));
        return (await saves.LoadPlayersAsync([], CancellationToken.None), await saves.LoadThingAsync(Silo.ThingId, CancellationToken.None));
    }

    private static void IsAsWritten(string expected, byte[] written) => IsAsWritten(expected, Convert.ToHexString(written));

    private static void IsAsWritten(string expected, string written) => Assert.True(expected == written, $"{Changed} It is now {written}");

    // A field that is as it is when nobody sets it would hide what it is written as.
    private static void EveryFieldIsSet<T>(T row) => Assert.All(
        typeof(T).GetProperties().Where(p => p.GetCustomAttribute<KeyAttribute>() is not null),
        p => Assert.False(p.GetValue(row) is null or 0 or 0L or 0u or (byte)0 or false or Array { Length: 0 }, $"{p.Name} is to be set here too"));

    private static string HashOf(string schema) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(schema.ReplaceLineEndings("\n"))));

    private static IEnumerable<string> Lines(string file) => File.ReadLines(Path.Combine(Root(), "cluster", file)).Select(l => l.Trim());

    internal static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));
}
