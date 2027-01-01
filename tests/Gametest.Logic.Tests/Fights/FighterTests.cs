using Gametest.Logic.Fights;
using static Gametest.Logic.Tests.ThrowAssert;

namespace Gametest.Logic.Tests.Fights;

public class FighterTests
{
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const FightAbility Fire = FightAbility.CoveringFire;
    private const FightAbility Pulse = FightAbility.CoolingPulse;

    private static readonly FightFigures F = FightTestFigures.Ours;

    // As ours, but the pulse does not go when one is overheated.
    private static readonly FightFigures Strict = F with
    {
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>(F.Abilities) { [Pulse] = F.Of(Pulse)! with { GoesWhenOver = false } },
    };

    [Fact]
    public void ANewOneIsWholeAndMayPressAll()
    {
        var he = new Fighter(1, F, 100);
        Assert.Equal((1, 2000, 500, 0, 0), (he.Id, he.SuitTenths, he.BodyTenths, he.Heat, he.Lock));
        Assert.Null(he.Marked);
        Assert.Null(he.Aims);
        Assert.False(he.IsDown);
        Assert.False(he.Shows(100));
        Assert.Equal((100u, 0u), (he.Reckoned, he.Told));

        he.Mark(2);
        Assert.Equal(2, he.Marked);
        Assert.All(Enum.GetValues<FightAbility>(), ability => Assert.Equal(FightRefusal.None, he.MayPress(ability, 100, F)));
    }

    // Him, with that one thing in the way.
    [Theory]
    [InlineData(FightRefusal.None, (FightAbility)99, 100, FightRefusal.NoSuchAbility)]
    [InlineData(FightRefusal.None, (FightAbility)0, 100, FightRefusal.NoSuchAbility)]
    [InlineData(FightRefusal.Down, Burst, 100, FightRefusal.Down)]
    [InlineData(FightRefusal.Down, Fire, 100, FightRefusal.Down)]
    [InlineData(FightRefusal.Down, Pulse, 100, FightRefusal.Down)]
    [InlineData(FightRefusal.Overheated, Pulse, 100, FightRefusal.Overheated)]
    [InlineData(FightRefusal.Aims, Burst, 100, FightRefusal.Aims)]
    [InlineData(FightRefusal.Aims, Fire, 100, FightRefusal.Aims)]
    [InlineData(FightRefusal.Runs, Burst, 100, FightRefusal.Runs)]
    [InlineData(FightRefusal.Runs, Fire, 100, FightRefusal.Runs)]
    [InlineData(FightRefusal.NobodyMarked, Burst, 100, FightRefusal.NobodyMarked)]
    [InlineData(FightRefusal.NobodyMarked, Fire, 100, FightRefusal.NobodyMarked)]
    [InlineData(FightRefusal.NobodyMarked, Pulse, 100, FightRefusal.None)]
    [InlineData(FightRefusal.Pause, Burst, 104, FightRefusal.Pause)]
    [InlineData(FightRefusal.Pause, Burst, 105, FightRefusal.None)]
    [InlineData(FightRefusal.Pause, Fire, 104, FightRefusal.Pause)]
    [InlineData(FightRefusal.Pause, Fire, 105, FightRefusal.None)]
    [InlineData(FightRefusal.Pause, Pulse, 104, FightRefusal.Pause)]
    [InlineData(FightRefusal.Pause, Pulse, 105, FightRefusal.None)]
    [InlineData(FightRefusal.Recovers, Burst, 109, FightRefusal.Recovers)]
    [InlineData(FightRefusal.Recovers, Burst, 110, FightRefusal.None)]
    [InlineData(FightRefusal.Recovers, Fire, 109, FightRefusal.Recovers)]
    [InlineData(FightRefusal.Recovers, Fire, 110, FightRefusal.None)]
    [InlineData(FightRefusal.Recovers, Pulse, 109, FightRefusal.Recovers)]
    [InlineData(FightRefusal.Recovers, Pulse, 110, FightRefusal.None)]
    public void EachRefusalHasItsReason(FightRefusal inTheWay, FightAbility ability, uint turn, FightRefusal answer)
    {
        var he = Him();
        Put(he, inTheWay, ability);
        Assert.Equal(answer, he.MayPress(ability, turn, Strict));
    }

