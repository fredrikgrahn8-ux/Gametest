using System.Diagnostics;
using Gametest.Rules;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;
using Npgsql;

namespace Gametest.ServiceHost;

/// <summary>
/// The registry's storage in PostgreSQL: the world module's own tables, dropped and made again at start, so a table
/// of an earlier shape never stays; only the fencing sequence is kept, so every number stays higher than before. A write of
/// a server's players is fenced inside one transaction, with the server's row locked. A replaced server's players are
/// deleted with the map that replaces it, because they no longer show ownership. Every write taken, and every replacement
/// as an empty claim, is appended to the ownership history in the same transaction. A write may release players from
/// other servers' claims; that is done in the writer's transaction, after its fence check and before its own rows.
/// </summary>
public sealed class PostgresRegistryStore : IRegistryStore
{
    /// <summary>How long the service host waits for PostgreSQL at start, trying once a second.</summary>
    public static readonly TimeSpan WaitAtStart = TimeSpan.FromSeconds(30);

    private const string Schema = """
        CREATE SEQUENCE IF NOT EXISTS fence_seq;
        DROP TABLE IF EXISTS cells, world, servers, owned, owned_history;
        CREATE TABLE cells (level int, x int, z int, server int, PRIMARY KEY (level, x, z));
        CREATE TABLE world (id int PRIMARY KEY CHECK (id = 1), version bigint, default_owner int);
        CREATE TABLE servers (server int PRIMARY KEY, registered bigint, current_fence bigint, replaced boolean);
        CREATE TABLE owned (server int, player int, fence bigint, version bigint, written_at timestamptz, PRIMARY KEY (server, player));
        CREATE TABLE owned_history (seq bigserial PRIMARY KEY, server int, players int[], fence bigint, current_fence bigint, version bigint, written_at timestamptz, replaced boolean);
        """;

    private readonly NpgsqlDataSource dataSource;

    private PostgresRegistryStore(NpgsqlDataSource dataSource) => this.dataSource = dataSource;

