using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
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
    public void TheSavingModuleAnswersSaveAndLoad() =>
        Assert.IsAssignableFrom<ISavingModule>(ServiceModules.All.Single(m => m.Name == "saving"));

    [Fact]
    public void EveryListedModuleAnswersHelloWithItsNameAndResponsibility()
    {
        var hello = Codec.EncodeInternal(new HelloRequest("test"));

        foreach (var module in ServiceModules.All)
        {
            var reply = Codec.DecodeInternal<HelloReply>(module.Answer(hello)!);
            Assert.Equal(new HelloReply(module.Name, module.Responsibility), reply);
        }
    }

    [Fact]
    public void EveryListedModuleHasASubjectOfItsOwn()
    {
        Assert.Equal(ServiceModules.All.Select(m => Subjects.ServiceHello(m.Name)), ServiceModules.All.Select(m => m.Subject));
        Assert.Equal(ServiceModules.All.Count, ServiceModules.All.Select(m => m.Subject).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task TheRollCallOverEveryListedModuleEndsWithTheExactLines()
    {
        var modules = ServiceModules.All;

        await RollCall.CallAsync(
            modules,
            (subject, request, _) => Task.FromResult(modules.Single(m => m.Subject == subject).Answer(request)),
            TimeSpan.FromMilliseconds(50),
            TimeSpan.FromSeconds(5),
            CancellationToken.None);

        Assert.Equal($"services listening: {Names}", RollCall.ListeningLine(modules));
        Assert.Equal($"every service answered: {Names}", RollCall.AnsweredLine(modules));
    }

    [Theory]
    [InlineData("garbage")]
    [InlineData("empty hello")]
    [InlineData("nothing")]
    public void ABadRequestGetsNoAnswer(string kind)
    {
        byte[] request = kind switch
        {
            "garbage" => [1, 2, 3],
            "empty hello" => Codec.EncodeInternal(new HelloRequest("")),
            _ => [],
        };

        Assert.All(ServiceModules.All, module => Assert.Null(module.Answer(request)));
    }
    [Fact]
    public void TheEconomyAndTheSavingEachKeepAFenceBookOfTheirOwn()
    {
        var modules = ServiceModules.Create(new Gametest.Rules.Ledger.MemoryLedgerStore(), new MemorySaveStore());

        var economy = Assert.IsAssignableFrom<IFenceKeeper>(modules.Single(m => m.Name == "economy"));
        var saving = Assert.IsAssignableFrom<IFenceKeeper>(modules.Single(m => m.Name == "saving"));

        Assert.Equal("ledger", economy.FenceName);
        Assert.Equal("saving", saving.FenceName);
        Assert.NotSame(economy.Fences, saving.Fences);
    }
}
