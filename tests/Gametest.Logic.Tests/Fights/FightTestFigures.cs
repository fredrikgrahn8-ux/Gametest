using Gametest.Logic.Fights;

namespace Gametest.Logic.Tests.Fights;

// The figures the tests of the fight's rules use: round, and all unlike those of cluster/fight.json, so that one written into a rule is caught.
internal static class FightTestFigures
{
    public static FightFigures Ours { get; } = new()
    {
        PauseTurns = 10,
        BetweenRepliesTurns = 8,
        PressKeptTurns = 4,
        SuitTenths = 2000,
        BodyTenths = 500,
        HarmVariesPerMille = 0, // so every hit is what it is reckoned to be; the throw has tests of its own
        HeatCools = 30,
        HeatCostsFrom = 4000,
        HeatCostsPerMille = 400,
        HeatOverFrom = 6000,
        OverHarmPerMille = 1250,
        LockGrows = 800,
        LockGrowsSlow = 200,
        ShowsTurns = 40,
        LockLostPerTenth = 5,
        StoppedHeatPerMille = 300,
        StoppedRecoveryPerMille = 600,
        LockKeptTurns = 25,
        ThinLets = 650,
        SolidLets = 300,
        Reach = new(140, 65),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [FightAbility.ControlledBurst] = new(FightKind.Action, AimTurns: 0, HarmTenths: 210, Heat: 900, RecoveryTurns: 0, GoesWhenOver: false),
            [FightAbility.CoveringFire] = new(FightKind.Heavy, AimTurns: 6, HarmTenths: 1000, Heat: 2500, RecoveryTurns: 55, GoesWhenOver: false, OnlyWalksTurns: 15, OnlyWalksRestTurns: 12),
            [FightAbility.CoolingPulse] = new(FightKind.Reply, AimTurns: 0, HarmTenths: 0, Heat: -2000, RecoveryTurns: 90, GoesWhenOver: true),
        },
    };
}
