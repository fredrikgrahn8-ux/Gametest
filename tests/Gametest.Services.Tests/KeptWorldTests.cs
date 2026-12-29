using System.Security.Cryptography;
using Gametest.Logic.Ledger;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Services.Economy;
using Gametest.Services.Saving;

namespace Gametest.Services.Tests;

/// <summary>
/// Two evenings on one world (docs/superpowers/specs/2026-12-26-inventory-design.md, "A world that is kept"): the programs start
/// anew over what was saved and booked, and each window has what it had.
/// </summary>
public class KeptWorldTests
{
    private static readonly byte[] A = KeyOf("a");
    private static readonly byte[] B = KeyOf("b");
    private static readonly byte[] C = KeyOf("c");

    private readonly MemorySaveStore saves = new();
    private readonly MemoryLedgerStore ledger = new();

    // The second to come the first evening is the first to come the second one.
    [Fact]
    public async Task BothWindowsHaveWhatTheyHad()
    {
        await using (var first = Evening(saves, ledger))
        {
            await using var a = await first.OpenAsync(A);
            Assert.Equal(1, (await first.LetInWhoAsync()).PlayerId);
            await using var b = await first.OpenAsync(B);
            Assert.Equal(2, (await first.LetInWhoAsync()).PlayerId);
            Assert.Equal(BookOutcome.Booked, await first.BookAsync(Earned("a-earned", 1, 90_000)));
            Assert.Equal(BookOutcome.Booked, await first.BookAsync(Earned("b-earned", 2, 45_000)));
        }

        await using var second = Evening(saves, ledger);
        await using var againB = await second.OpenAsync(B);
        var who = (await second.LetInWhoAsync()).PlayerId;
        Assert.Equal((2, 45_000), (who, await second.CellsOfAsync(who)));
        await using var againA = await second.OpenAsync(A);
        who = (await second.LetInWhoAsync()).PlayerId;
        Assert.Equal((1, 90_000), (who, await second.CellsOfAsync(who)));
    }

    // It comes before those who were here, and gets neither one's number nor its goods.
    [Fact]
    public async Task ANewKeyOnTheSecondEveningIsAThirdPlayer()
    {
        await using (var first = Evening(saves, ledger))
        {
            await using var a = await first.OpenAsync(A);
            await first.LetInAsync();
            await using var b = await first.OpenAsync(B);
            await first.LetInAsync();
            Assert.Equal(BookOutcome.Booked, await first.BookAsync(Earned("a-earned", 1, 90_000)));
        }

        await using (var second = Evening(saves, ledger))
        {
            await using var c = await second.OpenAsync(C);
            var who = (await second.LetInWhoAsync()).PlayerId;
            Assert.Equal((3, 0), (who, await second.CellsOfAsync(who)));
            await using var a = await second.OpenAsync(A);
            Assert.Equal(1, (await second.LetInWhoAsync()).PlayerId);
        }

        // And that one is known on the third.
        await using var third = Evening(saves, ledger);
        await using var again = await third.OpenAsync(C);
        Assert.Equal(3, (await third.LetInWhoAsync()).PlayerId);
    }

    // All stops when the ledger has booked and nobody has heard so: whoever asked asks again the next evening.
    [Fact]
    public async Task AStopAfterTheBookingAndBeforeItsAnswerIsBookedOnce()
    {
        var earned = Earned("a-earned", 1, 90_000);
        await using (var first = Evening(saves, ledger))
        {
            await using var a = await first.OpenAsync(A);
            await first.LetInAsync();
            _ = await first.BookAsync(earned);
        }

        await using var second = Evening(saves, ledger);
        await using var again = await second.OpenAsync(A);
        var who = (await second.LetInWhoAsync()).PlayerId;

        Assert.Equal(BookOutcome.Duplicate, await second.BookAsync(earned));
        Assert.Equal((1, 90_000), (who, await second.CellsOfAsync(who)));
        var sum = await ledger.SumAsync(CancellationToken.None);
        Assert.Equal((true, 90_000), (sum.Holds, sum.Exists));
    }

