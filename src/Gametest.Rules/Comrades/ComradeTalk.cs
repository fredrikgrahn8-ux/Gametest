using System.Globalization;
using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>What a window sees of its own player in a frame, for <see cref="ComradeTalk"/>.</summary>
/// <param name="X">Its x, in metres.</param>
/// <param name="Z">Its z, in metres.</param>
/// <param name="Pace">The pace it is asked to go at.</param>
/// <param name="CarriedG">What it carries, in grams.</param>
/// <param name="Controls">Whether the window has the controls.</param>
/// <param name="Ready">Whether the player stands in the world and the connection is up.</param>
/// <param name="Works">Whether it works.</param>
/// <param name="Downed">Whether it is downed.</param>
/// <param name="Distress">How it is with its distress signal; always up in a world without one.</param>
public readonly record struct ComradeSeen(double X, double Z, Pace Pace, int CarriedG, bool Controls, bool Ready, bool Works, bool Downed, DistressState Distress = DistressState.Up);

/// <summary>
/// The talk between the two windows of a test match about coming along: the window that is played asks and says where its
/// player is, the other's player walks after it (<see cref="ComradeWalk"/>) and says how far behind it is, or why it stopped.
/// Both ends are the same class. The caller carries the lines between them and walks the player as <see cref="Look"/> says;
/// the server is told nothing but the steps. Not thread-safe; it reads no clock.
/// </summary>
public sealed class ComradeTalk
{
    /// <summary>The asking window says where its player is this often, in milliseconds.</summary>
    public const long SaysEveryMs = 100;

    /// <summary>With nothing heard for this long the other window is taken for gone.</summary>
    public const long SilentAfterMs = 2_500;

    /// <summary>From how far behind a comrade who comes along is worth a word.</summary>
    public const int FarBehindMetres = 25;

    /// <summary>How long the last words stay on the screen when it is over.</summary>
    public const long ShownMs = 5_000;

    private readonly ComradeWalk walk = new();
    private readonly Queue<string> toSay = new();
    private readonly Waking waking = new();
    private bool asks;
    private long heardAtMs;
    private long saidAtMs;
    private string words = "";
    private long wordsUntilMs = long.MaxValue;

    // Whether the two walk together, or did when one of them fell; and what this window last said of its own signal.
    private bool together;
    private DistressState distress;
    private DistressState theirs;

    /// <summary>Whether this window's player comes along with the other's.</summary>
    public bool Comes => walk.Comes;

    /// <summary>How far behind the comrade is who comes along at this window's asking, in metres; null when none does.</summary>
    public int? Behind { get; private set; }

    /// <summary>What the window says of it now; empty when there is nothing to say.</summary>
    public string Words { get; private set; } = "";

    /// <summary>The key in the window with the controls: the other is asked to come along, or to stay when it does.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Press(long nowMs)
    {
        if (asks)
        {
            (asks, together) = (false, false);
            Say(new(ComradeWord.Stay));
            Tell("your comrade stays", nowMs + ShownMs);
            return;
        }

        (asks, Behind) = (true, null);
        (heardAtMs, saidAtMs) = (nowMs, nowMs - SaysEveryMs);
        Say(new(ComradeWord.Come));
        Tell("your comrade is asked to come along", long.MaxValue);
    }

    /// <summary>Takes a line from the other window; one that is not of this talk changes nothing.</summary>
    /// <param name="line">The line.</param>
    /// <param name="seen">What this window sees now.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Hear(string line, in ComradeSeen seen, long nowMs)
    {
        if (ComradeSaid.Read(line) is not { } said)
        {
            return;
        }

        switch (said.Word)
        {
            case ComradeWord.Come:
                heardAtMs = nowMs;
                walk.Come();
                if (WhyNot(seen) is { } not)
                {
                    End(not, nowMs);
                }

                break;
            case ComradeWord.Stay when walk.Comes:
                End(ComradeEnd.Told, nowMs);
                break;
            case ComradeWord.Here when walk.Comes:
                heardAtMs = nowMs;
                walk.Lead(said.A / 100.0, said.B / 100.0, (Pace)said.C);
                break;
            case ComradeWord.Coming when asks:
                heardAtMs = nowMs;
                Behind = said.A;
                Tell(string.Create(CultureInfo.InvariantCulture, $"your comrade comes along, {said.A} m behind"), long.MaxValue);
                break;
            case ComradeWord.Distress when together:
                theirs = (DistressState)said.A;
                Tell(theirs == DistressState.Up && said.B == (int)UpIs.AsBefore ? "your comrade is up again" : DistressWords(theirs), nowMs + ShownMs);
                break;
            case ComradeWord.Ended when asks:
                asks = false;
                together = said.A == (int)ComradeEnd.Downed;
                Tell(AskersWords((ComradeEnd)said.A), nowMs + ShownMs);
                break;
        }
    }

    /// <summary>Every frame: says what is to be said, and which way this window's player is to walk for the other's.</summary>
    /// <param name="seen">What this window sees.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The velocity on the ground, x and z in metres a second; zero unless it comes along.</returns>
    public (double X, double Z) Look(in ComradeSeen seen, long nowMs)
    {
        together |= asks || walk.Comes;
        SayDistress(seen, nowMs);
        var step = walk.Comes ? Follow(seen, nowMs) : (0, 0);
        if (asks)
        {
            Ask(seen, nowMs);
        }

        Words = nowMs < wordsUntilMs ? words : "";
        return step;
    }

