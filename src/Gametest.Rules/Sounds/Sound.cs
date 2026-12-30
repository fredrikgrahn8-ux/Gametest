namespace Gametest.Rules.Sounds;

/// <summary>Every sound the game has. Its file, its takes and its level are in <see cref="SoundBank"/>.</summary>
public enum Sound
{
    /// <summary>The low, soft wind that is nearly always there.</summary>
    WindLow,

    /// <summary>The edge of a harder wind, that rises and falls with the gusts.</summary>
    WindHigh,

    /// <summary>The wind that shakes the hood.</summary>
    WindHood,

    /// <summary>The wind round walls and steel.</summary>
    WindWalls,

    /// <summary>Rain on the ground.</summary>
    RainGround,

    /// <summary>Rain on bare stone.</summary>
    RainStone,

    /// <summary>Rain on steel plate.</summary>
    RainMetal,

    /// <summary>Rain on the hood.</summary>
    RainHood,

    /// <summary>The night's air.</summary>
    NightAir,

    /// <summary>A drop that falls in the fog.</summary>
    FogDrip,

    /// <summary>A step in grass.</summary>
    StepGrass,

    /// <summary>A step on gravel.</summary>
    StepGravel,

    /// <summary>A step on rock.</summary>
    StepRock,

    /// <summary>A step in mud.</summary>
    StepMud,

    /// <summary>A step on steel plate.</summary>
    StepMetal,

    /// <summary>A step in shallow water.</summary>
    StepWater,

    /// <summary>The clothes, at a step.</summary>
    Gear,

    /// <summary>Straps and buckles under a load, at a step.</summary>
    GearHeavy,

    /// <summary>A breath, a little deeper than at rest.</summary>
    BreathEasy,

    /// <summary>A breath of one who has run or carries much.</summary>
    BreathHard,

    /// <summary>The cutting torch is lit.</summary>
    TorchLight,

    /// <summary>The cutting torch burns.</summary>
    TorchBurn,

    /// <summary>The casing binds on the cut.</summary>
    TorchBind,

    /// <summary>The cutting torch goes out.</summary>
    TorchOut,

    /// <summary>The breaching tool turns.</summary>
    BreachTool,

    /// <summary>The lock counts, one tick.</summary>
    LockTick,

    /// <summary>The lock is answered, or gives way.</summary>
    LockAnswer,

    /// <summary>The lock's alarm.</summary>
    Alarm,

    /// <summary>A bolt is turned.</summary>
    Bolt,

    /// <summary>A bolt falls.</summary>
    BoltDrop,

    /// <summary>The hatch swings down.</summary>
    Hatch,

    /// <summary>The yoke is swung aside.</summary>
    Yoke,

    /// <summary>The tank comes loose.</summary>
    TankLoose,

    /// <summary>The lift's strain.</summary>
    LiftStrain,

    /// <summary>The heavy load is set down.</summary>
    SetDown,

    /// <summary>The lock is repaired.</summary>
    Repair,

    /// <summary>A tool is picked up.</summary>
    ToolUp,

    /// <summary>A tool is put down.</summary>
    ToolDown,

    /// <summary>A crate is picked up.</summary>
    CrateUp,

    /// <summary>A crate is put down.</summary>
    CrateDown,

    /// <summary>The lamp's switch.</summary>
    Lamp,

    /// <summary>The buoy's quiet call when it hears one.</summary>
    BuoyCall,

    /// <summary>Something working far away.</summary>
    WorkFar,

    /// <summary>The carbine, close by.</summary>
    CarbineNear,

    /// <summary>The carbine, from a way off.</summary>
    CarbineFar,

    /// <summary>The rifle, close by.</summary>
    RifleNear,

    /// <summary>The rifle, from a way off.</summary>
    RifleFar,

    /// <summary>What an open plain gives back of a shot.</summary>
    TailOpen,

    /// <summary>What a valley gives back of a shot.</summary>
    TailValley,

    /// <summary>The carbine's own mechanics after a shot.</summary>
    Action,

    /// <summary>The rifle's bolt, worked by hand.</summary>
    ActionBolt,

    /// <summary>The empty case that falls.</summary>
    Casing,

    /// <summary>A hit on the own suit.</summary>
    SuitHit,

    /// <summary>The interface: something was changed.</summary>
    UiTick,

    /// <summary>The interface: it was heard.</summary>
    UiYes,

    /// <summary>The interface: it was refused.</summary>
    UiNo,

    /// <summary>The interface: look up.</summary>
    UiNotice,

    /// <summary>The outpost's hum.</summary>
    OutpostHum,

    /// <summary>The outpost's generator.</summary>
    Generator,

    /// <summary>A flag line that beats its pole.</summary>
    FlagLine,

    /// <summary>Somebody takes aim for a heavy shot: a tone that is played faster and faster.</summary>
    AimTone,
}

/// <summary>What a sound belongs to: which slider it hears, and whether the alarm pushes it back.</summary>
public enum SoundGroup
{
    /// <summary>Wind and rain: they have a slider of their own.</summary>
    Weather,

    /// <summary>All that happens in the world.</summary>
    World,

    /// <summary>The interface: never pushed back.</summary>
    Interface,
}
