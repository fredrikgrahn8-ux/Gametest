using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Xunit.Abstractions;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// Whole fights at the fallen car whose end is known from outside the code: what the brake shoe, a plate and a hull do for the one who has them
/// between himself and the other, and what it is worth to get there, to go round and to sit still. The sums go by the figures of the page that
/// <c>FightKnownFightsTests</c> holds the rules to, without chance. The fights go by the game's own (<c>cluster/fight.json</c>), each forty times
/// with seeds of their own, and who moves sends every step as a window does. What each came to is written in the test's output, also when it holds.
/// Places are in centimetres from the car's middle.
/// </summary>
public class KnownCoverFightsTests(ITestOutputHelper output)
{
    private const int Fights = 40;
    private const int One = 1;
    private const int Two = 2;

    // The brake shoe's half width along x and half depth along z, and how far from it one stands who has it close: six tenths of a metre.
    private const int ShoeXCm = 60;
    private const int ShoeZCm = 160;
    private const int CloseCm = 60;

    private static readonly FightFigures Figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));

    // As FightKnownFightsTests has them: a record, and never tuned.
    private static readonly FightFigures Page = new()
    {
        PauseTurns = 12,
        BetweenRepliesTurns = 10,
        PressKeptTurns = 0,
        SuitTenths = 3000,
        BodyTenths = 600,
        HarmVariesPerMille = 0,
        HeatCools = 45,
        HeatCostsFrom = 5000,
        HeatCostsPerMille = 500,
        HeatOverFrom = 7500,
        OverHarmPerMille = 1300,
        LockGrows = 750,
        LockGrowsSlow = 300,
        ShowsTurns = 50,
        LockLostPerTenth = 6,
        StoppedHeatPerMille = 500,
        StoppedRecoveryPerMille = 500,
        LockKeptTurns = 50,
        ThinLets = 600,
        SolidLets = 370,
        Reach = new(150, 75),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [FightAbility.ControlledBurst] = new(FightKind.Action, AimTurns: 0, HarmTenths: 240, Heat: 700, RecoveryTurns: 0, GoesWhenOver: false),
            [FightAbility.CoveringFire] = new(FightKind.Heavy, AimTurns: 12, HarmTenths: 800, Heat: 2000, RecoveryTurns: 70, GoesWhenOver: false),
            [FightAbility.CoolingPulse] = new(FightKind.Reply, AimTurns: 0, HarmTenths: 0, Heat: -3000, RecoveryTurns: 160, GoesWhenOver: true),
        },
    };

    private static readonly Place WestOfTheShoe = new(-ShoeXCm - CloseCm, 0);
    private static readonly Place EastOfTheShoe = new(ShoeXCm + CloseCm, 0);

    // One with a whole lock fires the heavy when it is lit and else the quick one, at one who stands and does not answer. The turns are counted
    // from his first press.
    [Theory]
    [InlineData("in the open", 600, -100, -100, -1_500, 156, 11)]
    [InlineData("behind the plate W1", 600, -100, -1_370, -100, 240, 17)]
    [InlineData("behind the brake shoe", 1_800, 0, -120, 0, 516, 36)]
    [InlineData("at the corner of K1", 1_000, 600, -960, 1_240, 516, 36)]
    public void TheCellSaysWhatThePageSays(string where, int fromX, int fromZ, int toX, int toZ, int turns, int shots)
    {
        var fight = new Fight(Page, 0, new(fromX, fromZ), new(toX, toZ), oneHas: FightLock.Full);
        while (!fight.Fell(Two) && fight.Turns < 1_000)
        {
            FiresAll(fight, One);
            fight.Run();
        }

        output.WriteLine($"{where}: {fight.Turns - 1} turns, {fight.Went.Count} shots");
        Assert.Equal((where, true, turns, shots), (where, fight.Fell(Two), fight.Turns - 1, fight.Went.Count));
    }

    // For the first five seconds the other has a whole lock, and the hull alone takes all of it. After them the lock is gone as well, and that is
    // enough for no harm to be done: the rest holds that the two together never let anything by.
    [Fact]
    public void WhoIsQuiteHiddenNeverFalls()
    {
        var fight = new Fight(Page, 0, new(-500, 2_600), new(-500, 1_130), oneHas: FightLock.Full);
        while (fight.Turns < 2_000)
        {
            var (had, fired) = (fight.Of(One).Heat, fight.Went.Count);
            FiresAll(fight, One);
            fight.Run();
            Assert.Equal((fight.Turn, 3_000, 600), (fight.Turn, fight.Of(Two).SuitTenths, fight.Of(Two).BodyTenths));
            if (fight.Went.Count > fired)
            {
                // A tenth of a second cools him by 45, and the shot heats him by 700.
                Assert.Equal((fight.Turn, FightAbility.ControlledBurst), (fight.Turn, fight.Went[^1].Ability));
                Assert.Equal((fight.Turn, Math.Min(10_000, Math.Max(0, had - 45) + 700)), (fight.Turn, fight.Of(One).Heat));
            }
        }

        // Of each 48 turns a heavy takes 24, its aim and the pause after it, and two quick ones 12 each. Then the heavy that came to nothing is
        // ready again: half its seventy turns from when it was to go.
        output.WriteLine($"{fight.Went.Count} quick shots went");
        Assert.Equal(2 * (2_000 / 48) + 1, fight.Went.Count);
        Assert.All(fight.Went, shot => Assert.Equal(0, shot.HarmTenths));
    }

    // Both begin in the open. The one jogs to the shoe under fire and stands behind it; the other jogs to and fro in the open all the time.
    [Fact]
    public void WhoGetsToCoverBeatsWhoDoesNot()
    {
        var ended = Each(number =>
        {
            var fight = new Fight(Figures, number, new(-900, -500), new(1_000, -200));
            return Duel(fight, Along(WestOfTheShoe), ToAndFro(new(1_000, 500), new(1_000, -600)));
        });
        Assert.True(ended.Count(e => e is { OneFell: false, TwoFell: true }) >= 38, Says(ended));
    }

    // The one sits behind the shoe, and the other comes round its north end without ever being close to it. He is round when the line between
    // them passes the shoe's north-west corner; what he fires before that the shoe takes its part of, and nothing of what he fires after it.
    [Fact]
    public void ComeRoundItAndItIsOver()
    {
        var (before, after) = (0, 0);
        List<Ended> ended = [];
        for (var number = 0; number < Fights; number++)
        {
            var fight = new Fight(Figures, number, WestOfTheShoe, new(1_000, -200));
            var (one, two) = (Along(), RoundTheNorthEnd());
            var (shots, inThis) = (0, (Before: 0, After: 0));
            while (!fight.Fell(One) && !fight.Fell(Two) && fight.Turns < 1_000)
            {
                fight.Fires(One, FightAbility.ControlledBurst);
                fight.Fires(Two, FightAbility.ControlledBurst);
                fight.Run(one, two, comparedWithTheOpen: Two);
                if (fight.Went.Count(s => s.Who == Two) is var now && now == shots)
                {
                    continue;
                }

                shots = now;
                var (harm, open) = (fight.Went.Last(s => s.Who == Two).HarmTenths, fight.InTheOpenTenths);
                var at = fight.At(Two);
                var (x, z) = (at.XCm - WestOfTheShoe.XCm, at.ZCm - WestOfTheShoe.ZCm);
                var isRound = x <= 0 || z * (WestOfTheShoe.XCm + ShoeXCm) < -x * ShoeZCm;

                // Both are to the nearest tenth of a point: of what the open says half a tenth may be missing, and half a tenth of the answer.
                var isSo = isRound ? harm == open : Math.Abs((harm * 1_000) - (open * 370)) <= (370 / 2) + 500;
                Assert.True(isSo, $"fight {number}, turn {fight.Turns}, from {at}: {harm} of {open} tenths, and {(isRound ? "he is round" : "he is not round")}");
                inThis = isRound ? (inThis.Before, inThis.After + 1) : (inThis.Before + 1, inThis.After);
            }

            Assert.True(inThis is { Before: >= 2, After: >= 5 }, $"fight {number}: {inThis}");
            (before, after) = (before + inThis.Before, after + inThis.After);
            ended.Add(new(fight.Fell(One), fight.Fell(Two), fight.Turns));
        }

        output.WriteLine($"{before} hits before he was round, {after} after it; {Says(ended)}");
    }

    // The other goes the same way, and the one goes round the shoe as he does, so as to have it between them all the time.
    [Fact]
    public void WhoGoesRoundWithHimKeepsIt()
    {
        var ended = Each(number =>
        {
            var fight = new Fight(Figures, number, WestOfTheShoe, new(1_000, -200));
            return Duel(fight, OnTheFarSideFrom(() => fight.At(Two)), RoundTheNorthEnd());
        });
        Assert.True(ended.Count(e => e is { OneFell: false, TwoFell: true }) >= 38, Says(ended));
    }

    // From the plate W1 round its south end to the west end of the cargo S1: 10.3 m in the open. The other has a whole lock on him from the
    // start. With the heavy too, that shot goes at places along the way, all but the last stretch, by how long before the run it was begun: whom it
    // hits walks.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoRunsFromCoverToCoverGetsThere(bool withTheHeavy)
    {
        Place start = new(-1_370, -100), end = new(-910, -1_000);
        List<double> left = [];
        List<int> turns = [];
        for (var number = 0; number < Fights; number++)
        {
            var fight = new Fight(Figures, number, start, new(1_000, -300), twoHas: FightLock.Full);
            if (withTheHeavy)
            {
                fight.Fires(Two, FightAbility.CoveringFire);
                for (var i = 0; i < 1 + (number % 11); i++)
                {
                    fight.Run();
                }
            }

            Assert.Equal(360, fight.Left(One));
            var (sets, way, isSlowed) = (fight.Turns, Along(new(-1_370, -280), end), false);
            while (fight.At(One) != end && !fight.Fell(One) && fight.Turns < 300)
            {
                if (withTheHeavy)
                {
                    FiresAll(fight, Two);
                }
                else
                {
                    fight.Fires(Two, FightAbility.ControlledBurst);
                }

                fight.Run(way, oneRuns: true);
                isSlowed |= fight.Of(One).OnlyWalks(fight.Turn);
            }

            Assert.Equal((number, end, false), (number, fight.At(One), fight.Fell(One)));
            Assert.Equal((number, withTheHeavy), (number, isSlowed));
            left.Add(fight.Left(One));
            turns.Add(fight.Turns - sets);
        }

        var says = string.Create(CultureInfo.InvariantCulture, $"of 360 points {left.Min():0.0} to {left.Max():0.0} left, the middle one {Middle(left):0.0}; there in {turns.Min()} to {turns.Max()} turns");
        output.WriteLine(says);
        Assert.True(left.Count(l => l > (withTheHeavy ? 0 : 180)) == Fights, says);
    }

    // The one behind the shoe, the other behind the plate E1, and neither moves.
    [Fact]
    public void SolidBeatsThin()
    {
        var ended = Each(number => Duel(new(Figures, number, WestOfTheShoe, new(1_370, 100))));
        Assert.True(ended.Count(e => e is { OneFell: false, TwoFell: true }) >= 38, Says(ended));
    }

    // One on each side of it: it covers neither from the other.
    [Fact]
    public void AtTheSameShoeItIsEven()
    {
        const int fights = 200;
        var ended = Each(number => Duel(new(Figures, number, WestOfTheShoe, EastOfTheShoe)), fights);
        Assert.True(ended.Count(e => e is { OneFell: false, TwoFell: true }) <= fights * 6 / 10, Says(ended));
        Assert.True(ended.Count(e => e is { OneFell: true, TwoFell: false }) <= fights * 6 / 10, Says(ended));
    }

    // Against the one who keeps watch, by one who fires his quick shot each 1.8 s. He is at forty places spread over the two legs of his round in
    // the east when the player is there: close behind the shoe on its west side, or 18 m from him with nothing between, as near the shoe as can be.
    [Fact]
    public void FromTheShoeOneHasMoreLeft()
    {
        var shoe = InWorld(WestOfTheShoe);
        var covered = AgainstTheWatch(_ => shoe);
        var open = AgainstTheWatch(him => KnownWatchFightsTests.Fight.Open(him).MinBy(at => Cell.DistanceCm(at, shoe)));
        var says = $"from the shoe {SaysLeft(covered)}; from the open {SaysLeft(open)}";
        output.WriteLine(says);
        Assert.True(covered.Count(f => f.HeFell) >= open.Count(f => f.HeFell), says);
        Assert.True(Middle(covered.Select(f => f.Left)) - Middle(open.Select(f => f.Left)) >= 40, says);

        static string SaysLeft(List<(bool HeFell, double Left)> fights) => string.Create(
            CultureInfo.InvariantCulture,
            $"he falls in {fights.Count(f => f.HeFell)} of {fights.Count}, and the player has {fights.Min(f => f.Left):0.0} to {fights.Max(f => f.Left):0.0} of 360 left, the middle one {Middle(fights.Select(f => f.Left)):0.0}");
    }

    private static List<(bool HeFell, double Left)> AgainstTheWatch(Func<State, State> start)
    {
        // The two legs that meet at his first post: the one that leads to it, and the one from it.
        var corners = TheCar.Watch.Corners;
        var legs = corners.Select((c, i) => Cell.DistanceCm(new(c.XCm, c.ZCm, 0), new(corners[(i + 1) % corners.Count].XCm, corners[(i + 1) % corners.Count].ZCm, 0))).ToArray();
        List<(bool, double)> ended = [];
        for (var number = 0; number < Fights; number++)
        {
            var from = (double)(legs.Sum() - legs[^1]) + ((legs[^1] + legs[0]) * (long)number / Fights);
            var fight = new KnownWatchFightsTests.Fight(number, from % legs.Sum() / legs.Sum(), start);
            for (var turns = 0; !fight.HeFell && !fight.YouFell && turns < 3_000; turns++)
            {
                fight.Marks();
                if (turns % 18 == 0)
                {
                    fight.Presses(FightAbility.ControlledBurst);
                }

                fight.Run();
            }

            ended.Add((fight.HeFell, fight.Left));
        }

        return ended;
    }

    // Each a fight of its own, by its number.
    private List<Ended> Each(Func<int, Ended> fight, int fights = Fights)
    {
        var ended = Enumerable.Range(0, fights).Select(fight).ToList();
        output.WriteLine(Says(ended));
        return ended;
    }

    private static string Says(List<Ended> ended) => string.Create(
        CultureInfo.InvariantCulture,
        $"of {ended.Count} the one wins {ended.Count(e => e is { OneFell: false, TwoFell: true })}, the other {ended.Count(e => e is { OneFell: true, TwoFell: false })}, both fall in {ended.Count(e => e is { OneFell: true, TwoFell: true })}; {ended.Min(e => e.Turns) / 10.0:0.0} to {ended.Max(e => e.Turns) / 10.0:0.0} s, the middle one {Middle(ended.Select(e => e.Turns / 10.0)):0.0} s");

    // Of an even number the later of the two in the middle.
    private static double Middle(IEnumerable<double> of) => of.Order().ToArray() is var all ? all[all.Length / 2] : 0;

    // Both fire the quick shot whenever it is lit, till one of them falls.
    private static Ended Duel(Fight fight, Moves? one = null, Moves? two = null)
    {
        while (!fight.Fell(One) && !fight.Fell(Two) && fight.Turns < 2_000)
        {
            fight.Fires(One, FightAbility.ControlledBurst);
            fight.Fires(Two, FightAbility.ControlledBurst);
            fight.Run(one, two);
        }

        return new(fight.Fell(One), fight.Fell(Two), fight.Turns);
    }

    // The heavy whenever it is lit, and else the quick one.
    private static void FiresAll(Fight fight, int who)
    {
        fight.Fires(who, FightAbility.CoveringFire);
        fight.Fires(who, FightAbility.ControlledBurst);
    }

    // Where a step leads that is so long.
    private delegate Place Moves(Place from, double cm);

    // There by way of each place, and then he stands.
    private static Moves Along(params Place[] places) => Way(places, again: false);

    private static Moves ToAndFro(params Place[] places) => Way(places, again: true);

    // From the east to five metres west of the shoe's middle. He is nowhere within a metre and a half of it, and so has no use of it himself.
    private static Moves RoundTheNorthEnd() => Along(new(0, 450), new(-500, 0));

    private static Moves Way(Place[] places, bool again)
    {
        var next = 0;
        return (at, cm) =>
        {
            while (next < places.Length)
            {
                var (dx, dz) = (places[next].XCm - at.XCm, places[next].ZCm - at.ZCm);
                var away = Math.Sqrt((dx * dx) + (dz * dz));
                if (away > cm)
                {
                    return new(at.XCm + (dx * cm / away), at.ZCm + (dz * cm / away));
                }

                (at, cm, next) = (places[next], cm - away, again ? (next + 1) % places.Length : next + 1);
            }

            return at;
        };
    }

    // Close round the shoe, the shorter way, towards the place where its middle is straight between the two.
    private static Moves OnTheFarSideFrom(Func<Place> other)
    {
        const double x = ShoeXCm + CloseCm;
        const double z = ShoeZCm + CloseCm;
        const double round = 4 * (x + z);
        return (at, cm) =>
        {
            var him = other();
            var far = Math.Max(Math.Abs(him.XCm) / x, Math.Abs(him.ZCm) / z);
            var left = ((Gone(new(-him.XCm / far, -him.ZCm / far)) - Gone(at) + (1.5 * round)) % round) - (round / 2);
            return Spot((Gone(at) + Math.Clamp(left, -cm, cm) + round) % round);
        };

        // How far round it a place is, from the south-west corner north and on.
        static double Gone(Place at) =>
            at.XCm <= -x + 0.001 ? at.ZCm + z
            : at.ZCm >= z - 0.001 ? (2 * z) + at.XCm + x
            : at.XCm >= x - 0.001 ? (2 * z) + (2 * x) + z - at.ZCm
            : (4 * z) + (2 * x) + x - at.XCm;

        static Place Spot(double gone) =>
            gone < 2 * z ? new(-x, gone - z)
            : gone < (2 * z) + (2 * x) ? new(gone - (2 * z) - x, z)
            : gone < (4 * z) + (2 * x) ? new(x, z - (gone - (2 * z) - (2 * x)))
            : new(x - (gone - (4 * z) - (2 * x)), -z);
    }

    private static State InWorld(Place at) => new(TheCar.Place.XCm + (int)Math.Round(at.XCm), TheCar.Place.ZCm + (int)Math.Round(at.ZCm), 0);

    private readonly record struct Place(double XCm, double ZCm);

    private sealed record Ended(bool OneFell, bool TwoFell, int Turns);

    // Two in a cell with the fallen car, each with the other marked, a turn at a time as the cell server runs it.
    private sealed class Fight
    {
        private const uint Start = 1_000;

        private readonly FightFigures figures;
        private readonly ulong seed;
        private readonly Cell cell;
        private readonly Dictionary<int, Place> stands;
        private readonly Dictionary<int, FightAbility> pressed = [];
        private readonly HashSet<int> fell = [];
        private byte presses;

        public Fight(FightFigures figures, int number, Place one, Place two, int oneHas = 0, int twoHas = 0)
        {
            (this.figures, seed) = (figures, (ulong)(number + 1) * 0x9E37_79B9_7F4A_7C15);
            stands = new() { [One] = one, [Two] = two };
            cell = New(car: true, Start);
            Comes(cell, One, new(figures.SuitTenths, figures.BodyTenths, 0, Start, 0, 0, 0, 0, [], Two, oneHas));
            Comes(cell, Two, new(figures.SuitTenths, figures.BodyTenths, 0, Start, 0, 0, 0, 0, [], One, twoHas));
        }

        public uint Turn { get; private set; } = Start;

        public int Turns => (int)(Turn - Start);

        // The shots that went, hit or not.
        public List<FightEvent> Went { get; } = [];

        // What the shot of the one it was asked of would have done in the last turn with nothing in the world but the two.
        public int InTheOpenTenths { get; private set; }

        public Fighter Of(int who) => cell.FighterOf(who)!;

        public Place At(int who) => stands[who];

        public bool Fell(int who) => fell.Contains(who);

        public double Left(int who) => (Of(who).SuitTenths + Of(who).BodyTenths) / 10.0;

        // The key, when it is lit.
        public void Fires(int who, FightAbility ability)
        {
            if (!pressed.ContainsKey(who) && Of(who).MayPress(ability, Turn + 1, figures) == FightRefusal.None)
            {
                pressed[who] = ability;
            }
        }

        // Whoever moves does so at a jog, if he does not run, and whoever is slowed at the calm walk that his window shows him.
        public void Run(Moves? one = null, Moves? two = null, bool oneRuns = false, int comparedWithTheOpen = 0)
        {
            Turn++;
            for (var clientTurn = ClientTurn(Turn - 1) + 1; clientTurn <= ClientTurn(Turn); clientTurn++)
            {
                Steps(One, one, oneRuns ? FootSpeeds.RunCmPerSecond : FootSpeeds.WalkCmPerSecond, clientTurn);
                Steps(Two, two, FootSpeeds.WalkCmPerSecond, clientTurn);
            }

            if (pressed.TryGetValue(comparedWithTheOpen, out var compared))
            {
                var open = New(car: false, Turn - 1);
                Comes(open, One, SavedFight.Of(Of(One).Save()));
                Comes(open, Two, SavedFight.Of(Of(Two).Save()));
                open.Press(comparedWithTheOpen, (byte)compared, 1, Turn);
                InTheOpenTenths = Assert.Single(open.RunFight(Turn), e => e.Kind == FightEventKind.Went).HarmTenths;
            }

            foreach (var (who, ability) in pressed)
            {
                cell.Press(who, (byte)ability, ++presses, Turn);
            }

            pressed.Clear();
            foreach (var told in cell.RunFight(Turn))
            {
                if (told.Kind == FightEventKind.Went)
                {
                    Went.Add(told);
                }
                else if (told.Kind == FightEventKind.Fell)
                {
                    fell.Add(told.Who);
                }
            }

            cell.Tick(Turn);
        }

        private static uint ClientTurn(uint turn) => turn * 3 / 2;

        private void Steps(int who, Moves? moves, int cmPerSecond, uint clientTurn)
        {
            if (Fell(who))
            {
                return;
            }

            var speed = Of(who).OnlyWalks(Turn - 1) ? FootSpeeds.StrollCmPerSecond : cmPerSecond;
            stands[who] = moves?.Invoke(stands[who], speed / (double)Rules.Protocol.Protocol.ClientTurnsPerSecond) ?? stands[who];
            Assert.Equal(UpdateResult.Updated, cell.Update(who, new PlayerState(clientTurn, InWorld(stands[who]))));
        }

        private Cell New(bool car, uint turn)
        {
            var made = new Cell(Ground.SmallWorld) { Car = car, Fight = new(figures, seed, "{}") };
            made.Tick(turn);
            return made;
        }

        // As one who comes over from another server: with what he has.
        private void Comes(Cell to, int who, SavedFight fighter) =>
            to.Adopt(new HandOver(who, InWorld(stands[who]), ClientTurn(Turn), Fight: fighter));
    }
}
