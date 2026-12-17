using Gametest.Rules.Services;
using Gametest.ServiceHost;

namespace Gametest.Rules.Tests.Services;

public class ServiceModulesTests
{
    private const string Names = "npc-strategy, economy, contracts, structures, delta, social, saving, accounts, shuttles";

    [Fact]
    public void TheNineServicesOf16Point2AreListedInOrder()
    {
        (string Name, string Responsibility)[] expected =
        [
            ("npc-strategy", "Factions, minor factions and NPC actors at large"),
            ("economy", "Every transfer of cells and goods, booked with source and sink"),
            ("contracts", "Contracts, orders, bonds, shops' stock and regional trade"),
            ("structures", "Harvesters, farms, factories, power plants and leases"),
            ("delta", "Everything players have changed in the world"),
            ("social", "Guilds and their book, groups, mail and conversations"),
            ("saving", "The only one that writes state and condition to storage"),
            ("accounts", "Login, one character per account, the neural registration"),
            ("shuttles", "Moves a character and containers between two planets"),
        ];

        Assert.Equal(expected, ServiceModules.All.Select(m => (m.Name, m.Responsibility)));
    }

    [Fact]
    public async Task EveryListedModuleAnswersThroughTheBus()
    {
        var log = new SafeLog();
        using var cancel = new CancellationTokenSource();
        var timing = new RollCallTiming(TimeSpan.FromMilliseconds(50), TimeSpan.FromSeconds(5));
        var run = new ServiceRunner(new MemoryMessageBus(), ServiceModules.All, log, timing).RunAsync(cancel.Token);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!log.ToString().Contains("every service answered", StringComparison.Ordinal) && !run.IsCompleted)
        {
            Assert.True(DateTime.UtcNow < deadline, "The roll call never ended.");
            await Task.Delay(10);
        }

        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        var lines = log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal([$"services listening: {Names}", $"every service answered: {Names}"], lines);
    }
}
