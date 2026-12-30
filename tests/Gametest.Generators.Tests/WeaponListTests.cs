namespace Gametest.Generators.Tests;

public class WeaponListTests
{
    private const string Header = "name\tline\n";

    /// <summary>The list as it stands in the repository.</summary>
    internal static string Text { get; } = File.ReadAllText(Path.Combine(Root(), "trial", "weapons", "weapons.tsv"));

    /// <summary>The fifteen weapons of the list.</summary>
    internal static IReadOnlyList<(string Name, CarbineLine Line)> Listed { get; } = WeaponList.Read(Text);

    [Fact]
    public void TheListIsReadInItsOrder()
    {
        Assert.Equal(
            [
                "standard", "heavy", "smooth", "light", "close", "cell", "precise", "hunter's", "field",
                "carbine-least", "carbine-most", "rifle-least", "rifle-most", "short-box", "rear-feed",
            ],
            Listed.Select(row => row.Name));
        Assert.Equal(CarbineLibrary.Examples, Listed.Take(9).Select(row => row.Line.Mix.Example));
        Assert.Equal("feed-short", Listed[13].Line.Mix.Parts[CarbineSlot.Feed].Key);
    }

    [Fact]
    public void TheFourEndsAreAtTheFramesEnds()
    {
        static WeaponSize SizeOf(string name)
        {
            var line = Listed.Single(row => row.Name == name).Line;
            return line.Mix.Frame.Range.As(line.Recipe);
        }

        Assert.Equal(CarbineTarget.Frame.Range.Least, SizeOf("carbine-least"));
        Assert.Equal(CarbineTarget.Frame.Range.Most, SizeOf("carbine-most"));
        Assert.Equal(RifleFrame.Frame.Range.Least, SizeOf("rifle-least"));
        Assert.Equal(RifleFrame.Frame.Range.Most, SizeOf("rifle-most"));
    }

    [Fact]
    public void ACopyWithTheOtherLineEndsIsTheSame()
    {
        const string two = "name\tline\nlight\tlight\n\nshort-box\tstandard, feed-short\n";
        var read = WeaponList.Read(two);
        Assert.Equal(["light", "short-box"], read.Select(row => row.Name));
        Assert.Equal(Written(read), Written(WeaponList.Read(two.Replace("\n", "\r\n", StringComparison.Ordinal))));
        static IEnumerable<string> Written(IEnumerable<(string Name, CarbineLine Line)> rows) => rows.Select(row => row.Name + row.Line.Write());
    }

    [Fact]
    public void WhatIsNotOnTheListIsSaid()
    {
        Assert.Empty(WeaponList.Missing(Listed));
        Assert.Equal(["feed-rear"], WeaponList.Missing([.. Listed.Where(row => row.Name != "rear-feed")]));
    }

    [Fact]
    public void ALineThatCannotBeMadeIsNamed() => Refused(Header + "standard\tstandard\nodd\tstandard, stock-nothing\n", "line 3", "odd", "stock-nothing");

    [Fact]
    public void PartsThatCannotBeTogetherAreNamed()
    {
        const string line = "standard, grip-thumb, feed-rear";
        var why = Assert.Throws<FormatException>(() => CarbineLine.Read(line)).Message;
        Refused($"{Header}odd\t{line}\n", "line 2", "odd", why);
    }

    [Theory]
    [InlineData("")]
    [InlineData("standard\tstandard\n")]
    [InlineData("name\tbarrel_cm\nstandard\tstandard\n")]
    public void AListWithoutItsHeaderIsRefused(string text) => Refused(text, "line 1", "'name', a tab and 'line'");

    [Fact]
    public void ANameThatStandsTwiceIsRefused() => Refused(Header + "standard\tstandard\nstandard\tlight\n", "line 3", "standard");

    [Theory]
    [InlineData(Header)]
    [InlineData(Header + "\n\n")]
    public void AListWithNothingInItIsRefused(string text) => Refused(text, "nothing", "line 1");

    [Theory]
    [InlineData("standard")]
    [InlineData("\tstandard")]
    [InlineData("standard\tstandard\t860")]
    public void ALineThatIsNotANameAndALineIsRefused(string row) => Refused($"{Header}light\tlight\n{row}\n", "line 3", row);

    [Theory]
    [InlineData(" ")]
    [InlineData("light ")]
    [InlineData(" light")]
    public void ANameWithSpacesAtAnEndIsRefused(string name) => Refused($"{Header}light\tlight\n{name}\tstandard\n", "line 3", $"'{name}'", "space");

    [Theory]
    [InlineData("family")]
    [InlineData("family: standard, heavy, barrel 300")]
    public void TheWholeFamilyIsNoWeapon(string line) => Refused($"{Header}all\t{line}\n", "line 2", "'all'", "family");

    [Fact]
    public void ThereIsRoomForTwentyAndNoMore()
    {
        static string Of(int count) => Header + string.Concat(Enumerable.Range(1, count).Select(i => $"weapon-{i}\tstandard\n"));
        Assert.Equal(20, WeaponList.Read(Of(20)).Count);
        Refused(Of(21), "line 22", "weapon-21", "20");
    }

    private static void Refused(string text, params string[] told)
    {
        var message = Assert.Throws<FormatException>(() => WeaponList.Read(text)).Message;
        Assert.All(told, word => Assert.Contains(word, message, StringComparison.Ordinal));
    }

    /// <summary>The repository's own folder.</summary>
    internal static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "trial", "carbine")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("The tests are not run from inside the repository.");
    }
}
