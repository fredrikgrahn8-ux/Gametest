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

namespace Gametest.ServiceHost;

/// <summary>The services of concept 16.2 the service host carries, the world excepted. The only file here that names a module.</summary>
public static class ServiceModules
{
    public static IReadOnlyList<IServiceModule> All { get; } =
    [
        new NpcStrategyModule(),
        new EconomyModule(),
        new ContractsModule(),
        new StructuresModule(),
        new DeltaModule(),
        new SocialModule(),
        new SavingModule(),
        new AccountsModule(),
        new ShuttlesModule(),
    ];
}
