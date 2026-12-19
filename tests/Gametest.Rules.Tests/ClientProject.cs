namespace Gametest.Rules.Tests;

/// <summary>Reads files of the repository, found from the solution file upwards.</summary>
internal static class ClientProject
{
    public static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine([dir.FullName, .. parts]));
    }

    /// <summary>The client's input map: each action name in project.godot's [input] section, with its text up to the next action.</summary>
    public static Dictionary<string, string> InputActions()
    {
        var actions = new Dictionary<string, string>(StringComparer.Ordinal);
        var inInput = false;
        string? current = null;
        foreach (var line in RepoFile("client", "project.godot").Split('\n'))
        {
            if (line.StartsWith('['))
            {
                inInput = line.TrimEnd() == "[input]";
                current = null;
            }
            else if (inInput && line.IndexOf("={", StringComparison.Ordinal) is var at and > 0)
            {
                current = line[..at];
                actions[current] = string.Empty;
            }
            else if (inInput && current is not null)
            {
                actions[current] += line + "\n";
            }
        }

        return actions;
    }
}
