using Gametest.Client.Net;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Coming along, in a window of a test match: carries the lines of <see cref="ComradeTalk"/> between the two windows, shows
/// its words in one quiet line, and tells the match which way its own player is to walk for the other's. Every word and
/// every step is the rule library's.
/// </summary>
public partial class ComradeHud : Node
{
    private const ulong HintShownMs = 15_000;
    private const string Hint = "T: ask the other player to come along";

    private readonly ComradeTalk talk = new();
    private Label line = null!;
    private bool keyWasDown;
    private bool comes;
    private ulong? hintUntilMs;
    private string logged = "";

    /// <summary>Builds the line, hidden.</summary>
    /// <param name="hud">Where it goes.</param>
    public void Build(Node hud)
    {
        ArgumentNullException.ThrowIfNull(hud);
        line = new Label
        {
            Visible = false,
            AnchorTop = 1,
            AnchorBottom = 1,
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            OffsetLeft = -300,
            OffsetRight = 300,
            OffsetTop = -44,
            OffsetBottom = -12,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = new Color(1, 1, 1, 0.8f),
        };
        line.AddThemeConstantOverride("outline_size", 6);
        line.AddThemeColorOverride("font_outline_color", Colors.Black);
        line.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(line);
    }

    /// <summary>Every frame of a window that has another to talk to.</summary>
    /// <param name="handoff">The way to the other window, after its lines were read.</param>
    /// <param name="seen">What this window sees of its own player.</param>
    /// <param name="heading">The heading of the own player, turned the way it walks while it comes along.</param>
    /// <param name="seconds">The time since the last frame.</param>
    /// <returns>The velocity on the ground, x and z in metres a second; zero unless the player comes along.</returns>
    public Vector2 Look(ControlHandoff handoff, in ComradeSeen seen, ref double heading, double seconds)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        var now = (long)Time.GetTicksMsec();
        var keyDown = Input.IsActionPressed("come_along");
        if (seen.Controls && seen.Ready && keyDown && !keyWasDown)
        {
            talk.Press(now);
            hintUntilMs = 0;
        }

        keyWasDown = keyDown;
        while (handoff.TryHear(out var heard))
        {
            talk.Hear(heard, seen, now);
        }

        var step = talk.Look(seen, now);
        heading = ComradeWalk.Turned(heading, step, seconds);
        while (talk.TryNext(out var next))
        {
            handoff.Say(next);
        }

        ShowWords(seen.Controls && seen.Ready, (ulong)now);
        return new Vector2((float)step.X, (float)step.Z);
    }

    private void ShowWords(bool plays, ulong now)
    {
        if (plays)
        {
            hintUntilMs ??= now + HintShownMs;
        }

        var text = talk.Words.Length == 0 && plays && now < hintUntilMs ? Hint : talk.Words;
        if (text != line.Text)
        {
            line.Text = text;
            line.Visible = text.Length > 0;
        }

        // The metres behind change all the time: the log has the words without them.
        var words = text.Split(',')[0];
        if (words != logged || comes != talk.Comes)
        {
            (logged, comes) = (words, talk.Comes);
            GD.Print($"match: comrade: {(words.Length > 0 ? words : "nothing said")}{(comes ? " (walks)" : "")}");
        }
    }
}
