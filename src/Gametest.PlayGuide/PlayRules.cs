using System.Text.RegularExpressions;

namespace Gametest.PlayGuide;

/// <summary>What a play test must hold, so that one person can follow it and answer it.</summary>
public static partial class PlayRules
{
    /// <summary>The shared steps every start of the game ends with.</summary>
    public const string Close = "close";

    /// <summary>Holds a play test against the rules.</summary>
    /// <param name="test">The play test.</param>
    /// <param name="files">The repository.</param>
    /// <returns>What is wrong, a line each; empty when nothing is.</returns>
    public static IReadOnlyList<string> Check(PlayTest test, PlayFiles files)
    {
        ArgumentNullException.ThrowIfNull(test);
        ArgumentNullException.ThrowIfNull(files);
        var map = new InputMap(files.Text("client/project.godot"));
        return
        [
            .. Sentences(test),
            .. SentenceFiles(test),
            .. Tried(test),
            .. HoldRules(test, files),
            .. test.Starts.SelectMany((s, i) => OneStart(s, $"start {i + 1}", files, map)),
            .. Walks(test, map),
            .. Texts(test).Where(t => Markup.Loose(t) is not null).Select(t => $"a loose {Markup.Loose(t)} in \"{t}\""),
        ];
    }

    /// <summary>Whether a start has been tried on the system the test is played on.</summary>
    /// <param name="test">The play test.</param>
    /// <param name="start">One of its starts.</param>
    /// <returns>True when it has.</returns>
    public static bool IsTried(PlayTest test, Start start)
    {
        ArgumentNullException.ThrowIfNull(test);
        ArgumentNullException.ThrowIfNull(start);
        return start.Tried?.Any(t => t.System == test.System) == true;
    }

    // Every sentence is asked once, in the start that shows what it asks about, and after it was shown. And its
    // languages say the same: the reply answers the English, and the owner reads the Swedish.
    private static IEnumerable<string> Sentences(PlayTest test)
    {
        foreach (var asked in test.Starts.SelectMany(s => s.Steps).Select(s => s.Ask).Where(n => n < 1 || n > test.Sentences.Count))
        {
            yield return $"sentence {asked} is asked, but there are {test.Sentences.Count}";
        }

        for (var n = 1; n <= test.Sentences.Count; n++)
        {
            var asks = test.Starts.Sum(s => s.Steps.Count(x => x.Ask == n));
            if (asks != 1)
            {
                yield return $"sentence {n} is asked {asks} times, and not once";
            }

            foreach (var problem in test.Starts.SelectMany(s => Shown(s, n)).Concat(Languages(test.Sentences[n - 1], n)))
            {
                yield return problem;
            }
        }
    }

    private static IEnumerable<string> Shown(Start start, int n)
    {
        var steps = start.Steps.ToList();
        var ask = steps.FindIndex(s => s.Ask == n);
        var last = steps.FindLastIndex(s => s.Shows.Contains(n));
        if (ask >= 0 && steps.FindIndex(s => s.Shows.Contains(n)) is var first && (first < 0 || first > ask))
        {
            yield return $"sentence {n} is asked, but no step before it in the start shows it";
        }

        if (last > ask)
        {
            yield return ask < 0
                ? $"sentence {n} is shown in another start than the one it is asked in"
                : $"sentence {n} is asked before its last step";
        }
    }

