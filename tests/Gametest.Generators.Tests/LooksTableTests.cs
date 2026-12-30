using System.Text.RegularExpressions;

namespace Gametest.Generators.Tests;

/// <summary>
/// The table of looks drawn ahead, in docs/steps.md: every kind of thing with a model of ours has a row, and every row
/// says what locks its look or at which step the lock is asked about again. A form that is drawn in code, such as the
/// silo, has no model to be found by: its row is put there by hand.
/// </summary>
public partial class LooksTableTests
{
    private const string Title = "**Looks, sound and screen, drawn ahead of their steps**";

    private const string WayOut = "Either it is misspelt, or it has been taken away: then the row names the lock that took over, or the step where it is asked again";

    private const string Approvals = "baselines/approvals.tsv";

    private static readonly string Root = WeaponListTests.Root();
    private static readonly string Steps = File.ReadAllText(Path.Combine(Root, "docs", "steps.md")).ReplaceLineEndings("\n");
    private static readonly HashSet<string> StepNumbers = [.. StepRow().Matches(Steps).Select(m => m.Groups[1].Value)];

    private static IReadOnlyList<Look> Table => Read(Steps);

    [Fact]
    public void EveryModelStandsInTheTable()
    {
        var folders = ModelFolders(Path.Combine(Root, "client"));

        Assert.Contains("client/suits", folders);
        Assert.Equal(
            ["client/suits has a model, and no row of the table of looks drawn ahead in docs/steps.md names it under \"Files\""],
            NotInTheTable(["client/people", "client/suits"], [Row("`client/people`, `client/suits/man_coat.glb`", "asked again at G9")]));
        Assert.Empty(NotInTheTable(folders, Table));
    }

    [Fact]
    public void ALockThatIsNamedIsThere()
    {
        Assert.Equal([$"Coats: the lock measures/no-such.tsv is not there. {WayOut}"], LocksNotThere(Row("`client/suits`", "`measures/no-such.tsv`")));
        Assert.Equal(["Coats: README.md is no lock: one is below baselines/ or measures/"], LocksNotThere(Row("`client/suits`", "`README.md`")));
        Assert.Equal(["Coats: measures/../README.md is no lock: one is below baselines/ or measures/"], LocksNotThere(Row("`client/suits`", "`measures/../README.md`")));
        Assert.Equal(["Coats: baselines/approvals.tsv is a list of approvals and no lock"], LocksNotThere(Row("`client/suits`", "`baselines/approvals.tsv`")));
        Assert.Empty(Table.SelectMany(LocksNotThere));
    }

    [Fact]
    public void AStepThatIsNamedIsThere()
    {
        Assert.Equal(["Coats: Z9 is not a step in docs/steps.md"], StepsNotThere(Row("`client/suits`", "asked again at Z9.")));
        Assert.Equal(["Coats: a is not a step in docs/steps.md"], StepsNotThere(Row("`client/suits`", "asked again at a later step")));
        Assert.Equal(["Coats: H99 is not a step in docs/steps.md"], StepsNotThere(Row("`client/suits`", "asked again at G9 (the rest at H99, if that comes first)")));
        Assert.Empty(StepsNotThere(Row("`client/suits`", "the coat: asked again at G9; the rest: asked again at H13")));
        Assert.Empty(Table.SelectMany(StepsNotThere));
    }

    [Fact]
    public void ARowWithoutAnAnswerIsRefused()
    {
        Assert.Equal(["Coats: \"Its lock\" names no lock, and no step where it is asked again"], WithoutAnAnswer(Row("`client/suits`", "—")));
        Assert.Equal(["Coats: \"Files\" names no file"], WithoutAnAnswer(Row("the suits", "asked again at G9")));
        Assert.Equal(["Coats: client/no-such is not there"], WithoutAnAnswer(Row("`client/no-such`", "asked again at G9")));
        Assert.NotEmpty(Table);
        Assert.Empty(Table.SelectMany(WithoutAnAnswer));
    }

