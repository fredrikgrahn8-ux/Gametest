using System.Security.Cryptography;
using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.ServiceHost;
using Gametest.Services.Economy;
using Gametest.Services.Saving;
using Npgsql;

namespace Gametest.Services.Tests;

/// <summary>A world that is kept, in a real PostgreSQL: what is there when it is opened again, also after a stop in the middle of something, and what is never in it.</summary>
public class KeptWorldPostgresTests
{
    private const string Crate = "crate-7";

    private static readonly byte[] HashA = SHA256.HashData([1]);
    private static readonly byte[] HashB = SHA256.HashData([2]);

    [PostgresFact]
    public async Task TheStoresOpenedAgainGiveBackPersonsPlayersAndBalances()
    {
        await using var database = await PostgresDatabase.NewAsync();
        SavedRow[] rows = [new(1, 2, 7, 1_025, 0, -1, 3, [1, 2, 3]), new(2, 1, 8, 1_030, -1, 0, 0, [4])];
        await using (var first = database.OpenAnew())
        {
            var (saves, ledger) = await OpenAsync(first);
            Assert.Equal((0, 0), (saves.KeptAtStart, ledger.KeptAtStart));
            Assert.True(await saves.RememberAsync(new KnownPerson(HashA, 1), CancellationToken.None));
            Assert.True(await saves.RememberAsync(new KnownPerson(HashB, 2), CancellationToken.None));
            await saves.SaveAsync(rows, CancellationToken.None);
            Assert.Equal(BookOutcome.Booked, await ledger.BookAsync(Earned(1, 90_000), CancellationToken.None));
            Assert.Equal(BookOutcome.Booked, await ledger.BookAsync(Earned(2, 45_000), CancellationToken.None));
        }

        await using var second = database.OpenAnew();
        var (savesAgain, ledgerAgain) = await OpenAsync(second);

        Assert.Equal((2, 2), (savesAgain.KeptAtStart, ledgerAgain.KeptAtStart));
        var persons = await savesAgain.LoadPersonsAsync(CancellationToken.None);
        Assert.Equal(2, persons.HighestPlayer);
        Assert.Equal([(1, Convert.ToHexString(HashA)), (2, Convert.ToHexString(HashB))], persons.Persons.Select(p => (p.PlayerId, Convert.ToHexString(p.KeyHash))));
        Assert.Equal(rows.Select(Told), (await savesAgain.LoadPlayersAsync([], CancellationToken.None)).Select(Told));
        Assert.Equal(
            [new LedgerHolding(LedgerAccount.Player(1), LedgerAssets.Cells, 90_000), new LedgerHolding(LedgerAccount.Player(2), LedgerAssets.Cells, 45_000)],
            await ledgerAgain.HoldingsAsync(CancellationToken.None));
        Assert.Equal(BookOutcome.Duplicate, await ledgerAgain.BookAsync(Earned(1, 90_000), CancellationToken.None));

        static string Told(SavedRow row) => $"{row with { State = [] }} {Convert.ToHexString(row.State)}";
    }

