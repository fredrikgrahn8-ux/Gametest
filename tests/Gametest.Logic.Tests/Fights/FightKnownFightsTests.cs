using Gametest.Logic.Fights;

namespace Gametest.Logic.Tests.Fights;

/// <summary>
/// Whole fights whose end is known from outside the code: the combat plan reckoned them from the rules of the page "Tio knappar",
/// which the owner tried on 26 December 2026. They hold the rules to that page.
/// </summary>
public class FightKnownFightsTests
{
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const FightAbility Fire = FightAbility.CoveringFire;

    // The page's figures as the owner tried them, but without its chance. They are a record and are never tuned: the game's own
    // stand in cluster/fight.json and may be turned without this test.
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
            [Burst] = new(FightKind.Action, AimTurns: 0, HarmTenths: 240, Heat: 700, RecoveryTurns: 0, GoesWhenOver: false),
            [Fire] = new(FightKind.Heavy, AimTurns: 12, HarmTenths: 800, Heat: 2000, RecoveryTurns: 70, GoesWhenOver: false),
            [FightAbility.CoolingPulse] = new(FightKind.Reply, AimTurns: 0, HarmTenths: 0, Heat: -3000, RecoveryTurns: 160, GoesWhenOver: true),
        },
    };

    // One with a full lock shoots without a pause of his own, the heavy when it is ready and else the quick one, at one who stands and
    // does not answer. The turns are counted from his first press. Only in the last two has his heat
    // cost him anything before the end.
    [Theory]
    [InlineData(1000, 156, 11)]
    [InlineData(600, 240, 17)]
    [InlineData(370, 516, 36)]
    public void HeFallsWhenThePageSaysSo(int gets, int turns, int shots)
    {
        const uint first = 101;
        var (one, other) = (new Fighter(1, Page, first), new Fighter(2, Page, first));
        one.Mark(2);
        one.Lock = FightLock.Full;
        var people = new Dictionary<int, Fighter> { [1] = one, [2] = other };
        var ground = new Lets(gets);
        var fight = new FightTurn(Page, seed: 1);
        var events = new List<FightEvent>();
        var turn = first;
        while (!other.IsDown)
        {
            Assert.InRange(turn, first, first + 1000);
            var next = one.MayPress(Fire, turn, Page) == FightRefusal.None ? Fire : Burst;
            fight.Run(turn, people, [new(1, next)], ground, events);
            turn++;
        }

        Assert.Equal((turns, shots), ((int)(turn - 1 - first), events.Count(e => e.Kind == FightEventKind.Went)));
    }

    private sealed class Lets(int gets) : IFightGround
    {
        public FightSight Sight(int from, int at) => FightSight.Clear;

        public int GetsThere(int from, int at) => gets;
    }
}
