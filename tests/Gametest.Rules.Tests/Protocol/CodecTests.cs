using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules.Tests.Protocol;

public class CodecTests
{
    private static readonly IMessage[] AllMessages =
    [
        new PlayerState(7, new State(-250, 0, 17999)),
        new Welcome(3, 42, new State(350, 0, -250), "0123456789abcdef"),
        new WorldState(9, [new Other(1, new State(1, 2, 3)), new Other(2, new State(-4, -5, -6))]),
        new PlayerLeft(2),
    ];

    public static TheoryData<int> Messages => [.. Enumerable.Range(0, AllMessages.Length)];

    [Theory]
    [MemberData(nameof(Messages))]
    public void EachMessageSurvivesARoundTrip(int index)
    {
        var message = AllMessages[index];
        var decoded = Codec.Decode(Codec.Encode(message));

        Assert.IsType(message.GetType(), decoded);
        if (message is WorldState expected)
        {
            var actual = Assert.IsType<WorldState>(decoded);
            Assert.Equal(expected.Turn, actual.Turn);
            Assert.Equal(expected.Others, actual.Others);
        }
        else
        {
            Assert.Equal(message, decoded);
        }
    }

    [Fact]
    public void APlayerStateIsAtMostTwentyFourBytes() =>
        Assert.True(Codec.Encode(new PlayerState(123456, new State(-250000, 250000, 17999))).Length <= 24);

    [Fact]
    public void GarbageIsRefused() =>
        Assert.ThrowsAny<MessagePackSerializationException>(() => Codec.Decode(new byte[] { 0xC1, 0x00 }));

    [Fact]
    public void ADiscoveryReplySurvivesARoundTrip()
    {
        var withPr = new DiscoveryReply(Gametest.Rules.Protocol.Protocol.Version, "abc123", 17);
        var local = new DiscoveryReply(1, "", null);

        Assert.Equal(withPr, Codec.DecodeReply(Codec.EncodeReply(withPr)));
        Assert.Equal(local, Codec.DecodeReply(Codec.EncodeReply(local)));
    }
}
