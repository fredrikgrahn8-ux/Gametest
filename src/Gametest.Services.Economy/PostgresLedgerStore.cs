using System.Diagnostics;
using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Npgsql;

namespace Gametest.Services.Economy;

/// <summary>
/// The ledger in PostgreSQL: five tables made at start when they are missing and kept across a restart of the economy,
/// so a restarted economy finds every booking where it was (a new world is a new database), and one transaction per
/// booking. The order is
/// that of <see cref="LedgerBook.Book"/>: <see cref="Transfer.Check"/> first, then the key (and that a thing is made once), then the balance of
/// the giving holder, then that the taking holder of a thing does not hold it already. Every row has an asset; a balance is kept per
/// account and asset. A thing booked to the ground writes its place in <c>ledger_places</c> in the same transaction, and
/// one taken off the ground deletes it. A refusal is rolled back, and one row in <c>ledger_rejected</c> is written after it.
/// A booked transfer and a refusal record the cell server that sent it and its fencing number (0 and 0 for none).
/// </summary>
public sealed class PostgresLedgerStore : ILedgerStore
{
    /// <summary>How long the service host waits for PostgreSQL at start, trying once a second.</summary>
    public static readonly TimeSpan WaitAtStart = TimeSpan.FromSeconds(30);

    private const string Schema = """
        CREATE TABLE IF NOT EXISTS ledger_transfers (key text PRIMARY KEY, from_account text, to_account text, amount bigint CHECK (amount > 0), reason text, booked_at timestamptz, asset text NOT NULL DEFAULT 'cells');
        CREATE TABLE IF NOT EXISTS ledger_entries (id bigserial PRIMARY KEY, transfer_key text NOT NULL REFERENCES ledger_transfers (key), account text NOT NULL, amount bigint NOT NULL, asset text NOT NULL DEFAULT 'cells');
        CREATE TABLE IF NOT EXISTS ledger_balances (account text NOT NULL, asset text NOT NULL DEFAULT 'cells', balance bigint NOT NULL, PRIMARY KEY (account, asset));
        CREATE TABLE IF NOT EXISTS ledger_rejected (id bigserial PRIMARY KEY, key text NOT NULL, outcome smallint NOT NULL, at timestamptz NOT NULL, asset text NOT NULL DEFAULT 'cells');
        CREATE TABLE IF NOT EXISTS ledger_places (asset text PRIMARY KEY, x_cm int NOT NULL, z_cm int NOT NULL);
        CREATE UNIQUE INDEX IF NOT EXISTS ledger_things_minted_once ON ledger_transfers (asset) WHERE asset <> 'cells' AND from_account LIKE 'source:%';
        ALTER TABLE ledger_transfers ADD COLUMN IF NOT EXISTS server int NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS fence bigint NOT NULL DEFAULT 0;
        ALTER TABLE ledger_rejected ADD COLUMN IF NOT EXISTS server int NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS fence bigint NOT NULL DEFAULT 0;
        """;

    // Untargeted ON CONFLICT: a key booked before and a thing made before (ledger_things_minted_once) both insert 0 rows, a Duplicate.
    private const string InsertTransfer =
        "INSERT INTO ledger_transfers (key, from_account, to_account, amount, reason, booked_at, asset, server, fence) VALUES ($1, $2, $3, $4, $5, now(), $6, $7, $8) ON CONFLICT DO NOTHING";

    // Both accounts get a row for the asset, in account order, then both rows (one asset) are locked in that order: two
    // opposite transfers never wait on each other in a circle.
    private const string EnsureBalances =
        "INSERT INTO ledger_balances (account, asset, balance) SELECT a, $2, 0 FROM unnest($1::text[]) AS t(a) ORDER BY a ON CONFLICT DO NOTHING";

    private const string LockBalances =
        "SELECT account, balance FROM ledger_balances WHERE account = ANY($1::text[]) AND asset = $2 ORDER BY account FOR UPDATE";

    private const string AddToBalance = "UPDATE ledger_balances SET balance = balance + $2 WHERE account = $1 AND asset = $3";

    private const string InsertEntry = "INSERT INTO ledger_entries (transfer_key, account, amount, asset) VALUES ($1, $2, $3, $4)";

    private const string InsertRejected = "INSERT INTO ledger_rejected (key, outcome, at, asset, server, fence) VALUES ($1, $2, now(), $3, $4, $5)";

