using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

namespace Gametest.Rules.Tests.Fights;

// Somebody in the cell whom no window steers: he is born, seen, hit, falls and stands up like anybody, and nothing of him is saved,
// handed over or told to him. The figures are the tests' own (OurFight), with no chance in them.
public partial class CellWatchTests
{
    internal const byte Burst = (byte)FightAbility.ControlledBurst;
    private const uint UpAfter = 60;
    private const uint WholeAfter = 100;
    internal const uint Start = 1_000;

    internal static readonly FightFigures Ours = FightFile.Parse(OurFight.Json) with { HarmVariesPerMille = 0 };
    private static readonly WatchWorld Round = new(TheCar.Watch);

    // At his first post, which is at the eastern crate, he looks away from the car: east, and a little south as the post lies.
    internal static readonly State Post = new(TheCar.Watch.Corners[0].XCm, TheCar.Watch.Corners[0].ZCm, 9_395);

    [Fact]
    public void HeIsBornAtHisFirstPostWhole()
    {
        var cell = New();
        cell.Join(1, East(3_000), "abc", 1);

        // The players here are told of one who left, whether they had seen him or not.
        Assert.Equal([(1, new PlayerLeft(Watch.Id))], cell.KeepWatch(Start + 1, isMine: true));
        Assert.Equal([(1, East(3_000)), (Watch.Id, Post)], cell.Members);
        Assert.Equal([(1, East(3_000))], cell.Steered);
        var he = cell.Copies.Single(c => c.PlayerId == Watch.Id);
        Assert.Equal((255, 100, (byte)BodyState.Healthy, (byte)HelmetKind.Simple), (he.Place, he.Suit, he.Body, he.Helmet));
        Assert.Equal((2_000, 500, 0, null), (HimIn(cell).SuitTenths, HimIn(cell).BodyTenths, HimIn(cell).Heat, HimIn(cell).Marked));

        Assert.Empty(cell.KeepWatch(Start + 1, isMine: true));
        Assert.Empty(cell.KeepWatch(Start + 2, isMine: true));
        Assert.Equal(2, cell.Members.Count);
    }

    // A server's first turn: the cell has had no tick, and counts from nought.
    [Fact]
    public void HeIsBornBeforeTheFirstTick()
    {
        var cell = New(ticks: false);
        cell.KeepWatch(Start, isMine: true);
        Assert.Equal(UpdateResult.Updated, cell.Update(Watch.Id, new PlayerState(1, Post with { ZCm = Post.ZCm + 30 })));
        Run(cell, Start, Start);
        Assert.Equal((Post.ZCm + 30, 2_000, 0), (StateOf(cell).ZCm, HimIn(cell).SuitTenths, HimIn(cell).Heat));
        Assert.Equal(Start, cell.WatchSees!.Turn);
    }

    [Fact]
    public void ThePlayersSeeHimAsAnybody()
    {
        var cell = Born(East(3_000), BehindK1);
        var states = cell.Tick(Start + 1);

        var he = Assert.Single(OthersOf(states, 1));
        Assert.Equal((Watch.Id, Post, 255, 100, (byte)HandsHold.Carbine), (he.PlayerId, he.State, he.Place, he.Suit, he.Hands));
        Assert.Empty(OthersOf(states, 2));
    }

    // One rule for him and for them (CoverRule): past the corner that the other stands at both see, and what is hidden is hidden from both.
    [Theory]
    [InlineData(850, -1_770, true)]
    [InlineData(500, -1_800, false)]
    public void HeSeesAndIsSeenByTheRuleOfCover(int xCm, int zCm, bool isSeen)
    {
        var cell = Born(new State(TheCar.Watch.MiddleXCm + xCm, TheCar.Watch.MiddleZCm + zCm, 0));
        cell.Mark(1, Start + 1, Watch.Id);
        cell.RunFight(Start + 1);
        var him = OthersOf(cell.Tick(Start + 1), 1).SingleOrDefault();
        var player = cell.WatchSees!.Others.SingleOrDefault();
        Assert.Equal((isSeen ? Watch.Id : 0, isSeen ? 1 : 0), (him?.PlayerId ?? 0, player?.PlayerId ?? 0));
        Assert.Equal((isSeen, isSeen), (him?.Hands is > (byte)HandsHold.NotTold, player?.Hands is > (byte)HandsHold.NotTold));
    }

