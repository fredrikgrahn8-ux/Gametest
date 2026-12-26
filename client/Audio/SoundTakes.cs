using Gametest.Logic;
using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client.Audio;

/// <summary>
/// Writes every sound by itself to a folder, as the game's own mixing gives it to the loudspeaker: at the distance where it usually is, a
/// loop for some seconds, a blow a few times over with its takes. Then it quits. For ears that are not at the bench.
/// </summary>
/// <param name="player">The player that all sound goes through.</param>
/// <param name="folder">Where the files go.</param>
public partial class SoundTakes(SoundPlayer player, string folder) : Node
{
    private const double LoopSeconds = 7.5;
    private const double RestSeconds = 0.6;
    private const double TailSeconds = 0.5;
    private const double StepEverySeconds = 0.556;
    private const int Steps = 7;

    private readonly AudioEffectRecord record = new() { Format = AudioStreamWav.FormatEnum.Format16Bits };
    private int at = -1;
    private double left;
    private double untilNext;
    private int blowsLeft;

    /// <summary>For the engine, which makes a script's object by itself when it looks at it.</summary>
    public SoundTakes()
        : this(new SoundPlayer(), "")
    {
    }

    public override void _Ready()
    {
        Engine.MaxFps = 120;
        SoundSettings.Mute(false);
        SoundSettings.Set(0, 0);
        AudioServer.AddBusEffect(0, record);
    }

    public override void _Process(double delta)
    {
        left -= delta;
        untilNext -= delta;
        if (left <= 0 && !Next())
        {
            return;
        }

        var info = SoundBank.All[at];
        var layer = SoundTrial.Of(info.Sound, SoundTrial.UsualMetres(info.Sound), Weather.Clear) ?? default;
        if (info.Loops)
        {
            player.Play(new SoundFrame([layer], []));
            return;
        }

        var due = untilNext <= 0 && blowsLeft > 0;
        player.Play(new SoundFrame([], due ? [layer] : []));
        if (due)
        {
            blowsLeft--;
            untilNext = Every(info);
        }
    }

    // Keeps what was heard, and begins the next sound; false when that was the last.
    private bool Next()
    {
        if (at >= 0)
        {
            record.SetRecordingActive(false);
            var path = folder.PathJoin(SoundBank.All[at].File + ".wav");
            using var wav = record.GetRecording();
            if (wav is null || wav.SaveToWav(path) != Error.Ok)
            {
                GD.PrintErr($"sound: {path} could not be written");
            }
        }

        player.Silence();
        if (++at >= SoundBank.All.Count)
        {
            SetProcess(false);
            GD.Print($"sound: {SoundBank.All.Count} sounds are in {folder}");
            GetTree().Quit();
            return false;
        }

        var info = SoundBank.All[at];
        blowsLeft = info.Loops ? 0 : IsStep(info) ? Steps : Length(info) > 1.8 ? 2 : 3;
        untilNext = 0;
        left = info.Loops ? LoopSeconds : (blowsLeft * Every(info)) + TailSeconds;
        record.SetRecordingActive(true);
        return true;
    }

    private static bool IsStep(SoundInfo info) => info.File.StartsWith("step-", StringComparison.Ordinal) || info.Sound is Sound.Gear or Sound.GearHeavy;

    private static double Every(SoundInfo info) => IsStep(info) ? StepEverySeconds : Length(info) + RestSeconds;

    private static double Length(SoundInfo info) => info.Files.Max(f => GD.Load<AudioStream>($"res://sounds/{f}").GetLength());
}
