using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gametest.PlayGuide;

/// <summary>The files in plays/, found from the repository's root, and what the rules look up in the repository.</summary>
public sealed class PlayFiles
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

        return Parse(pull, Text(name), Text("plays/shared.json"));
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
        try
        {
            var number = pull.ToString(CultureInfo.InvariantCulture);
            var test = JsonSerializer.Deserialize<PlayTest>(json.Replace("$PR", number, StringComparison.Ordinal), Json)
                ?? throw new JsonException("the file is empty");
            var shared = JsonSerializer.Deserialize<Dictionary<string, List<PlayStep>>>(sharedJson, Json) ?? [];
            return test with
            {
                Pull = pull,
                Starts = [.. test.Starts.Select(s => s with { Steps = [.. Expand(s.Steps, shared, PlayLine(pull, s.Preset), 0)] })],
            };
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"plays/{pull}.json, or plays/shared.json, is not in the form: {e.Message}", e);
        }
    }

    /// <summary>The line that starts a preset on the target machine.</summary>
    /// <param name="pull">The pull request.</param>
    /// <param name="preset">The preset; null for a start without the game.</param>
    /// <returns>"play 126 -Preset silo-kill"; empty without a preset.</returns>
    public static string PlayLine(int pull, string? preset) =>
        preset is null ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"play {pull} -Preset {preset}");

    /// <summary>Whether a file is in the repository.</summary>
    /// <param name="path">The path from the root, with "/".</param>
    /// <returns>True when it is.</returns>
    public bool Exists(string path) => File.Exists(PathOf(path));

    /// <summary>A file's text, with line breaks as "\n".</summary>
    /// <param name="path">The path from the root, with "/".</param>
    /// <returns>The text.</returns>
    public string Text(string path) => File.ReadAllText(PathOf(path)).ReplaceLineEndings("\n");

    private static IEnumerable<PlayStep> Expand(IEnumerable<PlayStep> steps, Dictionary<string, List<PlayStep>> shared, string playLine, int depth)
    {
        foreach (var step in steps)
        {
            if (step.Use is not { } name)
            {
                yield return step.Run is { } run ? step with { Run = run.Replace("$PLAY", playLine, StringComparison.Ordinal) } : step;
                continue;
            }

            if (depth > DeepestUse || !shared.TryGetValue(name, out var used))
            {
                throw new JsonException($"the shared steps \"{name}\" are not in plays/shared.json, or use themselves");
            }

            foreach (var inner in Expand(used, shared, playLine, depth + 1))
            {
                yield return inner.Shared is null ? inner with { Shared = name } : inner;
            }
        }
    }

    private string PathOf(string path) => Path.Combine([root, .. path.Split('/')]);
}
