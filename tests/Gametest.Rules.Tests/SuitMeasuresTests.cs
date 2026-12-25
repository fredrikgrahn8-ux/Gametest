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

    [Fact]
    public void AShapeComesAsItsJointIsBent()
    {
        var bends = SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "bends": {"elbow_l": [60, 100], "knee_r": [10, 100]}}""").Bends;

        Assert.Equal(["elbow_l", "knee_r"], bends.Select(b => b.Shape));
        Assert.Equal(0, bends[0].At(20), 6);
        Assert.Equal(0.5, bends[0].At(80), 6);
        Assert.Equal(1, bends[0].At(140), 6);
    }

    [Fact]
    public void WhatCoversTheMouthIsToldInMillimetres()
    {
        Assert.Equal(0.014, SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "mouthOver": 14}""").MouthOver, 6);
        Assert.Equal(0, SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17]}""").MouthOver, 6);
        Assert.Throws<FormatException>(() => SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "mouthOver": 140}"""));
    }

    [Fact]
    public void TheLampHasAPlaceAndAWay()
    {
        var read = SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "lamp": [0.1, 1.3, 0.2, 0, -0.5, 0.9]}""");

        Assert.Equal([0.1, 1.3, 0.2, 0, -0.5, 0.9], read.Lamp);
    }

    [Fact]
    public void AShapeThatIsCutWhereTheJointIsStraighterComesTheOtherWay()
    {
        var bend = new SuitBend("elbow_r", 90, 40);

        Assert.Equal(0, bend.At(120), 6);
        Assert.Equal(0.5, bend.At(65), 6);
        Assert.Equal(1, bend.At(20), 6);
    }

    [Fact]
    public void ItSaysItsColoursAndWhetherItIsClosed()
    {
        var all = Colours(SuitDyes.Stuffs, "#4a302e");
        var read = SuitMeasures.Read(Dyed(all, all));

        Assert.True(read.Sealed);
        Assert.Equal(SuitDyes.Stuffs, read.Dyes.Bared.Count);
        Assert.Equal("#4a302e", read.Dyes.Whole[0]);
        Assert.Throws<FormatException>(() => SuitMeasures.Read(Dyed(all, Colours(3, "#4a302e"))));
        Assert.Throws<FormatException>(() => SuitMeasures.Read(Dyed(all, Colours(SuitDyes.Stuffs, "brown--"))));
    }

    [Theory]
    [InlineData("", 1, 1, 0)]
    [InlineData(", \"mirrors\": 0, \"weave\": 0.4, \"greased\": 0.7", 0, 0.4, 0.7)]
    public void ItSaysHowItsLiningClothAndLeatherTakeTheLight(string told, double mirrors, double weave, double greased)
    {
        var all = Colours(SuitDyes.Stuffs, "#4a302e");

        var read = SuitMeasures.Read(Dyed(all, all + told)).Dyes;

        Assert.Equal((mirrors, weave, greased), (Math.Round(read.Mirrors, 6), Math.Round(read.Weave, 6), Math.Round(read.Greased, 6)));
    }

    [Theory]
    [InlineData("mirrors")]
    [InlineData("weave")]
    [InlineData("greased")]
    public void NothingIsMoreThanAll(string name)
    {
        var all = Colours(SuitDyes.Stuffs, "#4a302e");

        Assert.Throws<FormatException>(() => SuitMeasures.Read(Dyed(all, all + $", \"{name}\": 1.5")));
        Assert.Throws<FormatException>(() => SuitMeasures.Read(Dyed(all, all + $", \"{name}\": -0.5")));
    }

    private static string Colours(int count, string one) => "[" + string.Join(", ", Enumerable.Repeat("\"" + one + "\"", count)) + "]";

    private static string Dyed(string some, string sewn) =>
        """{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "sealed": true, "dyes": {"whole": """ + some + ", \"bared\": " + some + ", \"sewn\": " + sewn + "}}";

    [Theory]
    [InlineData("not a file")]
    [InlineData("{}")]
    [InlineData("""{"sole": 0.018, "back": 0.21, "hat": [1.67]}""")]
    [InlineData("""{"sole": 0.4, "back": 0.21, "hat": [1.67, -0.05, -0.17]}""")]
    [InlineData("""{"sole": 0.018, "back": 0, "hat": [1.67, -0.05, -0.17]}""")]
    [InlineData("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "bends": {"elbow_l": [60, 61]}}""")]
    [InlineData("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "bends": {"elbow_l": [60]}}""")]
    [InlineData("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "lamp": [0.1, 1.3, 0.2]}""")]
    public void SaysNoToAnythingElse(string json) => Assert.Throws<FormatException>(() => SuitMeasures.Read(json));

    [Theory]
    [InlineData("woman", "coat")]
    [InlineData("man", "coat")]
    [InlineData("woman", "hunter")]
    [InlineData("man", "hunter")]
    public void EachSuitIsCutForBoth(string who, string suit)
    {
        var read = SuitMeasures.Read(File.ReadAllText(RepoFile($"client/suits/{who}_{suit}.json")));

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