    [Fact]
    public void AReplyMadeForItGoesWhenOverheated()
    {
        var he = Him();
        he.Heat = 6_000;
        Assert.Equal(FightRefusal.None, he.MayPress(Pulse, 100, F));
        he.Heat = 5_999;
        Assert.Equal(FightRefusal.None, he.MayPress(Pulse, 100, Strict));
    }

    [Fact]
    public void TheWeaponGoesHoweverHotHeIs()
    {
        var he = Him();
        he.Heat = 10_000;
        Assert.Equal(FightRefusal.None, he.MayPress(Burst, 100, F));
        Assert.Equal(FightRefusal.None, he.MayPress(Fire, 100, F));
    }

    [Fact]
    public void AReplyGoesInThePauseWhileAimingAndAtARun()
    {
        var he = Him();
        he.ActsFrom = 200;
        he.TakeAim(Fire, 100, 106, 2);
        he.Movement = Movement.Running;
        Assert.Equal(FightRefusal.None, he.MayPress(Pulse, 100, F));
    }

    // One waits for each by itself: a reply gives no pause to the weapon, and what recovers is that ability alone.
    [Fact]
    public void AReplyAndARecoveryHoldNothingElseBack()
    {
        var he = Him();
        he.RepliesFrom = 200;
        he.SetReady(Pulse, 200);
        he.SetReady(Fire, 110);
        Assert.Equal(FightRefusal.None, he.MayPress(Burst, 100, F));
        Assert.Equal((0u, 110u, 200u), (he.ReadyFrom(Burst), he.ReadyFrom(Fire), he.ReadyFrom(Pulse)));
    }

    // Everything from that reason on is in the way at once; what would come before it is not.
    [Theory]
    [InlineData(Fire, FightRefusal.Down)]
    [InlineData(Fire, FightRefusal.Aims)]
    [InlineData(Fire, FightRefusal.Runs)]
    [InlineData(Fire, FightRefusal.NobodyMarked)]
    [InlineData(Fire, FightRefusal.Pause)]
    [InlineData(Pulse, FightRefusal.Down)]
    [InlineData(Pulse, FightRefusal.Overheated)]
    [InlineData(Pulse, FightRefusal.Pause)]
    public void TheFirstReasonIsTheAnswer(FightAbility ability, FightRefusal first)
    {
        var he = Him();
        for (var reason = first; reason <= FightRefusal.Recovers; reason++)
        {
            Put(he, reason, ability);
        }

        Assert.Equal(first, he.MayPress(ability, 100, Strict));
        Assert.Equal(FightRefusal.NoSuchAbility, he.MayPress((FightAbility)99, 100, Strict));
    }

    [Fact]
    public void AWalkHoldsNothingBack()
    {
        var he = Him();
        he.Movement = Movement.Walking;
        Assert.All(Enum.GetValues<FightAbility>(), ability => Assert.Equal(FightRefusal.None, he.MayPress(ability, 100, F)));
    }

    [Fact]
    public void HeShowsWhileHeMovesAndAfterAShot()
    {
        var he = Him();
        he.ShowsUntil = 100;
        Assert.True(he.Shows(99));
        Assert.False(he.Shows(100));
        he.Movement = Movement.Walking;
        Assert.True(he.Shows(100));
        he.Movement = Movement.Running;
        Assert.True(he.Shows(100));
    }

    // A body below nothing would be a mistake, but not one that lets him fight on.
    [Theory]
    [InlineData(1, false)]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    public void HeIsDownWithNoBodyLeft(int body, bool down)
    {
        var he = Him();
        he.BodyTenths = body;
        Assert.Equal(down, he.IsDown);
    }

    [Fact]
    public void AnAimBeginsAndEndsWhole()
    {
        var he = Him();
        he.TakeAim(Fire, 100, 106, 2);
        Assert.Equal((Fire, 100u, 106u, 2), (he.Aims, he.AimsFrom, he.GoesAt, he.AimsAt));
        he.EndAim();
        Assert.Equal((null, 0u, 0u, 0), (he.Aims, he.AimsFrom, he.GoesAt, he.AimsAt));
    }

