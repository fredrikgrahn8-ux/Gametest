using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client.Audio;

/// <summary>
/// The bench's page for the sounds: every one with its name on a button, at a distance and in a weather; steps by ground, gait and load;
/// the weather by itself; the alarm over the valley; a shot by barrel and muzzle; and the evening in one minute, with the name of
/// what is heard, so that what is wrong can be said by name. All goes through the same ear and the same player as the match. With
/// <c>--sound-evening=&lt;file.wav&gt;</c> it plays the evening once, writes what the engine gave the loudspeaker, and quits; with <c>--sound-everything=&lt;file.wav&gt;</c> it
/// does the same with every sound at once, two metres away, again and again: the most that the voices and the limiter can be asked for. <c>--sound-each=&lt;folder&gt;</c> writes every sound by itself
/// (<see cref="SoundTakes"/>).
/// </summary>
public partial class SoundBench : Control
{
    private const string EveningOption = "--sound-evening=";
    private const string EverythingOption = "--sound-everything=";
    private const string EachOption = "--sound-each=";
    private const double EverythingSeconds = 12;
    private const double AfterEveningSeconds = 2;

    private static readonly (string Name, double Speed)[] Gaits = [("walk", 5), ("creep", 1.5), ("run", 8)];

    private readonly SoundPlayer player = new();
    private readonly HashSet<Sound> running = [];
    private readonly List<SoundLayer> asked = [];
    private readonly Dictionary<Sound, Button> loops = [];
    private Soundscape ear = new();
    private Label heard = null!;
    private Label part = null!;
    private Label distanceShown = null!;
    private HSlider distance = null!;
    private HSlider load = null!;
    private HSlider barrel = null!;
    private OptionButton weather = null!;
    private OptionButton surface = null!;
    private OptionButton gait = null!;
    private OptionButton muzzle = null!;
    private OptionButton weapon = null!;
    private CheckButton night = null!;
    private CheckButton valley = null!;
    private CheckButton walks = null!;
    private CheckButton weatherRuns = null!;
    private CheckButton alarm = null!;
    private CheckButton muted = null!;
    private double seconds;
    private double? eveningFrom;
    private double? countFrom;
    private int shots;
    private double everythingUntil;
    private AudioEffectRecord? record;
    private string recordTo = "";

