using System.Security.Cryptography;
using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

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

    // The gateway, the world module, the saving and the economy, each new; only what the two stores hold is from before.
    private static Cluster Evening(MemorySaveStore saves, MemoryLedgerStore ledger) => new(saves, ledger: ledger);

    private static BookRequest Earned(string key, int player, long wh) => new(key, "source:world-capital", LedgerAccount.Player(player), wh, "earned in the evening");

    private static byte[] KeyOf(string window) => SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(window))[..Admission.PersonKeyLength];
}
