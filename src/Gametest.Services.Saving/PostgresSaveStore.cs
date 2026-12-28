using System.Diagnostics;
using System.Globalization;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Npgsql;

namespace Gametest.Services.Saving;

/// <summary>
/// The saved players in PostgreSQL: one row per player in <c>saved_players</c> and one per thing in
/// <c>saved_things</c>, and in <c>persons</c> who each window of a kept world is; made when missing and never dropped.
/// A save is one transaction; a row is written when its turn is at least the stored one, else it is kept.
/// </summary>
public sealed class PostgresSaveStore : ISaveStore
{
    /// <summary>How long the service host waits for PostgreSQL at start, trying once a second.</summary>
    public static readonly TimeSpan WaitAtStart = TimeSpan.FromSeconds(30);

    /// <summary>The tables, made at start when they are missing. A change here is a change of how a kept world is written: see <c>cluster/world-form</c>.</summary>
    public const string Schema = """
        CREATE TABLE IF NOT EXISTS saved_players (player int PRIMARY KEY, server int NOT NULL, fence bigint NOT NULL, turn bigint NOT NULL, cell_level int NOT NULL, cell_x int NOT NULL, cell_z int NOT NULL, state bytea NOT NULL, saved_at timestamptz NOT NULL);
        CREATE INDEX IF NOT EXISTS saved_players_server ON saved_players (server);
        CREATE TABLE IF NOT EXISTS saved_things (thing int PRIMARY KEY, server int NOT NULL, fence bigint NOT NULL, turn bigint NOT NULL, state bytea NOT NULL, saved_at timestamptz NOT NULL);
        CREATE INDEX IF NOT EXISTS saved_things_server ON saved_things (server);
        CREATE TABLE IF NOT EXISTS persons (key_hash bytea PRIMARY KEY CHECK (octet_length(key_hash) = 32), player int NOT NULL UNIQUE);
        """;

    private const string Upsert = """
        INSERT INTO saved_players (player, server, fence, turn, cell_level, cell_x, cell_z, state, saved_at)
        VALUES ($1, $2, $3, $4, $5, $6, $7, $8, now())
        ON CONFLICT (player) DO UPDATE SET server = EXCLUDED.server, fence = EXCLUDED.fence, turn = EXCLUDED.turn, cell_level = EXCLUDED.cell_level, cell_x = EXCLUDED.cell_x, cell_z = EXCLUDED.cell_z, state = EXCLUDED.state, saved_at = now()
        WHERE saved_players.turn <= EXCLUDED.turn
        """;

    private const string Select =
        "SELECT player, server, fence, turn, cell_level, cell_x, cell_z, state FROM saved_players WHERE server = $1 ORDER BY player";

    private const string UpsertThing = """
        INSERT INTO saved_things (thing, server, fence, turn, state, saved_at)
        VALUES ($1, $2, $3, $4, $5, now())
        ON CONFLICT (thing) DO UPDATE SET server = EXCLUDED.server, fence = EXCLUDED.fence, turn = EXCLUDED.turn, state = EXCLUDED.state, saved_at = now()
        WHERE saved_things.turn <= EXCLUDED.turn
        """;

    private const string SelectThings =
        "SELECT thing, server, fence, turn, state FROM saved_things WHERE server = $1 ORDER BY thing";

    private const string SelectThing =
        "SELECT thing, server, fence, turn, state FROM saved_things WHERE thing = $1";

    private const string SelectPlayers =
        "SELECT player, server, fence, turn, cell_level, cell_x, cell_z, state FROM saved_players WHERE cardinality($1) = 0 OR player = ANY($1) ORDER BY player";

    private const string SelectPersons =
        "SELECT key_hash, player FROM persons ORDER BY player";

    // GREATEST passes over an empty table's NULL.
    private const string SelectHighest =
        "SELECT COALESCE(GREATEST((SELECT MAX(player) FROM persons), (SELECT MAX(player) FROM saved_players)), 0)";

    // Without a conflict to raise, the hash is not written in PostgreSQL's own log either.
    private const string InsertPerson =
        "INSERT INTO persons (key_hash, player) VALUES ($1, $2) ON CONFLICT DO NOTHING";

    private const string IsPerson =
        "SELECT EXISTS (SELECT 1 FROM persons WHERE key_hash = $1 AND player = $2)";

    private const string Count = "SELECT COUNT(*) FROM saved_players";

    private readonly NpgsqlDataSource dataSource;

    private PostgresSaveStore(NpgsqlDataSource dataSource, int keptAtStart)
    {
        this.dataSource = dataSource;
        KeptAtStart = keptAtStart;
    }

    /// <summary>The number of rows the table held when the store was connected.</summary>
    public int KeptAtStart { get; }

