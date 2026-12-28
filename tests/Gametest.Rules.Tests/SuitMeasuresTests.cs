using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class SuitMeasuresTests
{
    // Where the lining's cloth is among a suit's stuffs, as tools/suits/dyes.py has them.
    private const int Lining = 4;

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
    public void WhatIsUnderTheStockIsToldInMillimetres()
    {
        var read = SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "stock": [17, 40]}""").Stock;
        Assert.Equal(0.017, read.Raised, 6);
        Assert.Equal(0.040, read.Carried, 6);
        Assert.Equal((0, 0), (read.Turned, read.Inward));
        var deep = SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "stock": [17, 40, 12, 9]}""").Stock;
        Assert.Equal(12, deep.Turned, 6);
        Assert.Equal(0.009, deep.Inward, 6);
        Assert.Equal(default, SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17]}""").Stock);
        Assert.Throws<FormatException>(() => SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "stock": [17, 40, 31]}"""));
        Assert.Throws<FormatException>(() => SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "stock": [17, 40, 12, 31]}"""));
        Assert.Throws<FormatException>(() => SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "stock": [17, 170]}"""));
        Assert.Throws<FormatException>(() => SuitMeasures.Read("""{"sole": 0.018, "back": 0.21, "hat": [1.67, -0.05, -0.17], "stock": [-1, 40]}"""));
    }

    [Theory]
    [InlineData("man_coat", 0, 0, 0, 0)]
    [InlineData("woman_coat", 0, 0, 0, 0)]
    [InlineData("man_hunter", 0, 0, 0, 0)]
    [InlineData("woman_hunter", 0, 0, 0, 0)]
    [InlineData("man_light", 36, 42, 0, 0)]
    [InlineData("woman_light", 40, 48, 0, 0)]
    [InlineData("man_medium", 43, 52, 0, 0)]
    [InlineData("woman_medium", 49, 62, 0, 0)]
    [InlineData("man_heavy", 62, 70, 13, 0)]
    [InlineData("woman_heavy", 72, 84, 18, 16)]
    public void TheButtIsHeldAsFarOutAsTheStockNeedsToLieOnTheSuit(string suit, double raised, double carried, double turned, double inward)
    {
        // Found in the game with --stock-check, which says how deep each stock is in each suit. Whoever changes a suit's chest asks it again.
        var read = SuitMeasures.Read(File.ReadAllText(RepoFile($"client/suits/{suit}.json"))).Stock;

        Assert.Equal(raised / 1000, read.Raised, 6);
        Assert.Equal(carried / 1000, read.Carried, 6);
        Assert.Equal(turned, read.Turned, 6);
        Assert.Equal(inward / 1000, read.Inward, 6);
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
    [InlineData("woman", "light")]
    [InlineData("man", "light")]
    [InlineData("woman", "medium")]
    [InlineData("man", "medium")]
    [InlineData("woman", "heavy")]
    [InlineData("man", "heavy")]
    public void EachSuitIsCutForBoth(string who, string suit)
    {
        var read = SuitMeasures.Read(File.ReadAllText(RepoFile($"client/suits/{who}_{suit}.json")));

        Assert.InRange(read.Sole, 0.01, 0.03);
        Assert.InRange(read.Back, 0.12, 0.35);
    }

    [Theory]
    [InlineData("man", 0.0149)]
    [InlineData("woman", 0)]
    public void HeHasTheHuntersGaiterOverHisMouthAndSheHasHersUnderTheChin(string who, double metres)
    {
        // Else his breath would come out within the wool, or hers from the air before her.
        var read = SuitMeasures.Read(File.ReadAllText(RepoFile($"client/suits/{who}_hunter.json")));

        Assert.Equal(metres, read.MouthOver, 0.003);
    }

    [Theory]
    [InlineData("man", false)]
    [InlineData("woman", true)]
    public void WhatIsBrickRedOnHerIsBoneOnHim(string who, bool isRed)
    {
        // Beside the gaiter and the flaps it is this that tells them apart from behind: the roll, the collar's lining and the patch.
        var dyes = SuitMeasures.Read(File.ReadAllText(RepoFile($"client/suits/{who}_hunter.json"))).Dyes;

        Assert.All(new[] { dyes.Whole[Lining], dyes.Bared[Lining], dyes.Sewn[0] }, colour => Assert.Equal(isRed, Part(colour, 1) > 1.2 * Part(colour, 3)));

        static int Part(string colour, int at) => Convert.ToInt32(colour.Substring(at, 2), 16);
    }

    [Fact]
    public void PeopleOfTheMatchWearTheSuitThatIsAskedForAndItIsTheHunters()
    {
        var dress = File.ReadAllText(RepoFile("client/PersonDress.cs"));

        Assert.Contains("Suit Worn = Suit.Hunter;", dress, StringComparison.Ordinal);
        Assert.Contains("void Ask() => All.ForEach(SuitFiles.Ask);", dress, StringComparison.Ordinal);
        Assert.Contains("bool HasCome => All.TrueForAll(SuitFiles.HasCome);", dress, StringComparison.Ordinal);
        Assert.Contains("WornSuit.PutOn(body, WornBy(number))", dress, StringComparison.Ordinal);
        // Who has been given nothing has that.
        Assert.Contains("private static IReadOnlyList<Suit> given = [];", dress, StringComparison.Ordinal);
        Assert.Contains("number <= given.Count ? given[number - 1] : Worn;", dress, StringComparison.Ordinal);
        // No other suit is named in what it does; the comments may tell of one. Nor does the seller have one that nobody else has read: that is two more pictures on the card.
        Assert.All(new[] { dress, File.ReadAllText(RepoFile("client/OutpostSeller.cs")) }, text =>
            Assert.DoesNotContain(text.Split('\n'), line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && line.Contains("Suit.Coat", StringComparison.Ordinal)));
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
