using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;
using MessagePack;

namespace Gametest.Rules.Tests.Fights;

// What a fight has made of a player goes along: to another cell server whole, into a save and out of it on a server that takes over,
// and back in with whoever comes again. The figures are the tests' own: a suit of 400, a body of 60, a pause of 0.8 s.
public class FightHandedOverTests
{
    private const ulong Seed = 0x9E37_79B9_7F4A_7C15;
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const byte Heavy = (byte)FightAbility.CoveringFire;
    private const int One = 1;
    private const int Two = 2;
    private const int Three = 3;

    // The turn before the first, and one in which a server falls or a player is saved.
    private const uint Start = 1_000;
    private const uint Cools = 3;

    private static readonly FightFigures Ours = new()
    {
        PauseTurns = 8,
        BetweenRepliesTurns = 9,
        PressKeptTurns = 4,
        SuitTenths = 4_000,
        BodyTenths = 600,
        HarmVariesPerMille = 300,
        HeatCools = (int)Cools,
        HeatCostsFrom = 1_000,
        HeatCostsPerMille = 400,
        HeatOverFrom = 9_500,
        OverHarmPerMille = 1_100,
        LockGrows = 900,
        LockGrowsSlow = 250,
        ShowsTurns = 40,
        LockLostPerTenth = 4,
        StoppedHeatPerMille = 300,
        StoppedRecoveryPerMille = 600,
        LockKeptTurns = 30,
        ThinLets = 700,
        SolidLets = 250,
        Reach = new(130, 60),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [FightAbility.ControlledBurst] = new(FightKind.Action, 0, 310, 900, 0, false),
            [FightAbility.CoveringFire] = new(FightKind.Heavy, 6, 1_000, 2_500, 55, false),
            [FightAbility.CoolingPulse] = new(FightKind.Reply, 0, 0, -100, 500, true),
        },
    };

    private static readonly State AtTwo = new(2_000, 0, 0);

    // The same two stay on one server and are handed over in the middle of their fight, and nothing tells the two fights apart, to the
    // turn and to the tenth: whether the hand-over takes a turn or three, to a server that has run no turn yet, or one that stood still.
    [Theory]
    [InlineData(1, "runs")]
    [InlineData(3, "runs")]
    [InlineData(3, "is new")]
    [InlineData(1, "stood still")]
    public void WhoeverIsHandedOverKeepsLockHeatAndSuit(uint turnsBetween, string there)
    {
        var (alone, from, to) = (New(), New(), New(empty: true));
        var turn = Start;
        foreach (var cell in new[] { alone, from })
        {
            turn = Start;
            Assert.Equal((Two, One), (cell.Mark(One, turn), cell.Mark(Two, turn)));
            turn = Run(cell, turn, 14);
            cell.Press(One, Burst, 1, ++turn);
            Turn(cell, turn);
            Pulses(cell, One, turn);
            turn = Run(cell, turn, 2);
        }

        var (one, two) = (from.FighterOf(One)!, from.FighterOf(Two)!);
        Assert.True(one is { Heat: > 0, Lock: > 0 and < FightLock.Full, Told: > 0 } && one.ActsFrom > turn + turnsBetween && one.ReadyFrom(FightAbility.CoolingPulse) > turn + turnsBetween, "he has nothing to take along");
        Assert.True(two is { SuitTenths: < 4_000, Lock: > 0 and < FightLock.Full }, "he is not hurt, or has no lock");

        HandOver[] sent = [Travels(from.Release(One)!), Travels(from.Release(Two)!)];
        Assert.Equal((null, null), (from.FighterOf(One), from.FighterOf(Two)));
        if (there != "is new")
        {
            to.Tick(there == "runs" ? turn + turnsBetween - 1 : turn - 20);
        }

        Run(alone, turn, turnsBetween - 1);
        turn += turnsBetween;
        Array.ForEach(sent, s => to.Adopt(s));
        IsMirrored(to);
        Turn(alone, turn);
        Turn(to, turn);
        AreAlike(alone, to);

        var fell = false;
        for (byte press = 1; !fell; press++)
        {
            Assert.True(press < 250, "nobody ever falls");
            turn++;
            foreach (var cell in new[] { alone, to })
            {
                cell.Press(One, Burst, press, turn);
                cell.Press(Two, Burst, press, turn);
            }

            var (events, others) = (Turn(alone, turn), Turn(to, turn));
            Assert.Equal(events, others);
            Assert.Equal(alone.AnswersToTell(), to.AnswersToTell());
            AreAlike(alone, to);
            fell = events.Any(e => e.Kind == FightEventKind.Fell);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMarkOnOneUnknownThereGoes(bool isSaved)
    {
        var (fallen, turn) = Fighting();
        var to = New(empty: true);
        to.Tick(turn);
        if (isSaved)
        {
            to.TakeSave([RowOf(fallen, One, turn)]);
            to.Expect(One);
            Assert.Equal(UpdateResult.TakenUp, to.Update(One, new PlayerState(10, default)));
        }
        else
        {
            to.Adopt(Travels(fallen.Release(One)!));
        }

        Assert.Equal(Two, to.FighterOf(One)!.Marked);
        Turn(to, ++turn);
        Assert.Equal((null, 0), (to.FighterOf(One)!.Marked, to.FighterOf(One)!.Lock));
        Assert.Equal((0, 0), LockOf(to, One));

        // Also when that one comes a turn later.
        to.Adopt(Travels(fallen.Release(Two)!));
        Turn(to, turn + 1);
        Assert.Null(to.FighterOf(One)!.Marked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AReplacedServerStartsFromTheSave(bool away)
    {
        var (fallen, turn) = Fighting();
        Harms(fallen, Two, 1_605, turn);
        var row = RowOf(fallen, Two, turn);
        var then = fallen.FighterOf(Two)!;
        var (heat, actsFrom, told) = (then.Heat, then.ActsFrom, then.Told);
        Assert.True(heat > 60 * Cools && actsFrom > turn && told > 0, "he has nothing to be saved");

        // What happened after the save nobody knows.
        Run(fallen, turn, 40);
        Harms(fallen, Two, 1_000, turn + 40);

        var cell = TakesUp(row, null, turn + 40, away);
        var he = cell.FighterOf(Two)!;
        Assert.Equal((2_395, 600), Left(cell, Two));
        Assert.Equal(heat - (41 * (int)Cools), he.Heat);
        Assert.Equal((actsFrom, told, turn + 498), (he.ActsFrom, he.Told, he.ReadyFrom(FightAbility.CoolingPulse)));
        Assert.Equal(new Condition(60, BodyState.Healthy), Of(cell, Two));
    }

    // Nobody saw the turns between, and as many as that would else be a full lock.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AfterAServersFallTheMarkIsKeptAndTheLockBeginsAnew(bool isNew)
    {
        var (fallen, turn) = Fighting();
        turn = Run(fallen, turn, 60);
        Assert.Equal((FightLock.Full, FightLock.Full), (fallen.FighterOf(One)!.Lock, fallen.FighterOf(Two)!.Lock));
        SavedPlayer[] rows = [RowOf(fallen, One, turn), RowOf(fallen, Two, turn)];

        var cell = New(empty: true);
        if (!isNew)
        {
            cell.Tick(turn + 39);
        }

        cell.TakeSave(rows);
        foreach (var (id, at) in new[] { (One, default), (Two, AtTwo) })
        {
            cell.Expect(id);
            Assert.Equal(UpdateResult.TakenUp, cell.Update(id, new PlayerState(10, at)));
            Assert.Equal((3 - id, 0), LockOf(cell, id));
        }

        Turn(cell, turn + 40);
        Assert.Equal(((Two, 0), (One, 0)), (LockOf(cell, One), LockOf(cell, Two)));
        Turn(cell, turn + 41);
        Assert.Equal(((Two, 25), (One, 25)), (LockOf(cell, One), LockOf(cell, Two)));

        // The heat has cooled for all of them.
        Assert.Equal(fallen.FighterOf(Two)!.Heat - (41 * (int)Cools), cell.FighterOf(Two)!.Heat);
    }

    // A hand-over goes again when the server it went to fell, and then nobody saw the turns between. Else one has the lock he had.
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void OnlyWhoIsHandedOverAgainHasHisLockBegunAnew(bool again, bool isNew)
    {
        var (from, turn) = Fighting();
        turn = Run(from, turn, 60);
        var heat = from.FighterOf(Two)!.Heat;
        HandOver[] sent = [Travels(from.Release(One)!), Travels(from.Release(Two)!)];
        Assert.All(sent, s => Assert.Equal(FightLock.Full, s.Fight!.Lock));

        var cell = New(empty: true);
        if (!isNew)
        {
            cell.Tick(turn + 39);
        }

        Array.ForEach(sent, s => cell.Adopt(s, again));
        IsMirrored(cell);
        var (first, next) = again ? (0, 25) : (1_000, 1_000);
        Assert.Equal(((Two, first), (One, first)), (LockOf(cell, One), LockOf(cell, Two)));
        Turn(cell, turn + 40);
        Assert.Equal(((Two, first), (One, first)), (LockOf(cell, One), LockOf(cell, Two)));
        Turn(cell, turn + 41);
        Assert.Equal(((Two, next), (One, next)), (LockOf(cell, One), LockOf(cell, Two)));
        Assert.Equal(heat - (41 * (int)Cools), cell.FighterOf(Two)!.Heat);
    }

    // He closed his window after the save, which still says whom he had marked.
    [Fact]
    public void WhoHasNoWindowIsTakenUpWithNobodyMarked()
    {
        var (fallen, turn) = Fighting();
        var row = RowOf(fallen, Two, turn);
        Assert.Equal(One, row.Player.Fight!.Marked);
        var cell = New(empty: true);
        cell.Tick(turn);
        cell.Adopt(Travels(fallen.Release(One)!));
        cell.TakeSave([row]);
        cell.Expect(Two);
        cell.WindowLeft(Two);
        Turn(cell, ++turn);

        Assert.Null(cell.FighterOf(Two)!.Marked);
        Assert.Equal((0, 0), LockOf(cell, Two));
        Turn(cell, turn + 1);
        Assert.Null(cell.FighterOf(Two)!.Marked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoFellAfterTheSaveLies(bool away)
    {
        var (fallen, turn) = Fighting();
        var row = RowOf(fallen, Two, turn);
        Harms(fallen, Two, 4_600, turn);

        // Whom he had marked when he was saved stands there too, and he has let go of him.
        var cell = TakesUp(row, CopyOf(fallen, Two), turn + 10, away, beside: Travels(fallen.SaveOf(One)!));
        Assert.Equal((0, 0), Left(cell, Two));
        Assert.Equal(new Condition(0, BodyState.Downed), Of(cell, Two));
        Assert.Null(cell.FighterOf(Two)!.Marked);
        cell.Press(Two, Burst, 1, turn + 12);
        Assert.Empty(Turn(cell, turn + 12));
        Assert.Equal((byte)FightRefusal.Down, Assert.Single(cell.AnswersToTell()).Answer.Why);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoWasHitAfterTheSaveIsNotGivenItBack(bool away)
    {
        var (fallen, turn) = Fighting();
        Harms(fallen, Two, 800, turn);
        var row = RowOf(fallen, Two, turn);
        Assert.Equal(80, row.Player.Suit);
        var heat = fallen.FighterOf(Two)!.Heat;
        Harms(fallen, Two, 1_600, turn);

        var cell = TakesUp(row, CopyOf(fallen, Two), turn + 10, away);
        Assert.Equal((1_600, 600), Left(cell, Two));
        Assert.Equal(new Condition(40, BodyState.Healthy), Of(cell, Two));

        // The heat no neighbour is told, so it is the save's.
        Assert.Equal(heat - (11 * (int)Cools), cell.FighterOf(Two)!.Heat);

        // And one whose suit was spent has not a whole body.
        Harms(fallen, Two, 1_700, turn);
        Assert.Equal((0, 599), Left(TakesUp(row, CopyOf(fallen, Two), turn + 10, away), Two));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoStoodUpAfterTheSaveStands(bool away)
    {
        var (fallen, turn) = Fighting();
        Harms(fallen, Two, 4_600, turn);
        var row = RowOf(fallen, Two, turn);
        Assert.Equal((byte)BodyState.Downed, row.Player.Body);
        fallen.FighterOf(Two)!.Mend(Ours);
        Turn(fallen, turn + 1);

        var cell = TakesUp(row, CopyOf(fallen, Two), turn + 10, away);
        Run(cell, turn + 11, 20);
        Assert.Equal((4_000, 600), Left(cell, Two));
        Assert.Equal(Condition.Fresh, Of(cell, Two));
    }

    [Theory]
    [InlineData(1_605, 2_395, 600, false)]
    [InlineData(1_605, 2_395, 600, true)]
    [InlineData(4_460, 0, 140, false)]
    public void WhatTheNeighbourSawUnchangedIsTheSavesOwn(int harm, int suit, int body, bool away)
    {
        var (fallen, turn) = Fighting();
        Harms(fallen, Two, harm, turn);

        Assert.Equal((suit, body), Left(TakesUp(RowOf(fallen, Two, turn), CopyOf(fallen, Two), turn + 10, away), Two));
    }

    // He was saved hot and hurt, and then the trial made all whole.
    [Theory]
    [InlineData(null, 4_000)]
    [InlineData(100, 4_000)]
    [InlineData(40, 1_600)]
    public void WhoWasSavedBeforeAllWereMadeWholeIsWholeAndCool(int? shown, int suit)
    {
        var (fallen, turn) = Fighting();
        Harms(fallen, One, 1_605, turn);
        var row = RowOf(fallen, One, turn);
        var cell = new Cell { Fight = new(Ours, Seed, "{}"), Trial = new(new TrialRules(60, 100), _ => AtTwo) };
        cell.Tick(turn + 150);
        cell.Adopt(new HandOver(Three, AtTwo, 20, DownedAt: turn + 10));
        Turn(cell, turn + 151);
        if (shown is { } percent)
        {
            cell.SetShadows(2, [CopyOf(fallen, One) with { Suit = (byte)percent }], turn + 151);
            cell.DropShadowsOf(2);
        }

        cell.TakeSave([row]);
        cell.Expect(One);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(One, new PlayerState(10, default)));

        var he = cell.FighterOf(One)!;
        Assert.Equal((suit, 600, 0), (he.SuitTenths, he.BodyTenths, he.Heat));
        Assert.True(he.ActsFrom <= turn + 152 && he.ReadyFrom(FightAbility.CoolingPulse) <= turn + 152, "he still waits for something");
    }

    // Its row has every field but the last, as a build without the fight wrote it, and so has a hand-over of such a server.
    [Theory]
    [InlineData(41, BodyState.Healthy, 1_640, 600)]
    [InlineData(41, BodyState.Damaged, 1_640, 599)]
    [InlineData(0, BodyState.Downed, 0, 0)]
    public void ASaveFromBeforeTheFightIsRead(byte suit, BodyState body, int suitTenths, int bodyTenths)
    {
        var row = Codec.EncodeInternal(new HandOver(One, AtTwo, 5, Suit: suit, Body: (byte)body, Fight: new(1, 1, 1, 1, 1, 1, 1, 1, [], 1, 1)));
        var fields = (object[])MessagePackSerializer.Deserialize<object>(row)!;
        Assert.Equal(27, fields.Length);
        var old = Codec.DecodeInternal<HandOver>(MessagePackSerializer.Serialize<object>(fields[..25]));
        Assert.Null(old.Fight);

        var cell = New(empty: true);
        cell.Tick(Start);
        cell.TakeSave([new SavedPlayer(old, 0, 0, 0, Start - 20)]);
        cell.Expect(One);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(One, new PlayerState(10, AtTwo)));
        cell.Adopt(old with { PlayerId = Two });

        foreach (var id in new[] { One, Two })
        {
            Assert.Equal((suitTenths, bodyTenths), Left(cell, id));
            Assert.Equal((0, null, 0u), (cell.FighterOf(id)!.Heat, cell.FighterOf(id)!.Marked, cell.FighterOf(id)!.ActsFrom));
        }
    }

    [Fact]
    public void WhoComesInAnewIsAsHurtAsHeWas()
    {
        var (cell, turn) = Fighting();
        Harms(cell, One, 4_460, turn);
        Assert.True(cell.FighterOf(One)!.Heat > 0);
        var last = Codec.DecodeInternal<LastSeen>(Codec.EncodeInternal(cell.LastSeenOf(One)!));
        cell.Leave(One);
        var world = Evening();
        world.Join(One);
        world.Saw(One, last);
        world.Leave(One);

        ComesIn(cell, world.Join(One));
        var he = cell.FighterOf(One)!;
        Assert.Equal((0, 140, 0), (he.SuitTenths, he.BodyTenths, he.Heat));
        Assert.Equal((null, 0u, 0u), (he.Marked, he.ActsFrom, he.ReadyFrom(FightAbility.CoolingPulse)));
        Assert.Equal(new Condition(0, BodyState.Damaged), Of(cell, One));

        // Where there is no fight nothing is said of it.
        var other = new Cell();
        other.Join(One, default, "abc");
        Assert.Null(other.LastSeenOf(One)!.BodyTenths);
        Assert.Null(other.SaveOf(One)!.Fight);
        Assert.Null(other.Release(One)!.Fight);
    }

    [Theory]
    [InlineData(4_460, 0, 140, BodyState.Damaged)]
    [InlineData(1_600, 2_400, 600, BodyState.Healthy)]
    [InlineData(4_600, 0, 0, BodyState.Downed)]
    public void AWoundFollowsOverTheNight(int harm, int suit, int body, BodyState said)
    {
        var (cell, turn) = Fighting();
        Harms(cell, One, harm, turn);
        var world = Evening();
        world.Resume([RowOf(cell, One, turn)]);

        var next = New(empty: true);
        ComesIn(next, world.Join(One));
        Assert.Equal((suit, body), Left(next, One));
        Assert.Equal(said, Of(next, One).Body);
        Assert.Equal((0, null), (next.FighterOf(One)!.Heat, next.FighterOf(One)!.Marked));
    }

    [Theory]
    [InlineData(BodyState.Healthy, 600)]
    [InlineData(BodyState.Damaged, 599)]
    [InlineData(BodyState.Downed, 0)]
    public void ABodyKnownOnlyByItsStateIsNeverWholeWhenHurt(BodyState body, int tenths)
    {
        var condition = new Condition(body == BodyState.Healthy ? 70 : 0, body);
        var cell = New(empty: true);
        cell.Join(One, default, "abc", condition: condition);
        cell.Adopt(new HandOver(Two, AtTwo, 5, Suit: (byte)condition.Suit, Body: (byte)body));
        Assert.Equal((tenths, tenths), (cell.FighterOf(One)!.BodyTenths, cell.FighterOf(Two)!.BodyTenths));
        Assert.Equal((condition, condition), (Of(cell, One), Of(cell, Two)));

        // One that a neighbour showed, and that no save has.
        var shown = new Other(Two, AtTwo, Suit: (byte)condition.Suit, Body: (byte)body);
        Assert.Equal(tenths, TakesUp(null, shown, Start, away: false).FighterOf(Two)!.BodyTenths);
        Assert.Equal(tenths, TakesUp(null, shown, Start, away: true).FighterOf(Two)!.BodyTenths);
    }

    // The file may have been changed since he left.
    [Fact]
    public void NobodyComesInWithMoreThanAWholeBody()
    {
        var cell = New(empty: true);
        cell.Join(One, default, "abc", condition: new(50, BodyState.Healthy), bodyTenths: 900);
        Assert.Equal((2_000, 600), Left(cell, One));
    }

    [Fact]
    public void TwoHandOversWithTheSameFightAreEqual()
    {
        var one = WithAFight();
        Assert.Equal(one, WithAFight());
        Assert.Equal(one.GetHashCode(), WithAFight().GetHashCode());
        Assert.Equal(one, Travels(one));
        Assert.True(one.IsValid());

        var fight = one.Fight!;
        SavedFight[] others =
        [
            fight with { SuitTenths = 0 }, fight with { BodyTenths = 0 }, fight with { Heat = 0 }, fight with { Reckoned = 0 }, fight with { ActsFrom = 0 }, fight with { RepliesFrom = 0 }, fight with { ShowsUntil = 0 },
            fight with { Told = 0 }, fight with { ReadyFrom = [9, 10, 12] }, fight with { ReadyFrom = [9, 10] }, fight with { Marked = 0 }, fight with { Lock = 0 },
        ];
        Assert.All(others, o => Assert.NotEqual(one, one with { Fight = o }));
        Assert.All(others, o => Assert.NotEqual(one.GetHashCode(), (one with { Fight = o }).GetHashCode()));
        Assert.All(others, o => Assert.Equal(o, Travels(one with { Fight = o }).Fight));
        Assert.NotEqual(one, one with { Fight = null });
        Assert.NotEqual(one with { Fight = null }, one);

        SavedFight[] wrong =
        [
            fight with { SuitTenths = -1 }, fight with { SuitTenths = 100_001 }, fight with { BodyTenths = -1 }, fight with { BodyTenths = 100_001 }, fight with { Heat = -1 }, fight with { Heat = 10_001 },
            fight with { Marked = -1 }, fight with { Lock = -1 }, fight with { Lock = 10_001 }, fight with { ReadyFrom = [1, 2, 3, 4, 5] }, fight with { ReadyFrom = null! },
        ];
        Assert.All(wrong, w => Assert.False((one with { Fight = w }).IsValid(), $"{w}"));

        // The last of them cannot even be written, and is compared all the same.
        Assert.Equal(wrong[^1].GetHashCode(), (fight with { ReadyFrom = null! }).GetHashCode());
        Assert.NotEqual(wrong[^1].GetHashCode(), fight.GetHashCode());
        Assert.All(wrong[..^1], w => Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(one with { Fight = w }))));

        static HandOver WithAFight() => new(3, new State(1, 2, 3), 4, Fight: new(1, 2, 3, 4, 5, 6, 7, 8, [9, 10, 11], 12, 13));
    }

    [Fact]
    public void TwoSavedFightsThatDifferInTheAimAreNotEqual()
    {
        Assert.Equal(Aiming(), Aiming());
        Assert.Equal(Aiming().GetHashCode(), Aiming().GetHashCode());
        Assert.True(Aiming().IsValid());
        Assert.Equal(Aiming(), Travels(new(3, default, 4, Fight: Aiming())).Fight);
        Assert.Equal((FightAbility.CoveringFire, 14u, 20u, 21u), (Aiming().ToFighterSaved().Aims, Aiming().ToFighterSaved().AimsFrom, Aiming().ToFighterSaved().GoesAt, Aiming().ToFighterSaved().OnlyWalksUntil));
        var saved = Aiming() with { AimBeganXCm = 0, AimBeganZCm = 0, SlowedIn = 0, PutBack = null, HasWorked = false };
        Assert.Equal((30, 31u), (saved.AimsAt, saved.HiddenSince));
        Assert.Equal(saved, SavedFight.Of(Aiming().ToFighterSaved()));
        Assert.Null((Aiming() with { Aims = 0 }).ToFighterSaved().Aims);

        var fight = Aiming();
        SavedFight[] others =
        [
            fight with { Aims = 0 }, fight with { AimsFrom = 13 }, fight with { GoesAt = 22 }, fight with { OnlyWalksUntil = 0 }, fight with { AimBeganXCm = 0 }, fight with { AimBeganZCm = 0 }, fight with { SlowedIn = 0 },
            fight with { AimsAt = 0 }, fight with { HasWorked = false }, fight with { HiddenSince = 0 }, fight with { PutBack = null }, fight with { PutBack = fight.PutBack!.Value with { To = null } }, fight with { PutBack = fight.PutBack!.Value with { In = 1 } }, fight with { PutBack = fight.PutBack!.Value with { HeardTurn = 1 } },
        ];
        Assert.All(others, o => Assert.NotEqual(fight, o));
        Assert.All(others, o => Assert.NotEqual(fight.GetHashCode(), o.GetHashCode()));
        Assert.All(others, o => Assert.Equal(o, Travels(new(3, default, 4, Fight: o)).Fight));

        // An aim is for an ability there is, and takes a turn at least.
        SavedFight[] wrong = [fight with { Aims = 99 }, fight with { GoesAt = 14 }, fight with { GoesAt = 13 }, fight with { GoesAt = 0 }, fight with { AimsAt = -1 }];
        Assert.All(wrong, w => Assert.False(w.IsValid(), $"{w}"));
        Assert.All(wrong, w => Assert.Null(Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(new HandOver(3, default, 4, Fight: w)))));
        Assert.True((fight with { Aims = 0, AimsFrom = 0, GoesAt = 0 }).IsValid());

        static SavedFight Aiming() => new(1, 2, 3, 4, 5, 6, 7, 8, [9, 10, 11], 12, 13, Heavy, 14, 20, 21, 22, -23, 24, new(new State(25, 26, 27), 28, 29), 30, true, 31);
    }

    // Its row has eleven fields, as a build without the heavy shot wrote it.
    [Fact]
    public void AnOldSaveIsReadWithoutThem()
    {
        var (fallen, turn) = Fighting();
        var row = RowOf(fallen, Two, turn).Player;
        var fields = (object[])MessagePackSerializer.Deserialize<object>(Codec.EncodeInternal(row))!;
        var fight = (object[])fields[25];
        Assert.Equal(22, fight.Length);
        fields[25] = fight[..11];
        var old = Codec.DecodeInternal<HandOver>(MessagePackSerializer.Serialize<object>(fields));
        Assert.Equal(row, old);
        Assert.Equal((0, 0u, 0u, 0u), (old.Fight!.Aims, old.Fight.AimsFrom, old.Fight.GoesAt, old.Fight.OnlyWalksUntil));

        var cell = TakesUp(new(old, 0, 0, 0, turn), null, turn + 1, away: false);
        var (he, was) = (cell.FighterOf(Two)!, fallen.FighterOf(Two)!);
        Assert.Equal((null, false, was.ActsFrom, was.SuitTenths), (he.Aims, he.OnlyWalks(turn + 1), he.ActsFrom, he.SuitTenths));
    }

    // Nobody saw the turns between, so nobody was told of it: he waits as if he had fired, and it has cost him no heat.
    [Theory]
    [InlineData("saved")]
    [InlineData("saved, and has no window")]
    [InlineData("handed over again")]
    public void AnAimIsLetGoInASave(string he)
    {
        var (fallen, turn) = Fighting();
        turn = Run(fallen, turn, 60);
        Aims(fallen, Two, AtTwo, ++turn);
        turn = Run(fallen, turn, 1);
        var then = fallen.FighterOf(Two)!;
        var (heat, actsFrom, readyFrom) = (then.Heat, then.ActsFrom, then.ReadyFrom(FightAbility.CoveringFire));
        Assert.Equal((turn - 1 + 6 + 8, turn - 1 + 55), (actsFrom, readyFrom));

        Cell cell;
        if (he == "handed over again")
        {
            cell = New(empty: true);
            cell.Tick(turn + 1);
            cell.Adopt(Travels(fallen.Release(Two)!), again: true);
            Run(cell, turn + 1, 2);
        }
        else
        {
            var row = RowOf(fallen, Two, turn);
            Assert.Equal(Heavy, row.Player.Fight!.Aims);
            cell = TakesUp(row, null, turn + 2, away: he != "saved");
        }

        var him = cell.FighterOf(Two)!;
        Assert.Equal((null, 0u, 0u), (him.Aims, him.AimsFrom, him.GoesAt));
        Assert.Equal((actsFrom, readyFrom, heat - (3 * (int)Cools)), (him.ActsFrom, him.ReadyFrom(FightAbility.CoveringFire), him.Heat));
        for (var on = turn + 4; on < turn + 14; on++)
        {
            Assert.Empty(Turn(cell, on));
            Assert.Empty(cell.AnswersToTell());
        }
    }

    [Fact]
    public void AClosedWindowKeepsTheBodyInTheFight()
    {
        var (cell, turn) = Fighting();
        Assert.True(cell.WindowLeft(Two));
        Assert.Equal((null, 0), (cell.FighterOf(Two)!.Marked, cell.FighterOf(Two)!.Lock));
        Assert.Equal((0, 0), LockOf(cell, Two));
        Assert.Equal(Two, cell.FighterOf(One)!.Marked);

        Harms(cell, Two, 4_500, turn);
        turn = Run(cell, turn, 8);
        cell.Press(One, Burst, 1, ++turn);
        Assert.Contains(Turn(cell, turn), e => e is { Kind: FightEventKind.Fell, Who: Two });
        Assert.Equal(new Condition(0, BodyState.Downed), Of(cell, Two));
        Assert.True(cell.IsAway(Two));
    }

    // Player 1 at the origin and player 2 20 m east of it, both still; or nobody yet.
    private static Cell New(bool empty = false)
    {
        var cell = new Cell { Fight = new(Ours, Seed, "{}"), LogOut = true };
        if (!empty)
        {
            cell.Tick(Start);
            cell.Join(One, default, "abc");
            cell.Join(Two, AtTwo, "abc");
        }

        return cell;
    }

    // Both have the other marked and are on their way to a full lock; both have just fired and cooled themselves. Both suits are whole.
    private static (Cell Cell, uint Turn) Fighting()
    {
        var cell = New();
        Assert.Equal((Two, One), (cell.Mark(One, Start), cell.Mark(Two, Start)));
        var turn = Run(cell, Start, 10) + 1;
        cell.Press(One, Burst, 1, turn);
        cell.Press(Two, Burst, 1, turn);
        Turn(cell, turn);
        Pulses(cell, One, turn);
        Pulses(cell, Two, turn);
        cell.FighterOf(One)!.Mend(Ours);
        cell.FighterOf(Two)!.Mend(Ours);
        turn = Run(cell, turn, 2);
        Assert.True(cell.FighterOf(One) is { Marked: Two, Lock: > 0 and < FightLock.Full, Heat: > 700 }, "he is not in the middle of it");
        return (cell, turn);
    }

    // The rules take it straight, since a cell has not opened that key: from then on he waits for its recovery.
    private static void Pulses(Cell cell, int who, uint turn)
    {
        var told = new List<FightEvent>();
        new FightTurn(Ours, Seed).Run(turn, cell.Members.ToDictionary(m => m.PlayerId, m => cell.FighterOf(m.PlayerId)!), [new(who, FightAbility.CoolingPulse)], new Nothing(), told);
        Assert.Equal(FightEventKind.Went, Assert.Single(told).Kind);
    }

    // He stands where he is said to, and begins to take aim in this turn.
    private static void Aims(Cell cell, int who, State at, uint turn)
    {
        cell.Update(who, new PlayerState(1, at));
        cell.Update(who, new PlayerState(2, at));
        cell.Press(who, Heavy, 2, turn);
        Turn(cell, turn);
        Assert.Equal((FightAbility.CoveringFire, turn), (cell.FighterOf(who)!.Aims, cell.FighterOf(who)!.AimsFrom));
    }

    // Harmed so much from nowhere, in the turn that was run last.
    private static void Harms(Cell cell, int whom, int tenths, uint turn)
    {
        new FightTurn(Ours, Seed).Take(turn, cell.FighterOf(whom)!, 99, tenths, FightAbility.ControlledBurst, []);
        cell.RunFight(turn);
        cell.Tick(turn);
    }

    // Player 2 on another server two turns after it was taken up there, in this turn or the next: by its client's state, or, when it is
    // away, by the server itself. What a neighbour showed of it last is what the server that fell sent.
    private static Cell TakesUp(SavedPlayer? row, Other? shown, uint turn, bool away, HandOver? beside = null)
    {
        var cell = New(empty: true);
        cell.Tick(turn - 1);
        if (shown is not null)
        {
            cell.SetShadows(2, [shown], turn - 1);
            cell.DropShadowsOf(2);
        }

        if (beside is not null)
        {
            cell.Adopt(beside);
        }

        cell.TakeSave(row is null ? [] : [row]);
        cell.Expect(Two);
        if (away)
        {
            Assert.False(cell.WindowLeft(Two));
        }
        else
        {
            Assert.Equal(UpdateResult.TakenUp, cell.Update(Two, new PlayerState(10, AtTwo)));
        }

        Run(cell, turn - 1, 2);
        Assert.Equal(away, cell.IsAway(Two));
        return cell;
    }

    private static World Evening()
    {
        var preset = OutpostPresetTests.Load("evening");
        return new World(preset, new Registry(preset.Partition, preset.CellManager));
    }

    // As the cell server does with the world module's answer.
    private static void ComesIn(Cell cell, JoinReply reply)
    {
        reply = Codec.DecodeInternal<JoinReply>(Codec.EncodeInternal(reply));
        Assert.True(reply.Returns);
        cell.Join(One, reply.Place, "abc", reply.PlaceNumber, (HelmetKind)reply.Helmet, new(reply.Suit, (BodyState)reply.Body), reply.CalledAt, returns: true, bodyTenths: reply.BodyTenths);
        IsMirrored(cell);
    }

    private static HandOver Travels(HandOver handOver) => Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(handOver));

    // As the saving service gives it back.
    private static SavedPlayer RowOf(Cell cell, int who, uint turn) => Codec.DecodeInternal<SavedPlayer>(Codec.EncodeInternal(new SavedPlayer(cell.SaveOf(who)!, 0, 0, 0, turn, 1)));

    // A turn as the cell server runs it.
    private static FightEvent[] Turn(Cell cell, uint turn)
    {
        FightEvent[] events = [.. cell.RunFight(turn)];
        IsMirrored(cell);
        cell.Tick(turn);
        IsMirrored(cell);
        return events;
    }

    private static uint Run(Cell cell, uint after, uint turns)
    {
        for (var turn = after + 1; turn <= after + turns; turn++)
        {
            Turn(cell, turn);
        }

        return after + turns;
    }

    private static void AreAlike(Cell cell, Cell other)
    {
        foreach (var id in new[] { One, Two })
        {
            Assert.Equal(AllOf(cell.FighterOf(id)!), AllOf(other.FighterOf(id)!));
            Assert.Equal(LockOf(cell, id), LockOf(other, id));
            Assert.Equal(Of(cell, id), Of(other, id));
        }
    }

    private static object AllOf(Fighter he) =>
        (he.SuitTenths, he.BodyTenths, he.Heat, he.Lock, he.Marked, he.ActsFrom, he.RepliesFrom, he.ShowsUntil, he.Reckoned, he.Told, he.ReadyFrom(FightAbility.CoolingPulse), he.ReadyFrom(FightAbility.CoveringFire), he.Aims, he.AimsFrom, he.GoesAt, he.OnlyWalksUntil);

    // What everybody else reads of a fighter says the same as the fighter himself.
    private static void IsMirrored(Cell cell)
    {
        foreach (var copy in cell.Copies)
        {
            var he = cell.FighterOf(copy.PlayerId)!;
            Assert.Equal((he.Marked ?? 0, he.Lock / 10), (copy.LockTarget, copy.LockQuality));
            Assert.Equal((int)Math.Ceiling(he.SuitTenths / 40m), copy.Suit);
        }
    }

    private static Other CopyOf(Cell cell, int who) => cell.Copies.Single(c => c.PlayerId == who);

    private static Condition Of(Cell cell, int who) => new(CopyOf(cell, who).Suit, (BodyState)CopyOf(cell, who).Body);

    private static (int Target, int Quality) LockOf(Cell cell, int who) => (CopyOf(cell, who).LockTarget, CopyOf(cell, who).LockQuality);

    private static (int Suit, int Body) Left(Cell cell, int who) => (cell.FighterOf(who)!.SuitTenths, cell.FighterOf(who)!.BodyTenths);

    private sealed class Nothing : IFightGround
    {
        public FightSight Sight(int from, int at) => FightSight.Still;

        public int GetsThere(int from, int at) => 0;
    }
}
