using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Sending;

public class OutboxTests
{
    private static readonly State Here = new(0, 0, 0);

    private static Other Someone(int id, byte suit = 100, byte yourLock = 0) =>
        new(id, new State(id * 100, id * 200, 0), NoticesYou: 1, Place: 2, YourLock: yourLock, Suit: suit);

    private static WorldState World(uint turn, params Other[] others) => new(turn, others, new You(100, 0, 0));

    [Fact]
    public void AFirstTurnSendsRarelyAndEffectForEveryOtherThenPositions()
    {
        var outbox = new Outbox(1);
        var sent = outbox.Next(World(5, Someone(2), Someone(3), Someone(4)), Here);

        Assert.Equal(7, sent.Count);
        Assert.Equal(3, sent.Count(s => s.Message is Rarely));
        Assert.Equal(3, sent.Count(s => s.Message is Effect));
        Assert.All(sent.Take(6), s => Assert.True(s.Reliable));
        var last = sent[^1];
        Assert.False(last.Reliable);
        var positions = Assert.IsType<Positions>(last.Message);
        Assert.Equal([2, 3, 4], positions.Others.Select(m => m.PlayerId));
    }

    [Fact]
    public void AnUnchangedOtherSendsOnlyItsPosition()
    {
        var outbox = new Outbox(1);
        outbox.Next(World(5, Someone(2)), Here);
        var sent = outbox.Next(World(6, Someone(2)), Here);

        var only = Assert.Single(sent);
        Assert.False(only.Reliable);
        Assert.IsType<Positions>(only.Message);
    }

    [Fact]
    public void ASuitChangeSendsOneRarely()
    {
        var outbox = new Outbox(1);
        outbox.Next(World(5, Someone(2, suit: 100)), Here);
        var sent = outbox.Next(World(6, Someone(2, suit: 70)), Here);

        var reliable = Assert.Single(sent, s => s.Reliable);
        var rarely = Assert.IsType<Rarely>(reliable.Message);
        Assert.Equal(new Rarely(2, 2, 1, 70, 0), rarely);
    }

    [Fact]
    public void ALockStepSendsOneEffect()
    {
        var outbox = new Outbox(1);
        outbox.Next(World(5, Someone(2, yourLock: 3)), Here);
        var sent = outbox.Next(World(6, Someone(2, yourLock: 4)), Here);

        var reliable = Assert.Single(sent, s => s.Reliable);
        var effect = Assert.IsType<Effect>(reliable.Message);
        Assert.Equal(new Effect(2, 4, false, 0), effect);
    }

