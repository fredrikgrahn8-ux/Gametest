using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client.Audio;

/// <summary>
/// Plays what <see cref="Soundscape"/> says, and decides nothing itself. Each of the <see cref="VoiceTable.Most"/> voices has a bus
/// of its own with a panner, for where it comes from, and a low-pass, for what the air takes; the voices go to the bus of the weather, the world or the interface,
/// and those to the master, where a limiter lies under the ceiling. The place is worked out here and not by the engine's own
/// players in the world: those have a fall with distance of their own, and the rules have theirs.
/// </summary>
public partial class SoundPlayer : Node
{
    /// <summary>Nothing goes over this at the loudspeaker.</summary>
    public const float CeilingDb = -1.5f;

    private const string VoiceBus = "Voice";
    private const double LoopFadeInSeconds = 0.06;
    private const double LoopFadeOutSeconds = 0.35;
    private const double LoopFollowSeconds = 0.15;
    private const float SilentDb = -70;
    private const int GiveBackMs = 60;

    // Kept, for its bus is asked for in every picture.
    private static readonly StringName Weather = nameof(SoundGroup.Weather);

    private readonly VoiceTable table = new();
    private readonly Voice[] voices = new Voice[VoiceTable.Most];
    private readonly Dictionary<Sound, AudioStream[]> streams = [];
    private readonly Dictionary<Sound, int> takes = [];
    private readonly List<(SoundLayer Layer, double AtSeconds)> waiting = [];
    private readonly Dictionary<string, double> begun = [];
    private readonly RandomNumberGenerator chance = new() { Seed = 20261223 };
    private double seconds;

    /// <summary>Which way the ear is turned, as the game's headings are.</summary>
    public double FacingDegrees { get; set; }

    /// <summary>Whether this window is before the others; behind them it is heard half as loud.</summary>
    public bool Focused { get; set; } = true;

    /// <summary>How many voices sound now.</summary>
    public int Taken => table.Taken(seconds);

    /// <summary>The most voices that have sounded at once since the start.</summary>
    public int MostTaken { get; private set; }

    public override void _Ready()
    {
        SoundSettings.Load();
        AddBuses();
        foreach (var info in SoundBank.All)
        {
            streams[info.Sound] = [.. info.Files.Select(f => GD.Load<AudioStream>($"res://sounds/{f}")).OfType<AudioStream>()];
            if (streams[info.Sound].Length != info.Files.Count)
            {
                GD.PrintErr($"sound: {info.File} is not in the client");
            }
        }

        for (var i = 0; i < voices.Length; i++)
        {
            var bus = $"{VoiceBus} {i}";
            var player = new AudioStreamPlayer { Bus = bus };
            AddChild(player);
            voices[i] = new Voice(player, bus);
        }
    }

    public override void _ExitTree()
    {
        foreach (var voice in voices)
        {
            voice?.LetGo();
        }

        // The engine's sound thread lets a stopped voice die away and gives it back within a mix or two. A program that ends
        // before that leaves them behind, and the engine complains of it.
        OS.DelayMsec(GiveBackMs);
    }

    /// <summary>Plays a frame: starts its blows, and lets its loops and no others run.</summary>
    public void Play(SoundFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        waiting.AddRange(frame.Blows.Select(b => (b, seconds + (b.DelayMs / 1000))));
        foreach (var loop in frame.Loops)
        {
            begun.TryAdd(loop.Key, seconds + (loop.DelayMs / 1000));
            if (begun[loop.Key] <= seconds)
            {
                Follow(loop);
            }
        }

        var keys = frame.Loops.Select(l => l.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in begun.Keys.Except(keys, StringComparer.Ordinal).ToList())
        {
            begun.Remove(gone);
        }

        // What was far away is heard for as long after its end as it was late at its beginning.
        foreach (var over in table.Over(keys, seconds))
        {
            voices[over].EndAt(seconds + (voices[over].DelayMs / 1000));
        }
    }

    /// <summary>All falls silent at once.</summary>
    public void Silence()
    {
        waiting.Clear();
        begun.Clear();
        for (var i = 0; i < voices.Length; i++)
        {
            voices[i].Stop();
            table.Free(i);
        }
    }

    public override void _Process(double delta)
    {
        seconds += delta;
        SetLoudness();
        foreach (var (layer, _) in waiting.Where(w => w.AtSeconds <= seconds).ToList())
        {
            Start(layer);
        }

        waiting.RemoveAll(w => w.AtSeconds <= seconds);
        for (var i = 0; i < voices.Length; i++)
        {
            if (voices[i].Move(delta, seconds, FacingDegrees))
            {
                table.Free(i);
            }
        }

        MostTaken = Math.Max(MostTaken, Taken);
    }

    private void Follow(SoundLayer loop)
    {
        var voice = table.Of(loop.Key, seconds);
        if (voice < 0)
        {
            Start(loop);
            return;
        }

        table.Louder(voice, loop.Lufs);
        voices[voice].Follow(loop);
    }

