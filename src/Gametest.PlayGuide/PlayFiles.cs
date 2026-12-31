using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Gametest.PlayGuide;

/// <summary>The files in plays/, found from the repository's root, and what the rules look up in the repository.</summary>
public sealed partial class PlayFiles
{
    private const int DeepestUse = 5;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        NumberHandling = JsonNumberHandling.Strict,
    };

    private readonly string root;

    /// <summary>The files of a repository.</summary>
    /// <param name="root">The folder that holds Gametest.slnx.</param>
    public PlayFiles(string root) => this.root = root;

    /// <summary>The repository a folder lies in.</summary>
    /// <param name="folder">The folder to look upwards from.</param>
    /// <returns>Its files.</returns>
    /// <exception cref="InvalidDataException">No Gametest.slnx stands above the folder.</exception>
    public static PlayFiles Above(string folder)
    {
        for (var dir = new DirectoryInfo(folder); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
            {
                return new PlayFiles(dir.FullName);
            }
        }

        throw new InvalidDataException($"{folder} is not in the game's repository: no Gametest.slnx above it");
    }

    /// <summary>The pull requests that have a play test, lowest first.</summary>
    /// <returns>Their numbers.</returns>
    public IReadOnlyList<int> Numbers() =>
    [
        .. Directory.EnumerateFiles(PathOf("plays"), "*.json")
            .Select(f => int.TryParse(Path.GetFileNameWithoutExtension(f), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0)
            .Where(n => n > 0).Order(),
    ];

    /// <summary>Reads a play test: the shared steps put in their places, and "$PR" and "$PLAY" in the texts.</summary>
    /// <param name="pull">The pull request's number.</param>
    /// <returns>The play test.</returns>
    /// <exception cref="InvalidDataException">There is no such file, or it is not in the form.</exception>
    public PlayTest Read(int pull)
    {
        var name = $"plays/{pull}.json";
        if (!Exists(name))
        {
            throw new InvalidDataException($"{name} is not there");
        }

        var test = Parse(pull, Text(name), Text("plays/shared.json"));
        return test with { Starts = [.. test.Starts.Select(s => s with { Steps = [.. s.Steps.Select(Drawn)] })] };

        // One that is not there is for the rules to say.
        PlayStep Drawn(PlayStep step) => step.Picture is { } picture && Exists(picture) ? step with { Drawn = Text(picture) } : step;
    }

    /// <summary>Reads a play test from its text, as <see cref="Read"/>.</summary>
    /// <param name="pull">The pull request's number.</param>
    /// <param name="json">The file's text.</param>
    /// <param name="sharedJson">The text of plays/shared.json: named lists of steps.</param>
    /// <returns>The play test.</returns>
    /// <exception cref="InvalidDataException">A text is not in the form.</exception>
    public static PlayTest Parse(int pull, string json, string sharedJson)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(sharedJson);
        var name = $"plays/{pull}.json";
        var number = pull.ToString(CultureInfo.InvariantCulture);
        var test = Typed<PlayTest>(name, PullMark().Replace(json, number));
        var shared = Typed<Dictionary<string, List<PlayStep>>>("plays/shared.json", sharedJson);
        if (test.Starts.Count == 0 || test.Sentences.Count == 0)
        {
            throw new InvalidDataException($"{name}: \"starts\" and \"sentences\" need at least one line each: without them there is nothing to play and nothing to answer.");
        }

        return test with
        {
            Pull = pull,
            Starts = [.. test.Starts.Select(s => s with { Steps = [.. Expand(name, s.Steps, shared, PlayLine(pull, s.Preset, s.World), 0)] })],
        };
    }

    /// <summary>The line that starts a preset on the target machine.</summary>
    /// <param name="pull">The pull request.</param>
    /// <param name="preset">The preset; null for a start without the game.</param>
    /// <param name="world">The kept world; null for none. One that is played on knows its preset, which is then not typed.</param>
    /// <returns>"play 126 -Preset silo-kill", or "play 126 -World fjord"; empty without a preset.</returns>
    public static string PlayLine(int pull, string? preset, KeptWorld? world = null)
    {
        if (preset is null)
        {
            return string.Empty;
        }

        var kept = world is null ? string.Empty : $" -World {world.Name}{(world.New ? " -New" : string.Empty)}";
        var typed = world is { New: false } ? string.Empty : $" -Preset {preset}";
        return string.Create(CultureInfo.InvariantCulture, $"play {pull}{kept}{typed}");
    }

    /// <summary>Whether a file is in the repository.</summary>
    /// <param name="path">The path from the root, with "/".</param>
    /// <returns>True when it is.</returns>
    public bool Exists(string path) => File.Exists(PathOf(path));

    /// <summary>Whether a folder is in the repository.</summary>
    /// <param name="path">The path from the root, with "/".</param>
    /// <returns>True when it is.</returns>
    public bool IsFolder(string path) => Directory.Exists(PathOf(path));

    /// <summary>Whether a step is in docs/steps.md: a row of a stage's table begins with it.</summary>
    /// <param name="step">The step's number, such as "G9".</param>
    /// <returns>True when it is.</returns>
    public bool HasStep(string step) => StepRow().Matches(Text("docs/steps.md")).Any(m => m.Groups[1].Value == step);

    /// <summary>A file's text, with line breaks as "\n".</summary>
    /// <param name="path">The path from the root, with "/".</param>
    /// <returns>The text.</returns>
    public string Text(string path) => File.ReadAllText(PathOf(path)).ReplaceLineEndings("\n");

    private static T Typed<T>(string name, string json)
    {
        try
        {
            NoNulls(name, JsonNode.Parse(json), "$");
            return JsonSerializer.Deserialize<T>(json, Json) ?? throw new InvalidDataException($"{name} is empty.");
        }
        catch (JsonException e)
        {
            var where = e.Path is { Length: > 1 } path ? $" at {path}" : string.Empty;
            var line = e.LineNumber is { } n ? $", line {n + 1}" : string.Empty;
            var what = e.Path?.EndsWith(".in", StringComparison.Ordinal) == true || e.Path?.EndsWith(".to", StringComparison.Ordinal) == true
                ? "a step names one window. Write one of \"first\", \"second\", \"both\", \"alone\", \"server\", \"powershell\", \"page\", \"github\" and \"chat\", and not a list; make two steps for two windows."
                : e.Message;
            throw new InvalidDataException($"{name} is not in the form{where}{line}: {what}", e);
        }
    }

    // An empty place in a list, such as the one an extra comma and the word null leave.
    private static void NoNulls(string name, JsonNode? node, string path)
    {
        if (node is JsonArray list)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] is null)
                {
                    throw new InvalidDataException($"{name}: line {i + 1} of the list {path} is null. Take it away, or write what stands there.");
                }

                NoNulls(name, list[i], $"{path}[{i}]");
            }
        }
        else if (node is JsonObject named)
        {
            foreach (var (key, value) in named)
            {
                NoNulls(name, value, $"{path}.{key}");
            }
        }
    }

    private static IEnumerable<PlayStep> Expand(string file, IEnumerable<PlayStep> steps, Dictionary<string, List<PlayStep>> shared, string playLine, int depth)
    {
        foreach (var step in steps)
        {
            if (step.Use is not { } name)
            {
                yield return step.Run is { } run ? step with { Run = PlayMark().Replace(run, playLine) } : step;
                continue;
            }

            if (depth > DeepestUse || !shared.TryGetValue(name, out var used))
            {
                throw new InvalidDataException($"{file}: the shared steps \"{name}\" are not in plays/shared.json, or use themselves. There are: {string.Join(", ", shared.Keys)}.");
            }

            foreach (var inner in Expand(file, used, shared, playLine, depth + 1))
            {
                yield return inner.Shared is null ? inner with { Shared = name } : inner;
            }
        }
    }

    private string PathOf(string path) => Path.Combine([root, .. path.Split('/')]);

    // A step's row: the stage's letter, or 0 and a point, and a number. tools/sentences-missing.sh reads more: bold, and R to Z.
    [GeneratedRegex(@"^\| *([0-9]+\.[0-9]+|[A-Q][0-9]+) *\|", RegexOptions.Multiline)]
    private static partial Regex StepRow();

    [GeneratedRegex(@"\$PR\b")]
    private static partial Regex PullMark();

    [GeneratedRegex(@"\$PLAY\b")]
    private static partial Regex PlayMark();
}