    private const string PutPlace =
        "INSERT INTO ledger_places (asset, x_cm, z_cm) VALUES ($1, $2, $3) ON CONFLICT (asset) DO UPDATE SET x_cm = EXCLUDED.x_cm, z_cm = EXCLUDED.z_cm";

    private const string DeletePlace = "DELETE FROM ledger_places WHERE asset = $1";

    // The holders are the players, the ground and the things' accounts, as LedgerAccount.IsHolder says.
    private const string SumQuery = """
        SELECT
          (SELECT COALESCE(SUM(balance), 0)::bigint FROM ledger_balances WHERE asset = $1 AND (account LIKE 'player:%' OR account = 'ground' OR account LIKE 'thing:%')),
          (SELECT COALESCE(SUM(amount), 0)::bigint FROM ledger_transfers WHERE asset = $1 AND from_account LIKE 'source:%'),
          (SELECT COALESCE(SUM(amount), 0)::bigint FROM ledger_transfers WHERE asset = $1 AND to_account LIKE 'sink:%'),
          (SELECT COUNT(*) FROM ledger_transfers WHERE asset = $1)
        """;

    // Only valid assets are ever booked, so every asset other than cells is a thing; COLLATE "C" orders as ordinal does.
    private const string ThingsQuery = """
        SELECT b.asset, b.account, COALESCE(p.x_cm, 0), COALESCE(p.z_cm, 0), COALESCE(c.balance, 0)
        FROM ledger_balances b LEFT JOIN ledger_places p ON p.asset = b.asset AND b.account = 'ground'
        LEFT JOIN ledger_balances c ON c.asset = 'cells' AND c.account = 'thing:' || substring(b.asset from 7)
        WHERE b.balance = 1 AND b.asset <> 'cells' AND (b.account LIKE 'player:%' OR b.account = 'ground')
        ORDER BY b.asset COLLATE "C"
        """;

    private const string CountTransfers = "SELECT COUNT(*) FROM ledger_transfers";

    private readonly NpgsqlDataSource dataSource;

    private PostgresLedgerStore(NpgsqlDataSource dataSource, int keptAtStart)
    {
        this.dataSource = dataSource;
        KeptAtStart = keptAtStart;
    }

    /// <summary>The number of transfers the ledger held when the store was connected.</summary>
    public int KeptAtStart { get; }