    private void Start(SoundLayer layer)
    {
        var from = streams[layer.Sound];
        if (from.Length == 0)
        {
            return;
        }

        // Never the same take twice in a row.
        var last = takes.GetValueOrDefault(layer.Sound, -1);
        var take = from.Length == 1 ? 0 : (last + 1 + (int)(chance.Randi() % (from.Length - 1))) % from.Length;
        takes[layer.Sound] = take;
        var voice = table.Take(layer, seconds, from[take].GetLength() / layer.Pitch);
        if (voice >= 0)
        {
            voices[voice].Start(from[take], layer, FacingDegrees);
        }
    }

    private void SetLoudness()
    {
        AudioServer.SetBusMute(0, SoundSettings.Muted || SoundSettings.AllDb <= SoundSettings.SilentDb);
        AudioServer.SetBusVolumeDb(0, (float)(SoundSettings.AllDb + (Focused ? 0 : SoundSettings.UnfocusedDb)));
        var weather = AudioServer.GetBusIndex(Weather);
        AudioServer.SetBusMute(weather, SoundSettings.WindDb <= SoundSettings.SilentDb);
        AudioServer.SetBusVolumeDb(weather, (float)SoundSettings.WindDb);
    }

    // The buses are the engine's and outlive a player, so a second one finds them made.
    private static void AddBuses()
    {
        if (AudioServer.GetBusIndex(nameof(SoundGroup.Weather)) >= 0)
        {
            return;
        }

        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = CeilingDb, PreGainDb = 0, Release = 0.12f });
        foreach (var group in Enum.GetNames<SoundGroup>())
        {
            AddBus(group, "Master");
        }

        for (var i = 0; i < VoiceTable.Most; i++)
        {
            AddBus($"{VoiceBus} {i}", nameof(SoundGroup.World));
            AudioServer.AddBusEffect(AudioServer.BusCount - 1, new AudioEffectPanner());
            AudioServer.AddBusEffect(AudioServer.BusCount - 1, new AudioEffectLowPassFilter { CutoffHz = (float)Air.OpenHz, Resonance = 0.35f });
        }
    }

    private static void AddBus(string name, string send)
    {
        AudioServer.AddBus();
        AudioServer.SetBusName(AudioServer.BusCount - 1, name);
        AudioServer.SetBusSend(AudioServer.BusCount - 1, send);
    }

    /// <summary>One voice: a player and its bus.</summary>
    private sealed class Voice
    {
        private readonly StringName bus;
        private readonly AudioStreamPlayer player;
        private readonly AudioEffectPanner side;
        private readonly AudioEffectLowPassFilter air;
        private SoundLayer layer;
        private double gainDb;
        private double fade = 1;
        private double endAtSeconds = double.PositiveInfinity;
        private bool sounds;

        public Voice(AudioStreamPlayer player, StringName bus)
        {
            (this.player, this.bus) = (player, bus);
            var index = AudioServer.GetBusIndex(bus);
            side = (AudioEffectPanner)AudioServer.GetBusEffect(index, 0);
            air = (AudioEffectLowPassFilter)AudioServer.GetBusEffect(index, 1);
        }

        /// <summary>How late it is heard.</summary>
        public double DelayMs => layer.DelayMs;

        private bool Loops => layer.Key.Length > 0;

        public void Start(AudioStream stream, SoundLayer from, double facingDegrees)
        {
            Stop();
            AudioServer.SetBusSend(AudioServer.GetBusIndex(bus), SoundBank.Of(from.Sound).Group.ToString());
            Follow(from);
            (sounds, fade, gainDb) = (true, Loops ? 0 : 1, from.GainDb);
            player.Stream = stream;
            Set(facingDegrees);
            player.Play();
        }

        public void Follow(SoundLayer now)
        {
            layer = now;
            endAtSeconds = double.PositiveInfinity;
        }

        public void EndAt(double when) => endAtSeconds = Math.Min(endAtSeconds, when);

        /// <summary>One frame on; true when a loop has died away.</summary>
        public bool Move(double delta, double now, double facingDegrees)
        {
            if (!sounds)
            {
                return false;
            }

            if (!Loops)
            {
                sounds = player.Playing;
                Set(facingDegrees);
                return false;
            }

            var ending = now >= endAtSeconds;
            fade = Math.Clamp(fade + (ending ? -delta / LoopFadeOutSeconds : delta / LoopFadeInSeconds), 0, 1);
            gainDb += (layer.GainDb - gainDb) * (1 - Math.Exp(-delta / LoopFollowSeconds));
            Set(facingDegrees);
            if (!ending || fade > 0)
            {
                return false;
            }

            Stop();
            return true;
        }

        public void Stop()
        {
            sounds = false;
            player.Stop();
        }

        public void LetGo()
        {
            Stop();
            player.Stream = null;
        }

        private void Set(double facingDegrees)
        {
            var pan = Panning.Of(layer.Place, facingDegrees);
            side.Pan = (float)pan;
            air.CutoffHz = (float)Panning.CutoffHz(layer.CutoffHz, layer.Place, facingDegrees);
            player.PitchScale = (float)layer.Pitch;
            player.VolumeDb = fade <= 0 ? SilentDb : (float)(gainDb + Panning.EvenDb(pan) + Mathf.LinearToDb(fade));
        }
    }
}