    [Fact]
    public void TickGivesHisPictureToNobody()
    {
        var cell = Born(East(3_000), BehindK1);
        Assert.Null(cell.WatchSees);

        Assert.Equal([1, 2], cell.Tick(Start + 1).Select(s => s.PlayerId));
        Assert.Equal((Start + 1, 100), (cell.WatchSees!.Turn, cell.WatchSees.You!.Suit));
        Assert.Equal((1, East(3_000)), Assert.Single(cell.WatchSees.Others.Select(o => (o.PlayerId, o.State))));

        cell.KeepWatch(Start + 2, isMine: false);
        Assert.Null(cell.WatchSees);
        Assert.Equal([1, 2], cell.Tick(Start + 2).Select(s => s.PlayerId));
        Assert.Null(cell.WatchSees);
    }

    [Fact]
    public void NothingOfHimIsSaved()
    {
        var cell = Born(East(3_000));
        Assert.Equal(1, Assert.Single(cell.Saves()).PlayerId);
        Assert.Null(cell.SaveOf(Watch.Id));
        Assert.NotNull(cell.SaveOf(1));
    }

    [Fact]
    public void HeIsNeverHandedOver()
    {
        var cell = Born(Post with { ZCm = Post.ZCm + 500 });
        var partition = Partition.SplitAtX(-150_000, 1, 2);

        // The other server is silent, and then it is heard.
        Assert.Equal([(1, 2)], cell.KeptBack(partition, 1, Start + 1));
        Assert.Empty(cell.Leavers(partition, 1, Start + 1));
        cell.SetShadows(2, [], Start + 1);
        Assert.Empty(cell.KeptBack(partition, 1, Start + 1));
        Assert.Equal([(1, 2)], cell.Leavers(partition, 1, Start + 1));
    }

    [Fact]
    public void HeIsLetGoWithTheGround()
    {
        var cell = Born(East(2_000), East(4_500));
        Assert.Equal(Watch.Id, cell.Mark(1, Start + 1));
        Run(cell, Start + 1, Start + 5);
        Assert.True(cell.FighterOf(1)!.Lock > 0);

        Assert.Equal([(1, new PlayerLeft(Watch.Id)), (2, new PlayerLeft(Watch.Id))], cell.KeepWatch(Start + 6, isMine: false));
        Assert.Null(cell.FighterOf(Watch.Id));
        Assert.Equal([1, 2], cell.Members.Select(m => m.PlayerId));
        var states = Run(cell, Start + 6, Start + 6);
        Assert.Null(cell.FighterOf(1)!.Marked);
        Assert.All(states, s => Assert.DoesNotContain(s.Message.Others, o => o.PlayerId == Watch.Id));

        Assert.Empty(cell.KeepWatch(Start + 7, isMine: false));
    }

