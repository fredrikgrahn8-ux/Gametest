using Gametest.Client.Net;
using Gametest.Rules;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Coming along, in a window of a test match: carries the lines of <see cref="ComradeTalk"/> between the two windows, has
/// its words for the screen, and tells the match which way its own player is to walk for the other's. Every word and
/// every step is the rule library's.
/// </summary>
public partial class ComradeHud : Node
{
    private const ulong HintShownMs = 15_000;
    private const string Hint = "T: ask the other player to come along";

    private readonly ComradeTalk talk = new();
    private bool comes;
    private bool mayAsk;
    private ulong? hintUntilMs;
    private string logged = "";

    /// <summary>What the screen says of it, or null: in the beginning that there is a key for it.</summary>
    internal ComradeSays? Says => mayAsk ? GuiWords.AskAlong : talk.Says();

    /// <summary>Every frame of a window that has another to talk to.</summary>
    /// <param name="handoff">The way to the other window, after its lines were read.</param>
    /// <param name="seen">What this window sees of its own player.</param>
    /// <param name="keyPressed">Whether the key that asks the other to come along was pressed.</param>
    /// <param name="heading">The heading of the own player, turned the way it walks while it comes along.</param>
    /// <param name="seconds">The time since the last frame.</param>
    /// <returns>The velocity on the ground, x and z in metres a second; zero unless the player comes along.</returns>
    public Vector2 Look(ControlHandoff handoff, in ComradeSeen seen, bool keyPressed, ref double heading, double seconds)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        var now = (long)Time.GetTicksMsec();
        if (seen.Controls && seen.Ready && keyPressed)
        {
            talk.Press(now);
            hintUntilMs = 0;
        }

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

        LogWords(seen.Controls && seen.Ready, (ulong)now);
        return new Vector2((float)step.X, (float)step.Z);
    }

    private void LogWords(bool plays, ulong now)
    {
        if (plays)
        {
            hintUntilMs ??= now + HintShownMs;
        }

        mayAsk = talk.Words.Length == 0 && plays && now < hintUntilMs;

        // The metres behind change all the time: the log has the words without them.
        var words = (mayAsk ? Hint : talk.Words).Split(',')[0];
        if (words != logged || comes != talk.Comes)
        {
            (logged, comes) = (words, talk.Comes);
            GD.Print($"match: comrade: {(words.Length > 0 ? words : "nothing said")}{(comes ? " (walks)" : "")}");
        }
    }
}
