namespace Gametest.PlayGuide;

/// <summary>
/// Goes through the steps as one person does, with one keyboard: which window has the controls, and which keys are down.
/// It finds the step that person cannot do.
/// </summary>
/// <param name="map">The client's input map.</param>
/// <param name="holdsOn">The keys a window goes on holding when it loses the controls, by a rule in the game.</param>
internal sealed class StepWalk(InputMap map, IReadOnlySet<string> holdsOn)
{
    private const string HandOver = "F1";
    private const int WordsShown = 40;

    // The window with the controls; null when none of the game's has them, or it is not known which.
    private Window? controls;

    // The keys that are down, and where; empty when none is.
    private IReadOnlyList<string> down = [];
    private Window? downIn;

    /// <summary>Whether a window is one of the game's.</summary>
    /// <param name="window">The window.</param>
    /// <returns>True for the first, the second and both of the test match, and for the only one of "Start alone".</returns>
    public static bool IsGame(Window window) => window is Window.First or Window.Second or Window.Both or Window.Alone;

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
            return ["names no window: write where it is done in \"in\""];
        }

        var text = $"{step.Do} {step.Until}";
        var keys = Markup.Keys(text).Concat(step.Ready is { } r ? [r.Press] : []).Distinct(StringComparer.Ordinal).ToList();
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(step.Do) && step.File is null && !step.Waits)
        {
            problems.Add("says nothing to do: write it in \"do\"");
        }

        problems.AddRange(Countdown(step, text));
        problems.AddRange(Held(step, window, keys));
        controls = step.Click ? window : IsGame(window) ? controls : null;
        problems.AddRange(keys.Select(k => Pressed(k, window)).OfType<string>());
        problems.AddRange(HandedOver(step, window, keys));
        return problems;
    }

    // An ability's key answers a countdown. It is pressed only where the step has said that the countdown comes, or that the
    // number keys do something else in it.
    private IEnumerable<string> Countdown(PlayStep step, string text)
    {
        foreach (var key in Markup.Keys(text).Where(k => step.Numbers is null && map.IsAbility(k) && step.Ready?.Press != k))
        {
            yield return $"presses [{key}], which answers a countdown, without \"ready\": write there after how many seconds it comes, what the screen says, and what happens when it is missed; or, in an open locker or bank or for a shot, say so in \"numbers\"";
        }

        if (step.Ready is { } ready && !map.IsAbility(ready.Press))
        {
            yield return $"is ready with [{ready.Press}], but [{ready.Press}] answers no countdown";
        }
    }

    // Of every key that can be held a step says whether it ends down or up, and nobody goes to another window with one down.
    private IEnumerable<string> Held(PlayStep step, Window window, List<string> keys)
    {
        foreach (var key in down.Where(_ => window != downIn))
        {
            yield return $"[{key}] is still held in {Name(downIn!.Value)} when the step is in {Name(window)}: let it go in the step before, and put it in \"up\" there";
        }

        var stillDown = window == downIn ? down : [];
        foreach (var key in keys.Where(map.IsHeld).Union(stillDown, StringComparer.Ordinal))
        {
            if (step.Holds.Contains(key) == step.Up.Contains(key))
            {
                yield return $"does not say how [{key}] ends: put it in \"holds\" when it is still down after the step, or in \"up\" when it is not";
            }
        }
    }

    private string? Pressed(string key, Window window)
    {
        var allowed = window switch
        {
            Window.First or Window.Second or Window.Alone => key == "Enter" || map.Has(key),
            Window.Both => key is HandOver or "Esc",
            Window.Server => key is "Enter" or "Ctrl+C",
            Window.PowerShell => key == "Enter",
            _ => false,
        };
        if (!allowed)
        {
            return window is Window.First or Window.Second or Window.Alone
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
}