    [Fact]
    public void HeFallsAndStandsUpAtHisPost()
    {
        var cell = Born(East(2_000), Post with { ZCm = Post.ZCm + 2_000 });
        Assert.Equal((Watch.Id, Watch.Id), (cell.Mark(1, Start + 1), cell.Mark(2, Start + 1)));

        // He has gone two steps from his post, so that it is seen where he gets up.
        var lies = Post with { ZCm = Post.ZCm + 40 };
        Assert.Equal(UpdateResult.Updated, cell.Update(Watch.Id, new PlayerState(1, Post)));
        Assert.Equal(UpdateResult.Updated, cell.Update(Watch.Id, new PlayerState(3, lies)));
        var told = new List<(int PlayerId, TrialNow Message)>();
        var fell = Fight(cell, Start + 1, () => HimIn(cell).IsDown, told, 1, 2);
        Assert.Equal(lies, StateOf(cell));

        Run(cell, fell + 1, fell + UpAfter - 1, told);
        Assert.True(HimIn(cell).IsDown);
        Run(cell, fell + UpAfter, fell + UpAfter, told);
        Assert.Equal((Post, 2_000, 500), (StateOf(cell), HimIn(cell).SuitTenths, HimIn(cell).BodyTenths));
        Assert.Equal((100, (byte)BodyState.Healthy), cell.Copies.Where(c => c.PlayerId == Watch.Id).Select(c => ((int)c.Suit, c.Body)).Single());

        // From there he goes on, as anybody whose window has heard of it; and it is no reason to save him.
        Assert.Equal(UpdateResult.Updated, cell.Update(Watch.Id, new PlayerState(5, Post)));
        Assert.Empty(cell.HeardFromTheirStart());
        Run(cell, fell + UpAfter + 1, fell + WholeAfter, told);
        Assert.False(cell.IsTrialOn);

        // The shooters are told that all will be whole, and of no fall of their own.
        foreach (var shooter in new[] { 1, 2 })
        {
            Assert.Equal(
                [new TrialNow((byte)TrialState.Whole, 0), new TrialNow((byte)TrialState.Waits, (int)WholeAfter), new TrialNow((byte)TrialState.Whole, 0)],
                told.Where(t => t.PlayerId == shooter).Select(t => t.Message));
        }
    }

    [Fact]
    public void WhoHeFellsIsToldByWhom()
    {
        var cell = Born(East(2_000));
        Assert.Equal(1, cell.Mark(Watch.Id, Start + 1));
        var told = new List<(int PlayerId, TrialNow Message)>();
        Fight(cell, Start + 1, () => cell.FighterOf(1)!.IsDown, told, Watch.Id);

        Assert.Equal(new TrialNow((byte)TrialState.Down, (int)UpAfter, (byte)TrialHit.ControlledBurst, 255), told.Last(t => t.PlayerId == 1).Message);
    }

    [Fact]
    public void HeDoesNotLetTheClockOfTheTownGo()
    {
        var cell = New(outpost: true);
        cell.KeepWatch(Start + 1, isMine: true);
        Assert.False(cell.SomeoneIsOut);

        cell.Join(1, new State(Outpost.XCm, Outpost.ZCm, 0), "abc", 1);
        Assert.False(cell.SomeoneIsOut);
        cell.Join(2, East(3_000), "abc", 2);
        Assert.True(cell.SomeoneIsOut);
    }

    [Fact]
    public void NobodyGivesHimAnything()
    {
        var cell = New();
        cell.GroundThings = [(3, Post.XCm + 200, Post.ZCm, CrateRecipe.First)];
        cell.Join(1, East(200), "abc", 1);
        cell.Join(2, East(300), "abc", 2);
        cell.KeepWatch(Start + 1, isMine: true);
        cell.Settle(cell.TryPickUp(1, 3, Start + 1).Booking!.Key, BookOutcome.Booked, Start + 1);
        Assert.Equal([3], cell.CarriedBy(1));

        Assert.Equal(new ThingAction(null, ThingRefusal.NoOneToGive), cell.TryGive(1, 3, Watch.Id, Start + 2));
        Assert.False(cell.IsPending(3));
        Assert.NotNull(cell.TryGive(1, 3, 2, Start + 2).Booking);
    }

