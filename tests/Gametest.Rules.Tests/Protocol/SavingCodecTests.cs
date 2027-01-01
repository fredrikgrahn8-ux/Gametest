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
    public void ASaveRequestAndALoadReplyKeepTheFight()
    {
        var player = new SavedPlayer(Hand(7) with { Fight = new(2_395, 140, 5_000, 1_020, 1_025, 1_026, 1_060, 9, [1_030, 1_070, 1_500], 8, 7_500) }, 0, -1, 0);

        Assert.Equal(player, Assert.Single(Codec.DecodeInternal<SaveRequest>(Codec.EncodeInternal(new SaveRequest(1, 7, 1025, [player]))).Players));
        Assert.Equal(player, Assert.Single(Codec.DecodeInternal<LoadReply>(Codec.EncodeInternal(new LoadReply(1, [player]))).Players));

        // One that is none is refused before it is kept: a row that cannot be read would be the player's last.
        var wrong = player with { Player = player.Player with { Fight = player.Player.Fight! with { Heat = 10_001 } } };
        Assert.False(new SaveRequest(1, 7, 1025, [wrong]).IsValid());
        Assert.False(new LoadReply(1, [wrong]).IsValid());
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

    private static SavedSilo Fine() => new([0, 1], 1000, 0, 100, 0, true, 0, [], [], []);

    [Fact]
    public void ASaveRequestWithTheSiloRoundTrips()
    {
        var silo = Fine();
        var request = new SaveRequest(1, 7, 1025, [Player(7)], silo);

        var decoded = Codec.DecodeInternal<SaveRequest>(Codec.EncodeInternal(request));

        Assert.NotNull(decoded.Silo);
        Assert.Equal(silo.Done, decoded.Silo.Done);
        Assert.Equal((1000, 0, 100, 0, true, (byte)0), (decoded.Silo.Ore, decoded.Silo.LockNow, decoded.Silo.LockMax, decoded.Silo.LockLowered, decoded.Silo.LockBroke, decoded.Silo.RepairDone));
        Assert.Empty(decoded.Silo.Holders);
        Assert.True(decoded.IsValid());

        var held = new SavedSilo([0, 1, 2, 3], 400, 0, 80, 20, true, 3, [4, 9], [300, 300], [true, false]);
        var reply = Codec.DecodeInternal<LoadReply>(Codec.EncodeInternal(new LoadReply(2, [Player(7)], held)));
        Assert.Equal(held.Holders, reply.Silo!.Holders);
        Assert.Equal(held.HeldOre, reply.Silo.HeldOre);
        Assert.Equal(held.OneAnchor, reply.Silo.OneAnchor);
        Assert.Equal((byte)3, reply.Silo.RepairDone);
        Assert.True(reply.IsValid());
    }

    [Fact]
    public void AnOlderSaveRequestAndLoadReplyReadNoSilo()
    {
        var oldRequest = MessagePack.MessagePackSerializer.Serialize(new object[] { 1, 7L, 1025u, Array.Empty<object>() });
        var request = Codec.DecodeInternal<SaveRequest>(oldRequest);
        Assert.Null(request.Silo);
        Assert.True(request.IsValid());

        var oldReply = MessagePack.MessagePackSerializer.Serialize(new object[] { 2, Array.Empty<object>() });
        var reply = Codec.DecodeInternal<LoadReply>(oldReply);
        Assert.Null(reply.Silo);
        Assert.True(reply.IsValid());
    }

    [Fact]
    public void ASavedSiloThatFitsIsValid()
    {
        Assert.True(Fine().IsValid());
        Assert.True(new SavedSilo([], 1000, 70, 100, 0, false, 0, [], [], []).IsValid());
        Assert.True(new SavedSilo([0, 1, 2, 3], 0, 0, 100, 0, true, 3, [4, 9], [500, 500], [true, false]).IsValid());
    }

    [Fact]
    public void ASavedSiloThatDoesNotFitIsNotValid()
    {
        var all = new byte[] { 0, 1, 2, 3 };
        Assert.False((Fine() with { Done = [1] }).IsValid());
        Assert.False((Fine() with { Done = [0, 0] }).IsValid());
        Assert.False((Fine() with { Done = [4] }).IsValid());
        Assert.False((Fine() with { Ore = 1001 }).IsValid());
        Assert.False((Fine() with { Ore = -1 }).IsValid());
        Assert.False((Fine() with { LockNow = 81, LockMax = 80 }).IsValid());
        Assert.False((Fine() with { LockNow = -1 }).IsValid());
        Assert.False((Fine() with { LockMax = 101 }).IsValid());
        Assert.False((Fine() with { LockLowered = -10 }).IsValid());
        Assert.False((Fine() with { Done = all, LockBroke = false, RepairDone = 1 }).IsValid());
        Assert.False((Fine() with { RepairDone = 1 }).IsValid());
        Assert.False((Fine() with { Done = all, RepairDone = 4 }).IsValid());
        Assert.False((Fine() with { Holders = [1, 1], HeldOre = [5, 5], OneAnchor = [false, false] }).IsValid());
        Assert.False((Fine() with { Holders = [1, 2], HeldOre = [5], OneAnchor = [false, false] }).IsValid());
        Assert.False((Fine() with { Holders = [1, 2], HeldOre = [5, 5], OneAnchor = [false] }).IsValid());
        Assert.False((Fine() with { Holders = [1], HeldOre = [0], OneAnchor = [false] }).IsValid());
        Assert.False((Fine() with { Holders = [0], HeldOre = [5], OneAnchor = [false] }).IsValid());
        Assert.False((Fine() with { Done = null! }).IsValid());
        Assert.False((Fine() with { Holders = null! }).IsValid());
        Assert.False((Fine() with { HeldOre = null! }).IsValid());
        Assert.False((Fine() with { OneAnchor = null! }).IsValid());
    }

    [Fact]
    public void ASaveRequestIsValidWhateverItsSilo()
    {
        var bad = Fine() with { Ore = 1001 };
        Assert.True(new SaveRequest(1, 7, 1, [Player(7)], bad).IsValid());
        Assert.False(new SaveRequest(0, 7, 1, [Player(7)], Fine()).IsValid());
    }

    [Fact]
    public void TheProtocolVersionIsFiftyThree() => Assert.Equal(53, WireProtocol.Version);

    [Fact]
    public void AnInvalidSiloKeepsTheRepliesPlayersAndDoesNotFit()
    {
        var bad = Fine() with { Ore = -1 };
        Assert.False(bad.IsValid());
        var reply = new LoadReply(1, [Player(7)], bad);

        Assert.True(reply.IsValid());
        var cell = new Cell { Silo = true };
        Assert.Equal(1, cell.TakeSave(reply.Players));
        Assert.Equal(SiloTake.DoesNotFit, cell.TryTakeSiloSave(reply.Silo!));
    }

    [Fact]
    public void ALoadThingRequestAndReplyRoundTrip()
    {
        var request = Codec.DecodeInternal<LoadThingRequest>(Codec.EncodeInternal(new LoadThingRequest(1_000_000)));
        var reply = Codec.DecodeInternal<LoadThingReply>(Codec.EncodeInternal(new LoadThingReply(1_000_000, 2, Fine())));
        var none = Codec.DecodeInternal<LoadThingReply>(Codec.EncodeInternal(new LoadThingReply(1_000_000, 0)));

        Assert.Equal(1_000_000, request.ThingId);
        Assert.Equal((1_000_000, 2), (reply.ThingId, reply.Server));
        Assert.Equal(Fine().Done, reply.Silo!.Done);
        Assert.Equal(1000, reply.Silo.Ore);
        Assert.Null(none.Silo);
        Assert.Equal(0, none.Server);
    }

    [Fact]
    public void ALoadThingMessageIsValidOnlyWithAThingAndAServer()
    {
        Assert.False(new LoadThingRequest(0).IsValid());
        Assert.True(new LoadThingRequest(1).IsValid());
        Assert.False(new LoadThingReply(0, 0).IsValid());
        Assert.False(new LoadThingReply(1, -1).IsValid());
        Assert.True(new LoadThingReply(1, 0).IsValid());
        Assert.True(new LoadThingReply(1, 2, Fine() with { Ore = -1 }).IsValid());
    }

    [Fact]
    public void TheLoadThingSubjectIsNamed() => Assert.Equal("service.saving.loadthing", Subjects.SavingLoadThing);

    private static KnownPerson Person(int id, int hashLength = 32) => new([.. Enumerable.Range(id, hashLength).Select(i => (byte)i)], id);

    [Fact]
    public void AKnownPersonAndItsAnswerRoundTrip()
    {
        var person = Codec.DecodeInternal<KnownPerson>(Codec.EncodeInternal(Person(7)));
        var reply = Codec.DecodeInternal<RememberReply>(Codec.EncodeInternal(new RememberReply(7, true)));

        Assert.Equal(Person(7).KeyHash, person.KeyHash);
        Assert.Equal(7, person.PlayerId);
        Assert.Equal(new RememberReply(7, true), reply);
    }

    [Fact]
    public void APersonsRequestAndReplyRoundTrip()
    {
        Assert.Equal(new PersonsRequest(), Codec.DecodeInternal<PersonsRequest>(Codec.EncodeInternal(new PersonsRequest())));
        var reply = Codec.DecodeInternal<PersonsReply>(Codec.EncodeInternal(new PersonsReply([Person(1), Person(2)], 4)));

        Assert.Equal(4, reply.HighestPlayer);
        Assert.Equal([1, 2], reply.Persons.Select(p => p.PlayerId));
        Assert.Equal(Person(2).KeyHash, reply.Persons[1].KeyHash);
    }

    [Fact]
    public void ALoadPlayersRequestAndReplyRoundTrip()
    {
        var player = new SavedPlayer(Hand(7, [3, 18]), 1, 2, 3, 1025, 7);
        var request = Codec.DecodeInternal<LoadPlayersRequest>(Codec.EncodeInternal(new LoadPlayersRequest([7, 9])));
        var reply = Codec.DecodeInternal<LoadPlayersReply>(Codec.EncodeInternal(new LoadPlayersReply([7, 9], [player])));

        Assert.Equal([7, 9], request.PlayerIds);
        Assert.Equal([7, 9], reply.Asked);
        Assert.Equal(player, Assert.Single(reply.Players));
    }

    [Fact]
    public void AKnownPersonIsValidOnlyWithAWholeHashAndAPlayer()
    {
        Assert.True(Person(1).IsValid());
        Assert.False(Person(1, 31).IsValid());
        Assert.False(Person(1, 33).IsValid());
        Assert.False(Person(0).IsValid());
        Assert.False(new KnownPerson(null!, 1).IsValid());
        Assert.Null(Codec.TryDecodeInternal<KnownPerson>(Codec.EncodeInternal(Person(1, 31))));
    }

    [Fact]
    public void APersonsReplyIsValidOnlyWithValidPersonsUpToTheHighest()
    {
        Assert.True(new PersonsReply([], 0).IsValid());
        Assert.True(new PersonsReply([Person(2)], 2).IsValid());
        Assert.False(new PersonsReply([Person(2)], 1).IsValid());
        Assert.False(new PersonsReply([Person(2, 31)], 2).IsValid());
        Assert.False(new PersonsReply(null!, 0).IsValid());
        Assert.False(new PersonsReply([], -1).IsValid());
        Assert.False(new RememberReply(0, true).IsValid());
    }

    [Fact]
    public void ALoadPlayersMessageIsValidOnlyWithPlayersNumbersAndPlayers()
    {
        Assert.True(new LoadPlayersRequest([]).IsValid());
        Assert.False(new LoadPlayersRequest([1, 0]).IsValid());
        Assert.False(new LoadPlayersRequest(null!).IsValid());
        Assert.True(new LoadPlayersReply([], [Player(7)]).IsValid());
        Assert.False(new LoadPlayersReply(null!, []).IsValid());
        Assert.False(new LoadPlayersReply([], null!).IsValid());
        Assert.False(new LoadPlayersReply([], [Player(7, 9)]).IsValid());
    }

    [Fact]
    public void ThePersonsSubjectsAreNamed()
    {
        Assert.Equal("service.saving.persons", Subjects.SavingPersons);
        Assert.Equal("service.saving.remember", Subjects.SavingRemember);
        Assert.Equal("service.saving.loadplayers", Subjects.SavingLoadPlayers);
    }
}
