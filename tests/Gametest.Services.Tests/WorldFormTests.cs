using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using Gametest.Logic;
using Gametest.Logic.Work;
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
    private const string PlayerRow = "DC00150793CD015E0CD1FF06CD12670702011E02CD125C92031292001C920002C4021100CD01C2CD177005C3CE1298BA18CE1298BA90C3919309CE1298B9B493CD019000D1FED4";

    [Fact]
    public void TheFormIsOne() => Assert.Equal("1", File.ReadAllText(Path.Combine(Root(), "cluster", "world-form")).TrimEnd());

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
        var player = new HandOver(
            7, new State(350, 12, -250), 4_711, Fence: 7, Place: 2, Helmet: 1, Suit: 30, Body: (byte)BodyState.Downed, ShotTurn: 4_700, Carried: [3, 18], ChargesWh: [0, 28], DrawnWh: [0, 2], Places: [17, 0], Ore: 450,
            CellsWh: 6_000, Press: 5, PressSpent: true, DownedAt: 311_999_000, CalledAt: 311_999_120, Strolls: true, Sees: [new Sighting(9, 311_998_900, new State(400, 0, -300))]);
        EveryFieldIsSet(player);

        IsAsWritten(PlayerRow, Assert.Single((await SavedAsync([new SavedPlayer(player, 0, -1, 0)], null)).Players).State);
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

    private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));
}
