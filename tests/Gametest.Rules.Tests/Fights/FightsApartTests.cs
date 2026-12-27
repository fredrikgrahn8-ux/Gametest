using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests.Fights;

/// <summary>The rules of the fight are only rules so far: nothing the game runs, builds or publishes names them.</summary>
public partial class FightsApartTests
{
    private static readonly string[] Code = ["src", "client", "tests"];
    private static readonly string[] CodeEndings = [".cs"];
    private static readonly string[] Around = ["tools", "cluster", "src", "tests", ".github"];
    private static readonly string[] AroundEndings = [".sh", ".ps1", ".yml", ".csproj"];
    private static readonly string[] NotRead = ["Fights", "bin", "obj"];

    [Fact]
    public void NothingOutsideNamesTheFights()
    {
        var root = Root();
        string[] files = [.. Files(root, Code, CodeEndings), .. Files(root, Around, AroundEndings)];
        Assert.True(files.Length > 500, $"only {files.Length} files were read, so this says nothing");

        var named = new List<string>();
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(Path.Combine(root, file));
            for (var i = 0; i < lines.Length; i++)
            {
                if (TheFights().IsMatch(lines[i]))
                {
                    named.Add($"{file}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }

        Assert.True(
            named.Count == 0,
            "The rules of the fight are named outside their own folders. That the server starts to use them is a decision of its own, "
            + "and the pull request that does it takes this test away:\n" + string.Join('\n', named));
    }

    // Upper and lower case are kept apart: a carbine's rules have a list named fights.
    [GeneratedRegex(@"\bGametest\.(Logic|Rules)\.Fights\b|\bFights\.|\bFightFile\b|\bfight\.json\b", RegexOptions.CultureInvariant)]
    private static partial Regex TheFights();

    // The files with these endings, from the repository's root, but for the fight's own and what a build has made.
    private static IEnumerable<string> Files(string root, string[] folders, string[] endings) =>
        folders
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
            .Where(file => endings.Contains(Path.GetExtension(file)))
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(file => !file.Split('/')[..^1].Intersect(NotRead).Any());

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir.FullName;
    }
}
