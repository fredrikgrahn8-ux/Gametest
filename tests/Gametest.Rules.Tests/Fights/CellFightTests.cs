using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// The fight in the cell: every member is a fighter, the rules are run once a turn, and the lock and the suit that everybody is shown
// are read off the fighter. The figures are the tests' own: a suit of 100, a body of 30, a pause of 0.7 s, 31 a burst with no chance in it.
public partial class CellFightTests
{
    private const ulong Seed = 0x9E37_79B9_7F4A_7C15;
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const int One = 1;
    private const int Two = 2;
    private const int Three = 3;
    private const uint Pause = 7;

    // A lock on one who stands still and has not fired is full after so many turns, and on one who shows after so many.
    private const uint FullOnStill = 40;
    private const uint FullOnShown = 12;

    private static readonly FightFigures Ours = new()
    {
        PauseTurns = (int)Pause,
        BetweenRepliesTurns = 9,
        PressKeptTurns = 4,
        SuitTenths = 1000,
        BodyTenths = 300,
        HarmVariesPerMille = 0,
        HeatCools = 2,
        HeatCostsFrom = 9_000,
        HeatCostsPerMille = 100,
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
        Abilities = Abilities(310),
    };

    // Half a metre outside the town's edge, half a metre inside it, and outside it where nobody who walks out of town comes near.
    private static readonly State Outside = new(Outpost.XCm + Outpost.RadiusCm + 50, Outpost.ZCm, 0);
    private static readonly State Inside = Outside with { XCm = Outside.XCm - 100 };
    private static readonly State Beyond = Outside with { XCm = Outside.XCm + 2_000 };

    [Fact]
    public void ABurstTakesTheSuitThenTheBody()
    {
        var (cell, turn) = Locked();
        var seen = new List<You>();
        for (var shot = 0; shot < 5; shot++)
        {
            var (events, states) = Shoots(cell, ++turn, One);
            var went = Assert.Single(events, e => e.Kind == FightEventKind.Went);
            Assert.Equal((turn, One, Two, 310), (went.Turn, went.Who, went.At, went.HarmTenths));
            seen.Add(YouOf(states, Two));

            // Who shoots is perceived as one who shot in this turn, and it is heard from where he stands.
            Assert.Equal(turn, CopyOf(cell, One).ShotTurn);
            Assert.Contains(cell.LoudHere, s => s == new LoudSound((byte)LoudKind.Shot, 0, 0, turn, One));
            turn = Run(cell, turn, Pause - 1);
        }

        Assert.Equal([new You(69, 0, 31), new You(38, 0, 31), new You(7, 0, 31), new You(0, 1, 7), new You(0, 2, 1)], seen);
        Assert.Equal((0, 0), Left(cell, Two));
        Assert.Equal((1000, 300), Left(cell, One));
        Assert.Null(cell.FighterOf(One)!.Marked);
    }

    [Fact]
    public void ASpentSuitAloneSaysNought()
    {
        var (cell, turn) = Locked();
        Assert.Equal(new Condition(100, BodyState.Healthy), Harms(cell, ++turn, Two, 9));
        Assert.Equal(new Condition(70, BodyState.Healthy), Harms(cell, ++turn, Two, 300));
        Assert.Equal(new Condition(1, BodyState.Healthy), Harms(cell, ++turn, Two, 690));
        Assert.Equal((1, 300), Left(cell, Two));

        // The body has all its own left, and is said to be hurt from here on: the next hit is its.
        Assert.Equal(new Condition(0, BodyState.Damaged), Harms(cell, ++turn, Two, 1));
        Assert.Equal((0, 300), Left(cell, Two));
        Assert.Equal(new Condition(0, BodyState.Damaged), Harms(cell, ++turn, Two, 299));
        Assert.Equal(new Condition(0, BodyState.Downed), Harms(cell, ++turn, Two, 1));
    }

