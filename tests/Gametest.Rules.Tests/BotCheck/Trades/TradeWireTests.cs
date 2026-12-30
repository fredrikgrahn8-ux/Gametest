using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// A bot with a trade sends eight messages and no other, and there is no way past that.
public partial class TradeWireTests
{
    private static readonly IMessage[] TheEight =
    [
        new PlayerState(1, new(0, 0, 0)), new TakeOrder(), new DeliverOre(2), new SellOre(), new MoveLocker(3, true), new PlaceThing(3, 1), new UseAbility(3, 1),
        new BesidePress((byte)BesideDo.Out, (byte)BesideKind.Silo, 0, 0, 500),
    ];

    [Fact]
    public void TheEightAreSentEachItsOwnWayAndCounted()
    {
        List<IMessage> unreliable = [];
        List<IMessage> reliable = [];
        var wire = new TradeWire(unreliable.Add, reliable.Add);

        foreach (var message in TheEight)
        {
            wire.Post(message);
        }

        Assert.Equal([TheEight[0]], unreliable);
        Assert.Equal(TheEight[1..], reliable);
        Assert.Equal(TheEight.Sum(m => (long)Codec.Encode(m).Length), wire.BytesSent);
    }

    // Every message there is, also one that is made tomorrow.
    [Fact]
    public void NoOtherMessageOfTheProtocolGoesOut()
    {
        var others = typeof(IMessage).Assembly.GetTypes()
            .Where(t => typeof(IMessage).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false })
            .Except(TheEight.Select(m => m.GetType())).ToList();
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

    // Of what stands beside the bag it opens the silo and takes ore out of it, and nothing more.
    [Theory]
    [InlineData(BesideDo.Open, 0, true)]
    [InlineData(BesideDo.Out, 0, true)]
    [InlineData(BesideDo.In, 0, false)]
    [InlineData(BesideDo.Close, 0, false)]
    [InlineData(BesideDo.Out, 3, false)]
    [InlineData(BesideDo.In, 3, false)]
    [InlineData(BesideDo.Open, 3, false)]
    public void OfTheBoxOnlyOpenAndOreOutGoOut(BesideDo what, int thing, bool goes)
    {
        List<IMessage> sent = [];
        var wire = new TradeWire(sent.Add, sent.Add);
        var press = new BesidePress((byte)what, (byte)BesideKind.Silo, 0, thing, 500);

        if (goes)
        {
            wire.Post(press);
            Assert.Equal([press], sent);
            return;
        }

        var told = Assert.Throws<InvalidOperationException>(() => wire.Post(press));
        Assert.Contains(nameof(BesidePress), told.Message, StringComparison.Ordinal);
        Assert.Equal((0, 0L), (sent.Count, wire.BytesSent));
    }

    // None of the eight can be made into another by inheriting it.
    [Fact]
    public void TheEightAreSealed() => Assert.All(TheEight, m => Assert.True(m.GetType().IsSealed, m.GetType().Name));

    // The program itself is glue without tests, so its text is read, all of it. Where it plays a trade it has one connection a bot,
    // and all that is done with it stands here: it is given to the wire, hears, connects, polls, is closed, and tells how many bytes
    // it sent. What is left of the text when that is taken away does not know of it.
    [Fact]
    public void TheProgramSendsForATradeOnlyByTheWire()
    {
        var program = WithoutComments(ClientProject.RepoFile("src", "Gametest.Bot", "Program.cs"));
        var parts = program.Split("static async Task<int> PlayATradeAsync(");
        Assert.Equal(2, parts.Length);
        var (before, trade) = (parts[0], parts[1]);
        string[] uses =
        [
            "List<(TradeSeat Seat, TradeWire Wire, Connection Connection)>()", "var connection = new Connection(address, []);",
            "new TradeWire(state => connection.Send(state), connection.SendReliable)", "seats.Add((seat, wire, connection));",
            "connection.Received += message => seat.Take(message, started + clock.Elapsed);", "connection.Refused += seat.Refuse;",
            "connection.Lost += seat.Lose;", "connection.Connect();", "s.Connection.Poll()", "s.Connection.Dispose()",
            "foreach (var (_, wire, connection) in seats)", "if (connection.BytesSent != wire.BytesSent)", "{connection.BytesSent} bytes went out",
        ];

        Assert.All(uses, use => Assert.Equal(1, trade.Split(use).Length - 1));
        var rest = uses.Aggregate(trade, (text, use) => text.Replace(use, string.Empty, StringComparison.Ordinal));
        Assert.DoesNotContain("connection", rest, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(@"\bSend|\bPost\b|s\.Wire\b", rest);

        // Before it stand the walking bots, whose connections send two things. The trade has left by then, with nothing but what it is told.
        Assert.Equal(["return await PlayATradeAsync(options, address, stop.Token);"], LinesThatPlayATrade().Matches(before).Select(m => m.Value.Trim()));
        Assert.True(before.IndexOf("PlayATradeAsync(", StringComparison.Ordinal) < before.IndexOf("new Connection(", StringComparison.Ordinal));
        Assert.Equal(["connection.Send(state)", "connection.SendReliable(action)"], SendingCalls().Matches(before).Select(m => m.Value));
        Assert.Equal(2, WordsThatSend().Count(before));
        Assert.Equal(1, NewConnections().Count(before));

        // Nor is there any other way out to the net, or round what is read here.
        Assert.DoesNotMatch(@"/\*|LiteNetLib|NetManager|Sockets|UdpClient|TcpClient|HttpClient|Reflection|dynamic|unsafe|DllImport|LibraryImport|Process\.|Codec|MessagePack", program);
    }

    // It has nothing to reach the ledger, NATS or a cell server with: the rules, the client's own network code, and LiteNetLib for that.
    [Fact]
    public void TheProgramHasNoOtherWayToTheServers()
    {
        var project = ClientProject.RepoFile("src", "Gametest.Bot", "Gametest.Bot.csproj");

        Assert.Equal(
            ["LiteNetLib", @"..\Gametest.Rules\Gametest.Rules.csproj", @"..\..\client\Net\Connection.cs", @"..\..\client\Net\Discovery.cs"],
            Included().Matches(project).Select(m => m.Groups[1].Value));
        Assert.DoesNotContain(
            typeof(TradeWire).Assembly.GetReferencedAssemblies(),
            a => a.Name!.StartsWith("Npgsql", StringComparison.Ordinal) || a.Name.StartsWith("NATS", StringComparison.Ordinal) || a.Name.StartsWith("LiteNetLib", StringComparison.Ordinal));
    }

    private static string WithoutComments(string code) => CommentLines().Replace(code, string.Empty);

    [GeneratedRegex(@".*PlayATradeAsync.*")]
    private static partial Regex LinesThatPlayATrade();

    [GeneratedRegex(@"\w+\.Send\w*\([^)]*\)")]
    private static partial Regex SendingCalls();

    [GeneratedRegex(@"\bSend")]
    private static partial Regex WordsThatSend();

    [GeneratedRegex(@"new Connection\(")]
    private static partial Regex NewConnections();

    [GeneratedRegex("Include=\"([^\"]*)\"")]
    private static partial Regex Included();

    [GeneratedRegex(@"^\s*//.*$", RegexOptions.Multiline)]
    private static partial Regex CommentLines();
}
