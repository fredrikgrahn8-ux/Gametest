using System.Numerics;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Gametest.Rules.Tests.Gui;

namespace Gametest.Rules.Tests.Solids;

// In a world with a fight one rule says what stands between two (CoverRule), and what they see, lock and hit goes by its one answer. In
// every other world all is as before. Places are in centimetres from the car's middle, and the figures are the tests' own.
public class CoverInTheCellTests
{
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const byte Heavy = (byte)FightAbility.CoveringFire;
    private const int One = 1;
    private const int Two = 2;
    private const uint Start = 1_000;
    private const int Aim = 6;
    private const int Half = 5_000;
    private const int HeavyHeat = 2_500;

    // A burst is 100 points, so what gets there is told in thousandths by its tenths; the heavy is five times that.
    private static readonly FightFigures Ours = new()
    {
        PauseTurns = 7,
        BetweenRepliesTurns = 9,
        PressKeptTurns = 4,
        SuitTenths = 20_000,
        BodyTenths = 300,
        HarmVariesPerMille = 0,
        HeatCools = 0,
        HeatCostsFrom = 9_000,
        HeatCostsPerMille = 100,
        HeatOverFrom = 9_500,
        OverHarmPerMille = 1_100,
        LockGrows = 90,
        LockGrowsSlow = 25,
        ShowsTurns = 40,
        LockLostPerTenth = 0,
        StoppedHeatPerMille = 300,
        StoppedRecoveryPerMille = 600,
        LockKeptTurns = 80,
        ThinLets = 700,
        SolidLets = 250,
        Reach = new(130, 60),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [FightAbility.ControlledBurst] = new(FightKind.Action, 0, 1_000, 900, 0, false),
            [FightAbility.CoveringFire] = new(FightKind.Heavy, Aim, 5_000, HeavyHeat, 55, false, OnlyWalksTurns: 15, OnlyWalksRestTurns: 12),
            [FightAbility.CoolingPulse] = new(FightKind.Reply, 0, 0, -100, 500, true),
        },
    };

    private static readonly FightPlace Car = TheCar.Place;
    private static readonly Solid[] Things = [.. Car.Things.Select(t => t.Solid)];
    private static readonly Ground Hill = SolidWorldCoverTests.Hill;

    // South of the half K1, from where it hides whoever is north of it, and two places there: one just in sight past its western end and one just hidden.
    private static readonly State South = At(-500, 200);
    private static readonly State InSight = At(-1_150, 1_750);
    private static readonly State Hidden = At(-1_110, 1_750);

    [Theory]
    [InlineData("in the open", 600, -100, -1_500, -100, 1_000)]
    [InlineData("behind the plate W1", 600, -100, -1_370, -100, 700)]
    [InlineData("behind the brake shoe", 1_800, 0, -120, 0, 250)]
    [InlineData("at the corner of K1", 1_000, 600, -960, 1_240, 250)]
    [InlineData("and from it", -960, 1_240, 1_000, 600, 1_000)]
    [InlineData("behind the middle of K1", -500, 2_600, -500, 1_130, 0)]
    public void AShotDoesWhatTheCoverLets(string where, int fromX, int fromZ, int toX, int toZ, int thousandths)
    {
        var cell = AtTheCar(At(fromX, fromZ), At(toX, toZ), FightLock.Full);
        var went = Assert.Single(Shoots(cell, Start + 1), e => e.Kind == FightEventKind.Went);
        Assert.Equal((where, Two, thousandths), (where, went.At, went.HarmTenths));
        Assert.Equal(Ours.SuitTenths - thousandths, cell.FighterOf(Two)!.SuitTenths);
    }

    // He walks behind the hull and out again. He is hidden for longer than a moment, and for less than a lock is kept.
    [Fact]
    public void AlongTheHullTheLockStandsStillAndGoesOn()
    {
        var cell = AtTheCar(South, At(-1_300, 1_750), 1_000);
        var (before, hidden, after) = (0, 0, 0);
        for (var turn = Start + 1; turn <= Start + 95; turn++)
        {
            var at = At(-1_300 + (int)((ClientTurn(turn) - ClientTurn(Start)) * 170 / 15), 1_750);
            Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(ClientTurn(turn), at)));
            var had = cell.FighterOf(One)!.Lock;
            Turn(cell, turn);
            var isHidden = CoverRule.Between(Ground.SmallWorld, South.XCm, South.ZCm, at.XCm, at.ZCm, Things, Ours.Reach).By == Covered.Hidden;
            Assert.Equal((turn, Two, had + (isHidden ? 0 : 90)), (turn, cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));
            (before, hidden, after) = isHidden ? (before, hidden + 1, after) : hidden == 0 ? (before + 1, hidden, after) : (before, hidden, after + 1);
        }

        Assert.True(before > 5 && after > 5, $"{before} {hidden} {after}");
        Assert.InRange(hidden, 40, 80);
    }

    [Fact]
    public void HiddenForLongTheLockIsLostAndTheMarkKept()
    {
        var cell = AtTheCar(South, InSight, Half, Ours with { LockKeptTurns = 20 });
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(ClientTurn(Start + 1), Hidden)));
        for (var turn = Start + 1; turn <= Start + 20; turn++)
        {
            Turn(cell, turn);
            Assert.Equal((turn, Two, Half), (turn, cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));
        }

        for (var turn = Start + 21; turn <= Start + 40; turn++)
        {
            Turn(cell, turn);
            Assert.Equal((turn, Two, 0), (turn, cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));
        }

        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(ClientTurn(Start + 41), InSight)));
        Turn(cell, Start + 41);
        Assert.InRange(cell.FighterOf(One)!.Lock, 25, 90);
    }

    [Fact]
    public void EachTimeHeIsSeenTheCountBeginsAnew()
    {
        var cell = AtTheCar(South, InSight, Half, Ours with { LockKeptTurns = 20 });
        var turn = Start;
        for (var time = 0; time < 4; time++)
        {
            for (var hidden = 1; hidden <= 15; hidden++)
            {
                turn++;
                Moves(cell, Two, turn, Hidden);
                var had = cell.FighterOf(One)!.Lock;
                Turn(cell, turn);
                Assert.Equal((turn, had), (turn, cell.FighterOf(One)!.Lock));
            }

            Moves(cell, Two, ++turn, InSight);
            var before = cell.FighterOf(One)!.Lock;
            Turn(cell, turn);
            Assert.True(cell.FighterOf(One)!.Lock > before);
        }

        Assert.True(cell.FighterOf(One)!.Lock > Half);
    }

    [Fact]
    public void BehindALowThingTheLockGrowsAsInTheOpen()
    {
        var cell = AtTheCar(At(1_800, 0), At(-120, 0), 0);
        for (var turn = Start + 1; turn <= Start + 10; turn++)
        {
            Turn(cell, turn);
            Assert.Equal((int)(turn - Start) * 25, cell.FighterOf(One)!.Lock);
        }
    }

    // He takes aim in the open. What the other does meanwhile ends nothing; where he is when the shot goes says what gets there.
    [Theory]
    [InlineData("shoe", 1_250)]
    [InlineData("hull", null)]
    [InlineData("hull and out", 5_000)]
    public void TheAimIsJudgedInTheTurnItGoes(string goesBehind, int? harm)
    {
        var (from, open, behind) = goesBehind == "shoe" ? (At(1_800, 0), At(-230, 0), At(-180, 0)) : (South, InSight, Hidden);
        var cell = AtTheCar(from, open, FightLock.Full);
        var began = TakesAim(cell, Start + 1);
        List<FightEvent> told = [];
        for (var turn = began + 1; turn <= began + Aim; turn++)
        {
            var isBehind = goesBehind == "hull and out" ? turn < began + Aim : turn >= began + Aim - 1;
            Moves(cell, Two, turn, isBehind ? behind : open);
            told.AddRange(cell.RunFight(turn));
            cell.Tick(turn);
        }

        var ends = Assert.Single(told);
        Assert.Equal((began + Aim, FightAbility.CoveringFire), (ends.Turn, ends.Ability));
        Assert.Equal(harm is null ? FightEventKind.Stopped : FightEventKind.Went, ends.Kind);
        Assert.Equal(harm ?? 0, ends.HarmTenths);
        Assert.Equal(harm is null ? HeavyHeat * 3 / 10 : HeavyHeat, cell.FighterOf(One)!.Heat);
    }

    [Fact]
    public void ThroughCoverItStillSlows()
    {
        var cell = AtTheCar(At(1_800, 0), At(-120, 0), FightLock.Full);
        var goes = TakesAim(cell, Start + 1) + Aim;
        Run(cell, Start + 2, goes);
        Assert.Equal((Ours.SuitTenths - 1_250, goes + 15), (cell.FighterOf(Two)!.SuitTenths, cell.FighterOf(Two)!.OnlyWalksUntil));
    }

    [Fact]
    public void WhoLooksRoundTheCornerSeesAndIsSeen()
    {
        var cell = New(Ground.SmallWorld, Ours, car: true);
        cell.Join(One, At(1_000, 600), "abc");
        cell.Join(Two, At(-960, 1_240), "abc");
        var states = Turn(cell, Start + 1);
        Assert.Equal((true, true), (Sees(states, One, Two), Sees(states, Two, One)));
        Assert.Equal((Two, One), (cell.Mark(One, cell.Turn), cell.Mark(Two, cell.Turn, One)));
        Turn(cell, Start + 2);
        Assert.Equal((25, 25), (cell.FighterOf(One)!.Lock, cell.FighterOf(Two)!.Lock));
    }

    // Eight metres apart with the hull between, and neither has moved since they came.
    [Fact]
    public void WhoIsHiddenAndSilentIsNotMarked()
    {
        var cell = New(Ground.SmallWorld, Ours, car: true);
        cell.Join(One, At(-500, 1_000), "abc");
        cell.Join(Two, At(-500, 1_800), "abc");
        for (var turn = Start + 1; turn <= Start + 12; turn++)
        {
            var states = Turn(cell, turn);
            Assert.Empty(states.SelectMany(s => s.Message.Others));
            Assert.Equal((null, null), (cell.Mark(One, turn), cell.Mark(Two, turn, One)));
        }
    }

    [Fact]
    public void WhoIsHeardThroughItIsMarkedAndNoMore()
    {
        var cell = New(Ground.SmallWorld, Ours, car: true);
        cell.Join(One, At(-500, 1_000), "abc");
        cell.Join(Two, At(-300, 1_750), "abc");
        int? marked = null;
        for (var turn = Start + 1; turn <= Start + 60; turn++)
        {
            // To and fro at a jog, four metres each way.
            var way = (int)((turn - Start) % 20);
            Moves(cell, Two, turn, At(-300 - (40 * Math.Min(way, 20 - way)), 1_750));
            Assert.All(Turn(cell, turn).Select(s => s.PlayerId).ToArray(), id => Assert.Equal(0, cell.FighterOf(id)!.Lock));
            marked ??= cell.Mark(One, turn);
        }

        Assert.Equal((Two, Two), (marked, cell.FighterOf(One)!.Marked));
        for (var turn = Start + 61; turn <= Start + 110; turn++)
        {
            Moves(cell, Two, turn, At(-300 - (40 * (int)(turn - Start - 60)), 1_750));
            Turn(cell, turn);
        }

        Assert.True(cell.FighterOf(One)!.Lock > 0, "he came into sight, and the lock does not grow");
    }

    // The top of the rise lies between them, and they are 25 m from each other. Two metres nearer it one sees over.
    [Fact]
    public void OverARidgeNobodyIsLockedOrHit()
    {
        State low = new(-500, 0, 0), high = new(-300, 0, 0), beyond = new(2_000, 0, 0);
        var cell = New(Hill, Ours, car: false);
        Places(cell, One, low, Two, Half);
        Places(cell, Two, beyond, One, Half);
        var states = Turn(cell, Start + 1);
        Assert.Equal((false, false), (Sees(states, One, Two), Sees(states, Two, One)));
        var went = Assert.Single(Shoots(cell, Start + 2));
        Assert.Equal((FightEventKind.Went, Two, 0), (went.Kind, went.At, went.HarmTenths));
        Assert.Equal((900, Ours.SuitTenths), (cell.FighterOf(One)!.Heat, cell.FighterOf(Two)!.SuitTenths));

        var began = TakesAim(cell, Start + 10);
        Run(cell, began + 1, began + Aim - 1);
        var stopped = Assert.Single(cell.RunFight(began + Aim));
        Assert.Equal((FightEventKind.Stopped, FightAbility.CoveringFire), (stopped.Kind, stopped.Ability));
        cell.Tick(began + Aim);
        Assert.Equal((Half, Half), (cell.FighterOf(One)!.Lock, cell.FighterOf(Two)!.Lock));

        for (var step = 1; step <= 5; step++)
        {
            Moves(cell, One, Start + 20 + (uint)step, low with { XCm = low.XCm + ((high.XCm - low.XCm) * step / 5) });
            states = Turn(cell, Start + 20 + (uint)step);
        }

        Assert.Equal((true, true), (Sees(states, One, Two), Sees(states, Two, One)));
        Run(cell, Start + 26, Start + 40);
        Assert.True(cell.FighterOf(One)!.Lock > Half && cell.FighterOf(Two)!.Lock > Half);
        Assert.Contains(Shoots(cell, Start + 41), e => e is { Kind: FightEventKind.Went, HarmTenths: > 0 });
    }

    [Fact]
    public void SeenLockedHitAndWarnedHaveOneAnswer()
    {
        var (can, cannot, notInSight) = (0, 0, 0);
        foreach (var (ground, car, one, two) in Pairs(30))
        {
            var cell = New(ground, Ours, car);
            Places(cell, One, one, Two, Half);
            Places(cell, Two, two, 0, 0);
            var harm = Assert.Single(Shoots(cell, Start + 1)).HarmTenths;
            var locks = cell.FighterOf(One)!.Lock > Half;
            var sees = Sees(cell.Tick(Start + 1), One, Two);
            Assert.True(sees == locks && locks == harm > 0, $"{one} {two}: seen {sees}, locked {locks}, hit {harm}");
            (can, cannot) = sees ? (can + 1, cannot) : (can, cannot + 1);

            // And by day in rain, where one is warned of an aim by many whom one does not see.
            cell = New(ground, Ours, car);
            cell.SetDay(new WorldClock(0, DayClock.Parse("14:00"), true, Weather.Rain, false), 0);
            Places(cell, One, one, Two, Half);
            Places(cell, Two, two, 0, 0);
            var states = TickOfTheAim(cell, Start + 1);
            var isWarned = states.Single(s => s.PlayerId == Two).Message.Others.Any(o => o is { PlayerId: One, AimsAtYou: true, AimGoesAt: Start + 1 + Aim });
            Assert.True(isWarned == sees, $"{one} {two}: hit {sees}, warned {isWarned}");
            notInSight += isWarned && !Sees(states, Two, One) ? 1 : 0;
        }

        Assert.True(can > 300 && cannot > 300 && notInSight > 100, $"{can} {cannot} {notInSight}");
    }

    // The pointer says of a player what the cell does: nobody whom it hides has a name under the pointer, and everybody whom it shows can be clicked.
    [Fact]
    public void WhomTheCellTellsOfAsSeenCanBePointedAt()
    {
        var (can, cannot, oldLines) = (0, 0, 0);
        foreach (var (ground, car, one, two) in Pairs(33))
        {
            var cell = New(ground, Ours, car);
            cell.Join(One, one, "abc");
            cell.Join(Two, two, "abc");
            var sees = Sees(cell.Tick(Start + 1), One, Two);
            var solids = SolidWorld.Of(false, false, car);
            Assert.True(sees == IsPointedAt(solids, ground, one, two), $"{one} {two}: the cell says {sees}");
            (can, cannot) = sees ? (can + 1, cannot) : (can, cannot + 1);
            oldLines += Pointing.IsInSight(solids, ground, (one.XCm, one.ZCm), (two.XCm, two.ZCm)) == sees ? 0 : 1;
        }

        Assert.True(can > 300 && cannot > 300 && oldLines > 10, $"{can} {cannot} {oldLines}");
    }

    [Theory]
    [InlineData("at the corner of K1", 1_000, 600, -960, 1_240, true)]
    [InlineData("and from it", -960, 1_240, 1_000, 600, true)]
    [InlineData("behind the middle of K1", -500, 2_600, -500, 1_130, false)]
    public void AtACornerHeIsPointedAtAndBehindTheHullHeIsNot(string where, int fromX, int fromZ, int toX, int toZ, bool isIt)
    {
        var (one, two) = (At(fromX, fromZ), At(toX, toZ));
        Assert.Equal((where, isIt), (where, Sees(AtTheCar(one, two, 0).Tick(Start + 1), One, Two)));
        Assert.Equal((where, isIt), (where, IsPointedAt(SolidWorld.Of(false, false, true), Ground.SmallWorld, one, two)));
    }

    // With the car's things as walls that are drawn, and a camera that sees him over them: in a fight the rule alone decides, at a corner that hides him from the eyes too.
    // A thing in his place, and he in a world without a fight, are asked about past what is drawn as before.
    [Theory]
    [InlineData("at the corner of K1", 1_000, 600, -960, 1_240, true)]
    [InlineData("and from it", -960, 1_240, 1_000, 600, true)]
    [InlineData("behind the middle of K1", -500, 2_600, -500, 1_130, false)]
    public void InAFightTheRuleAloneSaysWhetherAPlayerIsSeen(string where, int fromX, int fromZ, int toX, int toZ, bool isIt)
    {
        var walls = PointingTests.Walls([.. Car.Things.Select(t => (
            new Vector3(t.Solid.On.MinXCm, 0, t.Solid.On.MinZCm) / 100, new Vector3(t.Solid.On.MaxXCm, t.Solid.HeightCm, t.Solid.On.MaxZCm) / 100))]);
        var (solids, one, two) = (SolidWorld.Of(false, false, true), At(fromX, fromZ), At(toX, toZ));
        var (own, other) = ((one.XCm, one.ZCm), (two.XCm, two.ZCm));
        var foot = new Vector3(two.XCm, 0, two.ZCm) / 100;
        var eyes = (new Vector3(one.XCm, 0, one.ZCm) / 100) + (1.7f * Vector3.UnitY);
        var camera = foot + (30 * Vector3.UnitY) + Vector3.UnitX;
        var him = GuiPointed.Standing(Two, foot);
        var thing = him with { What = new(PointedKind.Thing, Two) };

        Assert.Equal((where, him.What), (where, On(him, _ => true)));
        Assert.False(Pointing.IsSeenFrom(eyes, him.What, [him], Level, walls), where);
        Assert.Equal((where, isIt ? him.What : default), (where, On(him, b => Sees(b, Ours.Reach))));
        Assert.Equal((where, default(Pointed)), (where, On(him, b => Sees(b, null))));
        Assert.Equal((where, default(Pointed)), (where, On(thing, b => Sees(b, Ours.Reach))));

        float Level(float x, float z) => 0;
        Pointed On(PointedBox box, Func<PointedBox, bool> sees) => Pointing.At(camera, box.Middle - camera, 0.002f, [box], Level, walls, sees);
        bool Sees(PointedBox box, CoverReach? reach) => Pointing.CharacterSees(
            box.What,
            reach,
            r => Pointing.IsInSight(solids, Ground.SmallWorld, own, other, r),
            () => Pointing.IsSeenFrom(eyes, box.What, [box], Level, walls));
    }

    // Outside the small world nobody knows the ground, and the cell asks of what is solid alone.
    [Fact]
    public void OutsideTheSmallWorldThePointerDoesAsTheCellDoes() =>
        Assert.True(IsPointedAt(SolidWorld.Of(false, false, true), Ground.SmallWorld, new(CoarseMap.HalfSizeCm, 0, 0), new(CoarseMap.HalfSizeCm + 300, 0, 0)));

    // The pointer is on him, and nothing that is drawn is in the way: what is left is what the character sees.
    private static bool IsPointedAt(SolidWorld solids, Ground ground, State one, State two)
    {
        var him = GuiPointed.Standing(Two, new(0, 0, -10));
        return Pointing.At(new(0, 1.5f, 0), new(0, 0, -1), 0.002f, [him], (_, _) => 0, (_, _) => 1, _ => Pointing.IsInSight(solids, ground, (one.XCm, one.ZCm), (two.XCm, two.ZCm), Ours.Reach)) == him.What;
    }

    [Fact]
    public void OverACrestBothSeeOrNeither()
    {
        var (seen, oneAlone) = (0, 0);
        foreach (var (ground, car, one, two) in Pairs(31).Where(p => !p.Car))
        {
            var cell = New(ground, Ours, car);
            cell.Join(One, one, "abc");
            cell.Join(Two, two, "abc");
            var states = Turn(cell, Start + 1);
            Assert.True(Sees(states, One, Two) == Sees(states, Two, One), $"{one} {two}");
            seen += Sees(states, One, Two) ? 1 : 0;
            oneAlone += IsClear(ground, one, two) == IsClear(ground, two, one) ? 0 : 1;
        }

        Assert.True(seen > 300 && oneAlone > 10, $"{seen} {oneAlone}");
    }

    // As it was: the line from the one who looks, the land too, and nothing hides from both because it hides from one.
    [Fact]
    public void WithoutAFightNothingIsNew()
    {
        var (seen, oneAlone) = (0, 0);
        foreach (var (ground, car, one, two) in Pairs(32))
        {
            var cell = New(ground, null, car);
            cell.Join(One, one, "abc");
            cell.Join(Two, two, "abc");
            var states = cell.Tick(Start + 1);
            var isNear = Cell.DistanceCm(one, two) <= Perceiving.NearCm;
            var (there, back) = (Expected(one, two), Expected(two, one));
            Assert.Equal((one, two, there, back), (one, two, Sees(states, One, Two), Sees(states, Two, One)));
            Assert.Equal((one, two, there ? Two : (int?)null), (one, two, cell.Mark(One, cell.Turn)));
            (seen, oneAlone) = (seen + (there ? 1 : 0), oneAlone + (there == back ? 0 : 1));

            bool Expected(State from, State to) =>
                Things.All(t => !car || Sightline.Passes(ground, from.XCm, from.ZCm, to.XCm, to.ZCm, t.On, t.HeightCm)) && (isNear || IsClear(ground, from, to));
        }

        Assert.True(seen > 300 && oneAlone > 5, $"{seen} {oneAlone}");
    }

    // Who was seen to fall is seen to lie there, though one is not perceived so far off when one lies still: past a corner, and not through the hull.
    [Theory]
    [InlineData(-960, 1_240, true)]
    [InlineData(-500, 1_800, false)]
    public void WhoWasSeenToFallIsSeenToLieByTheSameRule(int xCm, int zCm, bool isSeen)
    {
        var cell = new Cell(Ground.SmallWorld) { Car = true, Fight = new(Ours, 1, "{}"), Trial = new(new TrialRules(600, 1_000), _ => At(3_000, 0)) };
        cell.Tick(Start);
        cell.Join(One, At(3_000, -53), "abc");
        cell.SetShadows(2, [new Other(Two, At(3_000, -553))], Start + 1);
        Assert.Contains(Turn(cell, Start + 1)[0].Message.Others, o => o.PlayerId == Two);
        for (var turn = Start + 2; turn <= Start + 40; turn++)
        {
            cell.SetShadows(2, [new Other(Two, At(xCm, zCm), Body: (byte)BodyState.Downed)], turn);
            var isTold = Turn(cell, turn)[0].Message.Others.Any(o => o.PlayerId == Two);

            // Whoever is hidden all at once is remembered for a moment.
            Assert.True(isTold == isSeen || (isTold && turn < Start + 20), $"{turn}: {isTold}");
        }
    }

    // The ground is known within the small world alone. Whoever stands outside it is seen, and is locked, as over level ground.
    [Fact]
    public void OutsideTheWorldTheGroundIsNotAsked()
    {
        var cell = New(Ground.SmallWorld, Ours, car: true);
        Places(cell, One, new(CoarseMap.HalfSizeCm - 1_000, 0, 0), Two, Half);
        cell.SetShadows(2, [new Other(Two, new State(CoarseMap.HalfSizeCm + 500, 0, 0), Suit: 100)], Start + 1);
        Assert.Contains(Turn(cell, Start + 1)[0].Message.Others, o => o.PlayerId == Two);
        Assert.True(cell.FighterOf(One)!.Lock > Half);
        Assert.True(Assert.Single(Shoots(cell, Start + 2)).HarmTenths > 0);
    }

    // They stand so near each other that each two of them are asked about four times in the turn: does the one see the other now, and is it to be
    // perceived from now on, and both back.
    [Fact]
    public void ThePairIsRememberedForOneTickAndNoLonger()
    {
        var cell = New(Ground.SmallWorld, Ours, car: true);
        State[] stand = [South, InSight, At(-500, 1_000), At(200, 300), At(-120, 0)];
        for (var i = 0; i < stand.Length; i++)
        {
            cell.Join(i + 1, stand[i], "abc");
        }

        Assert.Equal(0u, (Start + 5) % Buoy.DecideEveryTurns);
        Turn(cell, Start + 5);
        Assert.Equal(10, cell.LinesReckoned);

        // The next turn reckons them anew, but for two that the half K1 hides from each other: it is not until the next fifth turn that it is asked again.
        Assert.True(Sees(Turn(cell, Start + 6), One, Two));
        Assert.Equal(8, cell.LinesReckoned);

        // One who has moved between two ticks is judged anew, also when he was asked about before he moved.
        Assert.Equal(Two, cell.Mark(One, cell.Turn, Two));
        Moves(cell, Two, Start + 7, Hidden);
        Assert.False(Sees(Turn(cell, Start + 7), One, Two));
        Moves(cell, Two, Start + 8, InSight);
        Assert.True(Sees(Turn(cell, Start + 8), One, Two));

        // Without a fight nothing is asked so.
        var other = New(Ground.SmallWorld, null, car: true);
        other.Join(One, South, "abc");
        other.Join(Two, InSight, "abc");
        other.Tick(Start + 5);
        Assert.Equal(0, other.LinesReckoned);
    }

    // Two thousand: half of them among the car's things, half on both sides of a rise. None are farther from each other than one is seen by day.
    private static IEnumerable<(Ground Ground, bool Car, State One, State Two)> Pairs(int seed)
    {
        var random = new Random(seed);
        for (var i = 0; i < 1_000; i++)
        {
            yield return (Ground.SmallWorld, true, At(Next(2_700), Next(2_700)), At(Next(2_700), Next(2_700)));
            yield return (Hill, false, new(Next(1_600), Next(1_600), 0), new(Next(1_600), Next(1_600), 0));
        }

        int Next(int within) => random.Next(-within, within + 1);
    }

    private static bool IsClear(Ground ground, State from, State to) => Sightline.Clear(ground, from.XCm, from.ZCm, to.XCm, to.ZCm);

    private static State At(int xCm, int zCm) => new(Car.XCm + xCm, Car.ZCm + zCm, 0);

    private static uint ClientTurn(uint turn) => turn * 3 / 2;

    private static Cell New(Ground ground, FightFigures? figures, bool car)
    {
        var cell = new Cell(ground) { Car = car, Fight = figures is null ? null : new(figures, 0x9E37_79B9_7F4A_7C15, "{}") };
        cell.Tick(Start);
        return cell;
    }

    // Player 1 has marked player 2, and has so much of a lock on him.
    private static Cell AtTheCar(State one, State two, int hasLock, FightFigures? figures = null)
    {
        var cell = New(Ground.SmallWorld, figures ?? Ours, car: true);
        Places(cell, One, one, Two, hasLock);
        Places(cell, Two, two, 0, 0);
        return cell;
    }

    // As one who comes over from another server: with a mark and a lock that he has already.
    private static void Places(Cell cell, int id, State at, int marked, int hasLock) =>
        cell.Adopt(new HandOver(id, at, ClientTurn(Start), Fight: new(Ours.SuitTenths, Ours.BodyTenths, 0, Start, 0, 0, 0, 0, [], marked, hasLock)));

    private static void Moves(Cell cell, int id, uint turn, State to) =>
        Assert.Equal(UpdateResult.Updated, cell.Update(id, new PlayerState(ClientTurn(turn), to)));

    private static IReadOnlyList<(int PlayerId, WorldState Message)> Turn(Cell cell, uint turn)
    {
        cell.RunFight(turn);
        return cell.Tick(turn);
    }

    private static void Run(Cell cell, uint from, uint to)
    {
        for (var turn = from; turn <= to; turn++)
        {
            Turn(cell, turn);
        }
    }

    // Player 1 presses his quick shot. The tick is the caller's.
    private static IReadOnlyList<FightEvent> Shoots(Cell cell, uint turn)
    {
        cell.Press(One, Burst, 1, turn);
        return cell.RunFight(turn);
    }

    private static uint TakesAim(Cell cell, uint turn)
    {
        TickOfTheAim(cell, turn);
        return turn;
    }

    // What all are told in the turn that player 1 begins to take aim.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> TickOfTheAim(Cell cell, uint turn)
    {
        var at = cell.Members.Single(m => m.PlayerId == One).State;
        cell.Update(One, new PlayerState(ClientTurn(turn) - 1, at));
        cell.Update(One, new PlayerState(ClientTurn(turn), at));
        cell.Press(One, Heavy, 1, turn);
        Assert.Equal(FightEventKind.Began, Assert.Single(cell.RunFight(turn)).Kind);
        return cell.Tick(turn);
    }

    // What one has in his hands is told to those who see him, and to nobody who only hears him or has him marked.
    private static bool Sees(IReadOnlyList<(int PlayerId, WorldState Message)> states, int who, int whom) =>
        states.Single(s => s.PlayerId == who).Message.Others.Any(o => o.PlayerId == whom && o.Hands != (byte)HandsHold.NotTold);
}