    [Fact]
    public void ANewMarkStartsAtNothing()
    {
        var he = Him();
        he.Lock = 5_000;
        he.Mark(3);
        Assert.Equal((3, 0), (he.Marked, he.Lock));

        he.Lock = 5_000;
        he.Mark(3);
        Assert.Equal((3, 5_000), (he.Marked, he.Lock));

        Named("whom", Assert.Throws<ArgumentException>(() => he.Mark(1)));
        Assert.Equal((3, 5_000), (he.Marked, he.Lock));

        he.Mark(null);
        Assert.Null(he.Marked);
        Assert.Equal(0, he.Lock);
    }

    // A lock is earned by time on the one marked. Marked in the turn that is run, or after turns that nobody ran, he has none yet.
    [Theory]
    [InlineData(103, 103, 0)]
    [InlineData(103, 105, 2)]
    [InlineData(99, 105, 5)]
    [InlineData(0, 105, 5)]
    public void ANewMarkCountsNoTurnFromBeforeIt(uint marked, uint run, int turns)
    {
        var he = new Fighter(1, F, 100);
        he.Mark(2, marked);
        var people = new Dictionary<int, Fighter> { [1] = he, [2] = new(2, F, 100) };
        new FightTurn(F, 1).Run(run, people, [], new Bare(), []);
        Assert.Equal(turns * F.LockGrowsSlow, he.Lock);

        // The same one marked again keeps his, and every turn after that counts.
        he.Mark(2, run + 1);
        new FightTurn(F, 1).Run(run + 4, people, [], new Bare(), []);
        Assert.Equal((turns + 4) * F.LockGrowsSlow, he.Lock);
    }

    // He may have been down. His mark, his lock and all he waits for are as before.
    [Fact]
    public void MendedIsStillHot()
    {
        var he = Worn();
        he.Mend(F);
        Assert.Equal((2000, 500, 5_000), (he.SuitTenths, he.BodyTenths, he.Heat));
        Assert.Equal((210u, 205u, 230u, 100u, 7u), (he.ActsFrom, he.RepliesFrom, he.ShowsUntil, he.Reckoned, he.Told));
        Assert.Equal((0u, 240u, 280u), (he.ReadyFrom(Burst), he.ReadyFrom(Fire), he.ReadyFrom(Pulse)));
        Assert.Equal((2, 4_000), (he.Marked, he.Lock));
        Assert.Equal((Fire, 199u, 205u, 215u), (he.Aims, he.AimsFrom, he.GoesAt, he.OnlyWalksUntil));
    }

    // He lets go of it himself, or is made to: it costs nothing, and gives nothing back.
    [Fact]
    public void AnAimLetGoOfCostsNothing()
    {
        var he = Him();
        var events = new List<FightEvent>();
        var people = new Dictionary<int, Fighter> { [1] = he, [2] = new(2, F, 100) };
        var fight = new FightTurn(F, 1);
        fight.Run(101, people, [new(1, Fire)], new Bare(), events);
        he.LetAimGo();
        Assert.Equal((null, 0u, 0u), (he.Aims, he.AimsFrom, he.GoesAt));
        Assert.Equal((0, 117u, 156u), (he.Heat, he.ActsFrom, he.ReadyFrom(Fire)));

        events.Clear();
        fight.Run(107, people, [], new Bare(), events);
        Assert.Empty(events);
        Assert.Equal((0, 2000), (he.Heat, people[2].SuitTenths));
        he.LetAimGo();
        Assert.Equal((null, 117u), (he.Aims, he.ActsFrom));
    }

    [Fact]
    public void WholeAgainKeepsTheCountOfWhatWasTold()
    {
        var he = Worn();
        he.MakeWhole(F, 200);
        Assert.Equal((2000, 500, 0), (he.SuitTenths, he.BodyTenths, he.Heat));
        Assert.Null(he.Aims);
        Assert.Equal(0u, he.OnlyWalksUntil);
        Assert.All(Enum.GetValues<FightAbility>(), ability => Assert.Equal(FightRefusal.None, he.MayPress(ability, 200, F)));
        Assert.Equal((2, 4_000, 230u, 100u, 7u), (he.Marked, he.Lock, he.ShowsUntil, he.Reckoned, he.Told));

        he.Mark(null);
        var events = new List<FightEvent>();
        new FightTurn(F, 1).Run(200, new() { [1] = he }, [new FightPress(1, Pulse)], new Bare(), events);
        Assert.Equal([new FightEvent(200, 1, 8, FightEventKind.Went, Pulse)], events);
    }