    [Fact]
    public void ThreeHundredOthersSplitIntoPacketsOfAtMostAThousandBytes()
    {
        var others = Enumerable.Range(2, 300)
            .Select(id => new Other(id, new State(-1_000_000 - id, 1_000_000 + id, -17_999), Suit: 55, Body: 1))
            .ToArray();
        var outbox = new Outbox(1);
        var sent = outbox.Next(new WorldState(70_000, others, new You(80, 1, 20)), Here);

        var chunks = sent.Where(s => !s.Reliable).Select(s => Assert.IsType<Positions>(s.Message)).ToList();
        Assert.True(chunks.Count > 1, $"chunks {chunks.Count} sent {sent.Count} others {chunks.Sum(c => c.Others.Length)}");
        Assert.All(chunks, c => Assert.True(MessagePack.MessagePackSerializer.Serialize<IMessage>(c).Length <= Outbox.MaxPacketBytes));
        var ids = chunks.SelectMany(c => c.Others.Select(m => m.PlayerId)).ToList();
        Assert.Equal(Enumerable.Range(2, 300), ids.Order());
        Assert.All(chunks, c => Assert.Equal(70_000u, c.Turn));
        Assert.Equal(new You(80, 1, 20), chunks[0].You);
        Assert.All(chunks.Skip(1), c => Assert.Null(c.You));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryPositionsChunkOfATurnCarriesTheWorldStatesDay(bool withGrid)
    {
        var others = Enumerable.Range(2, 300)
            .Select(id => new Other(id, new State(id, id, 0), Suit: 55, Body: 1))
            .ToArray();
        var grid = withGrid ? new Neighbourhood([.. others.Select(o => (o.PlayerId, o.State)), (1, Here)]) : null;
        var outbox = new Outbox(1);

        // The first turn's rare values and effects fill a ranged turn's budget; the second sends positions only.
        outbox.Next(new WorldState(70_000, others, new You(80, 1, 20), DayMs: 10_799_899), Here, grid);
        outbox.Next(new WorldState(70_001, others, new You(80, 1, 20), DayMs: 10_799_949), Here, grid);
        var sent = outbox.Next(new WorldState(70_002, others, new You(80, 1, 20), DayMs: 10_799_999, Weather: 2), Here, grid);

        var chunks = sent.Where(s => !s.Reliable).Select(s => Assert.IsType<Positions>(s.Message)).ToList();
        Assert.True(chunks.Count > 1);
        Assert.All(chunks, c => Assert.Equal(10_799_999u, c.DayMs));
        Assert.All(chunks, c => Assert.Equal(2, c.Weather));
    }

    [Fact]
    public void NoOthersStillSendsOnePositionsWithYou()
    {
        var outbox = new Outbox(1);
        var sent = outbox.Next(World(5), Here);

        var only = Assert.Single(sent);
        Assert.False(only.Reliable);
        var positions = Assert.IsType<Positions>(only.Message);
        Assert.Empty(positions.Others);
        Assert.Equal(new You(100, 0, 0), positions.You);
    }

    [Fact]
    public void AnOtherThatComesBackIsSentItsRarelyAgain()
    {
        var outbox = new Outbox(1);
        outbox.Next(World(5, Someone(2)), Here);
        outbox.Next(World(6), Here);
        var sent = outbox.Next(World(7, Someone(2)), Here);

        Assert.Single(sent, s => s.Message is Rarely);
        Assert.Single(sent, s => s.Message is Effect);
    }

    [Fact]
    public void AnOtherThatGoesMissingIsSentOutOfRangeOnce()
    {
        var outbox = new Outbox(1);
        outbox.Next(World(5, Someone(2), Someone(3)), Here);
        var missing = outbox.Next(World(6, Someone(3)), Here);
        var still = outbox.Next(World(7, Someone(3)), Here);

        Assert.Equal((true, new OutOfRange(2, 6)), Assert.Single(missing, s => s.Message is OutOfRange));
        Assert.DoesNotContain(still, s => s.Message is OutOfRange);
    }

    [Fact]
    public void TheReceiverIsNeverSentItself()
    {
        var outbox = new Outbox(1);
        var sent = outbox.Next(World(5, Someone(1), Someone(2)), Here);

        Assert.DoesNotContain(sent, s => s.Message is Rarely { PlayerId: 1 });
        Assert.Equal([2], Assert.IsType<Positions>(sent[^1].Message).Others.Select(m => m.PlayerId));
    }

    [Fact]
    public void PositionsSurviveTheWire()
    {
        var chunk = new Positions(9, [new Moved(2, new State(1, 2, 3))], new You(90, 0, 5), 7_200_000);
        var back = Assert.IsType<Positions>(Codec.Decode(Codec.Encode(chunk)));
        Assert.Equal(chunk.Turn, back.Turn);
        Assert.Equal(chunk.Others, back.Others);
        Assert.Equal(chunk.You, back.You);
        Assert.Equal(chunk.DayMs, back.DayMs);
        Assert.Equal(new Rarely(2, 3, 1, 50, 1), Codec.Decode(Codec.Encode(new Rarely(2, 3, 1, 50, 1))));
        Assert.Equal(new Effect(2, 40, true, 60), Codec.Decode(Codec.Encode(new Effect(2, 40, true, 60))));
        Assert.Equal(new OutOfRange(2, 9), Codec.Decode(Codec.Encode(new OutOfRange(2, 9))));
    }
}
