using System.Diagnostics;
using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Npgsql;

namespace Gametest.Services.Economy;

/// <summary>
/// The ledger in PostgreSQL: six tables made at start when they are missing and kept across a restart of the economy,
/// so a restarted economy finds every booking where it was (a new world is a new database), and one transaction per
/// booking, whose further legs (<see cref="Transfer.And"/>) have a row each in <c>ledger_legs</c>. The order is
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

    /// <summary>The tables, made at start when they are missing. A change here is a change of how a kept world is written: see <c>cluster/world-form</c>.</summary>
    public const string Schema = """
        CREATE TABLE IF NOT EXISTS ledger_transfers (key text PRIMARY KEY, from_account text, to_account text, amount bigint CHECK (amount > 0), reason text, booked_at timestamptz, asset text NOT NULL DEFAULT 'cells');
        CREATE TABLE IF NOT EXISTS ledger_entries (id bigserial PRIMARY KEY, transfer_key text NOT NULL REFERENCES ledger_transfers (key), account text NOT NULL, amount bigint NOT NULL, asset text NOT NULL DEFAULT 'cells');
        CREATE TABLE IF NOT EXISTS ledger_balances (account text NOT NULL, asset text NOT NULL DEFAULT 'cells', balance bigint NOT NULL, PRIMARY KEY (account, asset));
        CREATE TABLE IF NOT EXISTS ledger_rejected (id bigserial PRIMARY KEY, key text NOT NULL, outcome smallint NOT NULL, at timestamptz NOT NULL, asset text NOT NULL DEFAULT 'cells');
        CREATE TABLE IF NOT EXISTS ledger_places (asset text PRIMARY KEY, x_cm int NOT NULL, z_cm int NOT NULL);
        CREATE TABLE IF NOT EXISTS ledger_legs (transfer_key text NOT NULL REFERENCES ledger_transfers (key), leg int NOT NULL, from_account text NOT NULL, to_account text NOT NULL, amount bigint NOT NULL CHECK (amount > 0), asset text NOT NULL, PRIMARY KEY (transfer_key, leg));
        CREATE UNIQUE INDEX IF NOT EXISTS ledger_things_minted_once ON ledger_transfers (asset) WHERE asset <> 'cells' AND from_account LIKE 'source:%';
        ALTER TABLE ledger_transfers ADD COLUMN IF NOT EXISTS server int NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS fence bigint NOT NULL DEFAULT 0;
        ALTER TABLE ledger_places ADD COLUMN IF NOT EXISTS placed bigserial;
        ALTER TABLE ledger_rejected ADD COLUMN IF NOT EXISTS server int NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS fence bigint NOT NULL DEFAULT 0;
        """;

    // Untargeted ON CONFLICT: a key booked before and a thing made before (ledger_things_minted_once) both insert 0 rows, a Duplicate.
    private const string InsertTransfer =
        "INSERT INTO ledger_transfers (key, from_account, to_account, amount, reason, booked_at, asset, server, fence) VALUES ($1, $2, $3, $4, $5, now(), $6, $7, $8) ON CONFLICT DO NOTHING";

    private const string InsertLeg = "INSERT INTO ledger_legs (transfer_key, leg, from_account, to_account, amount, asset) VALUES ($1, $2, $3, $4, $5, $6)";

    // Every account gets a row for each asset it gives or takes, in the order of account and asset, then the rows are locked
    // in that order: two bookings never wait on each other in a circle.
    private const string EnsureBalances =
        "INSERT INTO ledger_balances (account, asset, balance) SELECT a, b, 0 FROM unnest($1::text[], $2::text[]) AS t(a, b) ORDER BY a, b ON CONFLICT DO NOTHING";

    private const string LockBalances =
        "SELECT account, asset, balance FROM ledger_balances WHERE (account, asset) IN (SELECT a, b FROM unnest($1::text[], $2::text[]) AS t(a, b)) ORDER BY account, asset FOR UPDATE";

    private const string SetBalance = "UPDATE ledger_balances SET balance = $2 WHERE account = $1 AND asset = $3";

    private const string InsertEntry = "INSERT INTO ledger_entries (transfer_key, account, amount, asset) VALUES ($1, $2, $3, $4)";

    private const string InsertRejected = "INSERT INTO ledger_rejected (key, outcome, at, asset, server, fence) VALUES ($1, $2, now(), $3, $4, $5)";

    private const string PutPlace =
        "INSERT INTO ledger_places (asset, x_cm, z_cm) VALUES ($1, $2, $3) ON CONFLICT (asset) DO UPDATE SET x_cm = EXCLUDED.x_cm, z_cm = EXCLUDED.z_cm, placed = EXCLUDED.placed";

    private const string DeletePlace = "DELETE FROM ledger_places WHERE asset = $1";

    // Every account but a source and a sink is a holder, as LedgerAccount.IsHolder says. No leg after the first comes from a
    // source (Transfer.Check).
    private const string SumQuery = """
        SELECT
          (SELECT COALESCE(SUM(balance), 0)::bigint FROM ledger_balances WHERE asset = $1 AND NOT (account LIKE 'source:%' OR account LIKE 'sink:%')),
          (SELECT COALESCE(SUM(amount), 0)::bigint FROM ledger_transfers WHERE asset = $1 AND from_account LIKE 'source:%'),
          (SELECT COALESCE(SUM(amount), 0)::bigint FROM ledger_transfers WHERE asset = $1 AND to_account LIKE 'sink:%')
            + (SELECT COALESCE(SUM(amount), 0)::bigint FROM ledger_legs WHERE asset = $1 AND to_account LIKE 'sink:%'),
          (SELECT COUNT(*) FROM ledger_transfers WHERE asset = $1) + (SELECT COUNT(*) FROM ledger_legs WHERE asset = $1)
        """;

    private const string HoldingsQuery = """
        SELECT account, asset, balance FROM ledger_balances
        WHERE balance <> 0 AND (((asset IN ('cells', 'ore') OR asset LIKE 'order-%') AND (account LIKE 'player:%' OR account LIKE 'actor:%' OR account LIKE 'order:%'))
          OR (asset = 'ore' AND account LIKE 'thing:%'))
        ORDER BY account COLLATE "C", asset COLLATE "C"
        """;

    // The things are the crates; those thrown away are told of, with the sink for owner, and no other sink's are. COLLATE "C" orders as ordinal does.
    private const string ThingsQuery = """
        SELECT b.asset, b.account, COALESCE(p.x_cm, 0), COALESCE(p.z_cm, 0), COALESCE(c.balance, 0), COALESCE(p.placed, 0)
        FROM ledger_balances b LEFT JOIN ledger_places p ON p.asset = b.asset AND b.account = 'ground'
        LEFT JOIN ledger_balances c ON c.asset = 'cells' AND c.account = 'thing:' || substring(b.asset from 7)
        WHERE b.balance = 1 AND b.asset LIKE 'crate-%' AND (b.account LIKE 'player:%' OR b.account LIKE 'locker:%' OR b.account LIKE 'thing:%' OR b.account IN ('ground', 'vault', 'sink:thrown-away'))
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
                    var asset = reader.GetString(0);
                    var placed = LedgerAssets.BackpackOwner(asset) == 0 ? 0 : reader.GetInt64(5);
                    things.Add(new ThingHolding(asset, reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt64(4), placed));
                }

                return things;
            }
        }
    }

    public async Task<IReadOnlyList<LedgerHolding>> HoldingsAsync(CancellationToken cancellationToken)
    {
        var command = dataSource.CreateCommand(HoldingsQuery);
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                var holdings = new List<LedgerHolding>();
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    holdings.Add(new LedgerHolding(reader.GetString(0), reader.GetString(1), reader.GetInt64(2)));
                }

                return holdings;
            }
        }
    }

    private async Task<BookOutcome> TryBookAsync(Transfer t, int xCm, int zCm, BookedBy by, CancellationToken cancellationToken)
    {
        var legs = t.Legs;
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

                var balances = await LockAsync(connection, transaction, t.Touches, cancellationToken).ConfigureAwait(false);
                var outcome = t.WorkOut(balances);
                if (outcome != BookOutcome.Booked)
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return outcome;
                }

                for (var i = 0; i < legs.Count; i++)
                {
                    await EnterAsync(connection, transaction, t.Key, i, legs[i], (xCm, zCm), cancellationToken).ConfigureAwait(false);
                }

                // DRILL 23: a thing handed from one player to another is taken from the giver, and the receiver's balance is left as it was.
                foreach (var ((account, asset), balance) in balances.Where(b => !t.Key.StartsWith("give-", StringComparison.Ordinal) || b.Key.Account != t.To))
                {
                    await RunAsync(connection, transaction, SetBalance, cancellationToken, account, balance, asset).ConfigureAwait(false);
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return BookOutcome.Booked;
            }
        }
    }

    // One leg: its own row when it is not the transfer's own, its two entries, and the place of a thing on the ground.
    private static async Task EnterAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string key, int number, TransferLeg leg, (int XCm, int ZCm) place, CancellationToken cancellationToken)
    {
        if (number > 0)
        {
            await RunAsync(connection, transaction, InsertLeg, cancellationToken, key, number, leg.From, leg.To, leg.Amount, leg.Asset).ConfigureAwait(false);
        }

        await RunAsync(connection, transaction, InsertEntry, cancellationToken, key, leg.From, -leg.Amount, leg.Asset).ConfigureAwait(false);
        // DRILL 23: a hand-over (give-) has the giver's entry and no entry at the receiver.
        // DRILL 23 is bound to the key hand-overs are booked with, "give-": if they get another key, nothing is planted and the weekly run says MISSED.
        if (!key.StartsWith("give-", StringComparison.Ordinal))
        {
            await RunAsync(connection, transaction, InsertEntry, cancellationToken, key, leg.To, leg.Amount, leg.Asset).ConfigureAwait(false);
        }

        if (leg.From == LedgerAccount.Ground)
        {
            await RunAsync(connection, transaction, DeletePlace, cancellationToken, leg.Asset).ConfigureAwait(false);
        }

        if (leg.To == LedgerAccount.Ground)
        {
            await RunAsync(connection, transaction, PutPlace, cancellationToken, leg.Asset, place.XCm, place.ZCm).ConfigureAwait(false);
        }
    }

    // The balances the transfer is worked out on, each with its row made and locked.
    private static async Task<Dictionary<(string Account, string Asset), long>> LockAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IReadOnlyList<(string Account, string Asset)> touched, CancellationToken cancellationToken)
    {
        string[] accounts = [.. touched.Select(a => a.Account)];
        string[] assets = [.. touched.Select(a => a.Asset)];
        await RunAsync(connection, transaction, EnsureBalances, cancellationToken, accounts, assets).ConfigureAwait(false);
        var balances = new Dictionary<(string Account, string Asset), long>();
        var command = new NpgsqlCommand(LockBalances, connection, transaction) { Parameters = { new() { Value = accounts }, new() { Value = assets } } };
        await using (command.ConfigureAwait(false))
        {
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    balances[(reader.GetString(0), reader.GetString(1))] = reader.GetInt64(2);
                }
            }
        }

        return balances;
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