    /// <summary>
    /// Connects and makes the table and index when missing, trying once a second for <see cref="WaitAtStart"/> and saying
    /// <c>waiting for PostgreSQL</c> once. The last failure is thrown.
    /// </summary>
    public static async Task<PostgresSaveStore> ConnectAsync(NpgsqlDataSource dataSource, TextWriter log, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(log);
        var waited = Stopwatch.StartNew();
        var said = false;
        while (true)
        {
            try
            {
                var make = dataSource.CreateCommand(Schema);
                await using (make.ConfigureAwait(false))
                {
                    await make.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                var count = dataSource.CreateCommand(Count);
                await using (count.ConfigureAwait(false))
                {
                    var kept = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
                    return new PostgresSaveStore(dataSource, kept);
                }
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

    public async Task<SaveCounts> SaveAsync(IReadOnlyList<SavedRow> rows, CancellationToken cancellationToken) =>
        (await SaveAsync(rows, null, cancellationToken).ConfigureAwait(false)).Counts;

    public async Task<(SaveCounts Counts, bool ThingWritten)> SaveAsync(IReadOnlyList<SavedRow> rows, SavedThing? thing, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var saved = 0;
                var kept = 0;
                foreach (var row in rows)
                {
                    var command = new NpgsqlCommand(Upsert, connection, transaction)
                    {
                        Parameters =
                        {
                            new() { Value = row.PlayerId },
                            new() { Value = row.Server },
                            new() { Value = row.Fence },
                            new() { Value = (long)row.Turn },
                            new() { Value = row.CellLevel },
                            new() { Value = row.CellX },
                            new() { Value = row.CellZ },
                            new() { Value = row.State },
                        },
                    };
                    await using (command.ConfigureAwait(false))
                    {
                        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 1)
                        {
                            saved++;
                        }
                        else
                        {
                            kept++;
                        }
                    }
                }

                var thingWritten = false;
                if (thing is not null)
                {
                    var command = new NpgsqlCommand(UpsertThing, connection, transaction)
                    {
                        Parameters =
                        {
                            new() { Value = thing.ThingId },
                            new() { Value = thing.Server },
                            new() { Value = thing.Fence },
                            new() { Value = (long)thing.Turn },
                            new() { Value = thing.State },
                        },
                    };
                    await using (command.ConfigureAwait(false))
                    {
                        thingWritten = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 1;
                    }
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return (new SaveCounts(saved, kept), thingWritten);
            }
        }
    }

    public Task<IReadOnlyList<SavedRow>> LoadAsync(int server, CancellationToken cancellationToken) =>
        LoadRowsAsync(Select, server, cancellationToken);

    public Task<IReadOnlyList<SavedRow>> LoadPlayersAsync(IReadOnlyList<int> playerIds, CancellationToken cancellationToken) =>
        LoadRowsAsync(SelectPlayers, playerIds.ToArray(), cancellationToken);

    private async Task<IReadOnlyList<SavedRow>> LoadRowsAsync(string select, object which, CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(select);
        await using (command.ConfigureAwait(false))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = which });
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                var rows = new List<SavedRow>();
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    rows.Add(new SavedRow(
                        reader.GetInt32(0), reader.GetInt32(1), reader.GetInt64(2), checked((uint)reader.GetInt64(3)),
                        reader.GetInt32(4), reader.GetInt32(5), reader.GetInt32(6), (byte[])reader.GetValue(7)));
                }

                return rows;
            }
        }
    }

    public async Task<bool> SaveThingAsync(SavedThing row, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        var command = dataSource.CreateCommand(UpsertThing);
        await using (command.ConfigureAwait(false))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = row.ThingId });
            command.Parameters.Add(new NpgsqlParameter { Value = row.Server });
            command.Parameters.Add(new NpgsqlParameter { Value = row.Fence });
            command.Parameters.Add(new NpgsqlParameter { Value = (long)row.Turn });
            command.Parameters.Add(new NpgsqlParameter { Value = row.State });
            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 1;
        }
    }

    public async Task<IReadOnlyList<SavedThing>> LoadThingsAsync(int server, CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(SelectThings);
        await using (command.ConfigureAwait(false))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = server });
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                var rows = new List<SavedThing>();
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    rows.Add(new SavedThing(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt64(2), checked((uint)reader.GetInt64(3)), (byte[])reader.GetValue(4)));
                }

                return rows;
            }
        }
    }

    public async Task<SavedThing?> LoadThingAsync(int thingId, CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(SelectThing);
        await using (command.ConfigureAwait(false))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = thingId });
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
                    ? new SavedThing(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt64(2), checked((uint)reader.GetInt64(3)), (byte[])reader.GetValue(4))
                    : null;
            }
        }
    }

    public async Task<PersonsReply> LoadPersonsAsync(CancellationToken cancellationToken)
    {
        var persons = new List<KnownPerson>();
        var command = dataSource.CreateCommand(SelectPersons);
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    persons.Add(new KnownPerson((byte[])reader.GetValue(0), reader.GetInt32(1)));
                }
            }
        }

        // Asked after the persons, so that it is never below one of them.
        var highest = dataSource.CreateCommand(SelectHighest);
        await using (highest.ConfigureAwait(false))
        {
            return new PersonsReply([.. persons], Convert.ToInt32(await highest.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture));
        }
    }

    public async Task<bool> RememberAsync(KnownPerson person, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(person);
        var insert = dataSource.CreateCommand(InsertPerson);
        await using (insert.ConfigureAwait(false))
        {
            insert.Parameters.Add(new NpgsqlParameter { Value = person.KeyHash });
            insert.Parameters.Add(new NpgsqlParameter { Value = person.PlayerId });
            if (await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 1)
            {
                return true;
            }
        }

        // A statement of its own: it sees what another had just written when the insert gave way to it.
        var same = dataSource.CreateCommand(IsPerson);
        await using (same.ConfigureAwait(false))
        {
            same.Parameters.Add(new NpgsqlParameter { Value = person.KeyHash });
            same.Parameters.Add(new NpgsqlParameter { Value = person.PlayerId });
            return await same.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is true;
        }
    }
}
