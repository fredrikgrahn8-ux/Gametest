using Gametest.Rules.Ledger;
using Gametest.Rules.Saving;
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
    public static IReadOnlyList<IServiceModule> All { get; } = Create(new MemoryLedgerStore(), new MemorySaveStore());

    /// <summary>The ledger in PostgreSQL, kept from the last start, or in memory when there is no data source.</summary>
    public static async Task<ILedgerStore> OpenLedgerAsync(NpgsqlDataSource? dataSource, TextWriter log, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(log);
        if (dataSource is null)
        {
            await log.WriteLineAsync("ledger: in memory");
            return new MemoryLedgerStore();
        }

        var store = await PostgresLedgerStore.ConnectAsync(dataSource, log, cancellationToken);
        await log.WriteLineAsync($"ledger: in PostgreSQL, {store.KeptAtStart} transfers kept");
        return store;
    }

    /// <summary>The saved players in PostgreSQL, kept from the last start, or in memory when there is no data source.</summary>
    public static async Task<ISaveStore> OpenSavesAsync(NpgsqlDataSource? dataSource, TextWriter log, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(log);
        if (dataSource is null)
        {
            await log.WriteLineAsync("saving: in memory");
            return new MemorySaveStore();
        }

        var store = await PostgresSaveStore.ConnectAsync(dataSource, log, cancellationToken);
        await log.WriteLineAsync($"saving: in PostgreSQL, {store.KeptAtStart} players kept");
        return store;
    }

    /// <summary>
    /// The modules in the order of concept 16.2, the economy over the given ledger and the saving over the given store;
    /// both log their refusals of an old fencing number to the log.
    /// </summary>
    public static IReadOnlyList<IServiceModule> Create(ILedgerStore ledger, ISaveStore saves, TextWriter? log = null) =>
    [
        new NpcStrategyModule(),
        new EconomyModule(ledger, log),
        new ContractsModule(),
        new StructuresModule(),
        new DeltaModule(),
        new SocialModule(),
        new SavingModule(saves, log),
        new AccountsModule(),
        new ShuttlesModule(),
    ];
}