    // The folders below the client with a model in them, as "client/suits". The addons are not ours, and .godot is Godot's own.
    private static List<string> ModelFolders(string client) =>
    [
        .. Directory.EnumerateFiles(client, "*.glb", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Path.GetDirectoryName(client)!, Path.GetDirectoryName(f)!).Replace('\\', '/'))
            .Where(f => !$"{f}/".StartsWith("client/addons/", StringComparison.Ordinal) && !$"{f}/".StartsWith("client/.godot/", StringComparison.Ordinal))
            .Distinct().Order(StringComparer.Ordinal),
    ];

    private static List<string> NotInTheTable(IEnumerable<string> folders, IReadOnlyList<Look> table)
    {
        var named = table.SelectMany(r => Quoted(r.Files)).ToHashSet(StringComparer.Ordinal);
        return [.. folders.Where(f => !named.Contains(f)).Select(f => $"{f} has a model, and no row of the table of looks drawn ahead in docs/steps.md names it under \"Files\"")];
    }

    private static List<string> LocksNotThere(Look look) =>
    [
        .. Quoted(look.Lock).Where(p => !IsLock(p)).Select(p => p == Approvals
            ? $"{look.What}: {p} is a list of approvals and no lock"
            : $"{look.What}: {p} is no lock: one is below baselines/ or measures/"),
        .. Quoted(look.Lock).Where(p => IsLock(p) && !IsThere(p)).Select(p => $"{look.What}: the lock {p} is not there. {WayOut}"),
    ];

    private static List<string> StepsNotThere(Look look) =>
    [
        .. AskedAgain().Matches(look.Lock).Concat(StepNumber().Matches(InBackticks().Replace(look.Lock, string.Empty)))
            .Select(m => m.Groups[1].Value).Distinct().Where(s => !StepNumbers.Contains(s))
            .Select(s => $"{look.What}: {s} is not a step in docs/steps.md"),
    ];

    private static List<string> WithoutAnAnswer(Look look)
    {
        var files = Quoted(look.Files);
        return
        [
            .. files.Count == 0 ? [$"{look.What}: \"Files\" names no file"] : Array.Empty<string>(),
            .. files.Where(f => !IsThere(f)).Select(f => $"{look.What}: {f} is not there"),
            .. Quoted(look.Lock).Count == 0 && !AskedAgain().IsMatch(look.Lock) ? [$"{look.What}: \"Its lock\" names no lock, and no step where it is asked again"] : Array.Empty<string>(),
        ];
    }

    // As PlayRules of the play guide: below the two folders, no way out of them, and not the list of what was approved.
    private static bool IsLock(string path) =>
        (path.StartsWith("baselines/", StringComparison.Ordinal) || path.StartsWith("measures/", StringComparison.Ordinal))
        && !path.Contains("..", StringComparison.Ordinal) && path != Approvals;

    private static bool IsThere(string path) => Path.Exists(Path.Combine([Root, .. path.Split('/')]));

    private static List<string> Quoted(string cell) => [.. InBackticks().Matches(cell).Select(m => m.Groups[1].Value.TrimEnd('/'))];

    private static Look Row(string files, string itsLock) => Assert.Single(Read($"{Title}\n\n| What | Files | Its lock |\n|---|---|---|\n| Coats | {files} | {itsLock} |\n"));

    // The rows of the table under its title, by the names of the columns.
    private static List<Look> Read(string text)
    {
        var table = text.Split('\n').SkipWhile(l => !l.StartsWith(Title, StringComparison.Ordinal))
            .SkipWhile(l => !l.StartsWith('|')).TakeWhile(l => l.StartsWith('|')).Select(Cells).ToList();
        Assert.True(table.Count > 2, $"docs/steps.md has no table under \"{Title}\"");
        int Column(string name) => Array.IndexOf(table[0], name) is >= 0 and var at ? at : throw new InvalidDataException($"The table of looks drawn ahead in docs/steps.md has no column \"{name}\"");
        var (what, files, itsLock) = (Column("What"), Column("Files"), Column("Its lock"));
        return [.. table.Skip(2).Select(r => new Look(r[what], r[files], r[itsLock]))];
    }

    private static string[] Cells(string line) => [.. line.Trim().Trim('|').Split('|').Select(c => c.Trim())];

    // A step's row: the stage's letter, or 0 and a point, and a number. tools/sentences-missing.sh reads more: bold, and R to Z.
    [GeneratedRegex(@"^\| *([0-9]+\.[0-9]+|[A-Q][0-9]+) *\|", RegexOptions.Multiline)]
    private static partial Regex StepRow();

    [GeneratedRegex("asked again at ([^ ,.;:)]+)")]
    private static partial Regex AskedAgain();

    // Every number in the column that looks like a step, whatever words stand before it.
    [GeneratedRegex(@"\b([A-Z][0-9]+|[0-9]+\.[0-9]+)\b")]
    private static partial Regex StepNumber();

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex InBackticks();

    private sealed record Look(string What, string Files, string Lock);
}