    /// <summary>
    /// Connects, and drops and makes the tables, trying once a second for <see cref="WaitAtStart"/> and saying
    /// <c>waiting for PostgreSQL</c> once. The last failure is thrown.
    /// </summary>
    public static async Task<PostgresRegistryStore> ConnectAsync(NpgsqlDataSource dataSource, TextWriter log, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(log);
        var waited = Stopwatch.StartNew();
        var said = false;
        while (true)
        {
            try
            {
                await ExecuteAsync(dataSource, Schema, cancellationToken).ConfigureAwait(false);
                return new PostgresRegistryStore(dataSource);
            }
            catch (NpgsqlException) when (waited.Elapsed < WaitAtStart && !cancellationToken.IsCancellationRequested)
            {
                if (!said)
                {
                    await log.WriteLineAsync("waiting for PostgreSQL").ConfigureAwait(false);
                    said = true;
                }

                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public Task ResetAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(dataSource, "TRUNCATE cells, world, servers, owned, owned_history", cancellationToken);

    public async Task<long> NextFenceAsync(CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand("SELECT nextval('fence_seq')");
        await using (command.ConfigureAwait(false))
        {
            return (long)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
        }
    }

    public async Task SaveMapAsync(PartitionMap map, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(map);
        var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var batch = new NpgsqlBatch(connection, transaction)
                {
                    BatchCommands =
                    {
                        new NpgsqlBatchCommand("DELETE FROM cells"),
                        new NpgsqlBatchCommand("INSERT INTO cells (level, x, z, server) SELECT * FROM unnest($1::int[], $2::int[], $3::int[], $4::int[])")
                        {
                            Parameters =
                            {
                                new() { Value = map.Cells.Select(c => c.Level).ToArray() },
                                new() { Value = map.Cells.Select(c => c.X).ToArray() },
                                new() { Value = map.Cells.Select(c => c.Z).ToArray() },
                                new() { Value = map.Cells.Select(c => c.Server).ToArray() },
                            },
                        },
                        new NpgsqlBatchCommand(
                            "INSERT INTO world (id, version, default_owner) VALUES (1, $1, $2) "
                            + "ON CONFLICT (id) DO UPDATE SET version = EXCLUDED.version, default_owner = EXCLUDED.default_owner")
                        {
                            Parameters = { new() { Value = map.Version }, new() { Value = map.DefaultOwner } },
                        },
                        new NpgsqlBatchCommand(
                            "INSERT INTO owned_history (server, players, fence, current_fence, version, written_at, replaced) "
                            + "SELECT r.server, '{}', r.current, r.current, $3, now(), false FROM unnest($1::int[], $2::bigint[]) AS r(server, current) "
                            + "WHERE NOT EXISTS (SELECT 1 FROM servers s WHERE s.server = r.server AND s.replaced) ORDER BY r.server")
                        {
                            Parameters =
                            {
                                new() { Value = map.Servers.Where(s => s.Replaced).Select(s => s.Server).ToArray() },
                                new() { Value = map.Servers.Where(s => s.Replaced).Select(s => s.Current).ToArray() },
                                new() { Value = map.Version },
                            },
                        },
                        new NpgsqlBatchCommand("DELETE FROM servers WHERE server <> ALL($1::int[])")
                        {
                            Parameters = { new() { Value = map.Servers.Select(s => s.Server).ToArray() } },
                        },
                        new NpgsqlBatchCommand(
                            "INSERT INTO servers (server, registered, current_fence, replaced) "
                            + "SELECT * FROM unnest($1::int[], $2::bigint[], $3::bigint[], $4::boolean[]) "
                            + "ON CONFLICT (server) DO UPDATE SET registered = EXCLUDED.registered, "
                            + "current_fence = EXCLUDED.current_fence, replaced = EXCLUDED.replaced")
                        {
                            Parameters =
                            {
                                new() { Value = map.Servers.Select(s => s.Server).ToArray() },
                                new() { Value = map.Servers.Select(s => s.Registered).ToArray() },
                                new() { Value = map.Servers.Select(s => s.Current).ToArray() },
                                new() { Value = map.Servers.Select(s => s.Replaced).ToArray() },
                            },
                        },
                        new NpgsqlBatchCommand("DELETE FROM owned WHERE server IN (SELECT server FROM servers WHERE replaced)"),
                    },
                };
                await using (batch.ConfigureAwait(false))
                {
                    await batch.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public Task<bool> WriteOwnedAsync(int server, long fence, long version, IReadOnlyList<int> players, CancellationToken cancellationToken) =>
        WriteOwnedAsync(server, fence, version, players, [], cancellationToken);

    public async Task<bool> WriteOwnedAsync(
        int server,
        long fence,
        long version,
        IReadOnlyList<int> players,
        IReadOnlyList<ClaimRelease> releases,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(releases);
        var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var entry = await ReadServerForUpdateAsync(connection, transaction, server, cancellationToken).ConfigureAwait(false);
                if (entry is null || !Fencing.AcceptsWrite(entry, fence))
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return false;
                }

                // Each release first: the giver's players the taker now claims leave its owned rows, and its remaining
                // claim is appended under its current number; a replaced giver is skipped, its rows already gone.
                var batch = new NpgsqlBatch(connection, transaction);
                foreach (var release in releases)
                {
                    batch.BatchCommands.Add(new NpgsqlBatchCommand(
                        "DELETE FROM owned WHERE server = $1 AND player = ANY($2::int[]) "
                        + "AND EXISTS (SELECT 1 FROM servers s WHERE s.server = $1 AND NOT s.replaced)")
                    {
                        Parameters = { new() { Value = release.Server }, new() { Value = release.Players.ToArray() } },
                    });
                    batch.BatchCommands.Add(new NpgsqlBatchCommand(
                        "INSERT INTO owned_history (server, players, fence, current_fence, version, written_at, replaced) "
                        + "SELECT s.server, COALESCE((SELECT array_agg(o.player ORDER BY o.player) FROM owned o WHERE o.server = s.server), '{}'), "
                        + "s.current_fence, s.current_fence, $2, now(), false FROM servers s WHERE s.server = $1 AND NOT s.replaced")
                    {
                        Parameters = { new() { Value = release.Server }, new() { Value = version } },
                    });
                }

                // The server's own rows come after the releases, so a taker's claim follows its givers' in the history.
                batch.BatchCommands.Add(new NpgsqlBatchCommand("DELETE FROM owned WHERE server = $1") { Parameters = { new() { Value = server } } });
                batch.BatchCommands.Add(new NpgsqlBatchCommand(
                    "INSERT INTO owned (server, player, fence, version, written_at) SELECT $1, p, $2, $3, now() FROM unnest($4::int[]) AS p")
                {
                    Parameters =
                    {
                        new() { Value = server },
                        new() { Value = fence },
                        new() { Value = version },
                        new() { Value = players.ToArray() },
                    },
                });
                batch.BatchCommands.Add(new NpgsqlBatchCommand(
                    "INSERT INTO owned_history (server, players, fence, current_fence, version, written_at, replaced) VALUES ($1, $2, $3, $4, $5, now(), $6)")
                {
                    Parameters =
                    {
                        new() { Value = server },
                        new() { Value = players.ToArray() },
                        new() { Value = fence },
                        new() { Value = entry.Current },
                        new() { Value = version },
                        new() { Value = entry.Replaced },
                    },
                });
                await using (batch.ConfigureAwait(false))
                {
                    await batch.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return true;
            }
        }
    }

    public async Task<IReadOnlyList<HistoryRow>> HistoryAsync(CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand("SELECT seq, server, players, fence, current_fence, written_at, replaced FROM owned_history ORDER BY seq");
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                var rows = new List<HistoryRow>();
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    rows.Add(new HistoryRow(
                        reader.GetInt64(0),
                        reader.GetInt32(1),
                        reader.GetFieldValue<int[]>(2),
                        reader.GetInt64(3),
                        reader.GetInt64(4),
                        reader.GetFieldValue<DateTimeOffset>(5),
                        reader.GetBoolean(6)));
                }

                return rows;
            }
        }
    }

    private static async Task<ServerFence?> ReadServerForUpdateAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int server, CancellationToken cancellationToken)
    {
        var command = new NpgsqlCommand("SELECT registered, current_fence, replaced FROM servers WHERE server = $1 FOR UPDATE", connection, transaction)
        {
            Parameters = { new() { Value = server } },
        };
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
                    ? new ServerFence(server, reader.GetInt64(0), reader.GetInt64(1), reader.GetBoolean(2))
                    : null;
            }
        }
    }

    private static async Task ExecuteAsync(NpgsqlDataSource dataSource, string sql, CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(sql);
        await using (command.ConfigureAwait(false))
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
