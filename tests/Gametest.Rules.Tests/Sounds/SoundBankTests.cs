using System.Globalization;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class SoundBankTests
{
    private static readonly Dictionary<string, (double Lufs, double Peak)> Levels = ClientProject.RepoFile("client", "sounds", "levels.tsv")
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(l => l.TrimEnd().Split('\t'))
        .ToDictionary(c => c[0], c => (Number(c[3]), Number(c[4])), StringComparer.Ordinal);

    [Fact]
    public void EverySoundHasItsOwnLineInOrder()
    {
        Assert.Equal(Enum.GetValues<Sound>(), SoundBank.All.Select(i => i.Sound));
        Assert.All(Enum.GetValues<Sound>(), s => Assert.Equal(s, SoundBank.Of(s).Sound));
        Assert.Equal(SoundBank.All.Count, SoundBank.All.Select(i => i.File).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EveryFileIsThereAndNoneIsLeftOver()
    {
        Assert.Equal(Levels.Keys.Order(StringComparer.Ordinal), SoundBank.All.SelectMany(i => i.Files).Order(StringComparer.Ordinal));
        Assert.All(Levels.Keys, f => Assert.NotEmpty(ClientProject.RepoFile("client", "sounds", f)));
    }

    [Fact]
    public void EveryFileIsAsLoudAsTheTableSaysAndNoneIsCut()
    {
        Assert.All(
            SoundBank.All.SelectMany(i => i.Files.Select(f => (File: f, i.Lufs))),
            f =>
            {
                Assert.InRange(Levels[f.File].Lufs, f.Lufs - 0.6, f.Lufs + 0.6);
                Assert.True(Levels[f.File].Peak < -0.5, $"{f.File} peaks at {Levels[f.File].Peak} dB");
            });
    }

    [Fact]
    public void EveryFileHasItsSourceWrittenDown()
    {
        var sources = ClientProject.RepoFile("client", "sounds", "SOURCES.md");

        Assert.All(SoundBank.All, i => Assert.Contains($"`{i.File}`", sources, StringComparison.Ordinal));
    }

    [Fact]
    public void ALoopGoesRoundWhenItIsImported()
    {
        Assert.All(
            SoundBank.All.Where(i => i.Loops).SelectMany(i => i.Files),
            f => Assert.Contains("loop=true", ClientProject.RepoFile("client", "sounds", f + ".import"), StringComparison.Ordinal));
    }

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
