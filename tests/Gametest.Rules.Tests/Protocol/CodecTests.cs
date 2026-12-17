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

    [Fact]
    public void TestInfoRoundTrips()
    {
        var borders = new[] { new BorderSegment(0, -1_000_000, 0, -800_000), new BorderSegment(0, -800_000, 0, -600_000) };

        var decoded = Assert.IsType<TestInfo>(Codec.Decode(Codec.Encode(new TestInfo(2, borders))));

        Assert.Equal(2, decoded.CellServer);
        Assert.Equal(borders, decoded.Borders);
    }

    [Theory]
    [InlineData(5u)]
    [InlineData(null)]
    public void HandOverRoundTrips(uint? lastTurn)
    {
        var handOver = new HandOver(3, new State(-250, 10, 9000), lastTurn);

        Assert.Equal(handOver, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver)));
    }

    [Fact]
    public void TheOtherInternalMessagesRoundTrip()
    {
        Assert.Equal(new JoinRequest(4), Codec.DecodeInternal<JoinRequest>(Codec.EncodeInternal(new JoinRequest(4))));
        var reply = new JoinReply(2, new State(500, 0, -9000));
        Assert.Equal(reply, Codec.DecodeInternal<JoinReply>(Codec.EncodeInternal(reply)));
        Assert.IsType<AssignmentRequest>(Codec.DecodeInternal<AssignmentRequest>(Codec.EncodeInternal(new AssignmentRequest())));
        var assignment = new AssignmentReply("""{ "name": "x" }""");
        Assert.Equal(assignment, Codec.DecodeInternal<AssignmentReply>(Codec.EncodeInternal(assignment)));
        Assert.Equal(new Route(4, 2), Codec.DecodeInternal<Route>(Codec.EncodeInternal(new Route(4, 2))));

        var players = new[] { new Other(1, new State(1, 2, 3)), new Other(2, new State(4, 5, 6)) };
        var shadows = Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, players)));
        Assert.Equal(1, shadows.FromServer);
        Assert.Equal(players, shadows.Players);
    }

    [Fact]
    public void InternalGarbageAndNilAreRefused()
    {
        Assert.ThrowsAny<MessagePackSerializationException>(() => Codec.DecodeInternal<HandOver>([0xC1, 0x00]));
        Assert.Throws<MessagePackSerializationException>(() => Codec.DecodeInternal<HandOver>([0xC0]));
    }

    [Fact]
    public void AnotherInternalMessageIsNotAHandOver()
    {
        Assert.ThrowsAny<MessagePackSerializationException>(() => Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(new JoinRequest(4))));
        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(new JoinRequest(4))));
    }

    public static TheoryData<byte[]> MalformedShadows =>
    [
        MessagePackSerializer.Serialize(new object?[] { 1, new object?[] { null } }),
        Codec.EncodeInternal(new ShadowCopies(0, [])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(0, new State(1, 2, 3))])),
    ];

    [Theory]
    [MemberData(nameof(MalformedShadows))]
    public void MalformedShadowsAreRefused(byte[] bytes)
    {
        Assert.Null(Codec.TryDecodeInternal<ShadowCopies>(bytes));
        Assert.ThrowsAny<MessagePackSerializationException>(() => Codec.DecodeInternal<ShadowCopies>(bytes));
    }

    [Fact]
    public void AHandOverOfPlayerZeroIsRefused() =>
        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(new HandOver(0, new State(1, 2, 3), null))));

    [Fact]
    public void ARouteToServerZeroIsRefused() =>
        Assert.Null(Codec.TryDecodeInternal<Route>(Codec.EncodeInternal(new Route(3, 0))));

    [Fact]
    public void AWellFormedInternalMessageIsTaken() =>
        Assert.Equal(new Route(3, 2), Codec.TryDecodeInternal<Route>(Codec.EncodeInternal(new Route(3, 2))));

    [Fact]
    public void AJoinRequestForPlayerZeroIsRefused() =>
        Assert.Null(Codec.TryDecodeInternal<JoinRequest>(Codec.EncodeInternal(new JoinRequest(0))));
}