    /// <summary>The page is left.</summary>
    [Signal]
    public delegate void LeftEventHandler();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(player);
        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, 12);
        }

        AddChild(margin);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        margin.AddChild(row);
        row.AddChild(BuildChoices());
        row.AddChild(BuildNames());
        if (OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(EveningOption, StringComparison.Ordinal)) is { } option)
        {
            Callable.From(() => Record(option[EveningOption.Length..], StartEvening)).CallDeferred();
        }
        else if (OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(EverythingOption, StringComparison.Ordinal)) is { } most)
        {
            Callable.From(() => Record(most[EverythingOption.Length..], () => everythingUntil = seconds + EverythingSeconds)).CallDeferred();
        }
        else if (OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(EachOption, StringComparison.Ordinal)) is { } each)
        {
            SetProcess(false);
            AddChild(new SoundTakes(player, each[EachOption.Length..]));
        }
    }

    public override void _Process(double delta)
    {
        seconds += delta;
        player.Focused = record is not null || DisplayServer.WindowIsFocused();
        distanceShown.Text = string.Create(CultureInfo.InvariantCulture, $"distance {Metres:0} m");
        var frame = WithoutWeather(ear.Hear(Seen()));
        List<SoundLayer> trials = [.. running.Select(s => SoundTrial.Of(s, Metres, Weather, night.ButtonPressed)).OfType<SoundLayer>()];
        player.Play(new SoundFrame([.. frame.Loops, .. trials], [.. frame.Blows, .. asked]));
        asked.Clear();
        ShowPart(frame);
        AskForEverything();
        if (record is not null && eveningFrom is null && seconds > everythingUntil)
        {
            Finish();
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { PhysicalKeycode: Key.M, Pressed: true, Echo: false })
        {
            muted.ButtonPressed = !muted.ButtonPressed;
        }
    }

    private double Metres => distance.Value;

    private Weather Weather => (Weather)weather.Selected;

    private VBoxContainer BuildChoices()
    {
        var lines = new VBoxContainer { CustomMinimumSize = new Vector2(400, 0) };
        lines.AddThemeConstantOverride("separation", 6);
        lines.AddChild(NewButton("The evening in one minute", StartEvening));
        part = NewLine();
        lines.AddChild(part);

        distanceShown = new Label();
        distance = NewSlider(0, 1000, 1, 0);
        lines.AddChild(distanceShown);
        lines.AddChild(distance);
        weather = NewChoice("clear", "fog", "rain");
        night = new CheckButton { Text = "night" };
        weatherRuns = new CheckButton { Text = "the weather is heard" };
        lines.AddChild(Row(weather, night, weatherRuns));

        surface = NewChoice([.. Enum.GetNames<Underfoot>().Select(n => n.ToLowerInvariant())]);
        gait = NewChoice([.. Gaits.Select(g => g.Name)]);
        walks = new CheckButton { Text = "steps" };
        load = NewSlider(0, 40, 1, 0);
        lines.AddChild(Row(surface, gait, walks));
        lines.AddChild(Row(new Label { Text = "load, 0 to 40 kg" }, load));

        weapon = NewChoice("carbine", "rifle");
        muzzle = NewChoice([.. Enum.GetNames<ShotMuzzle>().Select(n => n.ToLowerInvariant())]);
        barrel = NewSlider(60, 140, 5, 100);
        lines.AddChild(Row(weapon, muzzle, NewButton("Shot", () => shots++)));
        lines.AddChild(Row(new Label { Text = "barrel, short to long" }, barrel));

        alarm = new CheckButton { Text = "the alarm" };
        valley = new CheckButton { Text = "in a valley", ButtonPressed = true };
        lines.AddChild(Row(alarm, valley, NewButton("The lock counts", () => countFrom = seconds)));

        var all = NewSlider(VolumeSlider.SilentDb, VolumeSlider.FullDb, 1, SoundSettings.AllDb);
        var wind = NewSlider(VolumeSlider.SilentDb, VolumeSlider.FullDb, 1, SoundSettings.WindDb);
        all.ValueChanged += v => SoundSettings.Set(v, SoundSettings.WindDb);
        wind.ValueChanged += v => SoundSettings.Set(SoundSettings.AllDb, v);
        muted = new CheckButton { Text = "mute (M)", ButtonPressed = SoundSettings.Muted };
        muted.Toggled += SoundSettings.Mute;
        lines.AddChild(Row(new Label { Text = "all" }, all));
        lines.AddChild(Row(new Label { Text = "wind and rain" }, wind));
        lines.AddChild(Row(muted, NewButton("Silence", Silence), NewButton("Back", () => EmitSignal(SignalName.Left))));
        heard = NewLine();
        lines.AddChild(heard);
        return lines;
    }

    private ScrollContainer BuildNames()
    {
        var scroll = new ScrollContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        var grid = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        scroll.AddChild(grid);
        foreach (var info in SoundBank.All)
        {
            var button = new Button { Text = info.File, ToggleMode = info.Loops, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(120, 34) };
            if (info.Loops)
            {
                button.Toggled += on => TryLoop(info.Sound, on);
                loops[info.Sound] = button;
            }
            else
            {
                button.Pressed += () => TryBlow(info.Sound);
            }

            grid.AddChild(button);
        }

        return scroll;
    }

    private void TryLoop(Sound sound, bool on)
    {
        if (!on)
        {
            running.Remove(sound);
            return;
        }

        running.Add(sound);
        Say(sound, SoundTrial.Of(sound, Metres, Weather, night.ButtonPressed));
    }

    private void TryBlow(Sound sound)
    {
        var layer = SoundTrial.Of(sound, Metres, Weather, night.ButtonPressed);
        if (layer is { } found)
        {
            asked.Add(found);
        }

        Say(sound, layer);
    }

    private void Say(Sound sound, SoundLayer? layer)
    {
        var file = SoundBank.Of(sound).File;
        var reach = SoundTrial.ReachMetres(sound, Conditions.Of(night.ButtonPressed, Weather));
        heard.Text = (layer, reach) switch
        {
            (null, { } far) => string.Create(CultureInfo.InvariantCulture, $"{file}: not heard at {Metres:0} m; the rules let a person hear it out to {far:0} m"),
            ({ } l, { } far) => string.Create(CultureInfo.InvariantCulture, $"{file}: {l.Lufs:0} LUFS at {Metres:0} m, heard out to {far:0} m, {l.DelayMs / 1000:0.0} s late"),
            ({ } l, null) => string.Create(CultureInfo.InvariantCulture, $"{file}: {l.Lufs:0} LUFS, with no distance: it is by the own ear"),
            _ => file,
        };
    }

    // The weather is heard in the evening, and else when it is asked for.
    private SoundFrame WithoutWeather(SoundFrame frame)
    {
        return eveningFrom is not null || weatherRuns.ButtonPressed ? frame : new SoundFrame([.. frame.Loops.Where(Other)], [.. frame.Blows.Where(Other)]);

        static bool Other(SoundLayer layer) => SoundBank.Of(layer.Sound).Group != SoundGroup.Weather;
    }

    // What a client would know that stood as the choices say.
    private SoundSeen Seen()
    {
        if (eveningFrom is { } from)
        {
            if (seconds - from < Evening.Seconds)
            {
                return Evening.At(seconds - from);
            }

            if (seconds - from > Evening.Seconds + AfterEveningSeconds)
            {
                (eveningFrom, ear) = (null, new Soundscape());
            }

            return Evening.At(Evening.Seconds - 1) with { Seconds = seconds, Shares = true, Controls = false };
        }

        var under = (Underfoot)surface.Selected;
        var counting = countFrom is { } start && seconds - start < Disturbances.CountdownSeconds ? Disturbances.CountdownSeconds - (seconds - start) : (double?)null;
        var place = new SoundPlace(0, -Math.Max(Metres, 2));
        var rifle = weapon.Selected == 1;
        return new SoundSeen
        {
            Seconds = seconds,
            Weather = Weather,
            DayMs = night.ButtonPressed ? 0 : DayClock.NoonMs,
            HeightMetres = 110,
            Terrain = valley.ButtonPressed ? Terrain.Valley : Terrain.Open,
            Ground = under switch
            {
                Underfoot.Grass or Underfoot.Mud => GroundKind.Soft,
                Underfoot.Rock => GroundKind.Rock,
                Underfoot.Water => GroundKind.Water,
                _ => GroundKind.Firm,
            },
            Surface = under,
            SpeedMetresPerSecond = walks.ButtonPressed && Metres < 2 ? Gaits[gait.Selected].Speed : 0,
            LoadKg = (int)load.Value,
            Walkers = walks.ButtonPressed && Metres >= 2 ? [new WalkerSeen(1, place, Gaits[gait.Selected].Speed, GroundKind.Firm, under)] : [],
            Work = alarm.ButtonPressed || counting is not null
                ? new SiloHeard { Place = place, Step = 1, Done = 1, LockSeconds = counting, Alarm = alarm.ButtonPressed }
                : null,
            Shot = new ShotSeen(shots, rifle ? ShotWeapon.Rifle : ShotWeapon.Carbine, (int)((rifle ? 6 : 4) * barrel.Value), (ShotMuzzle)muzzle.Selected, Metres < 2 ? null : place),
        };
    }

    private void StartEvening()
    {
        Silence();
        ear = new Soundscape();
        eveningFrom = seconds;
    }

    private void Silence()
    {
        running.Clear();
        foreach (var button in loops.Values)
        {
            button.SetPressedNoSignal(false);
        }

        (walks.ButtonPressed, alarm.ButtonPressed, weatherRuns.ButtonPressed) = (false, false, false);
        (eveningFrom, countFrom) = (null, null);
        player.Silence();
    }

    private void ShowPart(SoundFrame frame)
    {
        var now = eveningFrom is { } from && seconds - from < Evening.Seconds
            ? string.Create(CultureInfo.InvariantCulture, $"{seconds - from:0} s: {Evening.PartAt(seconds - from)}")
            : "";
        part.Text = now.Length > 0 ? $"{now}\n{string.Join(", ", frame.Loops.OrderByDescending(l => l.Lufs).Take(6).Select(l => SoundBank.Of(l.Sound).File).Distinct())}" : "";
    }

    private void AskForEverything()
    {
        if (seconds >= everythingUntil || everythingUntil <= 0 || player.Taken > SoundBank.All.Count(i => i.Loops))
        {
            return;
        }

        running.UnionWith(SoundBank.All.Where(i => i.Loops).Select(i => i.Sound));
        distance.Value = 2;
        asked.AddRange(SoundBank.All.Where(i => !i.Loops).Select(i => SoundTrial.Of(i.Sound, 2, Weather)).OfType<SoundLayer>());
    }

    private void Record(string path, Action start)
    {
        recordTo = path;
        Engine.MaxFps = 60;
        SoundSettings.Mute(false);
        SoundSettings.Set(0, 0);
        record = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits };
        AudioServer.AddBusEffect(0, record);
        record.SetRecordingActive(true);
        start();
    }

    private void Finish()
    {
        record!.SetRecordingActive(false);
        using var wav = record.GetRecording();
        var error = wav is null ? Error.Failed : wav.SaveToWav(recordTo);
        record = null;
        if (error == Error.Ok)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"sound: {recordTo} is written, at most {player.MostTaken} voices at once"));
        }
        else
        {
            GD.PrintErr($"sound: {recordTo} could not be written: {error}");
        }

        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }

    private static Button NewButton(string text, Action pressed)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None };
        button.Pressed += pressed;
        return button;
    }

    private static HSlider NewSlider(double min, double max, double step, double value) => new()
    {
        MinValue = min,
        MaxValue = max,
        Step = step,
        Value = value,
        CustomMinimumSize = new Vector2(200, 0),
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        FocusMode = FocusModeEnum.None,
    };

    private static OptionButton NewChoice(params string[] names)
    {
        var choice = new OptionButton { FocusMode = FocusModeEnum.None };
        foreach (var name in names)
        {
            choice.AddItem(name);
        }

        return choice;
    }

    private static Label NewLine() => new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(400, 52),
    };

    private static HBoxContainer Row(params Control[] controls)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        foreach (var control in controls)
        {
            row.AddChild(control);
        }

        return row;
    }
}