    private static IEnumerable<string> Languages(Sentence sentence, int n)
    {
        (string Name, Both Text)[] parts = [("title", sentence.Title), ("given", sentence.Given), ("when", sentence.When), ("then", sentence.Then)];
        (string Name, Func<string, IReadOnlyList<string>> Of)[] kinds =
            [("keys", Markup.Keys), ("numbers", Markup.Numbers), ("quoted words", Markup.Words)];
        return from part in parts
               from kind in kinds
               let sv = kind.Of(part.Text.Sv).Order(StringComparer.Ordinal).ToList()
               let en = kind.Of(part.Text.En).Order(StringComparer.Ordinal).ToList()
               where !sv.SequenceEqual(en, StringComparer.Ordinal)
               select $"sentence {n}, {part.Name}: the {kind.Name} differ: \"{string.Join("\", \"", sv)}\" in Swedish, \"{string.Join("\", \"", en)}\" in English";
    }

    private static IEnumerable<string> SentenceFiles(PlayTest test)
    {
        if (test.SentenceFiles.Count == 0)
        {
            yield return "names no sentence file: the check \"owner plays\" wants one";
        }

        foreach (var name in test.SentenceFiles.Where(f => !SentenceFile().IsMatch(f)))
        {
            yield return $"\"{name}\" is not sentences/<name>.feature, with a-z, 0-9 and - in the name";
        }

        foreach (var file in test.Before.Steps.Concat(test.Starts.SelectMany(s => s.Steps)).Select(s => s.File).OfType<NewFile>())
        {
            if (!test.SentenceFiles.Contains(file.Name))
            {
                yield return $"the new file {file.Name} is not among the sentence files";
            }

            if (!file.Text.StartsWith("Feature:", StringComparison.Ordinal))
            {
                yield return $"the new file {file.Name} does not begin with \"Feature:\"";
            }
        }
    }

    // What nobody has tried where the owner plays is said, and is met in the first start: a fault there costs minutes.
    private static IEnumerable<string> Tried(PlayTest test)
    {
        var untried = test.Untried ?? [];
        var seenTried = false;
        for (var i = 0; i < test.Starts.Count; i++)
        {
            if (IsTried(test, test.Starts[i]))
            {
                seenTried = true;
                continue;
            }

            if (untried.Count == 0)
            {
                yield return $"start {i + 1} is not tried on {test.System}, and nothing says what is untried";
            }

            if (seenTried)
            {
                yield return $"start {i + 1} is not tried on {test.System}, but comes after one that is";
            }
        }

        if (untried.Count > 0 && test.Starts.All(s => IsTried(test, s)))
        {
            yield return $"every start is tried on {test.System}, but \"untried\" is still there";
        }

        foreach (var one in untried.Where(u => !test.Starts[0].Steps.Any(s => s.Relies.Contains(u.Id))))
        {
            yield return $"the untried \"{one.Id}\" is not used in the first start: play it there first";
        }
    }

    private static IEnumerable<string> HoldRules(PlayTest test, PlayFiles files) =>
        (test.HoldsOn ?? []).Where(h => !files.Exists(h.Rule)).Select(h => $"{h.Rule} is not in the repository: which rule lets a window hold [{h.Key}]?");

    private static IEnumerable<string> OneStart(Start start, string name, PlayFiles files, InputMap map)
    {
        var inGame = start.Steps.Any(s => s.In is { } w && StepWalk.IsGame(w));
        if (start.Preset is not { } preset)
        {
            if (inGame)
            {
                yield return $"{name} uses the game's windows, but has no preset";
            }

            yield break;
        }

        if (!files.Exists($"cluster/presets/{preset}.json"))
        {
            yield return $"{name}: the preset {preset} is not in cluster/presets";
        }

        var runs = start.Steps.Count(s => s.In == Window.PowerShell && s.Run is { } r && r.EndsWith($" -Preset {preset}", StringComparison.Ordinal));
        if (runs != 1)
        {
            yield return $"{name} runs its play line {runs} times in PowerShell, and not once";
        }

        if (start.Overview is not { Count: > 0 })
        {
            yield return $"{name} begins with no table of what happens";
        }

        var told = (start.Overview ?? []).Sum(r => Markup.Keys(r.You).Count(map.IsAbility));
        var warned = start.Steps.Count(s => s.Ready is not null);
        if (told != warned)
        {
            yield return $"{name}: the table has {told} countdowns, and the steps warn of {warned}";
        }

        if (start.Steps.LastOrDefault(s => s.In is { } w && StepWalk.IsGame(w))?.Shared != Close)
        {
            yield return $"{name} does not end with the shared steps \"{Close}\"";
        }
    }

    private static IEnumerable<string> Walks(PlayTest test, InputMap map)
    {
        IEnumerable<(string Name, IReadOnlyList<PlayStep> Steps)> lists =
        [
            ("before", test.Before.Steps),
            .. test.Starts.Select((s, i) => ($"start {i + 1}", s.Steps)),
            ("whenAllHold", test.WhenAllHold),
            ("whenOneDoesNot", test.WhenOneDoesNot),
        ];
        var holdsOn = (test.HoldsOn ?? []).Select(h => h.Key).ToHashSet(StringComparer.Ordinal);
        return lists.SelectMany(l => new StepWalk(map, holdsOn).Through(l.Steps).Select(p => $"{l.Name}, {p}"));
    }

    private static IEnumerable<string> Texts(PlayTest test)
    {
        var steps = test.Before.Steps.Concat(test.Starts.SelectMany(s => s.Steps)).Concat(test.WhenAllHold).Concat(test.WhenOneDoesNot);
        var rows = test.Starts.SelectMany(s => s.Overview ?? []);
        IEnumerable<string?> all =
        [
            test.Intro, test.Unlocks, test.English, test.IfStuck, test.Before.Note, test.Answered?.Says,
            .. steps.SelectMany(s => new[] { s.Do, s.Until, s.LooksWrong, s.Ready?.At, s.Ready?.Missed }),
            .. rows.SelectMany(r => new[] { r.What, r.You, r.First, r.Second }),
            .. (test.Untried ?? []).SelectMany(u => new[] { u.What.Sv, u.What.En }),
            .. test.Sentences.SelectMany(s => new[] { s.Title, s.Given, s.When, s.Then }).SelectMany(b => new[] { b.Sv, b.En }),
        ];
        return all.OfType<string>();
    }

    [GeneratedRegex("^sentences/[a-z0-9-]+\\.feature$")]
    private static partial Regex SentenceFile();
}
