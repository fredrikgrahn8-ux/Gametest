using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// A bot with a trade sends seven messages and no other, and there is no way past that.
public class TradeWireTests
{
    private static readonly IMessage[] TheSeven =
    [
        new PlayerState(1, new(0, 0, 0)), new TakeOrder(), new DeliverOre(2), new SellOre(), new MoveLocker(3, true), new PlaceThing(3, 1), new UseAbility(3, 1),
    ];

    [Fact]
    public void TheSevenAreSentEachItsOwnWayAndCounted()
    {
        List<IMessage> unreliable = [];
        List<IMessage> reliable = [];
        var wire = new TradeWire(unreliable.Add, reliable.Add);

        foreach (var message in TheSeven)
        {
            wire.Post(message);
        }

        Assert.Equal([TheSeven[0]], unreliable);
        Assert.Equal(TheSeven[1..], reliable);
        Assert.Equal(TheSeven.Sum(m => (long)Codec.Encode(m).Length), wire.BytesSent);
    }

    // Every message there is, also one that is made tomorrow.
    [Fact]
    public void NoOtherMessageOfTheProtocolGoesOut()
    {
        var others = typeof(IMessage).Assembly.GetTypes()
            .Where(t => typeof(IMessage).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false })
            .Except(TheSeven.Select(m => m.GetType())).ToList();
        Assert.True(others.Count > 20, $"only {others.Count} other messages were found");
        var sent = 0;
        var wire = new TradeWire(_ => sent++, _ => sent++);

        foreach (var other in others)
        {
            var told = Assert.Throws<InvalidOperationException>(() => wire.Post((IMessage)RuntimeHelpers.GetUninitializedObject(other)));
            Assert.Contains(other.Name, told.Message, StringComparison.Ordinal);
        }

        Assert.Equal((0, 0L), (sent, wire.BytesSent));
    }

    // None of the seven can be made into another by inheriting it.
    [Fact]
    public void TheSevenAreSealed() => Assert.All(TheSeven, m => Assert.True(m.GetType().IsSealed, m.GetType().Name));

    // The program itself is glue without tests, so its text is read: where it plays a trade it gives its connection to the wire
    // and sends nothing on it, it compares the bytes that went out with the wire's, and a lost connection is told to the seat.
    [Fact]
    public void TheProgramSendsForATradeOnlyByTheWire()
    {
        var program = WithoutComments(ClientProject.RepoFile("src", "Gametest.Bot", "Program.cs"));
        var parts = program.Split("static async Task<int> PlayATradeAsync(");
        Assert.Equal(2, parts.Length);
        var trade = parts[1];

        Assert.Equal(["new TradeWire(connection.Send, connection.SendReliable)"], Regex.Matches(trade, @"new TradeWire\([^)]*\)").Select(m => m.Value));
        Assert.Equal(2, Regex.Count(trade, @"\bSend"));
        Assert.Equal(1, Regex.Count(trade, @"\bnew Connection\("));
        Assert.DoesNotContain("LiteNetLib", program, StringComparison.Ordinal);
        Assert.DoesNotContain("Reflection", program, StringComparison.Ordinal);
        Assert.DoesNotContain("Codec", program, StringComparison.Ordinal);
        Assert.Contains("connection.BytesSent != wire.BytesSent", trade, StringComparison.Ordinal);
        Assert.Contains("connection.Lost += seat.Lose;", trade, StringComparison.Ordinal);
        Assert.Contains("connection.Refused += seat.Refuse;", trade, StringComparison.Ordinal);
        Assert.Equal(1, Regex.Count(trade, @"\.Connect\(\)"));

        // The trade leaves before the walking bots, whose connections send as they like, are made.
        Assert.True(parts[0].IndexOf("PlayATradeAsync(", StringComparison.Ordinal) < parts[0].IndexOf("new Connection(", StringComparison.Ordinal));
    }

    // It has nothing to reach the ledger, NATS or a cell server with: the rules, the client's own network code, and LiteNetLib for that.
    [Fact]
    public void TheProgramHasNoOtherWayToTheServers()
    {
        var project = ClientProject.RepoFile("src", "Gametest.Bot", "Gametest.Bot.csproj");

        Assert.Equal(
            ["LiteNetLib", @"..\Gametest.Rules\Gametest.Rules.csproj", @"..\..\client\Net\Connection.cs", @"..\..\client\Net\Discovery.cs"],
            Regex.Matches(project, "Include=\"([^\"]*)\"").Select(m => m.Groups[1].Value));
        Assert.DoesNotContain(
            typeof(TradeWire).Assembly.GetReferencedAssemblies(),
            a => a.Name!.StartsWith("Npgsql", StringComparison.Ordinal) || a.Name.StartsWith("NATS", StringComparison.Ordinal) || a.Name.StartsWith("LiteNetLib", StringComparison.Ordinal));
    }

    private static string WithoutComments(string code) => Regex.Replace(code, @"^\s*//.*$", string.Empty, RegexOptions.Multiline);
}