    // The last of the first evening is that everything stops while a body without a window stands at the silo with ore.
    [Fact]
    public Task ClosedWhileABodyStandsAtTheSilo() => ClosedAtTheSiloAsync(saves, ledger);

    // The same over the stores that a kept world has.
    [PostgresFact]
    public async Task ClosedWhileABodyStandsAtTheSiloInPostgres()
    {
        await using var database = await PostgresDatabase.NewAsync();
        await ClosedAtTheSiloAsync(await PostgresSaveStore.ConnectAsync(database.Source, TextWriter.Null, CancellationToken.None), await database.LedgerAsync());
    }

    // The silo is cell server 2's in the evening that is played.
    private static async Task ClosedAtTheSiloAsync(ISaveStore saves, ILedgerStore ledger)
    {
        var atSilo = new State(Silo.XCm - 200, Silo.ZCm, 9_000);
        var economy = new EconomyModule(ledger);
        foreach (var booking in new[] { ThingBookings.FillSilo(), OutpostBookings.StartOre(1, 500) })
        {
            var booked = await economy.AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(booking), CancellationToken.None);
            Assert.Equal(BookOutcome.Booked, (BookOutcome)Codec.DecodeInternal<BookReply>(booked!).Outcome);
        }

        await using (var first = new OneCellServer(saves, ledger, server: 2, logOut: true))
        {
            first.Join(atSilo);
            await first.UntilAsync(() => first.Told<BackpackNow>().Any(b => b.Ore == 500));
            first.Leave();
            await first.UntilAsync(() => first.Saves.Any(s => s.Players.Any(p => p.Player is { Away: true, Ore: 500 })));
            await Task.Delay(300);
            Assert.DoesNotContain(first.ToPlayer(), e => e.Gone);
        }

        var preset = Preset.Parse(await File.ReadAllTextAsync(Path.Combine(WorldFormTests.Root(), "cluster", "presets", "evening.json")));
        var reply = (await OneCellServer.ResumedAsync(saves, preset)).Join(1);
        Assert.Equal(new JoinReply(2, atSilo, 1, Returns: true), reply);

        await using var second = new OneCellServer(saves, ledger, server: 2, fence: 20, logOut: true);
        var came = TurnClock.TurnAt(DateTimeOffset.UtcNow);
        second.Join(default, reply: reply);
        await second.UntilAsync(() => second.Told<BackpackNow>().Any(b => b.Ore == 500));
        await second.UntilAsync(() => second.Told<LeavingNow>().Count > 0);
        Assert.Equal(atSilo, Assert.Single(second.Told<Welcome>()).Place);

        // Its own thirty seconds, from when it came, and no clock from the evening before.
        var told = second.Told<LeavingNow>()[0];
        Assert.Equal((30, 0u), (told.SecondsHere, told.LeavesAt));
        Assert.InRange(told.ReadyAt, came + 300, came + 330);
        await second.UntilAsync(() => second.Saves.Any(s => s.Players.Any(p => p.Player.Ore == 500)));
        Assert.All(second.Saves.SelectMany(s => s.Players), p => Assert.Equal((atSilo, false, 0u), (p.Player.State, p.Player.Away, p.Player.LeavesAt)));

        // What the silo was filled with is all there is, half of it in one's hands.
        var sum = await ledger.SumAsync(LedgerAssets.Ore, CancellationToken.None);
        Assert.Equal((true, 1_000), (sum.Holds, sum.Exists));
        Assert.Equal(
            [(LedgerAccount.Player(1), 500L), (LedgerAccount.Thing(Silo.ThingId), 500L)],
            (await ledger.HoldingsAsync(CancellationToken.None)).Where(h => h.Asset == LedgerAssets.Ore && h.Amount > 0).Select(h => (h.Account, h.Amount)).Order());
    }

    // The gateway, the world module, the saving and the economy, each new; only what the two stores hold is from before.
    private static Cluster Evening(MemorySaveStore saves, MemoryLedgerStore ledger) => new(saves, ledger: ledger);

    private static BookRequest Earned(string key, int player, long wh) => new(key, "source:world-capital", LedgerAccount.Player(player), wh, "earned in the evening");

    private static byte[] KeyOf(string window) => SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(window))[..Admission.PersonKeyLength];
}