    // Two fight for 200 turns, and whoever falls stands up whole. In one of the fights both are saved and read back after every turn, in the
    // same turn or as the next one begins. Their aims go along: some go off, and a step breaks others.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void SavedAndBackIsTheSameFighter(uint later)
    {
        var varied = F with { HarmVariesPerMille = 350 };
        var fight = new FightTurn(varied, 20_261_228);
        var (kept, saved) = (Two(varied), Two(varied));
        var kinds = new HashSet<(FightEventKind, FightAbility?)>();
        for (var turn = 101u; turn <= 300; turn++)
        {
            var told = Run(turn, kept);
            Assert.Equal(told, Run(turn, saved));
            Assert.All([1, 2], id => Assert.Equal(State(kept[id]), State(saved[id])));
            kinds.UnionWith(told.Select(e => (e.Kind, e.Ability)));
            Assert.All([1, 2], id => saved[id] = Fighter.From(id, saved[id].Save(), varied, turn + later));
        }

        Assert.Superset(
            new HashSet<(FightEventKind, FightAbility?)> { (FightEventKind.Went, Burst), (FightEventKind.Went, Pulse), (FightEventKind.Refused, Burst), (FightEventKind.Refused, Pulse), (FightEventKind.Fell, null), (FightEventKind.Began, Fire), (FightEventKind.Broke, Fire), (FightEventKind.Went, Fire) },
            kinds);

        List<FightEvent> Run(uint turn, Dictionary<int, Fighter> two)
        {
            foreach (var he in two.Values)
            {
                he.Movement = (turn + (uint)he.Id) % 50 < 20 ? Movement.Walking : Movement.Still;
                if (he.IsDown)
                {
                    he.Mend(varied);
                }

                he.Mark(3 - he.Id);
            }

            var events = new List<FightEvent>();
            fight.Run(turn, two, [new(1, Fire), new(2, Fire), new(1, Burst), new(2, Burst), new(1, Pulse), new(2, Pulse)], new Bare(), events);
            return events;
        }
    }

    [Fact]
    public void ASaveSaysAllOfHim()
    {
        var saved = Worn().Save();
        Assert.Equal((300, 0, 5_000, 100u), (saved.SuitTenths, saved.BodyTenths, saved.Heat, saved.Reckoned));
        Assert.Equal((210u, 205u, 230u, 7u), (saved.ActsFrom, saved.RepliesFrom, saved.ShowsUntil, saved.Told));
        Assert.Equal([0u, 240u, 280u], saved.ReadyFrom);
        Assert.Equal((2, 4_000, 190u), (saved.Marked, saved.Lock, saved.HiddenSince));
        Assert.Equal((Fire, 199u, 205u, 215u), (saved.Aims, saved.AimsFrom, saved.GoesAt, saved.OnlyWalksUntil));

        var he = Worn();
        he.Mark(null);
        Assert.Equal((0, 0), (he.Save().Marked, he.Save().Lock));
        Assert.Null(Fighter.From(1, he.Save(), F, 200).Marked);
    }

    // What is saved stays as it was, whatever he does afterwards.
    [Fact]
    public void ASaveIsACopy()
    {
        var he = Him();
        var saved = he.Save();
        he.SetReady(Pulse, 500);
        Assert.Equal([0u, 0u, 0u], saved.ReadyFrom);
        Fighter.From(1, saved, F, 100).SetReady(Pulse, 500);
        Assert.Equal([0u, 0u, 0u], saved.ReadyFrom);
    }

