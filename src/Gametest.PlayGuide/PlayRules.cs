using System.Text.RegularExpressions;

namespace Gametest.PlayGuide;

/// <summary>What a play test must hold, so that one person can follow it and answer it.</summary>
public static partial class PlayRules
{
    /// <summary>The shared steps a start of the game ends with, for one whose mouse is caught.</summary>
    public const string Close = "close";

    /// <summary>The same, for a game whose pointer is free: there Esc has something else to do.</summary>
    public const string Cross = "cross";

    /// <summary>The same, for the only window of "Start alone".</summary>
    public const string CloseAlone = "close-alone";

    /// <summary>The first pull request whose play test must say what is new in its look, and what locks it.</summary>
    public const int LooksAskedFrom = 186;

    private const string Approvals = "baselines/approvals.tsv";

    /// <summary>Holds a play test against the rules.</summary>
    /// <param name="test">The play test.</param>
    /// <param name="files">The repository.</param>
    /// <returns>What is wrong, a line each; empty when nothing is.</returns>
    public static IReadOnlyList<string> Check(PlayTest test, PlayFiles files)
    {
        ArgumentNullException.ThrowIfNull(test);
        ArgumentNullException.ThrowIfNull(files);
        return
        [
            .. Sentences(test),
            .. NewFiles(test),
            .. Tried(test),
            .. NewLooks(test, files),
            .. test.AllSteps.Select(s => s.Picture).OfType<string>().Select(p => Picture(p, files)).OfType<string>(),
            .. Texts(test).Where(t => Markup.Loose(t) is not null).Select(t => $"a loose {Markup.Loose(t)} in \"{t}\""),
            .. Texts(test).Concat(test.AllSteps.Select(s => s.Run).OfType<string>()).SelectMany(t => UnknownMark().Matches(t)).Select(m => $"{m.Value} is not known: \"$PR\" is the number, and \"$PLAY\", in \"run\", the start's play line"),
            .. test.Played is null ? AsTheGameIs(test, files) : [],
        ];
    }

    /// <summary>What may be wrong, and is not refused: the owner puts a sentence file on main in their own time.</summary>
    /// <param name="test">The play test.</param>
    /// <param name="files">The repository.</param>
    /// <returns>A line each; empty when there is nothing.</returns>
    public static IReadOnlyList<string> Warnings(PlayTest test, PlayFiles files)
    {
        ArgumentNullException.ThrowIfNull(test);
        ArgumentNullException.ThrowIfNull(files);
        var unrehearsed = Unrehearsed(test) is { Count: > 0 } starts ? [$"a draft: nobody has rehearsed start {string.Join(" and ", starts)}. Go through it before the owner plays"] : Array.Empty<string>();
        var handed = test.AllSteps.Select(s => s.File?.Name).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return [.. unrehearsed, .. test.SentenceFiles.Where(f => !files.Exists(f) && !handed.Contains(f)).Select(f =>
            $"{f} is not in the repository, and no step hands it over: is its name spelt as the owner's file?")];
    }

    /// <summary>Whether a start is only read on GitHub: it runs on no machine of the owner's, and needs no rehearsal there.</summary>
    /// <param name="start">The start.</param>
    /// <returns>True when every step of it is on GitHub.</returns>
    public static bool IsRead(Start start)
    {
        ArgumentNullException.ThrowIfNull(start);
        return start.Steps.All(s => s.Ask is not null || s.In == Window.GitHub);
    }