    [Fact]
    public void AWorldWithoutAWatchIsAsBefore()
    {
        var cell = new Cell(Ground.SmallWorld) { Car = true };
        cell.Tick(Start);
        cell.Join(1, East(3_000), "abc", 1);
        Assert.Empty(cell.KeepWatch(Start + 1, isMine: true));
        Assert.Equal([(1, East(3_000))], cell.Members);
        Assert.Equal(cell.Members, cell.Steered);
        Assert.Equal(1, Assert.Single(cell.Tick(Start + 1)).PlayerId);
        Assert.Null(cell.WatchSees);
        Assert.Empty(cell.KeepWatch(Start + 2, isMine: false));

        // There his number is nobody's, and whoever had it would be a player like any other.
        cell.Join(Watch.Id, Post, "abc", 2);
        Assert.Equal([1, Watch.Id], cell.Steered.Select(m => m.PlayerId));
        Assert.Equal([1, Watch.Id], cell.Tick(Start + 2).Select(s => s.PlayerId));
        Assert.NotNull(cell.SaveOf(Watch.Id));
    }

    [Theory]
    [InlineData(false, true, "Fight")]
    [InlineData(true, false, "Trial")]
    public void HeNeedsTheFightAndTheTrial(bool fight, bool trial, string missing)
    {
        var cell = New(fight: fight, trial: trial);
        Assert.Contains(missing, Assert.Throws<InvalidOperationException>(() => cell.KeepWatch(Start + 1, isMine: true)).Message, StringComparison.Ordinal);
        Assert.Contains(missing, Assert.Throws<InvalidOperationException>(() => cell.KeepWatch(Start + 1, isMine: false)).Message, StringComparison.Ordinal);
        Assert.Empty(cell.Members);
    }

    [Fact]
    public void HeNeedsFiguresOfHisOwn()
    {
        var cell = new Cell(Ground.SmallWorld) { Car = true, Fight = new(Ours with { Opponent = null }, 1, "{}"), Trial = new(new TrialRules(UpAfter, WholeAfter), _ => Post), Watch = Round };
        Assert.Contains("Opponent", Assert.Throws<InvalidOperationException>(() => cell.KeepWatch(Start + 1, isMine: true)).Message, StringComparison.Ordinal);
        Assert.Empty(cell.Members);
    }

    // He is born at one place and stands up at another's word: they are to be the same.
    [Fact]
    public void WhereHeStandsUpIsHisFirstPost()
    {
        var cell = new Cell(Ground.SmallWorld) { Car = true, Fight = new(Ours, 1, "{}"), Trial = new(new TrialRules(UpAfter, WholeAfter), _ => Post with { ZCm = Post.ZCm + 1 }), Watch = Round };
        Assert.Contains("first post", Assert.Throws<InvalidOperationException>(() => cell.KeepWatch(Start + 1, isMine: true)).Message, StringComparison.Ordinal);
        Assert.Contains("first post", Assert.Throws<InvalidOperationException>(() => cell.KeepWatch(Start + 1, isMine: false)).Message, StringComparison.Ordinal);
        Assert.Empty(cell.Members);
    }

    // Whom one shot at far from here is not the one who is born: no lock, no sight and no wound goes along.
    [Fact]
    public void WhoIsBornIsNobodyWhoWasMarkedBefore()
    {
        var cell = New();
        var far = Post with { XCm = Post.XCm + 6_000 };
        cell.Join(1, East(4_500), "abc", 1);
        cell.Join(2, Behind(far), "abc", 2);
        for (var turn = Start + 1; turn <= Start + 20; turn++)
        {
            cell.SetShadows(2, [new Other(Watch.Id, far, Place: Watch.Place, Suit: 40)], turn);
            if (turn == Start + 10)
            {
                Assert.Equal(Watch.Id, cell.Mark(1, turn));
            }

            Run(cell, turn, turn);
        }

        Assert.True(cell.FighterOf(1)!.Lock > 0);
        cell.DropShadowsOf(2);

        // He is told of as somebody who left, for he was seen there.
        Assert.Equal([(1, new PlayerLeft(Watch.Id)), (2, new PlayerLeft(Watch.Id))], cell.KeepWatch(Start + 21, isMine: true));
        Assert.Null(cell.FighterOf(1)!.Marked);
        var states = Run(cell, Start + 21, Start + 21);
        Assert.Equal((Post, 100, false, 0), OthersOf(states, 1).Where(o => o.PlayerId == Watch.Id).Select(o => (o.State, (int)o.Suit, o.Marked, (int)o.YourLock)).Single());

        // At 100 m nobody sees one who stands, and what was seen of the other a moment ago is over.
        Assert.DoesNotContain(OthersOf(states, 2), o => o.PlayerId == Watch.Id);
    }

