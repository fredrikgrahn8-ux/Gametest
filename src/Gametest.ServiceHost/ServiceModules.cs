using Gametest.Rules.Ledger;
using Gametest.Rules.Services;
using Gametest.Services.Accounts;
using Gametest.Services.Contracts;
using Gametest.Services.Delta;
using Gametest.Services.Economy;
using Gametest.Services.NpcStrategy;
using Gametest.Services.Saving;
using Gametest.Services.Shuttles;
using Gametest.Services.Social;
using Gametest.Services.Structures;
using Npgsql;

namespace Gametest.ServiceHost;

/// <summary>The services of concept 16.2 the service host carries, the world excepted. The only file here that names a module.</summary>
public static class ServiceModules
{
    /// <summary>The modules with the economy's ledger in memory.</summary>
    public static IReadOnlyList<IServiceModule> All { get; } = Create(new MemoryLedgerStore());

    /// <summary>The ledger in PostgreSQL, made again empty, or in memory when there is no data source.</summary>
    public static async Task<ILedgerStore> OpenLedgerAsync(NpgsqlDataSource? dataSource, TextWriter log, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(log);
        ILedgerStore store = dataSource is null ? new MemoryLedgerStore() : await PostgresLedgerStore.ConnectAsync(dataSource, log, cancellationToken);
        await log.WriteLineAsync(dataSource is null ? "ledger: in memory" : "ledger: in PostgreSQL");
        return store;
    }

    /// <summary>The modules in the order of concept 16.2, the economy over the given ledger.</summary>
    public static IReadOnlyList<IServiceModule> Create(ILedgerStore ledger) =>
    [
        new NpcStrategyModule(),
        new EconomyModule(ledger),
        new ContractsModule(),
        new StructuresModule(),
        new DeltaModule(),
        new SocialModule(),
        new SavingModule(),
        new AccountsModule(),
        new ShuttlesModule(),
    ];
}
