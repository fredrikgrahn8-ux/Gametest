using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;
using MessagePack;

namespace Gametest.Rules.Tests.Protocol;

public class CodecTests
{
    private static readonly IMessage[] AllMessages =
    [
        new PlayerState(7, new State(-250, 0, 17999)),
        new Welcome(3, 42, new State(350, 0, -250), "0123456789abcdef"),
        new Welcome(3, 42, new State(350, 0, -250), "0123456789abcdef", 1),
        new WorldState(9, [new Other(1, new State(1, 2, 3), WarnPercent: 34, Helmet: 1, LockTarget: 2, LockQuality: 345)]),
        new WorldState(9, [new Other(1, new State(1, 2, 3)), new Other(2, new State(-4, -5, -6))]),
        new PlayerLeft(2),
        new LetInSoon(3_000),
        new Mark(),
        new Mark(7),
        new ClearMark(),
        new Fire(),
        new PressAbility(1, 7),
        new PressAbility(byte.MaxValue, byte.MaxValue),
        new PressAnswer(7, 0, 12),
        new PressAnswer(byte.MaxValue, 8, ushort.MaxValue),
        new ShotsTold(9, [new ToldShot(1, 2, 1, 3, 0), new ToldShot(0, int.MaxValue, byte.MaxValue, 0, byte.MaxValue)]),
        new ShotsTold(uint.MaxValue, []),
        new WorldState(9, [new Other(1, new State(1, 2, 3), Suit: 60, Body: 1)], new You(60, 1, 40)),
        new Welcome(3, 42, new State(350, 0, -250), "0123456789abcdef", 1, 14_399_999, true),
        new WorldState(9, [new Other(1, new State(1, 2, 3))], new You(60, 1, 40), 10_800_000),
        new TracesNear(30, [new TraceMark(-1200, 3400, -9000, 100), new TraceMark(5, 6, 18000, 1)]),
        new TracesNear(40, []),
        new CoarseMarks(60, [new CoarseMark(9000, 1250, 2), new CoarseMark(-18000, 65535, 255)]),
        new CoarseMarks(80, []),
        new ThingsNear(90, [new ThingSeen(1, -110_300, 0, CrateRecipeWire.Of(CrateRecipe.First)), new ThingSeen(int.MaxValue, int.MinValue, int.MaxValue, new CrateRecipeWire(1200, 200, 150, 30, 900, int.MaxValue))]),
        new ThingsNear(100, []),
        new Welcome(3, 42, new State(1, 2, 3), "abc", 1, 7_200_000, true, 2, true),
        new Welcome(3, 42, new State(1, 2, 3), "abc", Lamp: true),
        new Welcome(3, 42, new State(1, 2, 3), "abc", Fight: "{}"),
        new PickUp(3),
        new PickUp(0),
        new PutDown(int.MaxValue),
        new GiveThing(4, 9),
        new BackpackNow([new ThingSeen(1, 0, 0, CrateRecipeWire.Of(CrateRecipe.First))], 0),
        new BackpackNow([], 6),
        new BackpackNow([new ThingSeen(2, 0, 0, CrateRecipeWire.Of(CrateRecipe.First)), new ThingSeen(1, 0, 0, CrateRecipeWire.Of(CrateRecipe.First))], 0, [10_000, 0]),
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
            Assert.Equal(expected.You, actual.You);
            Assert.Equal(expected.DayMs, actual.DayMs);
        }
        else if (message is CoarseMarks coarse)
        {
            var actual = Assert.IsType<CoarseMarks>(decoded);
            Assert.Equal(coarse.Turn, actual.Turn);
            Assert.Equal(coarse.Marks, actual.Marks);
        }
        else if (message is ShotsTold told)
        {
            var actual = Assert.IsType<ShotsTold>(decoded);
            Assert.Equal(told.Turn, actual.Turn);
            Assert.Equal(told.Shots, actual.Shots);
        }
        else if (message is ThingsNear things)
        {
            var actual = Assert.IsType<ThingsNear>(decoded);
            Assert.Equal(things.Turn, actual.Turn);
            Assert.Equal(things.Things, actual.Things);
        }
        else if (message is BackpackNow backpack)
        {
            var actual = Assert.IsType<BackpackNow>(decoded);
            Assert.Equal(backpack.Carried, actual.Carried);
            Assert.Equal(backpack.Refusal, actual.Refusal);
            Assert.Equal(backpack.ChargesWh, actual.ChargesWh);
        }
        else if (message is TracesNear marks)
        {
            var actual = Assert.IsType<TracesNear>(decoded);
            Assert.Equal(marks.Turn, actual.Turn);
            Assert.Equal(marks.Marks, actual.Marks);
        }
        else
        {
            Assert.Equal(message, decoded);
        }
    }

    [Fact]
    public void AYouWithSensorsRoundTripsAndOneWithoutStaysNull()
    {
        var with = new WorldState(9, [], new You(60, 1, 40, [new SensorNotice(1, 6), new SensorNotice(2, 0)]));
        var back = MessagePackSerializer.Deserialize<WorldState>(MessagePackSerializer.Serialize(with));
        Assert.Equal([new SensorNotice(1, 6), new SensorNotice(2, 0)], back.You!.Sensors!);

        var without = MessagePackSerializer.Deserialize<WorldState>(MessagePackSerializer.Serialize(new WorldState(9, [], new You(60, 1, 40))));
        Assert.Null(without.You!.Sensors);
    }

    [Fact]
    public void AYouWithASignatureRoundTripsAndOneWithoutStaysNull()
    {
        var signature = new OwnSignature(2, 1, 25, 30, 12, 0);
        var with = new WorldState(9, [], new You(60, 1, 40, null, signature));
        var back = MessagePackSerializer.Deserialize<WorldState>(MessagePackSerializer.Serialize(with));
        Assert.Equal(signature, back.You!.Signature);

        var without = MessagePackSerializer.Deserialize<WorldState>(MessagePackSerializer.Serialize(new WorldState(9, [], new You(60, 1, 40))));
        Assert.Null(without.You!.Signature);
    }

    [Fact]
    public void ASensorNoticeKeepsItsIdAndItsChannelBits()
    {
        var back = MessagePackSerializer.Deserialize<SensorNotice>(MessagePackSerializer.Serialize(new SensorNotice(1, 15)));
        Assert.Equal((1, 15), (back.SensorId, back.Channels));
    }

    [Fact]
    public void AnOtherKeepsHowItNoticesYouAndItsPlaceUnderKeysTwoAndThree()
    {
        var other = new Other(5, new State(1, 2, 3), 2, 4);
        var decoded = Assert.IsType<WorldState>(Codec.Decode(Codec.Encode(new WorldState(9, [other]))));

        Assert.Equal(other, decoded.Others.Single());
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!;
        Assert.Equal(27, fields.Length);
        Assert.Equal(2, Convert.ToInt32(fields[2], CultureInfo.InvariantCulture));
        Assert.Equal(4, Convert.ToInt32(fields[3], CultureInfo.InvariantCulture));
        Assert.Equal(0, Convert.ToInt32(fields[4], CultureInfo.InvariantCulture));
        Assert.False((bool)fields[5]);
    }

    [Fact]
    public void AnOtherKeepsMarkedUnderKeyFive()
    {
        var other = new Other(5, new State(1, 2, 3), YourLock: 0, Marked: true);
        var decoded = Assert.IsType<WorldState>(Codec.Decode(Codec.Encode(new WorldState(9, [other]))));

        Assert.True(decoded.Others.Single().Marked);
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!;
        Assert.True((bool)fields[5]);
    }

    [Fact]
    public void AnOtherFromBeforeTheMarkDecodesAsNotMarked()
    {
        var old = MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), 2, 4, 37 });

        Assert.Equal(new Other(5, new State(1, 2, 3), 2, 4, 37), MessagePackSerializer.Deserialize<Other>(old));
    }

    [Fact]
    public void AnOtherKeepsYourLockUnderKeyFour()
    {
        var other = new Other(5, new State(1, 2, 3), YourLock: 37);
        var decoded = Assert.IsType<WorldState>(Codec.Decode(Codec.Encode(new WorldState(9, [other]))));

        Assert.Equal(37, decoded.Others.Single().YourLock);
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!;
        Assert.Equal(37, Convert.ToInt32(fields[4], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AnOtherFromBeforeTheLockDecodesWithNoLock()
    {
        var old = MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), 2, 4 });

        Assert.Equal(new Other(5, new State(1, 2, 3), 2, 4), MessagePackSerializer.Deserialize<Other>(old));
    }

    [Fact]
    public void MarkAndClearMarkHaveUnionTagsFiveAndSix()
    {
        var mark = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new Mark()))!;
        var clear = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new ClearMark()))!;

        Assert.Equal(5, Convert.ToInt32(mark[0], CultureInfo.InvariantCulture));
        Assert.Equal(6, Convert.ToInt32(clear[0], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AMarkFromAnOlderWindowIsTheNearest()
    {
        var old = MessagePackSerializer.Serialize(new object[] { 5, Array.Empty<object>() });

        Assert.Equal(0, Assert.IsType<Mark>(Codec.Decode(old)).PlayerId);
    }

    [Fact]
    public void AMarkKeepsWhomItIsForUnderKeyZero()
    {
        var named = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new Mark(7)))!;

        Assert.Equal(7, Convert.ToInt32(Assert.Single((object[])named[1]), CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AJoinReplyAndAHandOverKeepThePlaceNumber()
    {
        var reply = new JoinReply(2, new State(500, 0, -9000), 2);
        Assert.Equal(reply, Codec.DecodeInternal<JoinReply>(Codec.EncodeInternal(reply)));

        var handOver = new HandOver(3, new State(1, 2, 3), 4, 6, 2);
        Assert.Equal(handOver, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver)));
    }

    [Fact]
    public void WhatIsHeardSurvivesARoundTripAndSoDoesWhatIsLoudAtANeighbour()
    {
        HeardSound[] sounds = [new(1, -17_000, 3_000), new(2, 0, 250)];
        var heard = Assert.IsType<Heard>(Codec.Decode(Codec.Encode(new Heard(9, sounds))));
        Assert.Equal((9u, sounds.Length), (heard.Turn, heard.Sounds.Length));
        Assert.Equal(sounds, heard.Sounds);

        LoudSound[] loud = [new(1, 5, -6, 7), new(2, 1, 2, 3, 4)];
        Assert.Equal(loud, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [], 2, loud))).Loud);
        Assert.Null(Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [], 2))).Loud);
        Assert.Null(Codec.TryDecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [], 2, [new LoudSound(3, 0, 0, 1)]))));
        Assert.Null(Codec.TryDecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [], 2, [new LoudSound(2, 0, 0, 1, -1)]))));
    }

    // The shots that hit across a border, and those that are only seen there, with no harm. An older server, and every other world, says nothing of them.
    [Fact]
    public void TheShotsAtANeighboursPlayersSurviveARoundTripAndAreRefusedWhenTheyCannotBe()
    {
        var shot = new FightShot(1, 2, 3, 4, 5, 1, 3);
        FightShot[] shots = [shot, new(int.MaxValue, uint.MaxValue, uint.MaxValue, 4, 100_000, 2, 1), shot with { HarmTenths = 0 }, shot with { HarmTenths = 0, Heft = 0 }];
        Assert.Equal(shots, Sent(shots)!.Shots);
        var bytes = Codec.EncodeInternal(new ShadowCopies(1, [], 2, [], shots));
        Assert.Equal([1, 2, 3, 4, 5, 1, 3], ((object[])((object[])((object[])MessagePackSerializer.Deserialize<object>(bytes)!)[4])[0]).Select(Convert.ToInt32));

        Assert.Null(Sent(null)!.Shots);
        var old = (object[])MessagePackSerializer.Deserialize<object>(bytes)!;
        Assert.Null(Codec.DecodeInternal<ShadowCopies>(MessagePackSerializer.Serialize<object>(old[..4])).Shots);

        FightShot[] wrong =
        [
            shot with { Who = 0 }, shot with { Who = -1 }, shot with { At = 0 }, shot with { At = -1 }, shot with { HarmTenths = -1 }, shot with { HarmTenths = 100_001 },
            shot with { Ability = 0 }, shot with { Ability = 4 }, shot with { Heft = 4 },
        ];
        Assert.All(wrong, w => Assert.Null(Sent([shot, w])));

        Assert.Equal(2_000, Sent([.. Enumerable.Repeat(shot, 2_000)])!.Shots!.Length);
        Assert.Null(Sent([.. Enumerable.Repeat(shot, 2_001)]));

        static ShadowCopies? Sent(FightShot[]? shots) => Codec.TryDecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [], Shots: shots)));
    }

    [Fact]
    public void AJoinReplyAndALastSeenKeepTheSuitAndTheBodyAndRefuseWhatIsNone()
    {
        var reply = new JoinReply(2, new State(500, 0, -9000), 2, 1, 35, 2);
        var last = new LastSeen(new State(500, 0, -9000), 35, 2);

        Assert.Equal(reply, Codec.TryDecodeInternal<JoinReply>(Codec.EncodeInternal(reply)));
        Assert.Equal(last, Codec.TryDecodeInternal<LastSeen>(Codec.EncodeInternal(last)));
        Assert.Null(Codec.TryDecodeInternal<LastSeen>(Codec.EncodeInternal(last with { Suit = 101 })));
        Assert.Null(Codec.TryDecodeInternal<LastSeen>(Codec.EncodeInternal(last with { Body = 9 })));
        Assert.Null(Codec.TryDecodeInternal<JoinReply>(Codec.EncodeInternal(reply with { Suit = 101 })));
        Assert.Null(Codec.TryDecodeInternal<JoinReply>(Codec.EncodeInternal(reply with { Body = 9 })));
    }

    // In a fight what the body has left goes along to the tenth. An older server, and every other world, says nothing of it.
    [Fact]
    public void AJoinReplyAndALastSeenKeepWhatTheBodyHasLeft()
    {
        var reply = new JoinReply(2, new State(500, 0, -9000), 2, 1, 0, 1, 77, true, 140);
        var last = new LastSeen(new State(500, 0, -9000), 0, 1, 77, 140);
        Assert.Equal(140, Convert.ToInt32(((object[])MessagePackSerializer.Deserialize<object>(Codec.EncodeInternal(reply))!)[8], CultureInfo.InvariantCulture));
        Assert.Equal(140, Convert.ToInt32(((object[])MessagePackSerializer.Deserialize<object>(Codec.EncodeInternal(last))!)[4], CultureInfo.InvariantCulture));

        foreach (var tenths in new int?[] { null, 0, 140, 100_000 })
        {
            Assert.Equal(reply with { BodyTenths = tenths }, Codec.DecodeInternal<JoinReply>(Codec.EncodeInternal(reply with { BodyTenths = tenths })));
            Assert.Equal(last with { BodyTenths = tenths }, Codec.DecodeInternal<LastSeen>(Codec.EncodeInternal(last with { BodyTenths = tenths })));
        }

        foreach (var tenths in new[] { -1, 100_001 })
        {
            Assert.Null(Codec.TryDecodeInternal<JoinReply>(Codec.EncodeInternal(reply with { BodyTenths = tenths })));
            Assert.Null(Codec.TryDecodeInternal<LastSeen>(Codec.EncodeInternal(last with { BodyTenths = tenths })));
        }

        Assert.Equal(last with { BodyTenths = null }, Codec.DecodeInternal<LastSeen>(MessagePackSerializer.Serialize(new object[] { last.Place, (byte)0, (byte)1, 77u })));
        Assert.Null(Codec.DecodeInternal<JoinReply>(MessagePackSerializer.Serialize(new object[] { 2, reply.Place, (byte)2, (byte)1, (byte)0, (byte)1, 77u, true })).BodyTenths);
    }

    [Fact]
    public void AWelcomeKeepsTheHelmetUnderKeyFourAndAnOldOneIsSimple()
    {
        var fields = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new Welcome(3, 42, new State(1, 2, 3), "abc", 1)))!;
        Assert.Equal(1, Convert.ToInt32(fields[4], CultureInfo.InvariantCulture));

        var old = MessagePackSerializer.Serialize(new object[] { 3, 42, new State(1, 2, 3), "abc" });
        Assert.Equal(0, MessagePackSerializer.Deserialize<Welcome>(old).Helmet);
    }

    [Fact]
    public void AWelcomeKeepsTheLampUnderKeyThirteenAndAnOldOneIsOut()
    {
        var fields = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new Welcome(3, 42, new State(1, 2, 3), "abc", Lamp: true)))!;
        Assert.True((bool)fields[13]);

        var old = MessagePackSerializer.Serialize(new object[] { 3, 42, new State(1, 2, 3), "abc" });
        Assert.False(MessagePackSerializer.Deserialize<Welcome>(old).Lamp);
    }

    [Fact]
    public void AWelcomeKeepsTheFightsFileUnderKeyFourteenAndAnOldOneHasNone()
    {
        var fields = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new Welcome(3, 42, new State(1, 2, 3), "abc", Fight: "{ }")))!;
        Assert.Equal("{ }", fields[14]);

        var old = MessagePackSerializer.Serialize(new object[] { 3, 42, new State(1, 2, 3), "abc" });
        Assert.Null(MessagePackSerializer.Deserialize<Welcome>(old).Fight);
    }

    [Fact]
    public void AnAssignmentKeepsTheFightUnderKeysFourAndFiveAndAnOldOneHasNone()
    {
        var assignment = new AssignmentReply("{}", 1, SampleMap(), default, "{ }", ulong.MaxValue);
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(assignment))!;
        Assert.Equal(("{ }", ulong.MaxValue), (fields[4], fields[5]));
        var back = Codec.DecodeInternal<AssignmentReply>(Codec.EncodeInternal(assignment));
        Assert.Equal(("{ }", ulong.MaxValue), (back.FightJson, back.FightSeed));

        var old = MessagePackSerializer.Deserialize<AssignmentReply>(MessagePackSerializer.Serialize(new object[] { "{}", 1, SampleMap() }));
        Assert.Equal((null, 0ul), (old.FightJson, old.FightSeed));
        Assert.True(old.IsValid());
    }

    [Theory]
    [InlineData("{ }", 0ul)]
    [InlineData(null, 7ul)]
    public void AnAssignmentWithHalfAFightIsRefused(string? json, ulong seed) =>
        Assert.Null(Codec.TryDecodeInternal<AssignmentReply>(Codec.EncodeInternal(new AssignmentReply("{}", 1, SampleMap(), default, json, seed))));

    [Fact]
    public void AWelcomeKeepsTheDayUnderKeysFiveAndSixAndAnOldOneHasMidnightRunning()
    {
        var fields = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new Welcome(3, 42, new State(1, 2, 3), "abc", 1, 7_200_000, true)))!;
        Assert.Equal(7_200_000, Convert.ToInt32(fields[5], CultureInfo.InvariantCulture));
        Assert.True((bool)fields[6]);

        var old = MessagePackSerializer.Deserialize<Welcome>(MessagePackSerializer.Serialize(new object[] { 3, 42, new State(1, 2, 3), "abc", 1 }));
        Assert.Equal(0u, old.DayMs);
        Assert.False(old.DayFixed);
    }

    [Fact]
    public void AWorldStateAndAPositionsKeepTheDayUnderKeyThree()
    {
        var state = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new WorldState(9, [], null, 10_800_000)))!;
        var positions = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new Positions(9, [], null, 10_800_000)))!;

        Assert.Equal(10_800_000, Convert.ToInt32(state[3], CultureInfo.InvariantCulture));
        Assert.Equal(10_800_000, Convert.ToInt32(positions[3], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AnAssignmentKeepsTheClockUnderKeyThreeAndAnOldOneHasNone()
    {
        var assignment = new AssignmentReply("{}", 1, SampleMap(), new WorldClock(-5, 600_000, true));
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(assignment))!;
        Assert.Equal(
            [-5L, 600_000L, 1L, 0L, 0L, 0L, 0L, 0L],
            ((object[])fields[3]).Select(f => Convert.ToInt64(f, CultureInfo.InvariantCulture)).ToArray());

        var old = MessagePackSerializer.Serialize(new object[] { "{}", 1, SampleMap() });
        Assert.Equal(default, MessagePackSerializer.Deserialize<AssignmentReply>(old).Clock);
    }

    [Fact]
    public void TheWeatherRidesUnderTheNewKeysAndAnOldMessageIsClear()
    {
        var welcome = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new Welcome(3, 42, new State(1, 2, 3), "abc", 1, 7_200_000, true, 2)))!;
        var state = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new WorldState(9, [], null, 10_800_000, 1)))!;
        var positions = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new Positions(9, [], null, 10_800_000, 2)))!;
        Assert.Equal(2, Convert.ToInt32(welcome[7], CultureInfo.InvariantCulture));
        Assert.Equal(1, Convert.ToInt32(state[4], CultureInfo.InvariantCulture));
        Assert.Equal(2, Convert.ToInt32(positions[4], CultureInfo.InvariantCulture));

        var oldWelcome = MessagePackSerializer.Deserialize<Welcome>(MessagePackSerializer.Serialize(new object[] { 3, 42, new State(1, 2, 3), "abc", 1, 5, true }));
        var oldState = MessagePackSerializer.Deserialize<WorldState>(MessagePackSerializer.Serialize(new object[] { 9, Array.Empty<Other>(), null!, 5 }));
        var oldPositions = MessagePackSerializer.Deserialize<Positions>(MessagePackSerializer.Serialize(new object[] { 9, Array.Empty<Moved>(), null!, 5 }));
        Assert.Equal(0, oldWelcome.Weather);
        Assert.Equal(0, oldState.Weather);
        Assert.Equal(0, oldPositions.Weather);
    }

    [Fact]
    public void TheWeatherSurvivesARoundTripInEveryMessageThatCarriesTheDay()
    {
        var welcome = new Welcome(3, 42, new State(1, 2, 3), "abc", 1, 7_200_000, true, 2);
        Assert.Equal(welcome, Codec.Decode(Codec.Encode(welcome)));
        var state = Assert.IsType<WorldState>(Codec.Decode(Codec.Encode(new WorldState(9, [], null, 5, 1))));
        Assert.Equal(1, state.Weather);
        var positions = Assert.IsType<Positions>(Codec.Decode(Codec.Encode(new Positions(9, [], null, 5, 2))));
        Assert.Equal(2, positions.Weather);
    }

    [Fact]
    public void AnAssignmentKeepsTheWeatherInTheClockAndAnOldClockIsClearAndNotTurning()
    {
        var assignment = new AssignmentReply("{}", 1, SampleMap(), new WorldClock(-5, 600_000, true, Weather.Rain, true));
        var back = Codec.DecodeInternal<AssignmentReply>(Codec.EncodeInternal(assignment));
        Assert.Equal(Weather.Rain, back.Clock.StartWeather);
        Assert.True(back.Clock.WeatherTurns);

        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(assignment))!;
        Assert.Equal(
            [-5L, 600_000L, 1L, 2L, 1L, 0L, 0L, 0L],
            ((object[])fields[3]).Select(f => Convert.ToInt64(f, CultureInfo.InvariantCulture)).ToArray());

        var oldClock = MessagePackSerializer.Serialize(new object[] { "{}", 1, SampleMap(), new object[] { 7L, 600_000L, true } });
        var old = MessagePackSerializer.Deserialize<AssignmentReply>(oldClock).Clock;
        Assert.Equal(Weather.Clear, old.StartWeather);
        Assert.False(old.WeatherTurns);
    }

    [Fact]
    public void AnAssignmentWithAStartWeatherAboveRainIsRefused()
    {
        var bad = new AssignmentReply("{}", 1, SampleMap(), new WorldClock(0, 0, false, (Weather)3, false));
        Assert.Null(Codec.TryDecodeInternal<AssignmentReply>(Codec.EncodeInternal(bad)));
        var good = new AssignmentReply("{}", 1, SampleMap(), new WorldClock(0, 0, false, Weather.Rain, false));
        Assert.NotNull(Codec.TryDecodeInternal<AssignmentReply>(Codec.EncodeInternal(good)));
    }

    [Fact]
    public void AnAssignmentWhoseClockStartsOutsideTheDayIsRefused()
    {
        var assignment = new AssignmentReply("{}", 1, SampleMap(), new WorldClock(0, DayClock.DayLengthMs, false));
        Assert.Null(Codec.TryDecodeInternal<AssignmentReply>(Codec.EncodeInternal(assignment)));
    }

    [Fact]
    public void AnOtherKeepsTheWarningAndTheServersFieldsUnderKeysSixToNine()
    {
        var other = new Other(5, new State(1, 2, 3), WarnPercent: 34, Helmet: 1, LockTarget: 8, LockQuality: 345);

        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!;
        Assert.Equal(
            [34, 1, 8, 345],
            fields[6..10].Select(f => Convert.ToInt32(f, CultureInfo.InvariantCulture)).ToArray());

        var old = MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), 2, 4, 37, true });
        Assert.Equal(new Other(5, new State(1, 2, 3), 2, 4, 37, true), MessagePackSerializer.Deserialize<Other>(old));
    }

    [Fact]
    public void AJoinReplyAndAHandOverKeepTheHelmetAndRefuseAnUnknownOne()
    {
        var reply = new JoinReply(2, new State(500, 0, -9000), 2, 1);
        Assert.Equal(reply, Codec.DecodeInternal<JoinReply>(Codec.EncodeInternal(reply)));
        var handOver = new HandOver(3, new State(1, 2, 3), 4, 6, 2, 1);
        Assert.Equal(handOver, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver)));

        Assert.Null(Codec.TryDecodeInternal<JoinReply>(Codec.EncodeInternal(reply with { Helmet = 2 })));
        Assert.Null(Codec.TryDecodeInternal<JoinReply>(Codec.EncodeInternal(reply with { Server = 0 })));
        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(handOver with { Helmet = 2 })));
    }

    [Fact]
    public void ShadowsKeepEachPlayersHelmetAndLock()
    {
        var players = new[] { new Other(1, new State(1, 2, 3), Helmet: 1, LockTarget: 2, LockQuality: 1000) };

        Assert.Equal(players, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, players))).Players);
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
    public void PutBackRoundTrips()
    {
        var putBack = new PutBack(41, new State(-250, 1200, 9000));

        var decoded = Assert.IsType<PutBack>(Codec.Decode(Codec.Encode(putBack)));
        var tag = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(putBack))!;

        Assert.Equal(putBack, decoded);
        Assert.Equal(13, Convert.ToInt32(tag[0], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void TestInfoRoundTrips()
    {
        var borders = new[] { new BorderSegment(0, -1_000_000, 0, -800_000), new BorderSegment(0, -800_000, 0, -600_000) };

        var decoded = Assert.IsType<TestInfo>(Codec.Decode(Codec.Encode(new TestInfo(2, borders))));

        Assert.Equal(2, decoded.CellServer);
        Assert.Equal(borders, decoded.Borders);
    }

    [Fact]
    public void ClothesRoundTrip() =>
        Assert.Equal(["medium", "heavy"], Assert.IsType<Clothes>(Codec.Decode(Codec.Encode(new Clothes(["medium", "heavy"])))).Worn);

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
        Assert.IsType<AssignmentRequest>(Codec.DecodeInternal<AssignmentRequest>(Codec.EncodeInternal(new AssignmentRequest(1))));
        var assignment = new AssignmentReply("""{ "name": "x" }""", 0, new PartitionMap(1, [], 1, []), new WorldClock(1_766_000_000_000, 6_600_000, true));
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
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), Helmet: 2)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), LockTarget: -1)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), LockQuality: -1)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), LockQuality: 1001)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), Suit: 101)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), Body: 3)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), ShotTarget: -1)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), ShotDamage: -1)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), ShotDamage: 41)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), Pace: 5)])),
        Codec.EncodeInternal(new ShadowCopies(1, [new Other(1, new State(1, 2, 3), Ground: 4)])),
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

    private static PartitionMap SampleMap() =>
        new(7, [new CellOwner(-1, 0, 1), new CellOwner(0, 0, 2)], 1, [new ServerFence(1, 3, 5, false), new ServerFence(2, 4, 4, true)]);

    [Fact]
    public void OwnedReportRoundTrips()
    {
        var back = Codec.DecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4, 5, 6])));
        Assert.Equal(2, back.Server);
        Assert.Equal(9, back.Fence);
        Assert.Equal([4, 5, 6], back.Players);
        Assert.Empty(back.Loads);
    }

    [Fact]
    public void OwnedReportCarriesItsLoads()
    {
        var back = Codec.DecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4], [new CellLoad(3, -1, 0, 7)])));
        Assert.Equal([new CellLoad(3, -1, 0, 7)], back.Loads);
    }

    [Fact]
    public void AnOwnedReportFromBeforeTheLoadsDecodesWithNone()
    {
        int[] players = [4];
        var old = MessagePackSerializer.Serialize(new object[] { 2, 9L, players });
        var back = Codec.DecodeInternal<OwnedReport>(old);
        Assert.Equal([4], back.Players);
        Assert.Empty(back.Loads);
    }

    [Fact]
    public void ReportAndReplyKeepTheirNumber()
    {
        var report = Codec.DecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4], null, 17)));
        Assert.Equal(17, report.Number);
        var reply = Codec.DecodeInternal<OwnedReply>(Codec.EncodeInternal(new OwnedReply(Verdict.Accepted, 9, SampleMap(), 17)));
        Assert.Equal(17, reply.Number);

        int[] players = [4];
        Assert.Equal(0, Codec.DecodeInternal<OwnedReport>(MessagePackSerializer.Serialize(new object[] { 2, 9L, players })).Number);
        Assert.Equal(0, Codec.DecodeInternal<OwnedReply>(Codec.EncodeInternal(new OwnedReply(Verdict.Accepted, 9, SampleMap()))).Number);
    }

    [Fact]
    public void ReportAndReplyKeepThePlayersInTransit()
    {
        var report = Codec.DecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4], null, 17, [new InTransit(7, 2)])));
        Assert.Equal([new InTransit(7, 2)], report.Transit);
        var reply = Codec.DecodeInternal<OwnedReply>(Codec.EncodeInternal(new OwnedReply(Verdict.Accepted, 9, SampleMap(), 17, [7])));
        Assert.Equal([7], reply.Taken);
    }

    [Fact]
    public void AReportAndAReplyFromBeforeTheTransitDecodeWithNone()
    {
        int[] players = [4];
        var report = Codec.DecodeInternal<OwnedReport>(MessagePackSerializer.Serialize(new object[] { 2, 9L, players, Array.Empty<CellLoad>(), 17L }));
        Assert.Empty(report.Transit);
        var reply = Codec.DecodeInternal<OwnedReply>(MessagePackSerializer.Serialize(new object[] { (int)Verdict.Accepted, 9L, SampleMap(), 17L }));
        Assert.Empty(reply.Taken);
    }

    [Fact]
    public void AReportWithAPlayerBothOwnedAndInTransitIsRefused()
    {
        Assert.False(new OwnedReport(2, 9, [7], null, 17, [new InTransit(7, 3)]).IsValid());
        Assert.Null(Codec.TryDecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [7], null, 17, [new InTransit(7, 3)]))));
        Assert.Null(Codec.TryDecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4], null, 17, [new InTransit(7, 0)]))));
        Assert.Null(Codec.TryDecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4], null, 17, [new InTransit(0, 3)]))));
    }

    [Fact]
    public void AReportWithABadLoadIsRefused()
    {
        Assert.Null(Codec.TryDecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4], [new CellLoad(4, 0, 0, 1)]))));
        Assert.Null(Codec.TryDecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(2, 9, [4], [new CellLoad(3, 0, 0, -1)]))));
    }

    [Fact]
    public void OwnedReplyRoundTrips()
    {
        var back = Codec.DecodeInternal<OwnedReply>(Codec.EncodeInternal(new OwnedReply(Verdict.Stale, 12, SampleMap())));
        Assert.Equal(Verdict.Stale, back.Verdict);
        Assert.Equal(12, back.Fence);
        Assert.Equal(7, back.Map.Version);
        Assert.Equal(new CellOwner(0, 0, 2), back.Map.Cells[1]);
        Assert.Equal(new ServerFence(2, 4, 4, true), back.Map.Servers[1]);
    }

    [Fact]
    public void PartitionChangedRoundTrips()
    {
        var back = Codec.DecodeInternal<PartitionChanged>(Codec.EncodeInternal(new PartitionChanged(SampleMap(), [new Move(2, 1), new Move(1, 1)])));
        Assert.Equal(7, back.Map.Version);
        Assert.Equal(1, back.Map.DefaultOwner);
        Assert.Equal([new Move(2, 1), new Move(1, 1)], back.Moves);
    }

    [Fact]
    public void FencedMessagesRoundTrip()
    {
        Assert.Equal(new Route(4, 2, 11), Codec.DecodeInternal<Route>(Codec.EncodeInternal(new Route(4, 2, 11))));
        Assert.Equal(11, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(new HandOver(3, new State(1, 2, 3), null, 11))).Fence);
        Assert.Equal(11, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [], 11))).Fence);
    }

    [Fact]
    public void OldEncodingsDecodeWithFenceZero()
    {
        // Encoded as the messages were before the fencing number: an array of two or three values.
        var route = MessagePackSerializer.Serialize(new object[] { 4, 2 });
        Assert.Equal(new Route(4, 2, 0), MessagePackSerializer.Deserialize<Route>(route));
        var handOver = MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null });
        Assert.Equal(0, MessagePackSerializer.Deserialize<HandOver>(handOver).Fence);
        var shadows = MessagePackSerializer.Serialize(new object[] { 1, Array.Empty<Other>() });
        Assert.Equal(0, MessagePackSerializer.Deserialize<ShadowCopies>(shadows).Fence);
    }

    [Fact]
    public void EnvelopeWithoutServerDecodesAsZero()
    {
        var old = MessagePackSerializer.Serialize(new object[] { 5, true, new byte[] { 1, 2 } });
        var envelope = Codec.DecodeEnvelope(old);
        Assert.Equal(0, envelope.Server);
        Assert.Equal(0, envelope.Fence);
        Assert.Equal(new byte[] { 1, 2 }, envelope.Payload);
        Assert.Equal((0, false), (envelope.Window, envelope.Gone));
        var full = Codec.DecodeEnvelope(Codec.EncodeEnvelope(new Envelope(5, true, [], 2, 9)));
        Assert.Equal(2, full.Server);
        Assert.Equal(9, full.Fence);
    }

    [Fact]
    public void InvalidFencingMessagesAreRefused()
    {
        Assert.Null(Codec.TryDecodeInternal<OwnedReport>(Codec.EncodeInternal(new OwnedReport(0, 1, []))));
        Assert.Null(Codec.TryDecodeInternal<OwnedReport>(MessagePackSerializer.Serialize(new object?[] { 1, 1L, null })));
        Assert.Null(Codec.TryDecodeInternal<PartitionMap>(MessagePackSerializer.Serialize(new object?[] { 1L, null, 1, Array.Empty<ServerFence>() })));
        Assert.Null(Codec.TryDecodeInternal<PartitionMap>(MessagePackSerializer.Serialize(new object?[] { 1L, Array.Empty<CellOwner>(), 1, null })));
        Assert.Null(Codec.TryDecodeInternal<AssignmentRequest>(Codec.EncodeInternal(new AssignmentRequest(0))));
    }

    [Fact]
    public void AMapWithANullOrInvalidCellOrServerIsRefused()
    {
        Assert.False(new PartitionMap(1, [null!], 1, []).IsValid());
        Assert.False(new PartitionMap(1, [], 1, [null!]).IsValid());
        Assert.False(new PartitionMap(1, [new CellOwner(0, 0, 0)], 1, []).IsValid());
        Assert.False(new PartitionMap(1, [], 1, [new ServerFence(0, 1, 1, false)]).IsValid());
        Assert.True(SampleMap().IsValid());
    }

    [Fact]
    public void AMapWithOverlappingOrRepeatedLeavesIsRefusedOffTheWire()
    {
        PartitionMap Map(params CellOwner[] cells) => new(1, cells, 1, [new ServerFence(1, 1, 1, false)]);
        var inside = Map(new CellOwner(0, 0, 1), new CellOwner(1, 0, 2, 2));
        var twice = Map(new CellOwner(0, 0, 1), new CellOwner(0, 0, 2));
        var sideBySide = Map(new CellOwner(-1, 0, 1, 1), new CellOwner(0, 0, 2, 3), new CellOwner(1, 0, 2));

        Assert.False(inside.IsValid());
        Assert.False(twice.IsValid());
        Assert.True(sideBySide.IsValid());
        Assert.Null(Codec.TryDecodeInternal<PartitionChanged>(Codec.EncodeInternal(new PartitionChanged(inside, []))));
        Assert.NotNull(Codec.TryDecodeInternal<PartitionChanged>(Codec.EncodeInternal(new PartitionChanged(sideBySide, []))));
    }

    [Fact]
    public void AnAssignmentWithAnInvalidMapIsRefused()
    {
        Assert.Null(Codec.TryDecodeInternal<AssignmentReply>(Codec.EncodeInternal(new AssignmentReply("{}", 1, new PartitionMap(1, [], 0, [])))));
        Assert.Null(Codec.TryDecodeInternal<AssignmentReply>(Codec.EncodeInternal(new AssignmentReply("{}", 1, new PartitionMap(1, [], 1, [new ServerFence(-1, 1, 1, false)])))));
        Assert.NotNull(Codec.TryDecodeInternal<AssignmentReply>(Codec.EncodeInternal(new AssignmentReply("{}", 1, SampleMap()))));
    }

    [Fact]
    public void TheTakenKindIsACellSubject() => Assert.Equal("cell.2.taken", Subjects.Cell(2, "taken"));

    [Fact]
    public void FireHasUnionTagSeven()
    {
        var fire = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new Fire()))!;

        Assert.Equal(7, Convert.ToInt32(fire[0], CultureInfo.InvariantCulture));
    }

    // A turned number or key would be read as another message, or as another press.
    [Fact]
    public void APressItsAnswerAndTheShotsToldHaveTagsFiftyToFiftyTwo()
    {
        Assert.Equal([50, 2, 7], NumbersOf(new PressAbility(2, 7)));
        Assert.Equal([51, 7, 6, 300], NumbersOf(new PressAnswer(7, 6, 300)));

        var told = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new ShotsTold(900, [new ToldShot(5, 6, 1, 3, 2)])))!;
        var (turn, shots) = (((object[])told[1])[0], (object[])((object[])told[1])[1]);
        Assert.Equal([52, 900], new[] { told[0], turn }.Select(n => Convert.ToInt32(n, CultureInfo.InvariantCulture)));
        Assert.Equal([5, 6, 1, 3, 2], ((object[])Assert.Single(shots)).Select(n => Convert.ToInt32(n, CultureInfo.InvariantCulture)));

        static int[] NumbersOf(IMessage message)
        {
            var whole = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(message))!;
            return [.. ((object[])whole[1]).Prepend(whole[0]).Select(n => Convert.ToInt32(n, CultureInfo.InvariantCulture))];
        }
    }

    [Fact]
    public void AWorldStateKeepsYouUnderKeyTwoAndAnOldOneHasNone()
    {
        var fields = (object[])MessagePackSerializer.Deserialize<object>(
            MessagePackSerializer.Serialize(new WorldState(9, [], new You(60, 1, 40))))!;
        Assert.Equal(
            [60, 1, 40],
            ((object[])fields[2]).Take(3).Select(f => Convert.ToInt32(f, CultureInfo.InvariantCulture)).ToArray());
        Assert.Null(((object[])fields[2])[3]);

        var oldYou = MessagePackSerializer.Serialize(new object[] { 9, Array.Empty<Other>(), new object[] { 60, 1, 40 } });
        Assert.Null(MessagePackSerializer.Deserialize<WorldState>(oldYou).You!.Sensors);

        var old = MessagePackSerializer.Serialize(new object[] { 9, Array.Empty<Other>() });
        Assert.Null(MessagePackSerializer.Deserialize<WorldState>(old).You);
    }

    [Fact]
    public void AYouKeepsHowLongOneOnlyWalksUnderKeySixAndAnOldOneHasNought()
    {
        var you = new You(60, 1, 40, OnlyWalksTurns: 300);
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(you))!;
        Assert.Equal((7, 300), (fields.Length, Convert.ToInt32(fields[6], CultureInfo.InvariantCulture)));
        Assert.Equal(you, MessagePackSerializer.Deserialize<You>(MessagePackSerializer.Serialize(you)));

        Assert.Equal(0, MessagePackSerializer.Deserialize<You>(MessagePackSerializer.Serialize(new object?[] { 60, 1, 40, null, null, null })).OnlyWalksTurns);
    }

    [Fact]
    public void AnOtherKeepsTheSuitAndBodyUnderKeysTenAndElevenAndTheShotUnderTwelveToFourteen()
    {
        var other = new Other(5, new State(1, 2, 3), Suit: 60, Body: 2, ShotTurn: 77, ShotTarget: 8, ShotDamage: 40);

        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!;
        Assert.Equal(
            [60, 2, 77, 8, 40],
            fields[10..15].Select(f => Convert.ToInt32(f, CultureInfo.InvariantCulture)).ToArray());
        Assert.Equal(other, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [other]))).Players.Single());

        // From before the suit: a full suit, a healthy body and no shot.
        var old = MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), 0, 0, 0, false, 0, 0, 0, 0 });
        var decoded = MessagePackSerializer.Deserialize<Other>(old);
        Assert.Equal((100, 0, 0u, 0, 0), (decoded.Suit, decoded.Body, decoded.ShotTurn, decoded.ShotTarget, decoded.ShotDamage));
    }

    [Fact]
    public void AnOtherKeepsThePaceAndGroundUnderKeysFifteenAndSixteenAndAnOldOneIsStillOnFirm()
    {
        var other = new Other(5, new State(1, 2, 3), Pace: 3, Ground: 2);

        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!;
        Assert.Equal(
            [3, 2],
            fields[15..17].Select(f => Convert.ToInt32(f, CultureInfo.InvariantCulture)).ToArray());
        Assert.Equal(other, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [other]))).Players.Single());

        // From before the signature: still, on firm ground.
        var old = MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), 0, 0, 0, false, 0, 0, 0, 0, 100, 0, 0u, 0, 0 });
        var decoded = MessagePackSerializer.Deserialize<Other>(old);
        Assert.Equal((0, 0), (decoded.Pace, decoded.Ground));
    }

    [Fact]
    public void AnOtherKeepsTheLoadUnderKeySeventeenAndAnOldOneCarriesNothing()
    {
        var other = new Other(5, new State(1, 2, 3), Pace: 3, Ground: 2, LoadKg: 27);

        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!;
        Assert.Equal(27, Convert.ToInt32(fields[17], CultureInfo.InvariantCulture));
        Assert.Equal(other, MessagePackSerializer.Deserialize<Other>(MessagePackSerializer.Serialize(other)));
        Assert.Equal(other, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [other]))).Players.Single());

        var old = MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), 0, 0, 0, false, 0, 0, 0, 0, 100, 0, 0u, 0, 0, 3, 2 });
        Assert.Equal(0, MessagePackSerializer.Deserialize<Other>(old).LoadKg);
    }

    [Fact]
    public void AHandOverKeepsTheConditionAndTheLastShotAndAnOldOneIsFresh()
    {
        var handOver = new HandOver(3, new State(1, 2, 3), 4, 6, 2, 1, Suit: 20, Body: 1, ShotTurn: 77);
        Assert.Equal(handOver, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver)));
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(handOver))!;
        Assert.Equal([20, 1, 77], fields[6..9].Select(f => Convert.ToInt32(f, CultureInfo.InvariantCulture)).ToArray());

        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(handOver with { Suit = 101 })));
        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(handOver with { Body = 3 })));

        var old = MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null, 0, 0, 0 });
        var decoded = MessagePackSerializer.Deserialize<HandOver>(old);
        Assert.Equal((100, 0, 0u), (decoded.Suit, decoded.Body, decoded.ShotTurn));
    }

    [Fact]
    public void TheNewMessagesHaveTagsSeventeenToTwenty()
    {
        Assert.Equal(17, TagOf(new PickUp(1)));
        Assert.Equal(18, TagOf(new PutDown(1)));
        Assert.Equal(19, TagOf(new GiveThing(1, 2)));
        Assert.Equal(20, TagOf(new BackpackNow([], 0)));
    }

    private static int TagOf(IMessage message) =>
        Convert.ToInt32(((object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(message))!)[0], CultureInfo.InvariantCulture);

    [Fact]
    public void AHandOverCarriesItsCratesAndAnOldOneCarriesNone()
    {
        var handOver = new HandOver(3, new State(1, 2, 3), 4, Carried: [7, 2]);
        var back = Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver));
        Assert.Equal([7, 2], back.Carried);
        Assert.Equal(handOver, back);
        Assert.NotEqual(handOver, handOver with { Carried = [2, 7] });
        Assert.Equal(handOver.GetHashCode(), back.GetHashCode());

        Assert.Empty(new HandOver(3, new State(1, 2, 3), 4).Carried);
        var old = MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null, 0, 0, 0, 100, 0, 0 });
        Assert.Empty(Codec.DecodeInternal<HandOver>(old).Carried);
    }

    [Fact]
    public void AHandOverWithNilForItsCratesCarriesNone()
    {
        var nil = MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null, 0, 0, 0, 100, 0, 0, null });
        Assert.Empty(Codec.DecodeInternal<HandOver>(nil).Carried);
    }

    [Fact]
    public void AnOlderBackpackNowWithoutKeyTwoDecodesWithNullCharges()
    {
        var old = MessagePack.MessagePackSerializer.Serialize(new object[] { Array.Empty<object>(), (byte)0 });

        var back = MessagePack.MessagePackSerializer.Deserialize<BackpackNow>(old);

        Assert.Null(back.ChargesWh);
    }

    [Fact]
    public void PlaceThingRoundTripsAsAMessageWithTagTwentyOne()
    {
        var decoded = Assert.IsType<PlaceThing>(Codec.Decode(Codec.Encode(new PlaceThing(5, 17))));

        Assert.Equal(5, decoded.ThingId);
        Assert.Equal(17, decoded.Place);
        Assert.Equal(21, TagOf(new PlaceThing(5, 17)));
    }

    [Fact]
    public void ABackpackNowKeepsThePlacesAndTheMoveAndAnOldOneHasNone()
    {
        var sent = new BackpackNow([], 0, null, 0, [0, 17], 6, 3, 100);
        var back = Assert.IsType<BackpackNow>(Codec.Decode(Codec.Encode(sent)));

        Assert.Equal(new byte[] { 0, 17 }, back.Places);
        Assert.Equal((6, (byte)3, 100), (back.MovingThingId, back.MovingTo, back.MovingTurnsLeft));

        var old = MessagePackSerializer.Serialize(new object[] { Array.Empty<object>(), (byte)0, Array.Empty<int>(), 0 });
        var older = MessagePackSerializer.Deserialize<BackpackNow>(old);
        Assert.Null(older.Places);
        Assert.Equal((0, (byte)0, 0), (older.MovingThingId, older.MovingTo, older.MovingTurnsLeft));
    }

    [Fact]
    public void AHandOverKeepsItsPlacesAndRefusesBadOnes()
    {
        var handOver = new HandOver(3, new State(1, 2, 3), 4, Carried: [5, 6], Places: [17, 3]);
        var back = Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver));

        Assert.Equal(handOver, back);
        Assert.Equal(new byte[] { 17, 3 }, back.Places);
        Assert.True(back.IsValid());
        Assert.NotEqual(handOver, handOver with { Places = [3, 17] });

        int[] carried = [5, 6];
        var old = MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null, 0, 0, 0, 100, 0, 0, carried });
        var older = Codec.DecodeInternal<HandOver>(old);
        Assert.Empty(older.Places);
        Assert.True(older.IsValid());

        Assert.False((handOver with { Places = [17] }).IsValid());
        Assert.False((handOver with { Places = [18, 0] }).IsValid());
        Assert.False((handOver with { Places = [17, 17] }).IsValid());
        Assert.True((handOver with { Places = [0, 0] }).IsValid());
    }

    [Fact]
    public void ProtocolVersionIsFiftyOne() => Assert.Equal(51, Gametest.Rules.Protocol.Protocol.Version);

    [Fact]
    public void AUseAbilityRoundTripsAsAMessageWithItsFieldsAndHasUnionTagTwentyThree()
    {
        var back = Assert.IsType<UseAbility>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(new UseAbility(7, 2))));
        Assert.Equal(7, back.ThingId);
        Assert.Equal(2, back.Slot);

        var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new UseAbility(7, 2)))!;
        Assert.Equal(23, Convert.ToInt32(fields[0], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AnAbilityUsedRoundTripsAsAMessageWithItsFieldsAndHasUnionTagTwentyFour()
    {
        var back = Assert.IsType<AbilityUsed>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(new AbilityUsed(7, 1))));
        Assert.Equal(7, back.ThingId);
        Assert.Equal(1, back.Slot);

        var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new AbilityUsed(7, 1)))!;
        Assert.Equal(24, Convert.ToInt32(fields[0], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void TheFullBackpackIsThreeAndWhatIsFullBesideItIsSeventeen()
    {
        Assert.Equal(3, (byte)ThingRefusal.NoSlot);
        Assert.Equal(17, (byte)ThingRefusal.NoSlotBeside);
    }

    [Fact]
    public void TheAbilityRefusalsAreElevenAndTwelve()
    {
        Assert.Equal(11, (byte)ThingRefusal.NotInHand);
        Assert.Equal(12, (byte)ThingRefusal.NoSuchAbility);
    }

    [Fact]
    public void APlayerStateKeepsWorkingAndTheWayInOneByteAndAnOlderOneIsNotWorkingAndSafe()
    {
        var sent = PlayerState.Of(5, new State(1, 2, 3), false, true, 2);
        var back = MessagePackSerializer.Deserialize<PlayerState>(MessagePackSerializer.Serialize(sent));
        Assert.True(back.Working);
        Assert.Equal(2, back.Way);
        Assert.Equal(5, back.Work);

        var idle = MessagePackSerializer.Deserialize<PlayerState>(MessagePackSerializer.Serialize(PlayerState.Of(5, new State(1, 2, 3), true, false, 1)));
        Assert.False(idle.Working);
        Assert.Equal(1, idle.Way);

        var old = MessagePackSerializer.Serialize(new object[] { 5u, new State(1, 2, 3), true });
        var read = MessagePackSerializer.Deserialize<PlayerState>(old);
        Assert.False(read.Working);
        Assert.Equal(0, read.Way);
    }

    [Fact]
    public void AWorkOf255DecodesAndReadsAsNoWayAndTheLastPress()
    {
        var bytes = MessagePackSerializer.Serialize(new object[] { 5u, new State(1, 2, 3), false, (byte)255 });
        var read = MessagePackSerializer.Deserialize<PlayerState>(bytes);
        Assert.True(read.Working);
        Assert.Equal(3, read.Way);
        Assert.False(Gametest.Logic.Work.WorkWays.IsWay(read.Way));
        Assert.Equal(15, read.Press);
        Assert.True(read.Strolls);
    }

    [Fact]
    public void AStateSaysThatOneStrollsAndNothingElseChanges()
    {
        var sent = PlayerState.Of(5, new State(1, 2, 3), true, true, 2, 15, strolls: true);
        var back = MessagePackSerializer.Deserialize<PlayerState>(MessagePackSerializer.Serialize(sent));
        Assert.Equal((true, true, true, (byte)2, (byte)15), (back.Strolls, back.Lamp, back.Working, back.Way, back.Press));
        Assert.True(Codec.Encode(PlayerState.Of(123456, new State(-250000, 250000, 17999), true, true, 2, 15, strolls: true)).Length <= 25);
    }

    [Fact]
    public void AStateThatDoesNotSayItIsByteForByteWhatItWasAndAnOldOneDoesNotStroll()
    {
        // The bytes of a state of protocol 38: turn 5, at 1, 2 heading 3, the lamp on, press 3, fast, working.
        byte[] old = [0x94, 0x05, 0x93, 0x01, 0x02, 0x03, 0xC3, 0x1D];
        Assert.Equal(old, MessagePackSerializer.Serialize(PlayerState.Of(5, new State(1, 2, 3), true, true, 2, 3)));
        Assert.False(MessagePackSerializer.Deserialize<PlayerState>(old).Strolls);
    }

    [Fact]
    public void WhoStrollsIsToldOfAnOtherAndAtAHandOverAndAnOldSenderSaysNo()
    {
        var other = new Other(5, new State(1, 2, 3), Pace: 4, Strolls: true);
        Assert.Equal(other, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [other]))).Players[0]);
        var handOver = new HandOver(3, new State(1, 2, 3), 4, Strolls: true);
        Assert.Equal(handOver, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver)));
        Assert.NotEqual(handOver, handOver with { Strolls = false });
        Assert.NotEqual(handOver.GetHashCode(), (handOver with { Strolls = false }).GetHashCode());

        Assert.False(MessagePackSerializer.Deserialize<Other>(MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), (byte)0 })).Strolls);
        Assert.False(MessagePackSerializer.Deserialize<Rarely>(MessagePackSerializer.Serialize(new object[] { 5, (byte)0, (byte)0, (byte)100, (byte)0 })).Strolls);
        Assert.False(MessagePackSerializer.Deserialize<HandOver>(MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null })).Strolls);
    }

    [Fact]
    public void TheMessagesOfLoggingOutRoundTripWithTheUnionTagsFortyFourAndFortyFive()
    {
        Assert.Equal(new LogOutAsk(true), MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(new LogOutAsk(true))));
        Assert.Equal(new LogOutAsk(false), MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(new LogOutAsk(false))));
        var now = new LeavingNow(-1, 4_711, 5_000);
        Assert.Equal(now, MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(now)));

        Assert.Equal(44, Convert.ToInt32(((object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(new LogOutAsk(true)))!)[0], CultureInfo.InvariantCulture));
        var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(now))!;
        Assert.Equal(45, Convert.ToInt32(fields[0], CultureInfo.InvariantCulture));
        Assert.Equal([-1L, 4_711L, 5_000L], ((object[])fields[1]).Select(f => Convert.ToInt64(f, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void TheMessageOfATrialRoundTripsWithTheUnionTagFortySix()
    {
        var now = new TrialNow((byte)TrialState.Down, 60, (byte)TrialHit.AimedShot, 2);
        Assert.Equal(now, MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(now)));

        var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(now))!;
        Assert.Equal(46, Convert.ToInt32(fields[0], CultureInfo.InvariantCulture));
        Assert.Equal([1L, 60L, 1L, 2L], ((object[])fields[1]).Select(f => Convert.ToInt64(f, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void TheMessagesOfWhatStandsBesideTheBagRoundTripWithTheUnionTagsFortySevenAndFortyEight()
    {
        var press = new BesidePress((byte)BesideDo.In, (byte)BesideKind.Silo, 5, 7, 50);
        Assert.Equal(press, MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(press)));
        var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(press))!;
        Assert.Equal(47, Convert.ToInt32(fields[0], CultureInfo.InvariantCulture));
        Assert.Equal([3L, 4L, 5L, 7L, 50L], ((object[])fields[1]).Select(f => Convert.ToInt64(f, CultureInfo.InvariantCulture)));

        var now = new BesideNow((byte)BesideKind.Silo, 0, [new ThingSeen(18, 0, 0, CrateRecipeWire.Of(Gametest.Logic.Things.CellThings.Pack))], 25, [900]);
        var back = Assert.IsType<BesideNow>(MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(now)));
        Assert.Equal((now.Kind, now.Holder, now.Ore), (back.Kind, back.Holder, back.Ore));
        Assert.Equal(now.Things, back.Things);
        Assert.Equal(now.ChargesWh, back.ChargesWh);
        Assert.Equal(48, Convert.ToInt32(((object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(now))!)[0], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AThrowAwayRoundTripsWithTheUnionTagFortyNine()
    {
        foreach (var press in new[] { new ThrowAway(7), new ThrowAway(0, 50) })
        {
            Assert.Equal(press, MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(press)));
            var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(press))!;
            Assert.Equal(49, Convert.ToInt32(fields[0], CultureInfo.InvariantCulture));
            Assert.Equal([(long)press.Thing, press.Ore], ((object[])fields[1]).Select(f => Convert.ToInt64(f, CultureInfo.InvariantCulture)));
        }
    }

    [Fact]
    public void AJobSaysHowManyThingsLieInTheSiloAndAnOldOneNone()
    {
        var sent = (JobNow)MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(new JobNow(4, 0, false, 0, Inside: 3)))!;
        Assert.Equal(3, sent.Inside);
        Assert.Equal(23, ((object[])((object[])MessagePackSerializer.Deserialize<object>(Codec.Encode(sent))!)[1]).Length);
        Assert.Equal(0, MessagePackSerializer.Deserialize<JobNow>(MessagePackSerializer.Serialize(new object[] { (byte)4, 0, false, (byte)0 })).Inside);
    }

    [Fact]
    public void WhoIsLeavingIsToldOfAnOtherAndAtAHandOverAndAnOldSenderSaysNo()
    {
        var other = new Other(5, new State(1, 2, 3), Leaves: true);
        Assert.Equal(other, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [other]))).Players[0]);
        var rarely = new Rarely(5, 0, 0, 100, 0, Leaves: true);
        Assert.Equal(rarely, MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(rarely)));
        var handOver = new HandOver(3, new State(1, 2, 3), 4, LeavesAt: 900, Away: true, ReadyAt: 700, Lamp: true);
        Assert.Equal(handOver, Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver)));
        HandOver[] others = [handOver with { LeavesAt = 901 }, handOver with { Away = false }, handOver with { ReadyAt = 0 }, handOver with { Lamp = false }];
        Assert.All(others, o => Assert.NotEqual(handOver, o));
        Assert.All(others, o => Assert.NotEqual(handOver.GetHashCode(), o.GetHashCode()));

        Assert.False(MessagePackSerializer.Deserialize<Other>(MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), (byte)0 })).Leaves);
        Assert.Null(MessagePackSerializer.Deserialize<Rarely>(MessagePackSerializer.Serialize(new object[] { 5, (byte)0, (byte)0, (byte)100, (byte)0 })).Leaves);
        var old = MessagePackSerializer.Deserialize<HandOver>(MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null }));
        Assert.Equal((0u, false, 0u, false), (old.LeavesAt, old.Away, old.ReadyAt, old.Lamp));
    }

    [Fact]
    public void AnAimIsToldOfAnOtherAndAnOldSenderTellsOfNone()
    {
        var other = new Other(5, new State(1, 2, 3), AimGoesAt: 311_999_012, AimsAtYou: true);
        Assert.Equal(other, Codec.DecodeInternal<ShadowCopies>(Codec.EncodeInternal(new ShadowCopies(1, [other]))).Players[0]);
        Assert.Equal(27, ((object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(other))!).Length);
        var rarely = new Rarely(5, 0, 0, 100, 0, AimGoesAt: 311_999_012, AimsAtYou: true);
        Assert.Equal(rarely, MessagePackSerializer.Deserialize<IMessage>(Codec.Encode(rarely)));

        var old = MessagePackSerializer.Deserialize<Other>(MessagePackSerializer.Serialize(new object[] { 5, new State(1, 2, 3), (byte)0 }));
        Assert.Equal((0u, false), (old.AimGoesAt, old.AimsAtYou));
        var older = MessagePackSerializer.Deserialize<Rarely>(MessagePackSerializer.Serialize(new object[] { 5, (byte)0, (byte)0, (byte)100, (byte)0 }));
        Assert.Equal((0u, false), (older.AimGoesAt, older.AimsAtYou));
    }

    // It goes with what changes rarely, once when it begins and once when it ends, and the client puts it together again.
    [Fact]
    public void WhoIsLeavingIsSentWhenItChangesAndShown()
    {
        var (outbox, view) = (new Outbox(1), new View(1));
        (bool Leaves, int Rarely) Shown(uint turn, bool leaves)
        {
            var sent = outbox.Next(new WorldState(turn, [new Other(5, new State(1, 2, 3), Leaves: leaves)]), new State(0, 0, 0));
            WorldState? shown = null;
            foreach (var (_, message) in sent)
            {
                shown = view.Take(Codec.Decode(Codec.Encode(message)))?.Snapshot ?? shown;
            }

            return (shown!.Others.Single().Leaves, sent.Count(m => m.Message is Rarely));
        }

        Assert.Equal((false, 1), Shown(10, false));
        Assert.Equal((true, 1), Shown(11, true));
        Assert.Equal((true, 0), Shown(12, true));
        Assert.Equal((false, 1), Shown(13, false));
    }

    [Fact]
    public void AJobNowWithAWayRoundTripsAsAMessageWithAllFiveFieldsAndAnOlderOneIsSafe()
    {
        var sent = new JobNow(1, 40, true, 0, 2);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.Equal(1, back.StepsDone);
        Assert.Equal(40, back.TurnsIntoStep);
        Assert.True(back.Working);
        Assert.Equal(0, back.Pause);
        Assert.Equal(2, back.Way);

        var old = MessagePackSerializer.Serialize(new object[] { (byte)1, 40, true, (byte)0 });
        Assert.Equal(0, MessagePackSerializer.Deserialize<JobNow>(old).Way);
    }

    [Fact]
    public void AJobNowWithTheSilosOreRoundTripsAsAMessageWithAllSixFieldsAndAnOlderOneReadsMinusOne()
    {
        var sent = new JobNow(2, 0, false, 0, 2, 900);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.Equal(2, back.StepsDone);
        Assert.Equal(0, back.TurnsIntoStep);
        Assert.False(back.Working);
        Assert.Equal(0, back.Pause);
        Assert.Equal(2, back.Way);
        Assert.Equal(900, back.Ore);

        var old = MessagePackSerializer.Serialize(new object[] { (byte)2, 0, false, (byte)0, (byte)2 });
        Assert.Equal(-1, MessagePackSerializer.Deserialize<JobNow>(old).Ore);
    }

    [Fact]
    public void AJobNowWithADisturbanceRoundTripsAndAnOlderOneReadsNone()
    {
        var sent = new JobNow(1, 150, true, 0, 2, 1000, 1, 1, true);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.Equal(1, back.StepsDone);
        Assert.Equal(150, back.TurnsIntoStep);
        Assert.True(back.Working);
        Assert.Equal(0, back.Pause);
        Assert.Equal(2, back.Way);
        Assert.Equal(1000, back.Ore);
        Assert.Equal(1, back.Disturbance);
        Assert.Equal(1, back.DisturbancePhase);
        Assert.True(back.Alarm);

        var old = MessagePackSerializer.Deserialize<JobNow>(MessagePackSerializer.Serialize(new object[] { (byte)2, 0, false, (byte)0, (byte)2, 900 }));
        Assert.Equal(0, old.Disturbance);
        Assert.Equal(0, old.DisturbancePhase);
        Assert.False(old.Alarm);
    }

    [Fact]
    public void AJobNowWithAnotherHandRoundTripsAndAnOlderOneReadsFalse()
    {
        var sent = new JobNow(1, 0, false, 4, 2, 1000, 0, 0, false, true);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.True(back.OtherHand);
        Assert.Equal(4, back.Pause);

        var old = MessagePackSerializer.Deserialize<JobNow>(MessagePackSerializer.Serialize(new object[] { (byte)1, 0, false, (byte)0, (byte)2, 1000, (byte)0, (byte)0, false }));
        Assert.False(old.OtherHand);
    }

    [Fact]
    public void ADoSafelyRoundTripsAsAMessageWithItsFieldAndHasUnionTagTwentyFive()
    {
        var bytes = MessagePackSerializer.Serialize<IMessage>(new DoSafely(true));
        var back = Assert.IsType<DoSafely>(MessagePackSerializer.Deserialize<IMessage>(bytes));
        Assert.True(back.On);
        var array = MessagePackSerializer.Deserialize<object[]>(bytes);
        Assert.Equal(25, Convert.ToInt32(array[0], System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void AJobNowDoingItSafelyRoundTripsAndAnOlderOneReadsFalse()
    {
        var sent = new JobNow(0, 10, true, 0, 0, 1000, 0, 0, false, false, true, 4);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.True(back.Safely);
        Assert.Equal(4, back.SafelyWhy);

        var old = MessagePackSerializer.Deserialize<JobNow>(MessagePackSerializer.Serialize(new object[] { (byte)1, 0, false, (byte)0, (byte)2, 1000, (byte)0, (byte)0, false, false }));
        Assert.False(old.Safely);
        Assert.Equal(0, old.SafelyWhy);
    }

    [Fact]
    public void AJobNowSideBySideRoundTripsAndAnOlderOneReadsTheDefaults()
    {
        var sent = new JobNow(1, 0, false, 0, 2, 1000, Step: 2, DoneSteps: 0b0011, OthersOn: 0b0010, DisturbanceElsewhere: true);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.Equal((byte)2, back.Step);
        Assert.Equal((byte)0b0011, back.DoneSteps);
        Assert.Equal(0b0010, back.OthersOn);
        Assert.True(back.DisturbanceElsewhere);

        var old = MessagePackSerializer.Deserialize<JobNow>(MessagePackSerializer.Serialize(new object[] { (byte)1, 0, false, (byte)0, (byte)2, 1000, (byte)0, (byte)0, false, false, false, (byte)0 }));
        Assert.Null(old.Step);
        Assert.Null(old.DoneSteps);
        Assert.Equal(0, old.OthersOn);
        Assert.False(old.DisturbanceElsewhere);
    }

    [Fact]
    public void AJobNowWithTheOreCarriedRoundTripsAndAnOlderOneReadsTheDefaults()
    {
        var sent = new JobNow(4, 0, false, 0, 2, 900, Carried: 450);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.Equal(450, back.Carried);

        var old = MessagePackSerializer.Deserialize<JobNow>(MessagePackSerializer.Serialize(new object[] { (byte)1, 0, false, (byte)0, (byte)2, 1000, (byte)0, (byte)0, false, false, false, (byte)0, (byte)2, (byte)3, (byte)0, false }));
        Assert.Null(old.Carried);
    }

    // Key 17 was whether the lift lay on one anchor point. It is never used again, and what comes after it lies where it lay.
    [Fact]
    public void AJobNowLeavesKeySeventeenEmptyAndMovesNoneAfterIt()
    {
        var sent = new JobNow(4, 0, false, 0, 2, 900, Carried: 450, Job: 1, LockNow: 30, LockMax: 80, LockLowered: 20, Inside: 3);
        Assert.Equal(sent, Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent))));
        var keys = MessagePackSerializer.Deserialize<object?[]>(MessagePackSerializer.Serialize(sent));
        Assert.Equal(["450", null, "1", "30", "80", "20", "3"], keys[16..].Select(k => k?.ToString()));
    }

    [Fact]
    public void AJobNowOfTheRepairRoundTripsAndAnOlderOneReadsTheDefaults()
    {
        var sent = new JobNow(0, 0, false, 0, Job: 1, LockNow: 0, LockMax: 100, LockLowered: 10);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.Equal(1, back.Job);
        Assert.Equal(0, back.LockNow);
        Assert.Equal(100, back.LockMax);
        Assert.Equal(10, back.LockLowered);

        var old = MessagePackSerializer.Deserialize<JobNow>(MessagePackSerializer.Serialize(new object?[] { (byte)1, 0, false, (byte)0, (byte)2, 1000, (byte)0, (byte)0, false, false, false, (byte)0, (byte)2, (byte)3, (byte)0, false, 450, true }));
        Assert.Equal(0, old.Job);
        Assert.Null(old.LockNow);
        Assert.Equal(0, old.LockMax);
        Assert.Equal(0, old.LockLowered);
    }

    [Fact]
    public void TheSecondHandPauseTravels()
    {
        var sent = new JobNow(3, 0, false, (byte)JobPause.SecondHand, 2, 900, SafelyWhy: 9);
        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));
        Assert.Equal(5, back.Pause);
        Assert.Equal(9, back.SafelyWhy);
    }

    [Fact]
    public void AWelcomeKeepsTheSiloAndAnOlderOneHasNone()
    {
        var welcome = new Welcome(3, 42u, new State(1, 2, 3), "abc", 1, 7u, true, 2, true, true);
        var back = MessagePackSerializer.Deserialize<Welcome>(MessagePackSerializer.Serialize(welcome));
        Assert.True(back.Silo);

        var old = MessagePackSerializer.Serialize(new object[] { 3, 42u, new State(1, 2, 3), "abc", 1, 7u, true, 2, true });
        Assert.False(MessagePackSerializer.Deserialize<Welcome>(old).Silo);
    }

    [Fact]
    public void AWelcomeKeepsTheCarUnderKeyTwelveAndAnOlderOneHasNone()
    {
        var welcome = new Welcome(3, 42u, new State(1, 2, 3), "abc") with { Car = true };
        Assert.True(Assert.IsType<Welcome>(Codec.Decode(Codec.Encode(welcome))).Car);
        var fields = (object[])MessagePackSerializer.Deserialize<object>(MessagePackSerializer.Serialize(welcome))!;
        Assert.Equal(15, fields.Length);
        Assert.True((bool)fields[12]);
        Assert.False((bool)fields[13]);

        var old = MessagePackSerializer.Serialize(new object[] { 3, 42u, new State(1, 2, 3), "abc", 1, 7u, true, 2, true, true, true, true });
        var older = MessagePackSerializer.Deserialize<Welcome>(old);
        Assert.True(older.BuoyLine);
        Assert.False(older.Car);
    }

    [Fact]
    public void AJobNowRoundTripsAsAMessageWithAllFourFields()
    {
        var sent = new JobNow(2, 150, true, 1);

        var back = Assert.IsType<JobNow>(MessagePackSerializer.Deserialize<IMessage>(MessagePackSerializer.Serialize<IMessage>(sent)));

        Assert.Equal(2, back.StepsDone);
        Assert.Equal(150, back.TurnsIntoStep);
        Assert.True(back.Working);
        Assert.Equal((byte)JobPause.OutOfReach, back.Pause);
    }

    [Fact]
    public void APlayerStateKeepsTheLampsWishAndAnOlderOneWantsItOff()
    {
        var on = new PlayerState(5, new State(1, 2, 3), true);
        var back = MessagePack.MessagePackSerializer.Deserialize<PlayerState>(MessagePack.MessagePackSerializer.Serialize(on));
        Assert.True(back.Lamp);

        var old = MessagePack.MessagePackSerializer.Serialize(new object[] { 5u, new State(1, 2, 3) });
        Assert.False(MessagePack.MessagePackSerializer.Deserialize<PlayerState>(old).Lamp);
    }

    [Fact]
    public void ABackpackNowKeepsTheLampsCellAndAnOlderOneHasNone()
    {
        var backpack = new BackpackNow([], 0, [23], 18);
        var back = MessagePack.MessagePackSerializer.Deserialize<BackpackNow>(MessagePack.MessagePackSerializer.Serialize(backpack));
        Assert.Equal(18, back.LampThingId);

        var old = MessagePack.MessagePackSerializer.Serialize(new object?[] { Array.Empty<object>(), (byte)0, null });
        Assert.Equal(0, MessagePack.MessagePackSerializer.Deserialize<BackpackNow>(old).LampThingId);
    }

    [Fact]
    public void AHandOverKeepsTheChargeAndTheUnsentDrawAndEqualsItsCopy()
    {
        var handOver = new HandOver(3, new State(1, 2, 3), 4, Carried: [18, 1], ChargesWh: [23, 0], DrawnWh: [2, 0]);
        var back = Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver));

        Assert.Equal([23, 0], back.ChargesWh);
        Assert.Equal([2, 0], back.DrawnWh);
        Assert.Equal(handOver, back);
        Assert.True(back.IsValid());
        Assert.NotEqual(handOver, handOver with { DrawnWh = [3, 0] });
        Assert.NotEqual(handOver, handOver with { ChargesWh = [24, 0] });
    }

    [Fact]
    public void AnOlderHandOverWithoutKeysTenAndElevenIsValidWithBothEmpty()
    {
        int[] ids = [18, 1];
        var old = MessagePack.MessagePackSerializer.Serialize(new object?[] { 3, new State(1, 2, 3), null, 0L, (byte)0, (byte)0, (byte)100, (byte)0, 0u, ids });
        var back = MessagePack.MessagePackSerializer.Deserialize<HandOver>(old);

        Assert.Empty(back.ChargesWh);
        Assert.Empty(back.DrawnWh);
        Assert.True(back.IsValid());
    }

    [Fact]
    public void AHandOverWithChargesOfTheWrongLengthOrANegativeDrawIsNotValid()
    {
        var ok = new HandOver(3, new State(1, 2, 3), 4, Carried: [18, 1], ChargesWh: [23, 0], DrawnWh: [2, 0]);
        Assert.False((ok with { ChargesWh = [23] }).IsValid());
        Assert.False((ok with { DrawnWh = [-1, 0] }).IsValid());
        Assert.False((ok with { ChargesWh = [23, -1] }).IsValid());
        Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(ok with { DrawnWh = [-1, 0] })));
    }

    [Fact]
    public void AFullThingsNearWithTheWidestValuesFitsAPacket()
    {
        var wide = new CrateRecipeWire(1200, 1200, 1000, 30, 900, int.MaxValue);
        var things = Enumerable.Range(0, Cell.MaxThingsSent)
            .Select(i => new ThingSeen(int.MaxValue - i, i % 2 == 0 ? int.MinValue : int.MaxValue, int.MinValue, wide))
            .ToArray();

        var bytes = Codec.Encode(new ThingsNear(uint.MaxValue, things));

        Assert.True(bytes.Length <= Gametest.Rules.Sending.Outbox.MaxPacketBytes, $"{bytes.Length} bytes");
    }

    [Fact]
    public void ACrateRecipeSurvivesTheWire()
    {
        var back = CrateRecipeWire.Of(CrateRecipe.First).ToRecipe();

        Assert.Equal(CrateRecipe.First, back);
        Assert.Equal(5803, CrateMeasures.Of(back).WeightG);
    }

    [Fact]
    public void AFullTracesNearWithTheWidestValuesFitsAPacket()
    {
        var half = Gametest.Logic.CoarseMap.HalfSizeCm;
        var marks = Enumerable.Range(0, 48)
            .Select(i => new TraceMark(i % 2 == 0 ? half : -half, i % 2 == 0 ? -half : half, -18000, 100))
            .ToArray();

        var bytes = Codec.Encode(new TracesNear(uint.MaxValue, marks));

        Assert.True(bytes.Length <= Gametest.Rules.Sending.Outbox.MaxPacketBytes, $"{bytes.Length} bytes");
    }

    [Fact]
    public void EightCoarseMarksWithTheWidestValuesFitAPacket()
    {
        var marks = Enumerable.Range(0, 8)
            .Select(i => new CoarseMark(i % 2 == 0 ? short.MinValue : short.MaxValue, ushort.MaxValue, byte.MaxValue))
            .ToArray();

        var bytes = Codec.Encode(new CoarseMarks(uint.MaxValue, marks));

        Assert.True(bytes.Length <= Gametest.Rules.Sending.Outbox.MaxPacketBytes, $"{bytes.Length} bytes");
    }

    [Fact]
    public void AnOldWelcomeWithoutTheWorkSitesKeyHasNoWorkSites()
    {
        var old = MessagePackSerializer.Serialize(new object[] { 3, 42u, new State(1, 2, 3), "abc", 1, 7u, true, 2 });

        Assert.False(MessagePackSerializer.Deserialize<Welcome>(old).WorkSites);
    }

    [Fact]
    public void TheLedgerMessagesRoundTrip()
    {
        var book = new BookRequest("trial-1-1-100-g-3", "source:trial-grant", "player:3", 10, "grant");
        Assert.Equal(book, Codec.DecodeInternal<BookRequest>(Codec.EncodeInternal(book)));
        var reply = new BookReply("trial-1-1-100-g-3", 4);
        Assert.Equal(reply, Codec.DecodeInternal<BookReply>(Codec.EncodeInternal(reply)));
        var ask = new LedgerSumRequest();
        Assert.Equal(ask, Codec.DecodeInternal<LedgerSumRequest>(Codec.EncodeInternal(ask)));
        var sum = new LedgerSumReply(30, 40, 10, 7);
        Assert.Equal(sum, Codec.DecodeInternal<LedgerSumReply>(Codec.EncodeInternal(sum)));
    }

    [Fact]
    public void ALedgerMessageWithAnEmptyKeyOrAnUnknownOutcomeIsNotValid()
    {
        Assert.False(new BookRequest("", "player:1", "player:2", 1, "").IsValid());
        Assert.True(new BookRequest("k", "player:1", "player:2", 1, "").IsValid());
        Assert.False(new BookReply("", 0).IsValid());
        Assert.True(new BookReply("k", 6).IsValid());
        Assert.False(new BookReply("k", 7).IsValid());
        Assert.True(new BookReply("k", 4).IsValid());
        Assert.True(new LedgerSumReply(-1, 0, 0, 0).IsValid());
        Assert.False(new LedgerSumReply(0, -1, 0, 0).IsValid());
        Assert.Null(Codec.TryDecodeInternal<BookRequest>(Codec.EncodeInternal(new BookRequest("", "a", "b", 1, ""))));
    }

    [Fact]
    public void TheThingLedgerMessagesRoundTrip()
    {
        var book = new BookRequest("drop-1-3-40", "player:3", "ground", 1, "put down", "crate-1", -120, 4500);
        Assert.Equal(book, Codec.DecodeInternal<BookRequest>(Codec.EncodeInternal(book)));
        var ask = new ThingsRequest();
        Assert.Equal(ask, Codec.DecodeInternal<ThingsRequest>(Codec.EncodeInternal(ask)));
        var things = new ThingsReply([new ThingOwner("crate-1", "ground", -120, 4500), new ThingOwner("crate-2", "player:3", 0, 0)]);
        var back = Codec.DecodeInternal<ThingsReply>(Codec.EncodeInternal(things));
        Assert.Equal(things.Things, back.Things);
    }

    [Fact]
    public void ABookRequestWithoutAnAssetIsCellsAtNoPlace()
    {
        var book = new BookRequest("k", "source:trial-grant", "player:3", 10, "grant");
        Assert.Equal("cells", book.Asset);

        var old = MessagePackSerializer.Serialize(new object[] { "k", "source:trial-grant", "player:3", 10L, "grant" });
        var decoded = Codec.DecodeInternal<BookRequest>(old);

        Assert.Equal(book, decoded);
        Assert.Equal(("cells", 0, 0), (decoded.Asset, decoded.XCm, decoded.ZCm));
    }

    [Fact]
    public void ABookRequestCarriesItsSenderAndFence()
    {
        var book = new BookRequest("k", "player:1", "player:2", 1, "", Server: 2, Fence: 17);
        var back = Codec.DecodeInternal<BookRequest>(Codec.EncodeInternal(book));
        Assert.Equal((2, 17L), (back.Server, back.Fence));
        Assert.Equal(book, back);
    }

    [Fact]
    public void ABookRequestFromBeforeDecodesWithNoSender()
    {
        var old = MessagePackSerializer.Serialize(new object[] { "k", "a", "b", 1L, "r", "cells", 0, 0 });
        var back = Codec.DecodeInternal<BookRequest>(old);
        Assert.Equal((0, 0L), (back.Server, back.Fence));
    }

    [Fact]
    public void ABookRequestWithANegativeServerIsNotValid()
    {
        Assert.False(new BookRequest("k", "a", "b", 1, "", Server: -1).IsValid());
        Assert.True(new BookRequest("k", "a", "b", 1, "", Server: 0).IsValid());
    }

    [Fact]
    public void AThingsMessageWithNothingMissingIsValid()
    {
        Assert.False(new BookRequest("k", "player:1", "ground", 1, "", null!).IsValid());
        Assert.True(new ThingsRequest().IsValid());
        Assert.True(new ThingsReply([]).IsValid());
        Assert.False(new ThingsReply(null!).IsValid());
        Assert.False(new ThingsReply([null!]).IsValid());
        Assert.False(new ThingsReply([new ThingOwner(null!, "ground", 0, 0)]).IsValid());
        Assert.False(new ThingsReply([new ThingOwner("crate-1", null!, 0, 0)]).IsValid());
        Assert.True(new ThingsReply([new ThingOwner("crate-1", "ground", 0, 0)]).IsValid());
    }
}