    // The file may have been changed since, and the turns begun anew.
    [Fact]
    public void ASaveFromOtherFiguresIsHeldWithinThese()
    {
        const uint year = 315_360_000;
        var figures = F with { SuitTenths = 3000 };
        var he = Fighter.From(1, new(9_000, 9_000, 10_001, year, year, year, year, 7, [year, year, year, year], 2, 10_001), figures, 200);
        Assert.Equal((3000, 500, 10_000, 10_000), (he.SuitTenths, he.BodyTenths, he.Heat, he.Lock));
        Assert.Equal((200u, 216u, 208u, 240u), (he.Reckoned, he.ActsFrom, he.RepliesFrom, he.ShowsUntil));
        Assert.Equal((200u, 255u, 290u), (he.ReadyFrom(Burst), he.ReadyFrom(Fire), he.ReadyFrom(Pulse)));
        Assert.Equal((1, 2, 7u), (he.Id, he.Marked, he.Told));

        he = Fighter.From(1, new(-1, -1, -1, 0, 0, 0, 0, 0, [], 2, -1), figures, 200);
        Assert.Equal((0, 0, 0, 0), (he.SuitTenths, he.BodyTenths, he.Heat, he.Lock));
        Assert.Equal((0u, 0u, 0u), (he.ReadyFrom(Burst), he.ReadyFrom(Fire), he.ReadyFrom(Pulse)));

        // Nobody marks himself, and there is no lock on nobody.
        he = Fighter.From(1, new(0, 1, 0, 0, 0, 0, 0, 0, [], 1, 5_000), figures, 200);
        Assert.Equal((null, 0), (he.Marked, he.Lock));
        he = Fighter.From(1, new(0, 1, 0, 0, 0, 0, 0, 0, [], 0, 5_000), figures, 200);
        Assert.Equal((null, 0), (he.Marked, he.Lock));
    }

    // He has the same time left, and what comes of it is the same, whichever turn of it he is saved in.
    [Theory]
    [InlineData(101, 0)]
    [InlineData(101, 1)]
    [InlineData(102, 0)]
    [InlineData(102, 1)]
    [InlineData(103, 0)]
    [InlineData(103, 1)]
    [InlineData(104, 0)]
    [InlineData(104, 1)]
    [InlineData(105, 0)]
    [InlineData(105, 1)]
    [InlineData(106, 0)]
    [InlineData(106, 1)]
    public void AnAimGoesAlong(uint savedIn, uint later)
    {
        var (kept, saved) = (Two(F), Two(F));
        Run(101, kept, new FightPress(1, Fire));
        Run(101, saved, new FightPress(1, Fire));
        for (var turn = 102u; turn <= 108; turn++)
        {
            if (turn - 1 == savedIn)
            {
                saved[1] = Fighter.From(1, saved[1].Save(), F, savedIn + later);
                Assert.Equal((Fire, 101u, 107u, 117u), (saved[1].Aims, saved[1].AimsFrom, saved[1].GoesAt, saved[1].ActsFrom));
            }

            var told = Run(turn, kept);
            Assert.Equal(told, Run(turn, saved));
            Assert.Equal(turn == 107 ? 1 : 0, told.Count(e => e is { Kind: FightEventKind.Went, HarmTenths: > 0 }));
            Assert.All([1, 2], id => Assert.Equal(State(kept[id]), State(saved[id])));
        }

        static List<FightEvent> Run(uint turn, Dictionary<int, Fighter> two, params ReadOnlySpan<FightPress> presses)
        {
            two[1].Mark(2);
            var events = new List<FightEvent>();
            new FightTurn(F, 1).Run(turn, two, presses, new Bare(), events);
            return events;
        }
    }

    // Whom he began it at goes along, also when he has let go of that one since the last turn: it is asked in the next one.
    [Theory]
    [InlineData(null, 3, true)]
    [InlineData(null, 2, false)]
    [InlineData(2, 3, true)]
    [InlineData(2, 2, false)]
    public void WhomAnAimWasBegunAtGoesAlong(int? marks, int then, bool begins)
    {
        var two = Two(F);
        two[3] = new Fighter(3, F, 100);
        two[1].Mark(2);
        new FightTurn(F, 1).Run(101, two, [new(1, Fire)], new Bare(), []);
        two[1].Mark(marks);
        Assert.Equal((marks ?? 0, 2), (two[1].Save().Marked, two[1].Save().AimsAt));
        two[1] = Fighter.From(1, two[1].Save(), F, 102);
        Assert.Equal((2, 107u), (two[1].AimsAt, two[1].GoesAt));

        two[1].Mark(then);
        var events = new List<FightEvent>();
        new FightTurn(F, 1).Run(103, two, [], new Bare(), events);
        Assert.Equal(begins ? [FightEventKind.BeganOver] : [], events.Select(e => e.Kind));
    }

