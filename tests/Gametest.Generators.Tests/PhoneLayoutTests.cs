namespace Gametest.Generators.Tests;

public class PhoneLayoutTests
{
    [Fact]
    public void TwentyWithoutApprovedGivePagesAToEOfFour()
    {
        var pages = PhoneLayout.Pages(20, false);
        Assert.Equal("ABCDE", new string(pages.Select(p => p.Letter).ToArray()));
        Assert.All(pages, p =>        {
            Assert.Equal(8, p.Placements.Count);
            Assert.Equal(4, p.Placements.Count(x => !x.Silhouette));
            Assert.Equal(4, p.Placements.Count(x => x.Silhouette));
            Assert.All(p.Placements, x => Assert.Equal(PhoneSource.New, x.Source));
        });
    }

    [Fact]
    public void TwentyWithApprovedGivePagesAToJOfTwo()
    {
        var pages = PhoneLayout.Pages(20, true);
        Assert.Equal("ABCDEFGHIJ", new string(pages.Select(p => p.Letter).ToArray()));
        Assert.All(pages, p =>        {
            Assert.Equal(8, p.Placements.Count);
            Assert.Equal(4, p.Placements.Count(x => x.Source == PhoneSource.New));
            Assert.Equal(4, p.Placements.Count(x => x.Source == PhoneSource.Approved));
        });
    }

    [Fact]
    public void CarbineSevenWithoutApproved()
    {
        var page = PhoneLayout.Pages(20, false)[1];
        var mine = page.Placements.Where(p => p.Carbine == 6).ToList();
        Assert.Equal(2, mine.Count);
        Assert.Contains(new PhonePlacement(6, PhoneSource.New, false, 400, 300, 0, 600), mine);
        Assert.Contains(new PhonePlacement(6, PhoneSource.New, true, 400, 300, 0, 900), mine);
    }

    [Fact]
    public void CarbineThreeWithApproved()
    {
        var page = PhoneLayout.Pages(20, true)[1];
        var mine = page.Placements.Where(p => p.Carbine == 2).ToList();
        Assert.Equal(4, mine.Count);
        Assert.Contains(new PhonePlacement(2, PhoneSource.New, false, 800, 0, 0, 0), mine);
        Assert.Contains(new PhonePlacement(2, PhoneSource.New, true, 800, 0, 0, 300), mine);
        Assert.Contains(new PhonePlacement(2, PhoneSource.Approved, false, 800, 0, 400, 0), mine);
        Assert.Contains(new PhonePlacement(2, PhoneSource.Approved, true, 800, 0, 400, 300), mine);
    }

    [Fact]
    public void APartPageHoldsOnlyItsCarbines()
    {
        var five = PhoneLayout.Pages(5, false);
        Assert.Equal(2, five.Count);
        Assert.Equal(2, five[1].Placements.Count);
        Assert.All(five[1].Placements, p => Assert.Equal(4, p.Carbine));
        var one = PhoneLayout.Pages(1, true);
        Assert.Single(one);
        Assert.Equal(4, one[0].Placements.Count);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(4, false)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(5, true)]
    [InlineData(20, false)]
    [InlineData(20, true)]
    public void EveryPlacementLiesInsidePageAndSheet(int n, bool approved)
    {
        foreach (var page in PhoneLayout.Pages(n, approved))
        {
            Assert.All(page.Placements, p =>            {
                Assert.True(p.PageX + SheetLayout.CellWidth <= PhoneLayout.Width);
                Assert.True(p.PageY + SheetLayout.CellHeight <= PhoneLayout.Height);
                Assert.True(p.SourceX + SheetLayout.CellWidth <= SheetLayout.Width);
                Assert.True(p.SourceY + SheetLayout.CellHeight <= SheetLayout.Height);
            });
            Assert.Equal(page.Placements.Count, page.Placements.Select(p => (p.PageX, p.PageY)).Distinct().Count());
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void OutOfRangeCountsAreRefused(int n) =>        Assert.Throws<ArgumentOutOfRangeException>(() => PhoneLayout.Pages(n, false));

    [Fact]
    public void PagesFileListsLetterNumberName()
    {
        var text = PhoneLayout.PagesFile(PhoneLayout.Pages(5, false), ["a", "b", "c", "d", "e"]);
        Assert.Equal("page\tnumber\tname\nA\t1\ta\nA\t2\tb\nA\t3\tc\nA\t4\td\nB\t5\te\n", text);
        Assert.Throws<ArgumentException>(() => PhoneLayout.PagesFile(PhoneLayout.Pages(5, false), ["a"]));
    }

    [Fact]
    public void TrialLettersContinueAfterTheSheetPages()
    {
        Assert.Equal("FGHIJK", new string(PhoneLayout.TrialLetters(5, 6).ToArray()));
        Assert.Equal("KLMNOP", new string(PhoneLayout.TrialLetters(10, 6).ToArray()));
        Assert.Empty(PhoneLayout.TrialLetters(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => PhoneLayout.TrialLetters(20, 7));
    }
}
