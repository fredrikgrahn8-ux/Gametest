namespace Gametest.Logic.Fights;

/// <summary>The abilities of a fight. The numbers stay for good: they will go on the wire. A new ability takes the next one.</summary>
public enum FightAbility
{
    /// <summary><i>Controlled Burst</i>: a quick shot that is always there.</summary>
    ControlledBurst = 1,

    /// <summary><i>Covering Fire</i>: a heavy shot.</summary>
    CoveringFire = 2,

    /// <summary><i>Cooling Pulse</i>: cools one's own suit.</summary>
    CoolingPulse = 3,
}
