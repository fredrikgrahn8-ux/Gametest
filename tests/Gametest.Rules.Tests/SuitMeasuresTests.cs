using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class SuitMeasuresTests
{
    [Fact]
    public void ReadsWhatTheMakerWrites()
    {
        var read = SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17]}""");

        Assert.Equal(new SuitMeasures(0.018, 0.21, 1.67, -0.05, -0.17), read);
    }

    [Theory]
    [InlineData("not a file")]
    [InlineData("{}")]
    [InlineData("""{"sole": 0.018, "back": 0.21, "hat": [1.67]}""")]
    [InlineData("""{"sole": 0.4, "back": 0.21, "hat": [1.67, -0.05, -0.17]}""")]
    [InlineData("""{"sole": 0.018, "back": 0, "hat": [1.67, -0.05, -0.17]}""")]
    public void SaysNoToAnythingElse(string json) => Assert.Throws<FormatException>(() => SuitMeasures.Read(json));

    [Theory]
    [InlineData("woman")]
    [InlineData("man")]
    public void TheWaxedCoatIsCutForBoth(string who)
    {
        var read = SuitMeasures.Read(File.ReadAllText(RepoFile($"client/suits/{who}_coat.json")));

        Assert.InRange(read.Sole, 0.01, 0.03);
        Assert.InRange(read.Back, 0.12, 0.35);
    }

    private static string RepoFile(string path)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Gametest.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder!.FullName, path);
    }
}
