using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Protocol;

public class SubjectsTests
{
    private static readonly string[] All = [Subjects.Joined, Subjects.Left, Subjects.State, Subjects.ToPlayer];

    [Fact]
    public void TheFourNamesAreDistinct() => Assert.Equal(4, All.Distinct().Count());

    [Fact]
    public void TheCellSubjectsStartWithCell1AndTheGatewaySubjectWithGateway()
    {
        Assert.All([Subjects.Joined, Subjects.Left, Subjects.State], s => Assert.StartsWith("cell.1.", s, StringComparison.Ordinal));
        Assert.StartsWith("gateway.", Subjects.ToPlayer, StringComparison.Ordinal);
    }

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