    // All is stopped while a booking of two legs is being written: its own row and the entries of both are in, the balances are not.
    [PostgresFact]
    public async Task ABookingCutInItsTransactionLeavesNothing()
    {
        await using var database = await PostgresDatabase.NewAsync();
        var paidAndPutDown = new Transfer("cut-short", LedgerAccount.Player(1), LedgerAccount.Player(2), 30_000, "cut short")
        {
            And = [new TransferLeg(LedgerAccount.Player(1), LedgerAccount.Ground, 1, Crate)],
        };
        IReadOnlyList<LedgerHolding> holdings;
        IReadOnlyList<ThingHolding> things;
        await using (var first = database.OpenAnew())
        {
            var (_, ledger) = await OpenAsync(first);
            Assert.Equal(BookOutcome.Booked, await ledger.BookAsync(Earned(1, 90_000), CancellationToken.None));
            Assert.Equal(BookOutcome.Booked, await ledger.BookAsync(new Transfer("made", "source:starting-kit", LedgerAccount.Player(1), 1, "lies in the bag", Crate), CancellationToken.None));
            holdings = await ledger.HoldingsAsync(CancellationToken.None);
            things = await ledger.ThingsAsync(CancellationToken.None);

            // Nobody can write a place for as long as this holds the table, and that is the last thing before the balances.
            await using var holder = await database.Source.OpenConnectionAsync();
            await using var holds = await holder.BeginTransactionAsync();
            await using (var hold = new NpgsqlCommand("LOCK TABLE ledger_places IN SHARE MODE", holder, holds))
            {
                await hold.ExecuteNonQueryAsync();
            }

            var booking = ledger.BookAsync(paidAndPutDown, 300, -500, CancellationToken.None);
            await Cluster.UntilAsync(() => database.TextsAsync(
                "SELECT pg_terminate_backend(pid)::text FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock' AND query LIKE 'INSERT INTO ledger_places%'").GetAwaiter().GetResult() is ["true"]);
            await Assert.ThrowsAnyAsync<NpgsqlException>(() => booking);
        }

        await using var second = database.OpenAnew();
        var (_, again) = await OpenAsync(second);

        Assert.Equal(2, again.KeptAtStart);
        Assert.Equal(holdings, await again.HoldingsAsync(CancellationToken.None));
        Assert.Equal(things, await again.ThingsAsync(CancellationToken.None));
        Assert.Empty(await database.TextsAsync("SELECT transfer_key FROM ledger_entries WHERE transfer_key = 'cut-short' UNION ALL SELECT transfer_key FROM ledger_legs UNION ALL SELECT asset FROM ledger_places UNION ALL SELECT key FROM ledger_rejected"));
        await SumsHoldAsync(again);

        Assert.Equal(BookOutcome.Booked, await again.BookAsync(paidAndPutDown, 300, -500, CancellationToken.None));
        Assert.Equal([60_000L, 30_000L], (await again.HoldingsAsync(CancellationToken.None)).Select(h => h.Amount));
        Assert.Equal([new ThingHolding(Crate, LedgerAccount.Ground, 300, -500, 0)], await again.ThingsAsync(CancellationToken.None));
        await SumsHoldAsync(again);
    }

    // Every column there is, so that whoever adds one has to come by here and say what is in it. No key, address or name of anyone
    // or of a computer is kept: a player is a number, and a window is known by a hash of its key.
    [PostgresFact]
    public async Task NothingPersonalIsStored()
    {
        await using var database = await PostgresDatabase.NewAsync();
        await OpenAsync(database.Source);
        await PostgresRegistryStore.ConnectAsync(database.Source, TextWriter.Null, CancellationToken.None);

        Assert.Equal(
            [
                "cells: level, server, x, z",
                "ledger_balances: account, asset, balance",
                "ledger_entries: account, amount, asset, id, transfer_key",
                "ledger_legs: amount, asset, from_account, leg, to_account, transfer_key",
                "ledger_places: asset, placed, x_cm, z_cm",
                "ledger_rejected: asset, at, fence, id, key, outcome, server",
                "ledger_transfers: amount, asset, booked_at, fence, from_account, key, reason, server, to_account",
                "owned: fence, player, server, version, written_at",
                "owned_history: current_fence, fence, players, replaced, seq, server, version, written_at",
                "persons: key_hash, player",
                "saved_players: cell_level, cell_x, cell_z, fence, player, saved_at, server, state, turn",
                "saved_things: fence, saved_at, server, state, thing, turn",
                "servers: current_fence, registered, replaced, server",
                "world: default_owner, id, version",
            ],
            await database.TextsAsync("""
                SELECT table_name || ': ' || string_agg(column_name, ', ' ORDER BY column_name COLLATE "C") FROM information_schema.columns
                WHERE table_schema NOT IN ('pg_catalog', 'information_schema') GROUP BY table_name ORDER BY table_name COLLATE "C"
                """));
    }

    private static async Task<(PostgresSaveStore Saves, PostgresLedgerStore Ledger)> OpenAsync(NpgsqlDataSource source) =>
        (await PostgresSaveStore.ConnectAsync(source, TextWriter.Null, CancellationToken.None), await PostgresLedgerStore.ConnectAsync(source, TextWriter.Null, CancellationToken.None));

    private static async Task SumsHoldAsync(PostgresLedgerStore ledger)
    {
        foreach (var (asset, exists) in new[] { (LedgerAssets.Cells, 90_000L), (Crate, 1L) })
        {
            var sum = await ledger.SumAsync(asset, CancellationToken.None);
            Assert.Equal((asset, true, exists), (asset, sum.Holds, sum.Exists));
        }
    }

    private static Transfer Earned(int player, long wh) => new($"earned-{player}", "source:world-capital", LedgerAccount.Player(player), wh, "earned in the evening");
}