    /// <summary>The starts of a draft that nobody has gone through, on any machine.</summary>
    /// <param name="test">The play test.</param>
    /// <returns>Their numbers, from 1; none for a play test that is no draft, since that is refused.</returns>
    public static IReadOnlyList<int> Unrehearsed(PlayTest test)
    {
        ArgumentNullException.ThrowIfNull(test);
        return test.Draft ? [.. Enumerable.Range(1, test.Starts.Count).Where(n => IsUnrehearsed(test.Starts[n - 1]))] : [];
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

    private static bool IsUnrehearsed(Start start) => !IsRead(start) && start.Tried is not { Count: > 0 };

    // What changes with the game. A play test that has been played is a record, and is not held to it.
    private static IEnumerable<string> AsTheGameIs(PlayTest test, PlayFiles files)
    {
        var map = new InputMap(files.Text("client/project.godot"), files.Text("client/LandView.cs") + files.Text("client/Match.cs"));
        return
        [
            .. HoldRules(test, files),
            .. test.Starts.SelectMany((s, i) => OneStart(s, $"start {i + 1}", PlayFiles.PlayLine(test.Pull, s.Preset, s.World), files, map)),
            .. Walks(test, map),
        ];
    }

    // Every sentence is asked once, in the start that shows what it asks about, and after it was shown. And its
    // languages say the same: the reply answers the English, and the owner reads the Swedish.
    private static IEnumerable<string> Sentences(PlayTest test)
    {
        foreach (var asked in test.Starts.SelectMany(s => s.Steps).Select(s => s.Ask).Where(n => n < 1 || n > test.Sentences.Count))
        {
            yield return $"sentence {asked} is asked, but there are {test.Sentences.Count}";
        }

        foreach (var shown in test.AllSteps.SelectMany(s => s.Shows).Where(n => n < 1 || n > test.Sentences.Count))
        {
            yield return $"a step shows sentence {shown}, but there are {test.Sentences.Count}";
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
            [("keys", Markup.Keys), ("numbers", Markup.Numbers), ("quoted words", Markup.Words), ("typed lines", Markup.Typed)];
        var empty = parts.Where(p => string.IsNullOrWhiteSpace(p.Text.Sv) || string.IsNullOrWhiteSpace(p.Text.En))
            .Select(p => $"sentence {n}, {p.Name}: a text is empty");
        return empty.Concat(from part in parts
               from kind in kinds
               let sv = kind.Of(part.Text.Sv).Order(StringComparer.Ordinal).ToList()
               let en = kind.Of(part.Text.En).Order(StringComparer.Ordinal).ToList()
               where !sv.SequenceEqual(en, StringComparer.Ordinal)
               select $"sentence {n}, {part.Name}: the {kind.Name} differ: \"{string.Join("\", \"", sv)}\" in Swedish, \"{string.Join("\", \"", en)}\" in English");
    }

    private static IEnumerable<string> NewFiles(PlayTest test)
    {
        if (test.SentenceFiles.Count == 0)
        {
            yield return "names no sentence file: the check \"owner plays\" wants one";
        }

        foreach (var name in test.SentenceFiles.Where(f => !SentenceFile().IsMatch(f)))
        {
            yield return $"\"{name}\" is not sentences/<name>.feature, with a-z, 0-9 and - in the name";
        }

        foreach (var steps in test.Starts.Select(s => s.Steps).Append(test.First))
        {
            for (var i = 0; i < steps.Count; i++)
            {
                if (steps[i].File is { } saved && !steps.Skip(i + 1).SkipWhile(s => s.File is not null).Take(1).Any(s => s is { In: Window.Chat, Waits: true }))
                {
                    yield return $"after the new file {saved.Name} the owner must write in the chat and wait: put {{ \"in\": \"chat\", \"waits\": true }} after it, or the pull request is behind main";
                }
            }
        }

        foreach (var file in test.AllSteps.Select(s => s.File).OfType<NewFile>())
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
            if (IsRead(test.Starts[i]))
            {
                continue;
            }

            if (!test.Draft && IsUnrehearsed(test.Starts[i]))
            {
                yield return $"start {i + 1} has been rehearsed by nobody: go through it, and write where and when in \"tried\"";
            }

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

        if (test.Draft && !test.Starts.Any(IsUnrehearsed))
        {
            yield return "every start has been rehearsed: take away \"draft\"";
        }

        if (untried.Count > 0 && test.Starts.All(s => IsRead(s) || IsTried(test, s)))
        {
            yield return $"every start is tried on {test.System}, but \"untried\" is still there";
        }

        foreach (var one in untried.Where(u => test.Starts.FirstOrDefault(s => !IsRead(s))?.Steps.Any(s => s.Relies.Contains(u.Id)) != true))
        {
            yield return $"the untried \"{one.Id}\" is not used in the first start: play it there first";
        }
    }

    // A new look comes with its lock, or with the step where the lock is asked about again: this is what asks. A play test
    // that has been played is a record: a lock that the owner takes away later does not turn it red. One that is merged and
    // not played is turned red by it, for then nobody knows what locks the look. So the order is: first the new lock, and
    // the play tests and the row of docs/steps.md that named the old one changed; then the owner takes the old one away.
    private static IEnumerable<string> NewLooks(PlayTest test, PlayFiles files)
    {
        if (test.NewLooks is null && test.Pull >= LooksAskedFrom)
        {
            yield return "\"newLooks\" is not there: say what is new in its look and what locks it, or write \"newLooks\": [] for nothing";
        }

        var looks = test.NewLooks ?? [];
        for (var i = 0; i < looks.Count; i++)
        {
            var (what, lockedBy, askedAgainAt) = looks[i];
            var name = $"newLooks {i + 1}";
            if (string.IsNullOrWhiteSpace(what))
            {
                yield return $"{name} does not say what is new";
            }
            else if (what.AsSpan().ContainsAny('\n', '\r'))
            {
                yield return $"{name}: \"what\" has a line break. It is one line of the pull request";
            }
            else if (what.TrimEnd().EndsWith('.'))
            {
                yield return $"{name}, \"{what}\": \"what\" has a full stop at its end. A sentence is made of it, which has one";
            }

            if (string.IsNullOrWhiteSpace(lockedBy) == string.IsNullOrWhiteSpace(askedAgainAt))
            {
                yield return $"{name}, \"{what}\": say either which locked file holds it, \"lockedBy\", or at which step it is asked again, \"askedAgainAt\"";
            }
            else if (!string.IsNullOrWhiteSpace(askedAgainAt))
            {
                if (!files.HasStep(askedAgainAt))
                {
                    yield return $"{name}, \"{what}\": {askedAgainAt} is not a step in docs/steps.md";
                }
            }
            else if (!LockedFile().IsMatch(lockedBy!) || lockedBy!.Contains("..", StringComparison.Ordinal))
            {
                yield return $"{name}, \"{what}\": {lockedBy} is not below baselines/ or measures/";
            }
            else if (lockedBy == Approvals)
            {
                yield return $"{name}, \"{what}\": {lockedBy} locks no look: it is the list of what was approved";
            }
            else if (test.Played is null && !files.Exists(lockedBy))
            {
                var hint = files.IsFolder(lockedBy) ? "Name the file, not its folder. " : string.Empty;
                yield return $"{name}, \"{what}\": the lock {lockedBy} is no file in the repository. {hint}Either it is misspelt, or it has been taken away: then name the lock that took over, \"lockedBy\", or the step where it is asked again, \"askedAgainAt\"";
            }
        }
    }

    // It is put into the page as it stands, so it is a drawing that somebody has made for it, and nothing from elsewhere.
    private static string? Picture(string name, PlayFiles files) =>
        !PictureFile().IsMatch(name) ? $"the picture {name} is not plays/<name>.svg, with a-z, 0-9 and - in the name"
        : !files.Exists(name) ? $"the picture {name} is not in the repository"
        : null;

    private static IEnumerable<string> HoldRules(PlayTest test, PlayFiles files) =>
        (test.HoldsOn ?? []).Where(h => !files.Exists(h.Rule)).Select(h => $"{h.Rule} is not in the repository: which rule lets a window hold [{h.Key}]?");

    private static IEnumerable<string> OneStart(Start start, string name, string playLine, PlayFiles files, InputMap map)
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

        var runs = start.Steps.Count(s => s.In == Window.PowerShell && s.Run == playLine);
        if (runs != 1)
        {
            yield return $"{name} runs its play line, {playLine}, {runs} times in PowerShell, and not once";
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

        if (start.Steps.LastOrDefault(s => s.In is { } w && StepWalk.IsGame(w))?.Shared is not (Close or Cross or CloseAlone))
        {
            yield return $"{name} does not end with the shared steps \"{Close}\", \"{Cross}\" or \"{CloseAlone}\"";
        }
    }

    private static IEnumerable<string> Walks(PlayTest test, InputMap map)
    {
        IEnumerable<(string Name, IReadOnlyList<PlayStep> Steps)> lists =
        [
            ("before", test.First),
            .. test.Starts.Select((s, i) => ($"start {i + 1}", s.Steps)),
            ("whenAllHold", test.WhenAllHold),
            ("whenOneDoesNot", test.WhenOneDoesNot),
        ];
        var holdsOn = (test.HoldsOn ?? []).Select(h => h.Key).ToHashSet(StringComparer.Ordinal);
        return lists.SelectMany(l => new StepWalk(map, holdsOn).Through(l.Steps).Select(p => $"{l.Name}, {p}"));
    }

    private static IEnumerable<string> Texts(PlayTest test)
    {
        var rows = test.Starts.SelectMany(s => s.Overview ?? []);
        IEnumerable<string?> all =
        [
            test.Intro, test.Unlocks, test.English, test.IfStuck, test.Before?.Note, test.Played?.Says, test.Also?.Sv,
            .. test.AllSteps.SelectMany(s => new[] { s.Do, s.Until, s.LooksWrong, s.Ready?.At, s.Ready?.As, s.Ready?.Missed }),
            .. rows.SelectMany(r => new[] { r.What, r.You, r.First, r.Second }),
            .. (test.Untried ?? []).SelectMany(u => new[] { u.What.Sv, u.What.En }),
            .. (test.NewLooks ?? []).Select(l => l.What),
            .. test.Sentences.SelectMany(s => new[] { s.Title, s.Given, s.When, s.Then }).SelectMany(b => new[] { b.Sv, b.En }),
        ];
        return all.OfType<string>();
    }

    [GeneratedRegex("^sentences/[a-z0-9-]+\\.feature$")]
    private static partial Regex SentenceFile();

    [GeneratedRegex("^plays/[a-z0-9-]+\\.svg$")]
    private static partial Regex PictureFile();

    [GeneratedRegex("^(baselines|measures)/")]
    private static partial Regex LockedFile();

    [GeneratedRegex(@"\$(PR|PLAY)\w*")]
    private static partial Regex UnknownMark();
}
