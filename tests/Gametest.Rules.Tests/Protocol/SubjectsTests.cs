using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Protocol;

public class SubjectsTests
{
    [Theory]
    [InlineData(1, "joined", "cell.1.joined")]
    [InlineData(2, "left", "cell.2.left")]
    [InlineData(1, "state", "cell.1.state")]
    [InlineData(2, "handover", "cell.2.handover")]
    [InlineData(1, "shadows", "cell.1.shadows")]
    [InlineData(2, "back", "cell.2.back")]
    public void ACellSubjectNamesTheServerAndTheKind(int server, string kind, string expected) =>
        Assert.Equal(expected, Subjects.Cell(server, kind));

    [Fact]
    public void TheWorldMapSubjectIsNamed() => Assert.Equal("world.map", Subjects.WorldMap);

    [Fact]
    public void TheThingsAnswersListenOutsideTheInboxPrefix()
    {
        var wildcard = Subjects.ThingsAnswers("abc123");

        Assert.False(wildcard.StartsWith("_INBOX", StringComparison.Ordinal));
        Assert.EndsWith(".>", wildcard);
        Assert.Contains("abc123", wildcard);
        Assert.NotEqual(wildcard, Subjects.ThingsAnswers("def456"));
    }

    [Fact]
    public void TheSiloAnswersListenOutsideTheInboxPrefixAndApartFromTheThings()
    {
        var wildcard = Subjects.SiloAnswers("abc123");

        Assert.False(wildcard.StartsWith("_INBOX", StringComparison.Ordinal));
        Assert.EndsWith(".>", wildcard);
        Assert.Contains("abc123", wildcard);
        Assert.NotEqual(wildcard, Subjects.SiloAnswers("def456"));
        Assert.NotEqual(wildcard, Subjects.ThingsAnswers("abc123"));
        Assert.Throws<ArgumentException>(() => Subjects.SiloAnswers(""));
    }

    [Fact]
    public void ThePlayersAnswersListenOutsideTheInboxPrefixAndApartFromTheOthers()
    {
        var wildcard = Subjects.PlayersAnswers("abc123");

        Assert.False(wildcard.StartsWith("_INBOX", StringComparison.Ordinal));
        Assert.EndsWith(".abc123.>", wildcard);
        Assert.NotEqual(wildcard, Subjects.SiloAnswers("abc123"));
        Assert.NotEqual(wildcard, Subjects.ThingsAnswers("abc123"));
        Assert.Throws<ArgumentException>(() => Subjects.PlayersAnswers(""));
    }

    [Fact]
    public void ATurnAfterTheThingsPrefixParsesBackToTheTurn()
    {
        var wildcard = Subjects.ThingsAnswers("abc123");
        var prefix = wildcard[..^1];

        var ok = uint.TryParse((prefix + "17").AsSpan(prefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var turn);

        Assert.True(ok);
        Assert.Equal(17u, turn);
    }

    [Fact]
    public void AnUnknownKindIsRefused() =>
        Assert.Throws<ArgumentException>(() => Subjects.Cell(1, "welcome"));

    [Fact]
    public void TheFixedNamesAreDistinctAndOutsideTheCells()
    {
        string[] all = [Subjects.WorldJoin, Subjects.WorldLeft, Subjects.WorldAssignment, Subjects.GatewayRoute, Subjects.ToPlayer];

        Assert.Equal(all.Length, all.Distinct().Count());
        Assert.Equal(["world.join", "world.left", "world.assignment", "gateway.route", "gateway.to-player"], all);
    }

    [Fact]
    public void ServiceHelloIsServiceNameHello() =>
        Assert.Equal("service.npc-strategy.hello", Subjects.ServiceHello("npc-strategy"));

    [Theory]
    [InlineData("")]
    [InlineData("Economy")]
    [InlineData("a.b")]
    [InlineData("a*")]
    public void AServiceNameOfAnythingButLowerCaseLettersAndHyphensIsRefused(string name) =>
        Assert.Throws<ArgumentException>(() => Subjects.ServiceHello(name));

    [Theory]
    [InlineData(1, true)]
    [InlineData(40000, false)]
    public void AnEnvelopeSurvivesARoundTrip(int playerId, bool reliable)
    {
        var payload = Codec.Encode(new PlayerLeft(3));

        var decoded = Codec.DecodeEnvelope(Codec.EncodeEnvelope(new Envelope(playerId, reliable, payload)));

        Assert.Equal(playerId, decoded.PlayerId);
        Assert.Equal(reliable, decoded.Reliable);
        Assert.Equal(payload, decoded.Payload);
    }

    // Which window it is for, and that the body is gone.
    [Fact]
    public void AnEnvelopeCarriesTheWindowAndThatTheBodyIsGone()
    {
        var decoded = Codec.DecodeEnvelope(Codec.EncodeEnvelope(new Envelope(5, true, [], 2, 9, 3, true)));

        Assert.Equal((3, true), (decoded.Window, decoded.Gone));
        Assert.Equal((0, false), (new Envelope(5, true, []).Window, new Envelope(5, true, []).Gone));
    }

    [Fact]
    public void AnEnvelopeWithAnEmptyPayloadSurvivesARoundTrip()
    {
        var decoded = Codec.DecodeEnvelope(Codec.EncodeEnvelope(new Envelope(5, true, [])));

        Assert.Equal(5, decoded.PlayerId);
        Assert.Empty(decoded.Payload);
    }

    [Fact]
    public void ALoneNilByteIsRefusedByEveryDecoder()
    {
        byte[] nil = [0xC0];

        Assert.Throws<MessagePack.MessagePackSerializationException>(() => Codec.Decode(nil));
        Assert.Throws<MessagePack.MessagePackSerializationException>(() => Codec.DecodeReply(nil));
        Assert.Throws<MessagePack.MessagePackSerializationException>(() => Codec.DecodeEnvelope(nil));
    }
}