    // Who comes here with a mark from before he was born had marked the one who was here before him, and has nobody marked: he
    // stands behind the car, and is not told where the new one is. That goes for the turn of the birth too, which no sender had
    // seen him in. What comes from after it is a mark on him, but for a hand-over that goes again: nobody knows what its sender still saw.
    [Theory]
    [InlineData(Way.Save, 20, false)]
    [InlineData(Way.HandOver, 20, false)]
    [InlineData(Way.HandOverAgain, 20, false)]
    [InlineData(Way.Save, 21, false)]
    [InlineData(Way.HandOver, 21, false)]
    [InlineData(Way.Save, 22, true)]
    [InlineData(Way.HandOver, 22, true)]
    [InlineData(Way.HandOverAgain, 22, false)]
    public void AMarkFromBeforeHisBirthIsNotOnHim(Way way, uint madeAfter, bool isOnHim)
    {
        var before = WithAMarkOn(Watch.Id, madeAfter);
        var cell = New();
        cell.KeepWatch(Start + 21, isMine: true);
        Run(cell, Start + 21, Start + 24);
        Comes(cell, before, way, Start + madeAfter);

        var states = Run(cell, Start + 25, Start + 34);
        var he = cell.FighterOf(1)!;
        Assert.Equal(isOnHim ? Watch.Id : null, he.Marked);
        Assert.Equal(isOnHim, OthersOf(states, 1).Any(o => o.PlayerId == Watch.Id));
        if (!isOnHim)
        {
            Assert.Equal(0, he.Lock);
        }
    }

    // Only whoever was somewhere else before he was born here may still have another one in sight. Whoever comes by a hand-over comes
    // from a server that runs, and that tells its own (KeepWatch). One who is no member, or where nobody keeps watch, is told nothing.
    [Theory]
    [InlineData(Way.Save, 20, true)]
    [InlineData(Way.Save, 21, true)]
    [InlineData(Way.Save, 22, false)]
    [InlineData(Way.HandOver, 20, false)]
    public void WhoComesFromASaveOfBeforeHisBirthIsToldThatTheOldOneHasGone(Way way, uint madeAfter, bool isTold)
    {
        var before = WithAMarkOn(Watch.Id, madeAfter);
        var cell = New();
        cell.KeepWatch(Start + 21, isMine: true);
        Run(cell, Start + 21, Start + 24);
        Assert.Null(cell.WatchBeforeTo(1));
        Comes(cell, before, way, Start + madeAfter);
        Assert.Equal(isTold ? new PlayerLeft(Watch.Id) : null, cell.WatchBeforeTo(1));

        cell.KeepWatch(Start + 25, isMine: false);
        Assert.Null(cell.WatchBeforeTo(1));
    }

    // As when both come in one turn, and the messages are taken first.
    [Theory]
    [InlineData(Way.Save)]
    [InlineData(Way.HandOver)]
    [InlineData(Way.HandOverAgain)]
    public void WhoComesJustBeforeHisBirthHasNotMarkedHimEither(Way way)
    {
        var before = WithAMarkOn(Watch.Id, 20);
        var cell = New();
        Run(cell, Start + 1, Start + 20);
        Comes(cell, before, way, Start + 20);
        cell.KeepWatch(Start + 21, isMine: true);

        var states = Run(cell, Start + 21, Start + 30);
        Assert.Equal((null, 0), (cell.FighterOf(1)!.Marked, cell.FighterOf(1)!.Lock));
        Assert.Empty(OthersOf(states, 1));
    }