    /// <summary>The next line for the other window; false when there is none.</summary>
    /// <param name="line">The line.</param>
    /// <returns>Whether there was one.</returns>
    public bool TryNext(out string line)
    {
        if (toSay.TryDequeue(out var next))
        {
            line = next;
            return true;
        }

        line = "";
        return false;
    }

    private static ComradeEnd? WhyNot(in ComradeSeen seen) =>
        seen.Controls ? ComradeEnd.ControlsTaken
        : !seen.Ready ? ComradeEnd.NotReady
        : seen.Downed ? ComradeEnd.Downed
        : seen.Works ? ComradeEnd.Works
        : null;

    private static string AskersWords(ComradeEnd why) => why switch
    {
        ComradeEnd.Works => "your comrade works, and stays",
        ComradeEnd.Downed => "your comrade is down",
        ComradeEnd.CannotReach => "your comrade cannot get to you",
        ComradeEnd.NotReady => "your comrade is not ready",
        _ => "your comrade stays",
    };

    private static string DistressWords(DistressState now) => now switch
    {
        DistressState.Down => "your comrade is down",
        DistressState.Called => "your comrade is down, and has called for help",
        _ => "your comrade has woken",
    };

    private static string OwnWords(ComradeEnd why) => why switch
    {
        ComradeEnd.ControlsTaken => "you no longer come along: you have the controls",
        ComradeEnd.Works => "you work, and do not come along",
        ComradeEnd.Downed => "you are down, and do not come along",
        ComradeEnd.CannotReach => "you cannot get to the other player",
        ComradeEnd.Silent => "you stay: the other window is not heard",
        _ => "you stay",
    };

    private (double X, double Z) Follow(in ComradeSeen seen, long nowMs)
    {
        var why = WhyNot(seen) ?? (nowMs - heardAtMs > SilentAfterMs ? ComradeEnd.Silent : null);
        if (why is { } ends)
        {
            End(ends, nowMs);
            return (0, 0);
        }

        var step = walk.Step(seen.X, seen.Z, seen.CarriedG, nowMs);
        if (walk.CannotReach)
        {
            End(ComradeEnd.CannotReach, nowMs);
            return (0, 0);
        }

        if (nowMs - saidAtMs >= SaysEveryMs)
        {
            saidAtMs = nowMs;
            Say(new(ComradeWord.Coming, (int)Math.Round(walk.MetresBehind)));
        }

        Tell(theirs == DistressState.Up ? "you come along with the other player" : DistressWords(theirs), long.MaxValue);
        return step;
    }

    // How it is with one who fell, to the one it walked with: down, called, awake.
    private void SayDistress(in ComradeSeen seen, long nowMs)
    {
        if (seen.Distress == DistressState.Up)
        {
            if (waking.Look((int)Math.Round(seen.X * 100), (int)Math.Round(seen.Z * 100), seen.Ready, nowMs) is { } up)
            {
                SayUp(up, nowMs);
            }
            else if (distress != DistressState.Up)
            {
                distress = DistressState.Up;
                waking.Up();
            }

            return;
        }

        if (seen.Distress == distress)
        {
            return;
        }

        waking.Down();
        distress = seen.Distress;
        if (together)
        {
            Say(new(ComradeWord.Distress, (int)distress));
        }
    }

    // One who wakes stands far away and asks nobody along any more, so that the other does not walk after it. One who is up
    // where it was goes on as before.
    private void SayUp(UpIs up, long nowMs)
    {
        if (!together)
        {
            return;
        }

        if (up == UpIs.Woken)
        {
            if (asks)
            {
                Press(nowMs);
            }

            together = false;
        }

        Say(new(ComradeWord.Distress, (int)DistressState.Up, (int)up));
    }

    private void Ask(in ComradeSeen seen, long nowMs)
    {
        if (nowMs - heardAtMs > SilentAfterMs)
        {
            asks = false;
            Tell("the other window does not answer", nowMs + ShownMs);
            return;
        }

        if (nowMs - saidAtMs >= SaysEveryMs)
        {
            saidAtMs = nowMs;
            Say(new(ComradeWord.Here, (int)Math.Round(seen.X * 100), (int)Math.Round(seen.Z * 100), (int)seen.Pace));
        }
    }

    private void End(ComradeEnd why, long nowMs)
    {
        walk.Stay();
        together = why is ComradeEnd.Downed or ComradeEnd.Told;
        Say(new(ComradeWord.Ended, (int)why));
        Tell(OwnWords(why), nowMs + ShownMs);
    }

    private void Say(ComradeSaid said) => toSay.Enqueue(said.ToLine());

    private void Tell(string text, long untilMs) => (words, wordsUntilMs) = (text, untilMs);

    /// <summary>What the quiet screen says of it: the words in two parts, and whether they are news. They are not while the comrade comes along near by, nor while this window's own player does.</summary>
    /// <returns>It, or null for nothing.</returns>
    public Gui.ComradeSays? Says()
    {
        if (Words.Length == 0)
        {
            return null;
        }

        var parts = Words.Split(", ", 2);
        var goesWell = Comes || (asks && Behind is <= FarBehindMetres);
        return new(char.ToUpperInvariant(parts[0][0]) + parts[0][1..], parts.Length > 1 ? parts[1] : "", !goesWell);
    }
}