    // And that he aims at nobody: whomever he marks on the other side, the same one too, has been told that it was over.
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void ThatHeLetGoOfWhomHeAimedAtGoesAlong(int then)
    {
        var two = Two(F);
        two[3] = new Fighter(3, F, 100);
        two[1].Mark(2);
        new FightTurn(F, 1).Run(101, two, [new(1, Fire)], new Bare(), []);
        two[1].Mark(null);
        new FightTurn(F, 1).Run(102, two, [], new Bare(), []);
        Assert.Equal((0, 0), (two[1].Save().Marked, two[1].Save().AimsAt));
        two[1] = Fighter.From(1, two[1].Save(), F, 102);
        Assert.Equal((Fire, 0), (two[1].Aims, two[1].AimsAt));
        two[1].Mark(then);
        Assert.Equal((FightEventKind.BeganOver, then), Next(two, 103));
    }

    // One that does not say it is read as it is: it begins over at the one who is marked, for nobody knows that he was warned. One without an aim is at nobody.
    [Fact]
    public void ASaveThatDoesNotSayAtWhomBeginsItOver()
    {
        var two = Two(F);
        two[1] = Fighter.From(1, new(1, 1, 0, 0, 0, 0, 0, 0, [], 2, 0, Fire, 200, 206), F, 200);
        Assert.Equal((2, 0), (two[1].Marked, two[1].AimsAt));
        Assert.Equal((FightEventKind.BeganOver, 2), Next(two, 201));
        Assert.Equal(0, Fighter.From(1, new(1, 1, 0, 0, 0, 0, 0, 0, [], 2, 0), F, 200).AimsAt);
        Assert.Equal(0, Fighter.From(1, new(1, 1, 0, 0, 0, 0, 0, 0, [], 2, 0, AimsAt: 2), F, 200).AimsAt);
    }

    // What the next turn has to tell, and of whom.
    private static (FightEventKind Kind, int At) Next(Dictionary<int, Fighter> two, uint turn)
    {
        var events = new List<FightEvent>();
        new FightTurn(F, 1).Run(turn, two, [], new Bare(), events);
        var told = Assert.Single(events);
        return (told.Kind, told.At ?? 0);
    }

    [Fact]
    public void AnAimFromOtherFiguresIsHeldWithinThese()
    {
        const uint year = 315_360_000;
        var he = Fighter.From(1, new(1, 1, 0, 0, year, 0, 0, 0, [], 2, 0, Fire, year, year, year), F, 200);
        Assert.Equal((Fire, 200u, 206u, 216u), (he.Aims, he.AimsFrom, he.GoesAt, he.ActsFrom));
        Assert.Equal(215u, he.OnlyWalksUntil);

        // Turns that have been stand as they are, and so does a walk that is over: the rest is counted from it.
        he = Fighter.From(1, new(1, 1, 0, 0, 0, 0, 0, 0, [], 2, 0, Fire, 190, 196, 180), F, 200);
        Assert.Equal((Fire, 190u, 196u, 180u), (he.Aims, he.AimsFrom, he.GoesAt, he.OnlyWalksUntil));

        // Where no shot slows any more nobody only walks.
        var free = F with { Abilities = new Dictionary<FightAbility, FightAbilityFigures>(F.Abilities) { [Fire] = F.Of(Fire)! with { OnlyWalksTurns = 0 } } };
        Assert.False(Fighter.From(1, new(1, 1, 0, 0, 0, 0, 0, 0, [], 2, 0, OnlyWalksUntil: year), free, 200).OnlyWalks(200));
    }

