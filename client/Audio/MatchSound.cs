using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client.Audio;

/// <summary>
/// The match's sound: each frame it asks the match what the client knows, gives it to the ear and plays what the ear hears. M
/// mutes, until M again or the next start. It touches nothing in the match, and there is none in a headless run, in CI or with <c>--no-sound</c>.
/// </summary>
/// <param name="sees">What the client knows at a time, or null before the player stands in the world.</param>
/// <param name="facing">Which way the camera looks, in the game's degrees.</param>
public partial class MatchSound(Func<double, SoundSeen?> sees, Func<double> facing) : Node
{
    private const string OffOption = "--no-sound";

    private readonly Soundscape ear = new();
    private readonly SoundPlayer player = new();
    private double seconds;
    private bool failed;

    /// <summary>For the engine, which makes a script's object by itself when it looks at it.</summary>
    public MatchSound()
        : this(_ => null, () => 0)
    {
    }

    /// <summary>Whether this run is to be heard.</summary>
    public static bool Wanted(IReadOnlyList<string> args) =>
        DisplayServer.GetName() != "headless"
        && System.Environment.GetEnvironmentVariable("CI") is null or ""
        && !args.Contains(OffOption);

    /// <summary>Whether something else has the keyboard now, as while a number is typed: then no key is this one's.</summary>
    public Func<bool> KeysAreTaken { get; init; } = () => false;

    public override void _Ready() => AddChild(player);

    public override void _Process(double delta)
    {
        seconds += delta;
        if (failed)
        {
            return;
        }

        try
        {
            player.FacingDegrees = facing();
            var seen = sees(seconds);
            player.Focused = DisplayServer.WindowIsFocused() || seen?.IsHeard == true;
            player.Play(seen is null ? SoundFrame.Silence : ear.Hear(seen));
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or NullReferenceException)
        {
            // Sound is not worth a match: it says so once and falls silent.
            failed = true;
            player.Silence();
            GD.PrintErr($"sound: stopped: {e}");
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { PhysicalKeycode: Key.M, Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false } || KeysAreTaken())
        {
            return;
        }

        SoundSettings.Mute(!SoundSettings.Muted);
        GD.Print(SoundSettings.Muted ? "sound: muted" : "sound: heard again");
    }
}
