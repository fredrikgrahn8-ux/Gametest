using Gametest.Logic;
using Gametest.Rules.Protocol;
using WireProtocol = Gametest.Rules.Protocol.Protocol;

namespace Gametest.Rules.Tests.Protocol;

public class SavingCodecTests
{
    private static HandOver Hand(int id, int[]? carried = null) =>
        new(id, new State(1, 2, 3), 4, Carried: carried);

    private static SavedPlayer Player(int id, int level = 0) => new(Hand(id), level, -1, 0);

    [Fact]
    public void ASaveRequestRoundTrips()
    {
        var player = new SavedPlayer(Hand(7, [3, 18]), 0, -1, 0);
        var request = new SaveRequest(1, 7, 1025, [player]);

        var decoded = Codec.DecodeInternal<SaveRequest>(Codec.EncodeInternal(request));

        Assert.Equal(1, decoded.Server);
        Assert.Equal(7, decoded.Fence);
        Assert.Equal(1025u, decoded.Turn);
        Assert.Equal(player, Assert.Single(decoded.Players));
    }

    [Fact]
    public void ALoadReplyRoundTripsWithTurnAndFence()
    {
        var player = new SavedPlayer(Hand(7, [3, 18]), 1, 2, 3, 1025, 7);
        var reply = new LoadReply(2, [player]);

        var decoded = Codec.DecodeInternal<LoadReply>(Codec.EncodeInternal(reply));

        var back = Assert.Single(decoded.Players);
        Assert.Equal(1025u, back.Turn);
        Assert.Equal(7, back.Fence);
        Assert.Equal(player, back);
    }

    [Fact]
    public void ASaveRequestWithServerZeroIsNotValid() =>
        Assert.False(new SaveRequest(0, 7, 1, [Player(1)]).IsValid());

    [Fact]
    public void ASaveRequestWithTwoPlayersOfOneIdIsNotValid() =>
        Assert.False(new SaveRequest(1, 7, 1, [Player(7), Player(7)]).IsValid());

    [Theory]
    [InlineData(-2)]
    [InlineData(4)]
    public void ASaveRequestWithAnImpossibleCellLevelIsNotValid(int level) =>
        Assert.False(new SaveRequest(1, 7, 1, [Player(7, level)]).IsValid());

    [Fact]
    public void ASaveRequestWithoutPlayersArrayIsNotValid() =>
        Assert.False(new SaveRequest(1, 7, 1, null!).IsValid());

    [Fact]
    public void ASaneSaveRequestIsValid() =>
        Assert.True(new SaveRequest(1, 0, 1, [Player(7, -1), Player(8, 3)]).IsValid());

    [Fact]
    public void ALoadRequestOfServerZeroIsNotValid()
    {
        Assert.False(new LoadRequest(0).IsValid());
        Assert.True(new LoadRequest(1).IsValid());
    }

    [Fact]
    public void ASaveReplyWithANegativeCountIsNotValid()
    {
        Assert.False(new SaveReply(1025, -1, 0).IsValid());
        Assert.False(new SaveReply(1025, 0, -1).IsValid());
        Assert.True(new SaveReply(1025, 0, 0).IsValid());
    }

    [Fact]
    public void ASaveReplyRoundTripsWithFenced()
    {
        var reply = new SaveReply(1025, 0, 0, true);
        var back = Codec.DecodeInternal<SaveReply>(Codec.EncodeInternal(reply));
        Assert.True(back.Fenced);
        Assert.Equal(reply, back);
    }

    [Fact]
    public void ASaveReplyFromBeforeIsNotFenced()
    {
        var old = MessagePack.MessagePackSerializer.Serialize(new object[] { 1025u, 2, 1 });
        var back = Codec.DecodeInternal<SaveReply>(old);
        Assert.False(back.Fenced);
        Assert.Equal((2, 1), (back.Saved, back.Kept));
    }

    [Fact]
    public void ALoadReplyIsValidOnlyWithValidPlayers()
    {
        Assert.False(new LoadReply(1, null!).IsValid());
        Assert.False(new LoadReply(1, [Player(7, 9)]).IsValid());
        Assert.True(new LoadReply(1, [Player(7)]).IsValid());
    }

    [Fact]
    public void TheSavingSubjectsAreNamed()
    {
        Assert.Equal("service.saving.save", Subjects.SavingSave);
        Assert.Equal("service.saving.load", Subjects.SavingLoad);
    }

    [Fact]
    public void TheProtocolVersionIsStillSeventeen() => Assert.Equal(17, WireProtocol.Version);
}