    // An aim takes as long whoever read it back, and in whichever turn it was begun: a heavy always gives those it is aimed at that time.
    [Theory]
    [InlineData(198u, 199u, 204u)]
    [InlineData(198u, 204u, 204u)]
    [InlineData(198u, 206u, 204u)]
    [InlineData(200u, 0u, 206u)]
    [InlineData(250u, 251u, 206u)]
    public void AnAimThatIsReadBackTakesAsLongAsAnyOther(uint from, uint goesAt, uint goes)
    {
        var he = Fighter.From(1, new(1, 1, 0, 0, 0, 0, 0, 0, [], 2, 0, Fire, from, goesAt), F, 200);
        Assert.Equal((Fire, Math.Min(from, 200), goes), (he.Aims, he.AimsFrom, he.GoesAt));
    }

    // Nobody aims with what is no heavy or is not known, and one who lies neither aims nor walks.
    [Theory]
    [InlineData(1, Burst, 216u, 215u)]
    [InlineData(1, Pulse, 216u, 215u)]
    [InlineData(1, (FightAbility)99, 216u, 215u)]
    [InlineData(1, null, 216u, 215u)]
    [InlineData(0, Fire, 216u, 0u)]
    public void ASaveWithAnAimThatIsNoneHasNone(int body, FightAbility? aims, uint actsFrom, uint onlyWalksUntil)
    {
        var he = Fighter.From(1, new(0, body, 0, 200, 250, 0, 0, 0, [], 2, 0, aims, 200, 206, 215), F, 200);
        Assert.Equal((null, 0u, 0u), (he.Aims, he.AimsFrom, he.GoesAt));
        Assert.Equal((actsFrom, onlyWalksUntil), (he.ActsFrom, he.OnlyWalksUntil));
    }

    // Whoever let go of his aim waits as long before he acts again, whoever reads him back.
    [Fact]
    public void WhoLetGoOfHisAimWaitsAsLongWhenHeIsReadBack()
    {
        var two = Two(F);
        two[1].Mark(2);
        new FightTurn(F, 1).Run(101, two, [new(1, Fire)], new Bare(), []);
        two[1].LetAimGo();
        Assert.Equal((null, 117u), (two[1].Aims, two[1].ActsFrom));
        Assert.Equal((null, 117u), (Fighter.From(1, two[1].Save(), F, 101).Aims, Fighter.From(1, two[1].Save(), F, 101).ActsFrom));
    }

    // Three reasons are the server's own to give: it alone knows that he is seen to move, and why an aim ended. The numbers go on the wire.
    [Fact]
    public void TheReasonsOfAnAimHaveNumbersOfTheirOwn() =>
        Assert.Equal((10, 11, 12), ((int)FightRefusal.Moves, (int)FightRefusal.Broke, (int)FightRefusal.Stopped));

    // Of one on another server only this is known: whether he is down, and whether he shows.
    [Fact]
    public void WhoStandsElsewhereIsOnlySeen()
    {
        var he = Fighter.Elsewhere(3, F);
        Assert.True(he.IsElsewhere);
        Assert.False(he.IsDown);
        Assert.Equal((3, 2000, 500), (he.Id, he.SuitTenths, he.BodyTenths));

        he.SeenAs(isDown: true, showsUntil: 150);
        Assert.True(he.IsDown);
        Assert.True(he.Shows(149));
        Assert.False(he.Shows(150));

        he.SeenAs(isDown: false, showsUntil: 0);
        Assert.False(he.IsDown);
        Assert.Equal(500, he.BodyTenths);
        Assert.False(he.Shows(149));
        Assert.Throws<InvalidOperationException>(he.Save);

        var here = Him();
        Assert.False(here.IsElsewhere);
        Assert.False(Fighter.From(1, here.Save(), F, 100).IsElsewhere);
        Assert.Throws<InvalidOperationException>(() => here.SeenAs(isDown: true, showsUntil: 150));
        Assert.Equal((500, 0u), (here.BodyTenths, here.ShowsUntil));
    }