    // His aim at the one before is an aim at nobody: it comes to nothing when it is done, as when the birth itself lets go of the mark.
    [Fact]
    public void AnAimFromBeforeHisBirthHitsNobody()
    {
        var before = WithAMarkOn(Watch.Id, 19);
        before.Update(1, new PlayerState(20, BehindK1));
        before.Press(1, (byte)FightAbility.CoveringFire, 1, Start + 20);
        Run(before, Start + 20, Start + 20);
        var goesAt = before.FighterOf(1)!.GoesAt;
        Assert.True(goesAt > Start + 22);

        var cell = New();
        cell.KeepWatch(Start + 21, isMine: true);
        Run(cell, Start + 21, Start + 21);
        Comes(cell, before, Way.HandOver, Start + 20);
        Assert.Equal(goesAt, cell.FighterOf(1)!.GoesAt);
        List<FightEvent> events = [];
        for (var turn = Start + 22; turn <= goesAt + 5; turn++)
        {
            events.AddRange(cell.RunFight(turn));
            cell.Tick(turn);
        }

        Assert.Equal((goesAt, 1, FightEventKind.Stopped), events.Select(e => (e.Turn, e.Who, e.Kind)).Single());
        Assert.Equal((2_000, null), (HimIn(cell).SuitTenths, cell.FighterOf(1)!.Marked));
    }

    // Nor does it go on at the new one when he is marked before the next turn is run: nobody has aimed at him yet, so it begins over.
    [Fact]
    public void AnAimFromBeforeHisBirthBeginsOverAtHim()
    {
        var before = WithAMarkOn(Watch.Id, 19);
        before.Update(1, new PlayerState(20, BehindK1));
        before.Press(1, (byte)FightAbility.CoveringFire, 1, Start + 20);
        Run(before, Start + 20, Start + 20);

        var cell = New();
        cell.KeepWatch(Start + 21, isMine: true);
        Run(cell, Start + 21, Start + 21);
        var near = East(500);
        var handOver = before.Release(1)!;
        cell.Adopt(handOver with { State = near, Fight = handOver.Fight! with { AimBeganXCm = near.XCm, AimBeganZCm = near.ZCm } });
        Assert.Equal(Watch.Id, cell.Mark(1, Start + 22, Watch.Id));

        var begun = cell.RunFight(Start + 22).Single();
        Assert.Equal((FightEventKind.BeganOver, 1, Watch.Id), (begun.Kind, begun.Who, begun.At));
        Assert.Equal(Start + 22 + (uint)Ours.Of(FightAbility.CoveringFire)!.AimTurns, cell.FighterOf(1)!.GoesAt);
    }

    // A person is the same one wherever they stand.
    [Theory]
    [InlineData(Way.Save)]
    [InlineData(Way.HandOver)]
    [InlineData(Way.HandOverAgain)]
    public void AMarkOnAPersonGoesAlongAsBefore(Way way)
    {
        var before = WithAMarkOn(2, 20);
        var cell = New();
        cell.Join(2, NearBehindK1, "abc", 2);
        cell.KeepWatch(Start + 21, isMine: true);
        Run(cell, Start + 21, Start + 24);
        Comes(cell, before, way, Start + 20);

        Run(cell, Start + 25, Start + 34);
        Assert.Equal(2, cell.FighterOf(1)!.Marked);
        Assert.True(cell.FighterOf(1)!.Lock > 0);
    }

    // How one comes to a server that somebody already is on, or is about to be.
    public enum Way
    {
        Save,
        HandOver,
        HandOverAgain,
    }

    // Another server's cell after so many turns: player 1 stands still behind K1 and has marked this one, who is seen 8 m from there.
    private static Cell WithAMarkOn(int marked, uint turns)
    {
        var cell = New();
        cell.Join(1, BehindK1, "abc", 1);
        for (var turn = Start + 1; turn <= Start + turns; turn++)
        {
            cell.Update(1, new PlayerState(turn - Start, BehindK1));
            cell.SetShadows(2, [new Other(marked, NearBehindK1, Place: marked == Watch.Id ? Watch.Place : (byte)2)], turn);
            if (turn == Start + 10)
            {
                Assert.Equal(marked, cell.Mark(1, turn));
            }

            Run(cell, turn, turn);
        }

        Assert.Equal(marked, cell.FighterOf(1)!.Marked);
        Assert.True(cell.FighterOf(1)!.Lock > 0);
        return cell;
    }