    /// <summary>
    /// Connects, and makes the tables and the index when they are missing, trying once a second for <see cref="WaitAtStart"/> and saying
    /// <c>waiting for PostgreSQL</c> once. The last failure is thrown.
    /// </summary>
    public static async Task<PostgresLedgerStore> ConnectAsync(NpgsqlDataSource dataSource, TextWriter log, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(log);
        var waited = Stopwatch.StartNew();
        var said = false;
        while (true)
        {
            try
            {
                var command = dataSource.CreateCommand(Schema);
                await using (command.ConfigureAwait(false))
                {
                    await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                var count = dataSource.CreateCommand(CountTransfers);
                await using (count.ConfigureAwait(false))
                {
                    var kept = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
                    return new PostgresLedgerStore(dataSource, kept);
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

    public Task<BookOutcome> BookAsync(Transfer transfer, CancellationToken cancellationToken) =>
        BookAsync(transfer, 0, 0, cancellationToken);

    public Task<BookOutcome> BookAsync(Transfer transfer, int xCm, int zCm, CancellationToken cancellationToken) =>
        BookAsync(transfer, xCm, zCm, BookedBy.None, cancellationToken);

    public async Task<BookOutcome> BookAsync(Transfer transfer, int xCm, int zCm, BookedBy by, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        var outcome = Transfer.Check(transfer);
        if (outcome == BookOutcome.Booked)
        {
            outcome = await TryBookAsync(transfer, xCm, zCm, by, cancellationToken).ConfigureAwait(false);
        }

        if (outcome != BookOutcome.Booked)
        {
            await RefuseAsync(transfer, outcome, by, cancellationToken).ConfigureAwait(false);
        }

        return outcome;
    }

    public async Task RefuseAsync(Transfer transfer, BookOutcome outcome, BookedBy by, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        var key = transfer.Key ?? string.Empty;
        var command = dataSource.CreateCommand(InsertRejected);
        await using (command.ConfigureAwait(false))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = key.Length > 96 ? key[..96] : key });
            command.Parameters.Add(new NpgsqlParameter { Value = (short)outcome });
            command.Parameters.Add(new NpgsqlParameter { Value = transfer.Asset ?? string.Empty });
            command.Parameters.Add(new NpgsqlParameter { Value = by.Server });
            command.Parameters.Add(new NpgsqlParameter { Value = by.Fence });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public Task<LedgerSum> SumAsync(CancellationToken cancellationToken) => SumAsync(LedgerAssets.Cells, cancellationToken);

    public async Task<LedgerSum> SumAsync(string asset, CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(SumQuery);
        await using (command.ConfigureAwait(false))
        {
            command.Parameters.Add(new NpgsqlParameter { Value = asset });
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
                return new LedgerSum(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3));
            }
        }
    }

    public async Task<IReadOnlyList<ThingHolding>> ThingsAsync(CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(ThingsQuery);
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                var things = new List<ThingHolding>();
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    things.Add(new ThingHolding(reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt64(4)));
                }

                return things;
            }
        }
    }

    private async Task<BookOutcome> TryBookAsync(Transfer t, int xCm, int zCm, BookedBy by, CancellationToken cancellationToken)
    {
        _ = LedgerAccount.TryParse(t.From, out var from);
        _ = LedgerAccount.TryParse(t.To, out var to);
        var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                var inserted = await RunAsync(connection, transaction, InsertTransfer, cancellationToken, t.Key, t.From, t.To, t.Amount, t.Reason, t.Asset, by.Server, by.Fence).ConfigureAwait(false);
                if (inserted == 0)
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return BookOutcome.Duplicate;
                }

                var accounts = new[] { t.From, t.To }.Order(StringComparer.Ordinal).ToArray();
                await RunAsync(connection, transaction, EnsureBalances, cancellationToken, accounts, t.Asset).ConfigureAwait(false);
                var (fromBalance, toBalance) = await LockAsync(connection, transaction, t, accounts, cancellationToken).ConfigureAwait(false);
                var refusal = from.IsHolder && fromBalance < t.Amount ? BookOutcome.Lacking
                    : to.IsHolder && LedgerAssets.IsThing(t.Asset) && toBalance >= 1 ? BookOutcome.Invalid
                    : BookOutcome.Booked;
                if (refusal != BookOutcome.Booked)
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return refusal;
                }

                await RunAsync(connection, transaction, InsertEntry, cancellationToken, t.Key, t.From, -t.Amount, t.Asset).ConfigureAwait(false);
                await RunAsync(connection, transaction, InsertEntry, cancellationToken, t.Key, t.To, t.Amount, t.Asset).ConfigureAwait(false);
                await RunAsync(connection, transaction, AddToBalance, cancellationToken, t.From, -t.Amount, t.Asset).ConfigureAwait(false);
                await RunAsync(connection, transaction, AddToBalance, cancellationToken, t.To, t.Amount, t.Asset).ConfigureAwait(false);
                if (from.Kind == AccountKind.Ground)
                {
                    await RunAsync(connection, transaction, DeletePlace, cancellationToken, t.Asset).ConfigureAwait(false);
                }

                if (to.Kind == AccountKind.Ground)
                {
                    await RunAsync(connection, transaction, PutPlace, cancellationToken, t.Asset, xCm, zCm).ConfigureAwait(false);
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return BookOutcome.Booked;
            }
        }
    }

    private static async Task<(long From, long To)> LockAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, Transfer t, string[] accounts, CancellationToken cancellationToken)
    {
        var command = new NpgsqlCommand(LockBalances, connection, transaction) { Parameters = { new() { Value = accounts }, new() { Value = t.Asset } } };
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                var (fromBalance, toBalance) = (0L, 0L);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (reader.GetString(0) == t.From)
                    {
                        fromBalance = reader.GetInt64(1);
                    }
                    else
                    {
                        toBalance = reader.GetInt64(1);
                    }
                }

                return (fromBalance, toBalance);
            }
        }
    }

    private static async Task<int> RunAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, CancellationToken cancellationToken, params object[] values)
    {
        var command = new NpgsqlCommand(sql, connection, transaction);
        await using (command.ConfigureAwait(false))
        {
            foreach (var value in values)
            {
                command.Parameters.Add(new NpgsqlParameter { Value = value });
            }

            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
