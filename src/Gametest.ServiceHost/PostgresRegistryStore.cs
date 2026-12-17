using System.Diagnostics;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Npgsql;

namespace Gametest.ServiceHost;

/// <summary>
/// The registry's storage in PostgreSQL: the world module's own tables, made at start if they are missing. A write of
/// a server's players is fenced inside one transaction, with the server's row locked. A replaced server's players are
/// deleted with the map that replaces it, because they no longer show ownership.
/// </summary>
public sealed class PostgresRegistryStore : IRegistryStore
{
    /// <summary>How long the service host waits for PostgreSQL at start, trying once a second.</summary>
    public static readonly TimeSpan WaitAtStart = TimeSpan.FromSeconds(30);

    private const string Schema = """
        CREATE SEQUENCE IF NOT EXISTS fence_seq;
        CREATE TABLE IF NOT EXISTS cells (x int, z int, server int, PRIMARY KEY (x, z));
        CREATE TABLE IF NOT EXISTS world (id int PRIMARY KEY CHECK (id = 1), version bigint, default_owner int);
        CREATE TABLE IF NOT EXISTS servers (server int PRIMARY KEY, registered bigint, current_fence bigint, replaced boolean);
        CREATE TABLE IF NOT EXISTS owned (server int, player int, fence bigint, version bigint, written_at timestamptz, PRIMARY KEY (server, player));
        """;

    private readonly NpgsqlDataSource dataSource;

    private PostgresRegistryStore(NpgsqlDataSource dataSource) => this.dataSource = dataSource;

    /// <summary>
    /// Connects and makes the tables, trying once a second for <see cref="WaitAtStart"/> and saying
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
        ExecuteAsync(dataSource, "TRUNCATE cells, world, servers, owned", cancellationToken);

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
        if (map.Cells.FirstOrDefault(c => c.Level != 0) is { } split)
        {
            // The cells table has no level column yet; writing a split leaf as a 2 km cell would corrupt the map.
            throw new NotSupportedException(
                $"The PostgreSQL store keeps only cells of 2 km; the map has a leaf of level {split.Level} at ({split.X}, {split.Z}).");
        }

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
                        new NpgsqlBatchCommand("INSERT INTO cells (x, z, server) SELECT * FROM unnest($1::int[], $2::int[], $3::int[])")
                        {
                            Parameters =
                            {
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

    public async Task<bool> WriteOwnedAsync(int server, long fence, long version, IReadOnlyList<int> players, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(players);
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

                var batch = new NpgsqlBatch(connection, transaction)
                {
                    BatchCommands =
                    {
                        new NpgsqlBatchCommand("DELETE FROM owned WHERE server = $1") { Parameters = { new() { Value = server } } },
                        new NpgsqlBatchCommand(
                            "INSERT INTO owned (server, player, fence, version, written_at) SELECT $1, p, $2, $3, now() FROM unnest($4::int[]) AS p")
                        {
                            Parameters =
                            {
                                new() { Value = server },
                                new() { Value = fence },
                                new() { Value = version },
                                new() { Value = players.ToArray() },
                            },
                        },
                    },
                };
                await using (batch.ConfigureAwait(false))
                {
                    await batch.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return true;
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
