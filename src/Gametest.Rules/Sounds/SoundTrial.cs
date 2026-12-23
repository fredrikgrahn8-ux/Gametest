using Gametest.Logic;
using Gametest.Logic.Work;

namespace Gametest.Rules.Sounds;

/// <summary>One sound by itself, for the bench: as loud as it typically is in the match, at a distance and in a weather.</summary>
public static class SoundTrial
{
    /// <summary>How far away a sound typically is heard, by the rules' own strengths where they have one; null for what is in the own head.</summary>
    /// <param name="sound">The sound.</param>
    /// <param name="conditions">The night and the weather.</param>
    /// <returns>The reach in metres, or null.</returns>
    public static double? ReachMetres(Sound sound, ChannelPercents conditions) =>
        StrengthOf(sound) is { } strength ? Loudness.ReachMetres(strength, conditions) : null;

    /// <summary>How far away a sound usually is when it is heard in the match.</summary>
    /// <param name="sound">The sound.</param>
    /// <returns>The distance in metres; 0 for what the player does itself.</returns>
    public static double UsualMetres(Sound sound) => sound switch
    {
        Sound.WorkFar => 500,
        Sound.CarbineFar or Sound.RifleFar => 100,
        Sound.BuoyCall => 40,
        Sound.Generator => 14,
        Sound.OutpostHum => 10,
        Sound.FlagLine => 8,
        _ when StrengthOf(sound) is null || IsStep(sound) || IsShot(sound) => 0,
        _ => 2,
    };

    /// <summary>The sound as it is heard, or null where the rules say that a person hears nothing.</summary>
    /// <param name="sound">The sound.</param>
    /// <param name="metres">How far away.</param>
    /// <param name="weather">The weather.</param>
    /// <param name="night">Whether it is night.</param>
    /// <returns>The layer, or null.</returns>
    public static SoundLayer? Of(Sound sound, double metres, Weather weather, bool night = false)
    {
        var key = SoundBank.Of(sound).Loops ? $"trial-{SoundBank.Of(sound).File}" : "";
        if (ReachMetres(sound, Conditions.Of(night, weather)) is not { } reach)
        {
            return new SoundLayer(sound, InTheHead(sound), Key: key);
        }

        return Loudness.At(reach, metres) is { } heard
            ? new SoundLayer(sound, heard + Over(sound) + (IsStep(sound) && metres <= Loudness.NearestMetres ? StepSounds.OwnFeetDb : 0), metres > Loudness.NearestMetres ? new SoundPlace(0, -metres) : null, 1, Air.CutoffHz(metres, weather), Air.DelayMs(metres), key)
            : null;
    }

    private static int? StrengthOf(Sound sound) => sound switch
    {
        Sound.StepGrass => Foot(GroundKind.Soft),
        Sound.StepGravel or Sound.StepMetal => Foot(GroundKind.Firm),
        Sound.StepMud => Foot(GroundKind.Soft),
        Sound.StepRock => Foot(GroundKind.Rock),
        Sound.StepWater => Foot(GroundKind.Water),
        Sound.CarbineNear or Sound.CarbineFar or Sound.RifleNear or Sound.RifleFar or Sound.TailOpen or Sound.TailValley =>
            FootSignature.Of(Pace.Run, GroundKind.Firm, 0).Sound,
        Sound.TorchLight or Sound.TorchBurn or Sound.TorchBind or Sound.TorchOut or Sound.Hatch => Safe(0),
        Sound.BreachTool => Safe(1),
        Sound.LockTick or Sound.LockAnswer => WorkSounds.SmallStrength,
        Sound.Bolt or Sound.BoltDrop or Sound.Yoke or Sound.TankLoose => Safe(2),
        Sound.LiftStrain or Sound.SetDown => Safe(3),
        Sound.Repair => LockRepair.Steps[0].In(WorkWay.Safe).Sound,
        Sound.Alarm => Disturbances.AlarmSound,
        Sound.WorkFar => WorkSite.Ridge.Strengths.Sound,
        Sound.BuoyCall => 333,
        Sound.OutpostHum => 40,
        Sound.Generator => 55,
        Sound.FlagLine => 18,
        _ => null,
    };

    private static int Foot(GroundKind ground) => FootSignature.Of(Pace.Walk, ground, 0).Sound;

    private static int Safe(int step) => Silo.Steps[step].In(WorkWay.Safe).Sound;

    // Blows that end a step, and shots, are played over what their reach says, as in the match.
    private static double Over(Sound sound) => sound switch
    {
        Sound.CarbineNear or Sound.CarbineFar or Sound.RifleNear or Sound.RifleFar => ShotSounds.BlowDb,
        Sound.Hatch or Sound.TankLoose or Sound.SetDown or Sound.LockAnswer => 4,
        Sound.BuoyCall => -5,
        Sound.LockTick => -2,
        _ => 0,
    };

    private static bool IsStep(Sound sound) => sound is >= Sound.StepGrass and <= Sound.StepWater;

    private static bool IsShot(Sound sound) => sound is Sound.CarbineNear or Sound.RifleNear or Sound.TailOpen or Sound.TailValley;

    private static double InTheHead(Sound sound) => sound switch
    {
        Sound.WindLow or Sound.RainGround or Sound.RainStone or Sound.RainHood or Sound.RainMetal => -37,
        Sound.WindHigh or Sound.WindHood or Sound.WindWalls => -40,
        Sound.NightAir => -48,
        Sound.FogDrip => -42,
        Sound.BreathEasy => -40,
        Sound.BreathHard => -35,
        Sound.Gear => -39,
        Sound.GearHeavy => -36,
        Sound.SuitHit => -19,
        Sound.Action or Sound.ActionBolt => -30,
        Sound.Casing => -36,
        Sound.UiTick or Sound.UiYes or Sound.UiNo or Sound.UiNotice => -40,
        _ => -33,
    };
}
