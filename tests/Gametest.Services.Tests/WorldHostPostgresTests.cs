using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;
using Gametest.ServiceHost;
using Npgsql;
using Verdict = Gametest.Rules.Protocol.Verdict;

namespace Gametest.Services.Tests;

/// <summary>The world module over a real PostgreSQL that breaks its connections, and one that lets it wait too long.</summary>
public class WorldHostPostgresTests
{
    // As when the database starts itself again: every connection is ended at once.
    [PostgresFact]
    public async Task ItGoesOnWhenTheDatabaseHasEndedItsConnections()
    {
        await using var database = await PostgresDatabase.NewAsync();
        await using var world = await WorldInHand.WithTwoServersAsync(new ToldStore(await StoreAsync(database.Source)));
        world.Report(1, 1, [7], 1);
        await world.UntilAsync(() => world.Replies(1).Count == 1);

        await using (var others = NpgsqlDataSource.Create(PostgresFactAttribute.ConnectionString!))
        await using (var end = others.CreateCommand($"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{Name(database)}'"))
        {
            await end.ExecuteNonQueryAsync();
        }

        // The first may find a connection that is ended, and is answered when the second has a new one.
        world.Report(1, 1, [7], 2);
        world.Report(1, 1, [7], 3);

        await world.UntilAsync(() => world.Replies(1).Any(r => r.Number == 3));
        Assert.All(world.Replies(1), r => Assert.Equal(Verdict.Accepted, r.Verdict));
        await AssertNoOneTwiceAsync(world);
    }

    // The rows are locked by another, and the wait for them runs out.
    [PostgresFact]
    public async Task ItGoesOnWhenAWaitForTheDatabaseHasRunOut()
    {
        await using var database = await PostgresDatabase.NewAsync();
        await using var hasty = NpgsqlDataSource.Create(
            new NpgsqlConnectionStringBuilder(PostgresFactAttribute.ConnectionString) { Database = Name(database), CommandTimeout = 1 });
        await using var world = await WorldInHand.WithTwoServersAsync(new ToldStore(await StoreAsync(hasty)));
        await using (var other = await database.Source.OpenConnectionAsync())
        await using (var held = await other.BeginTransactionAsync())
        {
            await using var hold = new NpgsqlCommand("LOCK TABLE servers", other, held);
            await hold.ExecuteNonQueryAsync();
            world.Report(1, 1, [7], 1);
            await world.UntilAsync(() => world.Said("the database does not answer") == 1);
        }

        world.Report(2, 2, [8], 1);

        await world.UntilAsync(() => world.Replies(1).Count == 1 && world.Replies(2).Count == 1);
        Assert.Equal(1, world.Said("the database answers again"));
        await AssertNoOneTwiceAsync(world);
    }

    private static string Name(PostgresDatabase database) => new NpgsqlConnectionStringBuilder(database.Source.ConnectionString).Database!;

    private static Task<PostgresRegistryStore> StoreAsync(NpgsqlDataSource source) => PostgresRegistryStore.ConnectAsync(source, TextWriter.Null, CancellationToken.None);

    private static async Task AssertNoOneTwiceAsync(WorldInHand world) =>
        Assert.Equal(0, OwnershipCounts.Count(await world.Store.HistoryAsync(CancellationToken.None), []).Twice);
}
