namespace Gametest.Rules.Sounds;

/// <summary>What a sound is on the disk.</summary>
/// <param name="Sound">The sound.</param>
/// <param name="File">The file's name in <c>client/sounds</c>, without take and ending.</param>
/// <param name="Takes">How many takes there are; 0 is one file without a number.</param>
/// <param name="Loops">Whether it goes round; a loop is an OGG, a blow a WAV.</param>
/// <param name="Lufs">The files' own loudness: the whole of a loop, the loudest 400 ms of a blow.</param>
/// <param name="Group">What it belongs to.</param>
public sealed record SoundInfo(Sound Sound, string File, int Takes, bool Loops, double Lufs, SoundGroup Group)
{
    /// <summary>The names of its files, with their endings.</summary>
    public IReadOnlyList<string> Files { get; } = Takes == 0
        ? [File + (Loops ? ".ogg" : ".wav")]
        : [.. Enumerable.Range(1, Takes).Select(t => $"{File}-{t}{(Loops ? ".ogg" : ".wav")}")];
}

/// <summary>The table of all sounds. <c>tools/sound/make.py</c> makes the files at these levels and writes them in <c>levels.tsv</c>.</summary>
public static class SoundBank
{
    /// <summary>A blow's own loudness.</summary>
    public const double BlowLufs = -26;

    /// <summary>A loop's own loudness.</summary>
    public const double LoopLufs = -23;

    /// <summary>The own loudness of a shot and of a hit.</summary>
    public const double ShotLufs = -18;

    private static readonly SoundInfo[] Table =
    [
        Loop(Sound.WindLow, "wind-low", SoundGroup.Weather),
        Loop(Sound.WindHigh, "wind-high", SoundGroup.Weather),
        Loop(Sound.WindHood, "wind-hood", SoundGroup.Weather),
        Loop(Sound.WindWalls, "wind-walls", SoundGroup.Weather),
        Loop(Sound.RainGround, "rain-ground", SoundGroup.Weather),
        Loop(Sound.RainStone, "rain-stone", SoundGroup.Weather),
        Loop(Sound.RainMetal, "rain-metal", SoundGroup.Weather),
        Loop(Sound.RainHood, "rain-hood", SoundGroup.Weather),
        Loop(Sound.NightAir, "night-air", SoundGroup.Weather),
        Blow(Sound.FogDrip, "fog-drip", 3) with { Group = SoundGroup.Weather },
        Blow(Sound.StepGrass, "step-grass", 5),
        Blow(Sound.StepGravel, "step-gravel", 5),
        Blow(Sound.StepRock, "step-rock", 5),
        Blow(Sound.StepMud, "step-mud", 5),
        Blow(Sound.StepMetal, "step-metal", 5),
        Blow(Sound.StepWater, "step-water", 5),
        Blow(Sound.Gear, "gear", 4),
        Blow(Sound.GearHeavy, "gear-heavy", 4),
        Blow(Sound.BreathEasy, "breath-easy", 3),
        Blow(Sound.BreathHard, "breath-hard", 3),
        Blow(Sound.TorchLight, "torch-light"),
        Loop(Sound.TorchBurn, "torch-burn"),
        Blow(Sound.TorchBind, "torch-bind"),
        Blow(Sound.TorchOut, "torch-out"),
        Loop(Sound.BreachTool, "breach-tool"),
        Blow(Sound.LockTick, "lock-tick"),
        Blow(Sound.LockAnswer, "lock-answer"),
        Loop(Sound.Alarm, "alarm"),
        Blow(Sound.Bolt, "bolt", 3),
        Blow(Sound.BoltDrop, "bolt-drop", 2),
        Blow(Sound.Hatch, "hatch"),
        Blow(Sound.Yoke, "yoke"),
        Blow(Sound.TankLoose, "tank-loose"),
        Loop(Sound.LiftStrain, "lift-strain"),
        Blow(Sound.SetDown, "set-down"),
        Loop(Sound.Repair, "repair") with { Lufs = -26 },
        Blow(Sound.ToolUp, "tool-up"),
        Blow(Sound.ToolDown, "tool-down"),
        Blow(Sound.CrateUp, "crate-up"),
        Blow(Sound.CrateDown, "crate-down"),
        Blow(Sound.Lamp, "lamp"),
        Blow(Sound.BuoyCall, "buoy-call"),
        Loop(Sound.WorkFar, "work-far"),
        Shot(Sound.CarbineNear, "carbine-near", 2),
        Shot(Sound.CarbineFar, "carbine-far", 2),
        Shot(Sound.RifleNear, "rifle-near", 2),
        Shot(Sound.RifleFar, "rifle-far", 2),
        Blow(Sound.TailOpen, "tail-open"),
        Blow(Sound.TailValley, "tail-valley"),
        Blow(Sound.Action, "action", 2),
        Blow(Sound.ActionBolt, "action-bolt", 1),
        Blow(Sound.Casing, "casing", 2),
        Shot(Sound.SuitHit, "suit-hit", 3),
        Blow(Sound.UiTick, "ui-tick") with { Group = SoundGroup.Interface },
        Blow(Sound.UiYes, "ui-yes") with { Group = SoundGroup.Interface },
        Blow(Sound.UiNo, "ui-no") with { Group = SoundGroup.Interface },
        Blow(Sound.UiNotice, "ui-notice") with { Group = SoundGroup.Interface },
        Loop(Sound.OutpostHum, "outpost-hum"),
        Loop(Sound.Generator, "generator"),
        Loop(Sound.FlagLine, "flag-line"),
        Loop(Sound.AimTone, "aim-tone"),
    ];

    /// <summary>Every sound, in the order of <see cref="Sound"/>.</summary>
    public static IReadOnlyList<SoundInfo> All => Table;

    /// <summary>What a sound is on the disk.</summary>
    /// <param name="sound">The sound.</param>
    /// <returns>Its line in the table.</returns>
    public static SoundInfo Of(Sound sound) => Table[(int)sound];

    private static SoundInfo Loop(Sound sound, string file, SoundGroup group = SoundGroup.World) => new(sound, file, 0, true, LoopLufs, group);

    private static SoundInfo Blow(Sound sound, string file, int takes = 0) => new(sound, file, takes, false, BlowLufs, SoundGroup.World);

    private static SoundInfo Shot(Sound sound, string file, int takes) => new(sound, file, takes, false, ShotLufs, SoundGroup.World);
}