    // The one after the last is the nearest that nobody knows.
    [Fact]
    public void TheNumberAfterTheLastAbilityIsNone() => AnAbilityNobodyKnowsIsNeverReady((int)Enum.GetValues<FightAbility>()[^1] + 1);

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(99)]
    public void AnAbilityNobodyKnowsIsNeverReady(int ability)
    {
        Named("ability", Assert.Throws<ArgumentOutOfRangeException>(() => Him().ReadyFrom((FightAbility)ability)));
        Named("ability", Assert.Throws<ArgumentOutOfRangeException>(() => Him().SetReady((FightAbility)ability, 1)));
    }

    // Whether there is such an ability is told by its number alone: a gap would let an unknown one through.
    [Fact]
    public void TheNumbersOfTheAbilitiesHaveNoGap()
    {
        var numbers = Enum.GetValues<FightAbility>().Select(ability => (int)ability).ToArray();
        Assert.Equal(Enumerable.Range(1, numbers.Length), numbers);
    }

    // Asked for everybody in every turn. The first round is not counted: what is made once is made in it. The collections themselves are
    // not counted either: when .NET has collected in the background meanwhile, it adds the room this thread had left to what it has used.
    [Fact]
    public void AskingAllocatesNothing()
    {
        var he = Him();
        _ = AskAll(he);
        long bytes = 0;
        var goes = 0;
        for (var i = 0; i < 1000; i++)
        {
            if (i % 100 == 0)
            {
                GC.Collect(); // what .NET keeps only until the next collection is then built anew, and counted
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            goes += AskAll(he);
            bytes += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Assert.Equal(0, bytes);
        Assert.Equal(3000, goes);
    }

    private static int AskAll(Fighter he)
    {
        var goes = 0;
        for (var ability = Burst; ability <= Pulse; ability++)
        {
            if (!he.Shows(100) && he.ReadyFrom(ability) <= 100 && he.MayPress(ability, 100, F) == FightRefusal.None)
            {
                goes++;
            }
        }

        return goes;
    }

    private static Fighter Him()
    {
        var he = new Fighter(1, F, 100);
        he.Mark(2);
        return he;
    }

    // One who has been through it all: down, hot, with an aim and a wait for each thing that can be waited for.
    private static Fighter Worn()
    {
        var he = Him();
        (he.SuitTenths, he.BodyTenths, he.Heat, he.Lock, he.Told) = (300, 0, 5_000, 4_000, 7);
        (he.ActsFrom, he.RepliesFrom, he.ShowsUntil) = (210, 205, 230);
        he.SetReady(Fire, 240);
        he.SetReady(Pulse, 280);
        he.TakeAim(Fire, 199, 205, 2);
        he.OnlyWalksUntil = 215;
        he.HiddenSince = 190;
        return he;
    }

    private static Dictionary<int, Fighter> Two(FightFigures figures) => new() { [1] = new(1, figures, 100), [2] = new(2, figures, 100) };

    private static object State(Fighter he) => (
        (he.SuitTenths, he.BodyTenths, he.Heat, he.Lock, he.Marked, he.Told),
        (he.ActsFrom, he.RepliesFrom, he.ShowsUntil, he.Reckoned),
        (he.Aims, he.AimsFrom, he.GoesAt, he.OnlyWalksUntil),
        (he.ReadyFrom(Burst), he.ReadyFrom(Fire), he.ReadyFrom(Pulse)));

    private static void Put(Fighter he, FightRefusal inTheWay, FightAbility ability)
    {
        switch (inTheWay)
        {
            case FightRefusal.Down:
                he.BodyTenths = 0;
                break;
            case FightRefusal.Overheated:
                he.Heat = 6_000;
                break;
            case FightRefusal.Aims:
                he.TakeAim(Fire, 100, 106, 2);
                break;
            case FightRefusal.Runs:
                he.Movement = Movement.Running;
                break;
            case FightRefusal.NobodyMarked:
                he.Mark(null);
                break;
            case FightRefusal.Pause when ability == Pulse:
                he.RepliesFrom = 105;
                break;
            case FightRefusal.Pause:
                he.ActsFrom = 105;
                break;
            case FightRefusal.Recovers:
                he.SetReady(ability, 110);
                break;
        }
    }

    private sealed class Bare : IFightGround
    {
        public FightSight Sight(int from, int at) => FightSight.Clear;

        public int GetsThere(int from, int at) => 1000;
    }
}
