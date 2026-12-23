using System.Text.RegularExpressions;

namespace Gametest.PlayGuide;

/// <summary>
/// Goes through the steps as one person does, with one keyboard: which window has the controls, and which keys are down.
/// It finds the step that person cannot do.
/// </summary>
/// <param name="map">The client's input map.</param>
/// <param name="holdsOn">The keys a window goes on holding when it loses the controls, by a rule in the game.</param>
internal sealed partial class StepWalk(InputMap map, IReadOnlySet<string> holdsOn)
{
    private const string HandOver = "F1";
    private const int WordsShown = 40;

    // The window with the controls; null when none of the game's has them, or it is not known which.
    private Window? controls;

    // The keys that are down, and where; empty when none is.
    private IReadOnlyList<string> down = [];
    private Window? downIn;

    /// <summary>Whether a window is one of the test match's.</summary>
    /// <param name="window">The window.</param>
    /// <returns>True for the first, the second and both.</returns>
    public static bool IsGame(Window window) => window is Window.First or Window.Second or Window.Both;

    /// <summary>Goes through the steps.</summary>
    /// <param name="steps">The steps, in order.</param>
    /// <returns>What is wrong, a line each.</returns>
    public IEnumerable<string> Through(IEnumerable<PlayStep> steps) =>
        steps.Where(s => s.Ask is null).SelectMany(s => One(s).Select(p => $"\"{Short(s)}\" {p}"));

    private static string Short(PlayStep step)
    {
        var words = step.Do ?? step.Use ?? step.File?.Name ?? string.Empty;
        return words.Length <= WordsShown ? words : words[..WordsShown] + "…";
    }

    private static string Name(Window window) => window.ToString().ToLowerInvariant();

    private List<string> One(PlayStep step)
    {
        if (step.In is not { } window)
        {
            return ["names no window"];
        }

        var text = $"{step.Do} {step.Until}";
        var keys = Markup.Keys(text).Concat(step.Ready is { } r ? [r.Press] : []).Distinct(StringComparer.Ordinal).ToList();
        var problems = new List<string>();
        if (step.Do is null && step.File is null)
        {
            problems.Add("says nothing to do");
        }

        problems.AddRange(Countdown(step, text));
        problems.AddRange(Held(step, window, text));
        controls = step.Click ? window : IsGame(window) ? controls : null;
        problems.AddRange(keys.Select(k => Pressed(k, window)).OfType<string>());
        problems.AddRange(HandedOver(step, window, keys));
        return problems;
    }

    // An ability's key answers a countdown. It is pressed only where the step has said that the countdown comes.
    private IEnumerable<string> Countdown(PlayStep step, string text)
    {
        foreach (var key in Markup.Keys(text).Where(k => map.IsAbility(k) && step.Ready?.Press != k))
        {
            yield return $"presses [{key}], which answers a countdown, without \"ready\"";
        }

        if (step.Ready is { } ready && !map.IsAbility(ready.Press))
        {
            yield return $"is ready with [{ready.Press}], but [{ready.Press}] answers no countdown";
        }
    }

    // A key that is down stays down until a step says "släpp", and nobody goes to another window with it.
    private IEnumerable<string> Held(PlayStep step, Window window, string text)
    {
        var letsGo = text.Contains("släpp", StringComparison.OrdinalIgnoreCase);
        foreach (var key in down)
        {
            if (window != downIn)
            {
                yield return $"[{key}] is still held in {Name(downIn!.Value)} when the step is in {Name(window)}";
            }
            else if (!letsGo && !step.Holds.Contains(key))
            {
                yield return $"[{key}] is down from the step before: say \"släpp\", or put it in \"holds\"";
            }
        }

        foreach (var key in Hold().Matches(text).Select(m => m.Groups[1].Value).Where(k => !letsGo && !step.Holds.Contains(k)))
        {
            yield return $"holds [{key}] and does not let it go: say \"släpp\", or put it in \"holds\"";
        }
    }

    private string? Pressed(string key, Window window)
    {
        var allowed = window switch
        {
            Window.First or Window.Second => key == "Enter" || map.Has(key),
            Window.Both => key is HandOver or "Esc",
            Window.Server => key is "Enter" or "Ctrl+C",
            Window.PowerShell => key == "Enter",
            _ => false,
        };
        if (!allowed)
        {
            return window is Window.First or Window.Second
                ? $"[{key}] is not in the client's input map"
                : $"[{key}] is not a key for {Name(window)}";
        }

        // Enter is the start menu's, before there are two windows.
        if (key == "Enter" || window is not (Window.First or Window.Second) || controls == window)
        {
            return null;
        }

        return $"presses [{key}] in {Name(window)}, but {(controls is { } c ? $"{Name(c)} has" : "no window of the game has")} the controls";
    }

    private IEnumerable<string> HandedOver(PlayStep step, Window window, List<string> keys)
    {
        (down, downIn) = (step.Holds, window);
        var handsOver = keys.Contains(HandOver);
        if (handsOver && step.To is null)
        {
            yield return $"presses [{HandOver}], but does not say which window gets the controls";
        }

        if (step.To is not { } to)
        {
            yield break;
        }

        if (!handsOver || to is not (Window.First or Window.Second) || to == window)
        {
            yield return $"gives the controls away, but presses no [{HandOver}] in the window that has them, or gives them to no other";
        }

        foreach (var key in step.Holds.Where(k => !holdsOn.Contains(k)))
        {
            yield return $"[{key}] stays held in {Name(window)}, which has no longer the controls, and \"holdsOn\" names no rule in the game that allows it";
        }

        controls = to;
        (down, downIn) = ([], null);
    }

    [GeneratedRegex(@"\bhåll(?: kvar)? \[([^\]]+)\]", RegexOptions.IgnoreCase)]
    private static partial Regex Hold();
}