    // Player 1 comes from that cell, as the messages between the servers have it.
    private static void Comes(Cell cell, Cell from, Way way, uint madeIn)
    {
        if (way == Way.Save)
        {
            cell.Expect(1);
            cell.TakeSave([Saves.Of(from.SaveOf(1)!, Partition.SingleServer()) with { Turn = madeIn }]);
            Assert.Equal(UpdateResult.TakenUp, cell.Update(1, new PlayerState(madeIn - Start + 5, BehindK1)));
        }
        else
        {
            cell.Adopt(Codec.DecodeInternal<HandOver>(Codec.EncodeInternal(from.Release(1)!)), again: way == Way.HandOverAgain);
        }
    }

    private static State BehindK1 => new(TheCar.Watch.MiddleXCm - 1_500, TheCar.Watch.MiddleZCm + 2_067, 0);

    private static State NearBehindK1 => BehindK1 with { ZCm = BehindK1.ZCm + 800 };

    private static State Behind(State far) => far with { XCm = far.XCm + 4_000 };

    private static State East(int cm) => new(Post.XCm + cm, Post.ZCm, 0);

    internal static Fighter HimIn(Cell cell) => cell.FighterOf(Watch.Id)!;

    private static State StateOf(Cell cell) => cell.Members.Single(m => m.PlayerId == Watch.Id).State;

    internal static Other[] OthersOf(IReadOnlyList<(int PlayerId, WorldState Message)> states, int player) => states.Single(s => s.PlayerId == player).Message.Others;

    private static Cell New(bool fight = true, bool trial = true, bool outpost = false, bool ticks = true)
    {
        var cell = new Cell(Ground.SmallWorld)
        {
            Car = true,
            Outpost = outpost,
            Fight = fight ? new(Ours, 0x9E37_79B9_7F4A_7C15, "{}") : null,
            Trial = trial ? new(new TrialRules(UpAfter, WholeAfter), place => place == Watch.Place - 1 ? Round.FirstPost : East(3_000 + (100 * place))) : null,
            Watch = Round,
        };
        if (ticks)
        {
            cell.Tick(Start);
        }

        return cell;
    }

    // He, and players 1 and on at these places, before the first turn with him.
    private static Cell Born(params State[] players)
    {
        var cell = New();
        for (var i = 0; i < players.Length; i++)
        {
            cell.Join(i + 1, players[i], "abc", (byte)(i + 1));
        }

        cell.KeepWatch(Start + 1, isMine: true);
        return cell;
    }

    private static IReadOnlyList<(int PlayerId, WorldState Message)> Run(Cell cell, uint from, uint to, List<(int PlayerId, TrialNow Message)>? told = null)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> states = [];
        for (var turn = from; turn <= to; turn++)
        {
            cell.RunFight(turn);
            states = cell.Tick(turn);
            var risen = cell.RisenToTell().Select(r => (r.PlayerId, r.Now)).ToList();
            told?.AddRange(risen.Concat(cell.TrialToTell()));
        }

        return states;
    }

    // These press each turn until it is over. The turn it is over in.
    private static uint Fight(Cell cell, uint from, Func<bool> isOver, List<(int PlayerId, TrialNow Message)> told, params int[] who)
    {
        for (var turn = from; turn < from + 400; turn++)
        {
            foreach (var one in who)
            {
                cell.Press(one, Burst, 1, turn);
            }

            Run(cell, turn, turn, told);
            if (isOver())
            {
                return turn;
            }
        }

        throw new InvalidOperationException("It is never over.");
    }
}
