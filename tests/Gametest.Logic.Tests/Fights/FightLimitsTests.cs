using Gametest.Logic.Fights;

namespace Gametest.Logic.Tests.Fights;

/// <summary>The rules with every figure as large, and as small, as it may be: nothing has too little room, and nobody goes outside what he can have.</summary>
public class FightLimitsTests
{
    private const int Hour = 36_000;
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const FightAbility Fire = FightAbility.CoveringFire;
    private const FightAbility Pulse = FightAbility.CoolingPulse;

    private static readonly FightFigures Most = new()
    {
        PauseTurns = Hour,
        BetweenRepliesTurns = Hour,
        PressKeptTurns = 50,
        SuitTenths = 100_000,
        BodyTenths = 100_000,
        HarmVariesPerMille = 1000,
        HeatCools = 10_000,
        HeatCostsFrom = 9_999,
        HeatCostsPerMille = 1000,
        HeatOverFrom = 10_000,
        OverHarmPerMille = 10_000,
        LockGrows = 10_000,
        LockGrowsSlow = 10_000,
        ShowsTurns = Hour,
        LockLostPerTenth = 10_000,
        StoppedHeatPerMille = 1000,
        StoppedRecoveryPerMille = 1000,
        LockKeptTurns = 600,
        ThinLets = 1000,
        SolidLets = 1000,
        Reach = new(500, 200),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [Burst] = new(FightKind.Action, AimTurns: 0, HarmTenths: 100_000, Heat: 10_000, RecoveryTurns: Hour, GoesWhenOver: false),
            [Fire] = new(FightKind.Heavy, AimTurns: Hour, HarmTenths: 100_000, Heat: 10_000, RecoveryTurns: Hour, GoesWhenOver: false),
            [Pulse] = new(FightKind.Reply, AimTurns: 0, HarmTenths: 100_000, Heat: 10_000, RecoveryTurns: Hour, GoesWhenOver: true),
        },
    };

    private static readonly FightFigures Least = new()
    {
        PauseTurns = 1,
        BetweenRepliesTurns = 1,
        PressKeptTurns = 0,
        SuitTenths = 0,
        BodyTenths = 1,
        HarmVariesPerMille = 0,
        HeatCools = 0,
        HeatCostsFrom = 0,
        HeatCostsPerMille = 0,
        HeatOverFrom = 1,
        OverHarmPerMille = 0,
        LockGrows = 1,
        LockGrowsSlow = 0,
        ShowsTurns = 0,
        LockLostPerTenth = 0,
        StoppedHeatPerMille = 0,
        StoppedRecoveryPerMille = 0,
        LockKeptTurns = 0,
        ThinLets = 0,
        SolidLets = 0,
        Reach = new(0, 0),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [Burst] = new(FightKind.Action, AimTurns: 0, HarmTenths: 0, Heat: 0, RecoveryTurns: 0, GoesWhenOver: false),
            [Fire] = new(FightKind.Heavy, AimTurns: 1, HarmTenths: 0, Heat: 0, RecoveryTurns: 0, GoesWhenOver: false),
            [Pulse] = new(FightKind.Reply, AimTurns: 0, HarmTenths: 0, Heat: -10_000, RecoveryTurns: 0, GoesWhenOver: false),
        },
    };

    // A burst, a heavy and a turn to wait, eight times over, and a reply each turn, from both. Where all costs as much as it may, the heat of a shot takes all of its harm, so nobody falls.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFightAtTheLimitsKeepsWithinThem(bool most)
    {
        var figures = most ? Most : Least;
        var people = Two(figures);
        var step = (uint)figures.PauseTurns;
        var fight = new FightTurn(figures, ulong.MaxValue);
        var went = new Dictionary<(int, FightAbility), int>();
        for (var i = 0u; i < 24; i++)
        {
            var (first, second) = i % 3 == 0 ? (Burst, Fire) : (Fire, Burst);
            var events = new List<FightEvent>();
            fight.Run(101 + (i * step), people, [new(1, first), new(1, second), new(1, Pulse), new(2, first), new(2, second), new(2, Pulse)], new Open(), events);
            Assert.All(people.Values, he => Within(he, figures));
            foreach (var told in events.Where(e => e.Kind == FightEventKind.Went))
            {
                went[(told.Who, told.Ability!.Value)] = went.GetValueOrDefault((told.Who, told.Ability.Value)) + 1;
            }
        }

        Assert.All([1, 2], id => Assert.Equal((8, 8, 24), (went[(id, Burst)], went[(id, Fire)], went[(id, Pulse)])));
    }

    // The largest hit there can be: heat costs nothing, the throw is the highest, and the one hit is overheated.
    [Fact]
    public void TheLargestHitHasRoom()
    {
        var figures = Most with { HeatCools = 0, HeatCostsPerMille = 0 };
        var goes = 101u + Hour;
        while (FightChance.Of(1, goes, 1, Fire, figures) != 2000)
        {
            goes++;
        }

        var people = Two(figures);
        (people[1].Heat, people[2].Heat) = (FightHeat.Full, FightHeat.Full);
        var fight = new FightTurn(figures, 1);
        var events = new List<FightEvent>();
        fight.Run(goes - Hour, people, [new(1, Fire), new(2, Fire)], new Open(), events);
        fight.Run(goes, people, [], new Open(), events);

        Assert.Equal(2_000_000, Assert.Single(events, e => e is { Who: 1, Kind: FightEventKind.Went }).HarmTenths);
        Assert.Single(events, e => e is { Who: 2, Kind: FightEventKind.Went });
        Assert.Equal((0, 0), (people[2].SuitTenths, people[2].BodyTenths));
        Assert.All(people.Values, he => Within(he, figures));
        Assert.Equal(0, FightLock.AfterHit(FightLock.Full, 2_000_000, figures));
    }

    private static void Within(Fighter he, FightFigures figures)
    {
        Assert.InRange(he.Heat, 0, FightHeat.Full);
        Assert.InRange(he.Lock, 0, FightLock.Full);
        Assert.InRange(he.SuitTenths, 0, figures.SuitTenths);
        Assert.InRange(he.BodyTenths, 0, figures.BodyTenths);
    }

    private static Dictionary<int, Fighter> Two(FightFigures figures)
    {
        var people = new Dictionary<int, Fighter> { [1] = new(1, figures, 100), [2] = new(2, figures, 100) };
        people[1].Mark(2);
        people[2].Mark(1);
        (people[1].Lock, people[2].Lock) = (FightLock.Full, FightLock.Full);
        return people;
    }

    private sealed class Open : IFightGround
    {
        public FightSight Sight(int from, int at) => FightSight.Clear;

        public int GetsThere(int from, int at) => 1000;
    }
}
