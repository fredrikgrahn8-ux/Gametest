namespace Gametest.Rules.Tests;

public class BuildInfoTests
{
    private const string Sha = "7992672391dd562d7d9c18cceb093da8cf6f577c";

    [Fact]
    public void AnEmptyCommitIsALocalBuild() =>
        Assert.Equal("local build", BuildInfo.FromMetadata("", null).Display);

    [Fact]
    public void ACommitIsShortenedToSeven() =>
        Assert.Equal("commit 7992672", BuildInfo.FromMetadata(Sha, "").Display);

    [Fact]
    public void APullRequestIsNamed() =>
        Assert.Equal("commit 7992672 (pull request #14)", BuildInfo.FromMetadata(Sha, "14").Display);

    [Fact]
    public void ANonNumericPullRequestIsIgnored() =>
        Assert.Null(BuildInfo.FromMetadata(Sha, "x").PullRequest);

    [Fact]
    public void TheTestAssemblyCarriesTheStampWhenOneIsGiven()
    {
        var expected = Environment.GetEnvironmentVariable("GametestCommit");
        var stamp = BuildInfo.Read(typeof(BuildInfoTests).Assembly);
        if (string.IsNullOrEmpty(expected))
        {
            Assert.True(stamp.IsLocal);
        }
        else
        {
            Assert.Equal(expected, stamp.Commit);
        }
    }
}
