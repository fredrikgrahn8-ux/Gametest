using System.Globalization;
using System.Reflection;

namespace Gametest.Rules;

/// <summary>The commit (and pull request, if any) a build was made from.</summary>
public sealed record BuildStamp(string Commit, int? PullRequest)
{
    public bool IsLocal => Commit.Length == 0;

    public string Display
    {
        get
        {
            if (IsLocal)
            {
                return "local build";
            }

            var shortCommit = Commit.Length > 7 ? Commit[..7] : Commit;
            return PullRequest is { } number
                ? $"commit {shortCommit} (pull request #{number.ToString(CultureInfo.InvariantCulture)})"
                : $"commit {shortCommit}";
        }
    }
}

public static class BuildInfo
{
    public static BuildStamp Read(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        string? commit = null;
        string? pullRequest = null;
        foreach (var attribute in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (attribute.Key == "GametestCommit")
            {
                commit = attribute.Value;
            }
            else if (attribute.Key == "GametestPullRequest")
            {
                pullRequest = attribute.Value;
            }
        }

        return FromMetadata(commit, pullRequest);
    }

    public static BuildStamp FromMetadata(string? commit, string? pullRequest)
    {
        var number = int.TryParse(pullRequest, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : (int?)null;
        return new BuildStamp(commit?.Trim() ?? string.Empty, number);
    }
}