    // Whoever comes in is as hurt as he was, as near as a percent and a word can say it, and nobody hurt is told to be whole.
    [Theory]
    [InlineData(100, BodyState.Healthy, 1000, 300)]
    [InlineData(41, BodyState.Healthy, 410, 300)]
    [InlineData(41, BodyState.Damaged, 410, 299)]
    [InlineData(0, BodyState.Damaged, 0, 299)]
    [InlineData(0, BodyState.Downed, 0, 0)]
    public void WhoComesInHurtIsAsHurtInTheFight(int suit, BodyState body, int suitTenths, int bodyTenths)
    {
        var cell = new Cell { Fight = World(Ours) };
        cell.Join(One, default, "abc", condition: new(suit, body));

        Assert.Equal((suitTenths, bodyTenths), Left(cell, One));
        Assert.Equal(new Condition(suit, body), Of(cell, One));
        Assert.Equal((0, null), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.Marked));
    }

    // Today's shot may spend the suit to the last point and leave the body called whole. The fight says that he is hurt.
    [Fact]
    public void WhoComesInWithASpentSuitIsShownAsTheFighterSays()
    {
        var cell = new Cell { Fight = World(Ours) };
        cell.Join(One, default, "abc", condition: new(0, BodyState.Healthy));

        Assert.Equal((0, 300), Left(cell, One));
        Assert.Equal(new Condition(0, BodyState.Damaged), Of(cell, One));
    }

    // At 60 m, with today's simple helmet, today's rule would stop at 40 % for one who stands still.
    [Fact]
    public void TheLockGrowsByTheFileAndHasNoCeiling()
    {
        var cell = New(two: new(6_000, 0, 0));
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        for (uint turn = 1; turn <= FullOnStill + 5; turn++)
        {
            var (_, states) = Turn(cell, turn);
            Assert.Equal(((int)Math.Min(100, turn * 250 / 100), true), Shown(states, One, Two));
        }

        // And faster on one who walks.
        cell = New(two: new(6_000, 0, 0));
        cell.Update(Two, new PlayerState(1, new(6_000, 0, 0)));
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        for (uint turn = 1; turn <= FullOnShown + 3; turn++)
        {
            cell.Update(Two, new PlayerState(1 + (2 * turn), new(6_000, (int)turn * 40, 0)));
            Assert.Equal(((int)Math.Min(100, turn * 9), true), Shown(Turn(cell, turn).States, One, Two));
        }
    }

    // The two halves of the car hide a person, and its brake shoe reaches one to the chest.
    [Fact]
    public void BehindAHalfTheLockStandsAndTheShotStops()
    {
        var (half, shoe) = (Middle("K1"), Middle("M"));
        var cell = new Cell { Fight = World(Ours), Car = true };
        cell.Join(One, shoe with { XCm = shoe.XCm - 1_000 }, "abc");
        cell.Join(Two, shoe with { XCm = shoe.XCm + 1_000 }, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        var turn = Run(cell, 0, 10);
        Assert.Equal(10 * 250, cell.FighterOf(One)!.Lock);

        Moves(cell, One, 1, half with { XCm = half.XCm - 1_000 });
        Moves(cell, Two, 1, half with { XCm = half.XCm + 1_000 });
        turn = Run(cell, turn, 10);
        Assert.Equal((Two, 10 * 250), (cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));

        // It goes, and costs what it costs.
        var (events, states) = Shoots(cell, ++turn, One);
        var stopped = Assert.Single(events);
        Assert.Equal((FightEventKind.Went, Two, 0, FightHeft.None), (stopped.Kind, stopped.At, stopped.HarmTenths, stopped.Heft));
        Assert.Equal(new You(100, 0, 0), YouOf(states, Two));
        Assert.Equal((900, turn + Pause, turn), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.ActsFrom, CopyOf(cell, One).ShotTurn));

        Moves(cell, One, 2, shoe with { XCm = shoe.XCm - 1_000 });
        Moves(cell, Two, 2, shoe with { XCm = shoe.XCm + 1_000 });
        turn = Run(cell, turn, FullOnStill);
        Assert.Equal(FightLock.Full, cell.FighterOf(One)!.Lock);
        (events, states) = Shoots(cell, ++turn, One);
        Assert.Equal((310, FightHeft.Hit), (Assert.Single(events).HarmTenths, events[0].Heft));
        Assert.Equal(new You(69, 0, 31), YouOf(states, Two));
    }

    [Fact]
    public void AMarkIsLostBeyondAHundredMetres()
    {
        var cell = New();
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Moves(cell, Two, 1, new(10_000, 0, 0));
        var turn = Run(cell, 0, 10);
        Assert.Equal((Two, 10 * 250), (cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));

        Moves(cell, Two, 2, new(10_001, 0, 0));
        var (events, _) = Shoots(cell, ++turn, One);
        Assert.Empty(events);
        Assert.Equal((byte)FightRefusal.NobodyMarked, Assert.Single(cell.AnswersToTell()).Answer.Why);
        Assert.Null(cell.FighterOf(One)!.Marked);
        Assert.Equal((0, 0), LockOf(cell, One));

        Moves(cell, Two, 3, new(9_900, 0, 0));
        Run(cell, turn, 10);
        Assert.Equal((null, 0), (cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));
        Assert.Equal((0, 0), LockOf(cell, One));
        Assert.Equal((1000, 300), Left(cell, Two));
    }

    // The flinch, the red and the word hang on it, and what the suit is said to have left may not have changed.
    [Fact]
    public void EachHitThatHarmsIsFelt()
    {
        var (cell, turn) = Locked(Ours with { Abilities = Abilities(4) });
        Assert.Equal(new You(100, 0, 1), YouOf(Shoots(cell, ++turn, One).States, Two));

        // A turn without one is felt as nothing.
        Assert.Equal(new You(100, 0, 0), YouOf(Turn(cell, ++turn).States, Two));

        Harms(cell, ++turn, Two, 996);
        Assert.Equal((0, 300), Left(cell, Two));
        turn = Run(cell, turn, Pause);
        Assert.Equal(new You(0, 1, 1), YouOf(Shoots(cell, ++turn, One).States, Two));
        Assert.Equal((0, 296), Left(cell, Two));

        // Two in the same turn are felt as one, as great as both.
        cell = New();
        cell.Join(Three, new(2_500, 0, 0), "abc");
        Assert.Equal((Two, Two), (cell.Mark(One, cell.Turn), cell.Mark(Three, cell.Turn)));
        turn = Run(cell, 0, FullOnStill);
        cell.Press(One, Burst, 1, turn + 1);
        cell.Press(Three, Burst, 1, turn + 1);
        Assert.Equal(new You(38, 0, 62), YouOf(Turn(cell, turn + 1).States, Two));
    }

    [Theory]
    [InlineData(86, FightRefusal.None)] // 645 cm a second: a jog
    [InlineData(87, FightRefusal.Runs)] // 652.5: a run
    public void OneFiresAtAJogAndNotAtARun(int stepCm, FightRefusal why)
    {
        var (cell, turn) = Locked();
        for (uint step = 1; step <= 5; step++)
        {
            Moves(cell, One, 2 * step, new(0, (int)step * stepCm, 0));
            Turn(cell, ++turn);
        }

        Moves(cell, One, 12, new(0, 6 * stepCm, 0));
        var (events, states) = Shoots(cell, ++turn, One);

        var goes = why == FightRefusal.None;
        for (var step = 7; !goes && step <= 9; step++)
        {
            // One who runs is told so three turns later, for he may be about to stop. This one runs on.
            Assert.Empty(cell.AnswersToTell());
            Assert.Empty(events);
            Moves(cell, One, 2 * (uint)step, new(0, step * stepCm, 0));
            (events, states) = Turn(cell, ++turn);
        }

        Assert.Equal((byte)why, Assert.Single(cell.AnswersToTell()).Answer.Why);
        Assert.Equal(goes ? 1 : 0, events.Count(e => e.Kind == FightEventKind.Went));
        Assert.Equal(goes ? new You(69, 0, 31) : new You(100, 0, 0), YouOf(states, Two));
        Assert.Equal(goes ? turn : 0, CopyOf(cell, One).ShotTurn);
    }

    [Fact]
    public void TwoWhoFireInTheSameTurnMayBothFall()
    {
        var cell = New(figures: Ours with { Abilities = Abilities(1_300) });
        Assert.Equal((Two, One), (cell.Mark(One, cell.Turn), cell.Mark(Two, cell.Turn)));
        var turn = Run(cell, 0, FullOnStill);
        cell.Press(One, Burst, 1, turn + 1);
        cell.Press(Two, Burst, 1, turn + 1);
        var (events, states) = Turn(cell, turn + 1);

        Assert.Equal([One, Two], events.Where(e => e.Kind == FightEventKind.Fell).Select(e => e.Who).Order());
        Assert.Equal((new You(0, 2, 100), new You(0, 2, 100)), (YouOf(states, One), YouOf(states, Two)));
        Assert.Equal(((0, 0), (0, 0)), (LockOf(cell, One), LockOf(cell, Two)));

        // Nobody marks one who lies there, also where nobody gets up again.
        cell.Join(Three, new(1_000, 0, 0), "abc");
        Assert.Null(cell.Mark(Three, cell.Turn));
    }

    // What everybody is shown is asked straight after everything that may change it: every message, the fight and the tick. In one world
    // the fallen stand up and all are made whole; in the other they wake in the outpost, a town mends, and nobody there is marked.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheMirrorNeverDiffersFromTheFighter(bool trial)
    {
        var place = trial ? Middle("M") with { ZCm = Middle("M").ZCm + 1_000 } : Outside with { XCm = Outside.XCm + 300 };
        var cell = trial
            ? new Cell { Fight = World(Ours), Car = true, LogOut = true, Trial = new(new TrialRules(60, 100), n => place with { XCm = place.XCm - 2_000 + (n * 800) }) }
            : new Cell { Fight = World(Ours), Outpost = true, Distress = true, LogOut = true };
        var by = new BookedBy(1, 1);
        var random = new Random(28);
        var paces = new int[5];
        var away = new bool[5];
        var done = new SortedDictionary<string, int>();
        var turn = 1_000u;
        cell.Tick(turn);
        for (var id = 1; id <= 4; id++)
        {
            cell.Join(id, place with { ZCm = place.ZCm + (id * 100) }, "abc", (byte)id);
            IsMirrored(cell);
        }

        for (var end = turn + 3_000; turn < end;)
        {
            turn++;
            for (var id = 1; id <= 4; id++)
            {
                if (cell.Members.All(m => m.PlayerId != id))
                {
                    if (random.Next(20) == 0)
                    {
                        cell.Join(id, place, "abc", (byte)id, condition: random.Next(2) == 0 ? new(random.Next(1, 100), BodyState.Healthy) : null);
                        away[id] = false;
                        Did("came");
                    }

                    continue;
                }

                var before = cell.FighterOf(id)!;
                if (random.Next(60) == 0)
                {
                    var had = before.Marked is not null;
                    Assert.Equal(had, cell.ClearMark(id));
                    Assert.Null(before.Marked);
                    Did(had ? "cleared" : "nothing to clear");
                }

                if (random.Next(3) == 0)
                {
                    var (had, held) = (before.Marked, before.Lock);
                    var marked = cell.Mark(id, cell.Turn);
                    Assert.Equal((marked ?? had, marked is null ? held : 0), (before.Marked, before.Lock));
                    Assert.True(marked is null || (had is null && !before.IsDown), "he had one marked already, or lies there");
                    Did(marked is null ? "marked nobody" : "marked");
                }

                if (random.Next(10) == 0)
                {
                    // A click: also in place of another.
                    var (had, held, whom) = (before.Marked, before.Lock, random.Next(1, 5));
                    var marked = cell.Mark(id, cell.Turn, whom);
                    Assert.Equal((marked ?? had, marked is null ? held : 0), (before.Marked, before.Lock));
                    Assert.True(marked is null || (marked == whom && had != whom && !before.IsDown), "it is another than he named, or he lies there");
                    Did(marked is null ? "named in vain" : had is null ? "named" : "named another");
                }

                IsMirrored(cell);
                // Half the time nobody fires, so that some time is without a fall and all are made whole.
                if (turn % 400 < 200 && random.Next(2) == 0)
                {
                    cell.Press(id, Burst, 1, turn);
                }

                if (random.Next(400) == 0)
                {
                    Assert.True(away[id] ? cell.WindowBack(id) : cell.WindowLeft(id));
                    away[id] = !away[id];
                    Assert.True(!away[id] || before.Marked is null, "his window is closed, and he has one marked");
                    Did(away[id] ? "closed" : "opened");
                }

                if (random.Next(1_200) == 0)
                {
                    cell.Leave(id);
                    Assert.Null(cell.FighterOf(id));
                    Did("left");
                    IsMirrored(cell);
                    continue;
                }

                Walks(id);
                IsMirrored(cell);
            }

            var events = cell.RunFight(turn);
            foreach (var fell in events.Where(e => e.Kind == FightEventKind.Fell))
            {
                Did($"{fell.Kind}");
            }

            foreach (var (_, answer) in cell.AnswersToTell())
            {
                Did(answer.Why == 0 ? "Went" : $"{(FightRefusal)answer.Why}");
            }

            IsMirrored(cell);
            var stood = cell.Members.Select(m => m.PlayerId).Where(id => !cell.FighterOf(id)!.IsDown && cell.FighterOf(id)!.SuitTenths < 1000).ToList();
            var lay = cell.Members.Select(m => m.PlayerId).Where(id => cell.FighterOf(id)!.IsDown).ToList();
            var states = cell.Tick(turn);
            IsMirrored(cell);
            AreShown(cell, states);
            stood.Where(id => cell.FighterOf(id)!.SuitTenths == 1000).ToList().ForEach(_ => Did("mended"));
            if (!trial)
            {
                lay.ForEach(id => cell.CallForHelp(id));
                cell.TakeThings(new ThingsReply([], []), turn);
                Assert.Empty(cell.Falls(by, turn));
                IsMirrored(cell);
            }

            lay.Where(id => !cell.FighterOf(id)!.IsDown).ToList().ForEach(_ => Did("up"));
            foreach (var gone in cell.Leaving(turn))
            {
                cell.Leave(gone);
                IsMirrored(cell);
            }
        }

        foreach (var what in (string[])["came", "cleared", "nothing to clear", "marked", "marked nobody", "named in vain", "named", "named another", "closed", "opened", "left", "Went", "Runs", "Pause", "NobodyMarked", "Fell", "mended", "up"])
        {
            Assert.True(done.GetValueOrDefault(what) >= 3, $"'{what}' is hardly tried: {string.Join(", ", done.Select(d => $"{d.Key} {d.Value}"))}");
        }

        void Did(string what) => done[what] = done.GetValueOrDefault(what) + 1;

        // To the middle when he is far from it, else anywhere; still, at a jog or at a run, and at that for a while.
        void Walks(int id)
        {
            paces[id] = random.Next(25) == 0 ? random.Next(3) : paces[id];
            var at = cell.Members.Single(m => m.PlayerId == id).State;
            var step = paces[id] switch { 0 => 0, 1 => 60, _ => 100 };
            var isFar = Cell.DistanceCm(at, place) > 1_200;
            var x = isFar ? Math.Sign(place.XCm - at.XCm) : random.Next(-1, 2);
            var z = isFar ? Math.Sign(place.ZCm - at.ZCm) : random.Next(-1, 2);
            cell.Update(id, new PlayerState(2 * turn, at with { XCm = at.XCm + (x * step), ZCm = at.ZCm + (z * step) }));
        }
    }

    [Fact]
    public void WhoLetsGoMayMarkAgainInTheSameInbox()
    {
        var (cell, turn) = Locked();
        Assert.Null(cell.Mark(One, cell.Turn));
        Assert.Equal((Two, 1000), LockOf(cell, One));

        Assert.True(cell.ClearMark(One));
        Assert.Equal((null, 0), (cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));
        Assert.Equal((0, 0), LockOf(cell, One));
        Assert.False(cell.ClearMark(One));

        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Assert.Equal((Two, 0), (cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));
        Assert.Equal((Two, 0), LockOf(cell, One));

        // The lock of before is gone with the mark: one turn's growth, and no more.
        Turn(cell, turn + 1);
        Assert.Equal((Two, 25), LockOf(cell, One));
    }

    [Fact]
    public void WhoStandsUpIsSentAsStandingInThatTurn()
    {
        // At his own start, on the ground the server judges steps by.
        var (cell, fell) = FallsInATrial();
        Run(cell, fell, 59);
        Assert.Equal(new Condition(0, BodyState.Downed), Of(cell, Two));
        var (_, states) = Turn(cell, fell + 60);
        Assert.Equal(new You(100, 0, 0), YouOf(states, Two));
        Assert.Equal((100, 0), (EntryOf(states, One, Two).Suit, EntryOf(states, One, Two).Body));
        var start = StartOf(1);
        Assert.Equal(start, PlaceOf(cell, Two));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(1_000, start with { ZCm = start.ZCm + 40 })));
        Assert.Equal(start with { ZCm = start.ZCm + 40 }, PlaceOf(cell, Two));

        // In the outpost, where he wakes after the tick of a turn.
        cell = new Cell { Fight = World(Ours), Outpost = true, Distress = true };
        cell.Join(Two, Beyond, "abc", condition: new(0, BodyState.Downed));
        Turn(cell, 1);
        Assert.True(cell.CallForHelp(Two));
        for (uint turn = 2; cell.WokenToTell().Count == 0; turn++)
        {
            Assert.True(turn < 400, "he never wakes");
            Turn(cell, turn);
            Assert.Equal(new Condition(0, BodyState.Downed), Of(cell, Two));
            cell.TakeThings(new ThingsReply([], []), turn);
            cell.Falls(new BookedBy(1, 1), turn);
        }

        Assert.Equal((Condition.Fresh, (1000, 300)), (Of(cell, Two), Left(cell, Two)));
        var awake = PlaceOf(cell, Two);
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(1_000, awake with { ZCm = awake.ZCm + 40 })));
    }

    [Fact]
    public void InTownNobodyIsMarkedOrHit()
    {
        var cell = new Cell { Fight = World(Ours), Outpost = true };
        cell.Join(One, Beyond, "abc");
        cell.Join(Two, Outside, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        var turn = Run(cell, 0, FullOnStill);
        Assert.Equal((Two, 1000), LockOf(cell, One));

        Moves(cell, Two, 1, Inside);
        var (events, states) = Shoots(cell, ++turn, One);
        Assert.Empty(events);
        Assert.Equal((byte)FightRefusal.NobodyMarked, Assert.Single(cell.AnswersToTell()).Answer.Why);
        Assert.Equal(new You(100, 0, 0), YouOf(states, Two));
        Assert.Equal((null, (0, 0)), (cell.FighterOf(One)!.Marked, LockOf(cell, One)));

        // Nor is he marked anew there; one who stands outside is, though farther away.
        Assert.Null(cell.Mark(One, cell.Turn));
        cell.Join(Three, Outside with { ZCm = Outside.ZCm + 3_000 }, "abc");
        Moves(cell, One, 1, Outside);
        Assert.Equal(Three, cell.Mark(One, cell.Turn));
    }

    [Fact]
    public void ATownMendsTheFightersOwnPoints()
    {
        var (cell, turn) = AtTheEdge(logOut: true);
        cell.Press(Two, Burst, 1, turn + 1);
        turn = Run(cell, turn, 1);
        Harms(cell, ++turn, Two, 1_250);
        Assert.Equal((0, 50), Left(cell, Two));
        Assert.Equal(new Condition(0, BodyState.Damaged), Of(cell, Two));

        Moves(cell, Two, 1, Inside);
        cell.RunFight(++turn);
        var heat = cell.FighterOf(Two)!.Heat;
        Assert.True(heat > 0, "he is cold, so this says nothing of heat");
        Assert.Equal((0, 50), Left(cell, Two));
        Assert.Equal(new You(100, 0, 0), YouOf(cell.Tick(turn), Two));
        Assert.Equal(((1000, 300), heat), (Left(cell, Two), cell.FighterOf(Two)!.Heat));

        Moves(cell, Two, 2, Outside);
        Assert.Equal(new Condition(69, BodyState.Healthy), Harms(cell, ++turn, Two, 310));

        // One who lies there is not raised by it.
        Moves(cell, One, 1, Inside with { ZCm = Inside.ZCm + 500 });
        Harms(cell, ++turn, One, 1_300);
        Run(cell, turn, 5);
        Assert.Equal(((0, 0), new Condition(0, BodyState.Downed)), (Left(cell, One), Of(cell, One)));

        // And where nobody can log out a town mends nobody.
        (cell, turn) = AtTheEdge(logOut: false);
        Harms(cell, ++turn, Two, 1_250);
        Moves(cell, Two, 1, Inside);
        Run(cell, turn, 5);
        Assert.Equal((0, 50), Left(cell, Two));
    }

    [Fact]
    public void ATrialMakesTheFallenWholeAndLaterAllCool()
    {
        var (cell, fell) = FallsInATrial();
        var down = cell.TrialToTell().Single(t => t.PlayerId == Two).Message;
        Assert.Equal(((byte)TrialState.Down, 60, (byte)TrialHit.ControlledBurst, (byte)1), (down.State, down.TurnsLeft, down.What, down.By));

        var (one, two) = (cell.FighterOf(One)!, cell.FighterOf(Two)!);
        Assert.Equal((690, 300), Left(cell, One));
        Run(cell, fell, 59);
        Assert.Equal((0, 0), Left(cell, Two));
        Run(cell, fell + 59, 1);
        Assert.Equal((1000, 300), Left(cell, Two));
        Assert.True(two.Heat > 0 && two.ReadyFrom(FightAbility.CoolingPulse) > fell + 100, "he is cool and ready already");

        Run(cell, fell + 60, 39);
        Assert.Equal((690, 300), Left(cell, One));
        Assert.True(one.Heat > 0 && two.Heat > 0, "they are cold before anybody cooled them");
        Run(cell, fell + 99, 1);
        foreach (var he in new[] { one, two })
        {
            Assert.Equal((1000, 300, 0), (he.SuitTenths, he.BodyTenths, he.Heat));
            Assert.True(he.ActsFrom <= fell + 100 && he.RepliesFrom <= fell + 100 && he.ReadyFrom(FightAbility.CoolingPulse) <= fell + 100, "he still waits for something");
            Assert.Equal(Condition.Fresh, Of(cell, he.Id));
        }

        Assert.False(cell.IsTrialOn);
    }

    // It hits in the turn in which all are made whole, and is over with the rest: nobody goes into the next fight hurt.
    [Fact]
    public void WhoIsHitInTheTurnAllAreMadeWholeIsWhole()
    {
        var (cell, fell) = FallsInATrial();
        Run(cell, fell, 60);
        Assert.Equal(One, cell.Mark(Two, cell.Turn));
        Run(cell, fell + 60, 39);
        Assert.Equal((690, 300), Left(cell, One));

        var (events, states) = Shoots(cell, fell + 100, Two);
        Assert.True(Assert.Single(events).HarmTenths > 200);
        Assert.Equal((new You(100, 0, 0), (1000, 300)), (YouOf(states, One), Left(cell, One)));

        // One who is hit in the turn after is not.
        (events, states) = Shoots(cell, fell + 101, Two);
        Assert.Equal(new You(69, 0, 31), YouOf(states, One));
        Run(cell, fell + 101, 5);
        Assert.Equal(new Condition(69, BodyState.Healthy), Of(cell, One));
    }

    // The one named is the one whose shot it was that did it.
    [Fact]
    public void WhoFellIsToldWhoseBurstDidIt()
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        foreach (var second in new[] { One, Three })
        {
            var cell = new Cell { Fight = World(Ours), Car = true, Trial = new(new TrialRules(60, 100), _ => at) };
            cell.Join(Two, at, "abc", 2);
            cell.Join(One, at with { XCm = at.XCm + 500 }, "abc", 1);
            Assert.Equal(Two, cell.Mark(One, cell.Turn));
            cell.Join(Three, at with { XCm = at.XCm - 400 }, "abc", 3);
            Assert.Equal(Two, cell.Mark(Three, cell.Turn));
            var turn = Run(cell, 0, FullOnStill);
            Harms(cell, ++turn, Two, second == One ? 1_300 - 310 : 1_300 - 311);

            // The first that is pressed is judged first. With as much left as one burst takes, it is that one; with more, the second.
            cell.Press(One, Burst, 1, turn + 1);
            cell.Press(Three, Burst, 1, turn + 1);
            Turn(cell, turn + 1);

            Assert.Equal((byte)second, cell.TrialToTell().Single(t => t.PlayerId == Two).Message.By);
        }
    }

    // Also when it comes from another server, which does not know that he is overheated: what that adds has to count here, or it was no
    // shot at all that felled him.
    [Theory]
    [InlineData(false, 1_000)]
    [InlineData(false, 1_100)]
    [InlineData(true, 1_000)]
    [InlineData(true, 1_100)]
    public void TheFallenIsToldWhatFelledHim(bool across, int left)
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        var hot = Abilities(1);
        hot[FightAbility.ControlledBurst] = hot[FightAbility.ControlledBurst] with { Heat = 10_000 };
        var figures = Ours with { Abilities = hot };
        var cell = new Cell { Fight = World(figures), Car = true, Trial = new(new TrialRules(60, 100), _ => at) };
        cell.Join(One, at with { XCm = at.XCm + 500 }, "abc", 1);
        cell.Join(Two, at, "abc", 2);
        Assert.Equal((Two, One), (cell.Mark(One, cell.Turn), cell.Mark(Two, cell.Turn)));
        Moves(cell, One, 1, at with { XCm = at.XCm + 500 });
        Moves(cell, One, 2, at with { XCm = at.XCm + 500 }); // it is seen to stand
        var turn = Run(cell, 0, FullOnStill);
        if (left > 1_000)
        {
            Shoots(cell, ++turn, Two); // it makes him as hot as one can be
        }

        Harms(cell, ++turn, Two, 1_300 - left);
        if (across)
        {
            cell.TakeShots([new FightShot(9, 1, turn, Two, 1_000, (byte)FightAbility.CoveringFire, (byte)FightHeft.Hit)], turn + 1);
        }
        else
        {
            cell.Press(One, (byte)FightAbility.CoveringFire, 1, turn + 1);
            turn = Run(cell, turn, 6);
        }

        Assert.False(cell.FighterOf(Two)!.IsDown);
        Turn(cell, turn + 1);
        var down = cell.TrialToTell().Single(t => t.PlayerId == Two).Message;
        Assert.Equal(((byte)TrialState.Down, (byte)TrialHit.CoveringFire, across ? (byte)0 : (byte)1), (down.State, down.What, down.By));
        Assert.All(cell.ShotsFelt(), s => Assert.Equal(left, s.HarmTenths));
    }

    // One stands still 95 m off, and does not see him. He walks, is marked, and is shot before any lock is so high that his helmet warns.
    [Fact]
    public void WhoFellToOneHeNeverSawIsNotToldWho()
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        var cell = new Cell { Fight = World(Ours), Car = true, Trial = new(new TrialRules(60, 100), _ => at) };
        cell.Join(One, at with { ZCm = at.ZCm + 9_500 }, "abc", 1);
        cell.Join(Two, at, "abc", 2);
        var turn = 0u;
        for (; turn < 40; turn++)
        {
            Moves(cell, Two, 1 + (2 * turn), at with { XCm = at.XCm + ((int)(turn % 2) * 60) });
            Turn(cell, turn + 1);
        }

        Harms(cell, ++turn, Two, 1_299);
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        turn = Run(cell, turn, 2);
        Assert.DoesNotContain(Turn(cell, ++turn).States.Single(s => s.PlayerId == Two).Message.Others, o => o.PlayerId == One);
        Shoots(cell, ++turn, One);

        var down = cell.TrialToTell().Single(t => t.PlayerId == Two).Message;
        Assert.Equal(((byte)TrialState.Down, (byte)TrialHit.ControlledBurst, (byte)0), (down.State, down.What, down.By));
    }

    // Somebody comes here who brings the word of a fall so long ago that all are whole after it at once. Whoever was hurt since then is not.
    [Fact]
    public void WhoWasHitAfterALateFallStaysHurt()
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        foreach (var (hitAt, left) in new[] { (110u, 1000), (112u, 690) })
        {
            var cell = new Cell { Fight = World(Ours), Car = true, Trial = new(new TrialRules(60, 100), _ => at) };
            cell.Join(One, at, "abc", 1);
            cell.Join(Two, at with { XCm = at.XCm + 500 }, "abc", 2);
            Assert.Equal(Two, cell.Mark(One, cell.Turn));
            Run(cell, 0, hitAt - 1);
            Shoots(cell, hitAt, One);
            Run(cell, hitAt, 5);
            Assert.Equal((690, 300), Left(cell, Two));

            cell.Adopt(new HandOver(Three, at with { XCm = at.XCm - 400 }, 20, DownedAt: 11));
            Run(cell, hitAt + 5, 1);

            Assert.Equal((left, 300), Left(cell, Two));
        }
    }

    // A person has one press a turn, and it is nobody else's when he is gone.
    [Fact]
    public void ThePressIsTheFirstOneAndGoesWithWhoLeaves()
    {
        var (cell, turn) = Locked();
        cell.Press(One, Burst, 1, turn + 1);
        cell.Press(One, 200, 2, turn + 1);
        Assert.Equal(FightEventKind.Went, Assert.Single(Turn(cell, ++turn).Events).Kind);
        turn = Run(cell, turn, Pause);

        cell.Press(One, Burst, 3, turn + 1);
        cell.Press(One, Burst, 4, turn + 1);
        cell.Leave(One);
        Assert.Null(cell.FighterOf(One));
        cell.Join(One, default, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Assert.Empty(Turn(cell, ++turn).Events);
        Assert.Empty(cell.AnswersToTell());

        cell.Press(One, Burst, 4, turn + 1);
        Assert.NotNull(cell.Release(One));
        Assert.Null(cell.FighterOf(One));
        cell.Press(One, Burst, 5, turn + 1);
        cell.Join(One, default, "abc");
        Assert.Empty(Turn(cell, turn + 1).Events);
        Assert.Empty(cell.AnswersToTell());
    }

    [Fact]
    public void TheThrowIsMadeFromTheSeedOfTheWorld()
    {
        var ours = Ours with { HarmVariesPerMille = 300 };
        var (cell, turn) = Locked(ours);

        var went = Assert.Single(Shoots(cell, ++turn, One).Events);

        Assert.Equal(FightShare.Whole.Times(FightChance.Of(Seed, turn, One, FightAbility.ControlledBurst, ours)).Of(310), went.HarmTenths);
        Assert.NotEqual(310, went.HarmTenths);
    }

    [Fact]
    public void TodaysShotDoesNothingInAFight()
    {
        var (cell, turn) = Locked();

        Assert.Null(cell.Fire(One));
        Assert.Empty(cell.SetShadows(2, [new Other(9, new(3_000, 0, 0), ShotTarget: Two, ShotDamage: 40, ShotTurn: turn)], turn));

        Assert.Equal((1000, 300), Left(cell, Two));
        var (_, states) = Turn(cell, turn + 1);
        Assert.Equal(new You(100, 0, 0), YouOf(states, Two));
        Assert.Equal(0u, CopyOf(cell, One).ShotTurn);
        Assert.Empty(cell.LoudHere);
    }

    [Fact]
    public void WithoutTheKeyNothingOfThisRuns()
    {
        var cell = new Cell();
        cell.Join(One, default, "abc");
        cell.Join(Two, new(2_000, 0, 0), "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        for (uint turn = 1; turn <= 200; turn++)
        {
            cell.Press(One, Burst, 1, turn);
            Assert.Empty(cell.RunFight(turn));
            cell.Tick(turn);
            Assert.Equal((Two, 5 * (int)turn), LockOf(cell, One));
        }

        Assert.Null(cell.FighterOf(One));
        Assert.Equal(Condition.Fresh, Of(cell, Two));
        Assert.Equal(new Shot(One, Two, 40, new Condition(60, BodyState.Healthy)), cell.Fire(One));
    }

    // Everybody in the cell built anew once is some kB with a hundred of them, and today's shot does that each time.
    [Fact]
    public void NobodyIsLookedUpForAShot()
    {
        var cell = new Cell { Fight = World(Ours), Outpost = true };
        for (var id = 1; id <= 100; id++)
        {
            cell.Join(id, new State(id * 100, 0, 0), "abc");
        }

        for (var id = 1; id <= 100; id++)
        {
            Assert.NotNull(cell.Mark(id, cell.Turn));
        }

        var least = new Dictionary<int, long> { [0] = long.MaxValue, [20] = long.MaxValue };
        for (uint turn = 1; turn <= 400; turn++)
        {
            var bursts = turn % 20 == 0 ? 20 : 0;
            for (var id = 1; id <= bursts; id++)
            {
                cell.Press(id, Burst, 1, turn);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            var events = cell.RunFight(turn);
            var took = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(bursts, events.Count(e => e.Kind == FightEventKind.Went));
            least[bursts] = turn > 40 ? Math.Min(least[bursts], took) : least[bursts];
            cell.HeardToSend(turn);

            // Everybody whole and ready again, so that nobody falls and every press goes.
            foreach (var (id, _) in cell.Members)
            {
                cell.FighterOf(id)!.MakeWhole(Ours, 0);
            }
        }

        // Nor once a turn, whether anybody fires or not.
        Assert.True(least[0] <= 2_048, $"a turn with no burst takes {least[0]} bytes");
        Assert.True(least[20] - least[0] <= 4_096, $"a turn with no burst takes {least[0]} bytes, and one with twenty {least[20]}");
    }

    private static Dictionary<FightAbility, FightAbilityFigures> Abilities(int burstTenths) => new()
    {
        [FightAbility.ControlledBurst] = new(FightKind.Action, 0, burstTenths, 900, 0, false),
        [FightAbility.CoveringFire] = new(FightKind.Heavy, 6, 1000, 2_500, 55, false),
        [FightAbility.CoolingPulse] = new(FightKind.Reply, 0, 0, -100, 500, true),
    };

    private static FightWorld World(FightFigures figures) => new(figures, Seed, "{}");

    // Player 1 at the origin and player 2 20 m east of it, or where it is said, both still.
    private static Cell New(State? two = null, FightFigures? figures = null)
    {
        var cell = new Cell { Fight = World(figures ?? Ours) };
        cell.Join(One, default, "abc");
        cell.Join(Two, two ?? new(2_000, 0, 0), "abc");
        return cell;
    }

    // Player 1 has a full lock on player 2.
    private static (Cell Cell, uint Turn) Locked(FightFigures? figures = null)
    {
        var cell = New(figures: figures ?? Ours);
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        return (cell, Run(cell, 0, FullOnStill));
    }

    // Player 2 at the edge of the town, and player 1 20 m from it, each with the other marked and a full lock.
    private static (Cell Cell, uint Turn) AtTheEdge(bool logOut)
    {
        var cell = new Cell { Fight = World(Ours), Outpost = true, LogOut = logOut };
        cell.Join(One, Beyond, "abc");
        cell.Join(Two, Outside, "abc");
        Assert.Equal((Two, One), (cell.Mark(One, cell.Turn), cell.Mark(Two, cell.Turn)));
        return (cell, Run(cell, 0, FullOnStill));
    }

    // Player 2 has shot player 1 once, has cooled itself, and is shot down by it. The turn it fell in.
    private static (Cell Cell, uint Fell) FallsInATrial()
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        var cell = new Cell(Ground.SmallWorld) { Fight = World(Ours), Car = true, Trial = new(new TrialRules(60, 100), StartOf) };
        cell.Join(One, at, "abc", 1);
        cell.Join(Two, at with { XCm = at.XCm + 500 }, "abc", 2);
        Assert.Equal((Two, One), (cell.Mark(One, cell.Turn), cell.Mark(Two, cell.Turn)));
        var turn = Run(cell, 0, FullOnStill);
        Shoots(cell, ++turn, Two);

        // The rules take it straight, since a cell may not have opened that key.
        var told = new List<FightEvent>();
        new FightTurn(Ours, Seed).Run(turn, new() { [One] = cell.FighterOf(One)!, [Two] = cell.FighterOf(Two)! }, [new(Two, FightAbility.CoolingPulse)], new NothingGrows(), told);
        Assert.Equal(FightEventKind.Went, Assert.Single(told).Kind);
        turn = Run(cell, turn, FullOnStill);
        for (var shot = 0; shot < 5; shot++)
        {
            Shoots(cell, ++turn, One);
            turn = shot < 4 ? Run(cell, turn, Pause - 1) : turn;
        }

        Assert.Equal(new Condition(0, BodyState.Downed), Of(cell, Two));
        return (cell, turn);
    }

    private static State StartOf(int place) => Middle("M") with { XCm = Middle("M").XCm + (place * 800), ZCm = Middle("M").ZCm + 2_000 };

    private static State Middle(string thing)
    {
        var on = TheCar.Place.Things.Single(t => t.Name == thing).Solid.On;
        return new((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2, 0);
    }

    // A turn as the cell server runs it: the messages, the fight, the tick.
    private static (FightEvent[] Events, IReadOnlyList<(int PlayerId, WorldState Message)> States) Turn(Cell cell, uint turn)
    {
        FightEvent[] events = [.. cell.RunFight(turn)];
        IsMirrored(cell);
        var states = cell.Tick(turn);
        IsMirrored(cell);
        AreShown(cell, states);
        return (events, states);
    }

    private static uint Run(Cell cell, uint from, uint turns)
    {
        for (var turn = from + 1; turn <= from + turns; turn++)
        {
            Turn(cell, turn);
        }

        return from + turns;
    }

    private static (FightEvent[] Events, IReadOnlyList<(int PlayerId, WorldState Message)> States) Shoots(Cell cell, uint turn, int who)
    {
        cell.Press(who, Burst, 1, turn);
        return Turn(cell, turn);
    }

    // It is harmed so much from nowhere, in the last turn, and what this turn shows of it.
    private static Condition Harms(Cell cell, uint turn, int whom, int tenths)
    {
        new FightTurn(Ours, Seed).Take(turn, cell.FighterOf(whom)!, 99, tenths, FightAbility.ControlledBurst, []);
        cell.RunFight(turn);
        cell.Tick(turn);
        IsMirrored(cell);
        return Of(cell, whom);
    }

    private static void Moves(Cell cell, int who, uint clientTurn, State to) => Assert.Equal(UpdateResult.Updated, cell.Update(who, new PlayerState(clientTurn, to)));

    // What the neighbours, the warnings and the screen read, beside what the fighters say themselves.
    private static void IsMirrored(Cell cell)
    {
        foreach (var copy in cell.Copies)
        {
            var he = cell.FighterOf(copy.PlayerId)!;
            Assert.Equal((he.Marked ?? 0, he.Lock / 10), (copy.LockTarget, copy.LockQuality));
            Assert.Equal(ShownOf(he), new Condition(copy.Suit, (BodyState)copy.Body));
        }
    }

    private static void AreShown(Cell cell, IReadOnlyList<(int PlayerId, WorldState Message)> states)
    {
        var here = cell.Members.Select(m => m.PlayerId).ToHashSet();
        foreach (var (id, message) in states)
        {
            var he = cell.FighterOf(id)!;
            Assert.Equal(ShownOf(he), new Condition(message.You!.Suit, (BodyState)message.You.Body));
            Assert.Equal(he.Marked is { } marked && here.Contains(marked) ? marked : 0, message.Others.SingleOrDefault(o => o.Marked)?.PlayerId ?? 0);
            Assert.All(message.Others, o => Assert.Equal(o.PlayerId == he.Marked ? he.Lock / 100 : 0, o.YourLock));
            Assert.All(message.Others.Where(o => here.Contains(o.PlayerId)), o => Assert.Equal(ShownOf(cell.FighterOf(o.PlayerId)!), new Condition(o.Suit, (BodyState)o.Body)));
        }
    }

    // Said anew here, in the test's own way.
    private static Condition ShownOf(Fighter he) => new(
        (int)Math.Ceiling(he.SuitTenths / 10m),
        he.BodyTenths == 0 ? BodyState.Downed : he.SuitTenths == 0 || he.BodyTenths < 300 ? BodyState.Damaged : BodyState.Healthy);

    private static (int SuitTenths, int BodyTenths) Left(Cell cell, int who) => (cell.FighterOf(who)!.SuitTenths, cell.FighterOf(who)!.BodyTenths);

    private static Other CopyOf(Cell cell, int who) => cell.Copies.Single(c => c.PlayerId == who);

    private static Condition Of(Cell cell, int who) => new(CopyOf(cell, who).Suit, (BodyState)CopyOf(cell, who).Body);

    private static (int Target, int Quality) LockOf(Cell cell, int who) => (CopyOf(cell, who).LockTarget, CopyOf(cell, who).LockQuality);

    private static State PlaceOf(Cell cell, int who) => cell.Members.Single(m => m.PlayerId == who).State;

    private static Other EntryOf(IReadOnlyList<(int PlayerId, WorldState Message)> states, int receiver, int other) =>
        states.Single(s => s.PlayerId == receiver).Message.Others.Single(o => o.PlayerId == other);

    private static (int YourLock, bool Marked) Shown(IReadOnlyList<(int PlayerId, WorldState Message)> states, int receiver, int other) =>
        (EntryOf(states, receiver, other).YourLock, EntryOf(states, receiver, other).Marked);

    private static You YouOf(IReadOnlyList<(int PlayerId, WorldState Message)> states, int who) =>
        states.Single(s => s.PlayerId == who).Message.You! with { Sensors = null, Signature = null, Zone = null };

    private sealed class NothingGrows : IFightGround
    {
        public FightSight Sight(int from, int at) => FightSight.Still;

        public int GetsThere(int from, int at) => 0;
    }
}
