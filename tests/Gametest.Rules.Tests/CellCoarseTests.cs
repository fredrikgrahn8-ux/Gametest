using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The coarse marker: a work site beyond the sending range, 1450 m east of the origin behind the ridge, is sent to a
// member whose senses reach it, as a bearing and a rough distance, every twentieth turn.
public class CellCoarseTests
{
    private const long Origin = 1_766_000_000_000;
    private const int PresetPlaceX = 20_000;
    private const int SiteX = 145_000;

    private static WorldClock Pinned(string face, Weather weather) =>
        new(Origin, DayClock.Parse(face), true, weather, false);

    private static Cell Cell(int x, string face = "10:00", Weather weather = Weather.Clear, bool sites = true)
    {
        var cell = new Cell(Ground.SmallWorld) { WorkSites = sites };
        cell.SetDay(Pinned(face, weather), Origin);
        cell.Join(1, new State(x, 0, 9000), "abc");
        cell.Tick(20);
        return cell;
    }

    private static CoarseMark[] Marks(Cell cell) => cell.CoarseToSend(20).Single().Message.Marks;

    [Fact]
    public void AtThePresetPlaceThePlayerGetsOneMarkEastOfAboutTwelveHundredAndFiftyMetres()
    {
        var mark = Assert.Single(Marks(Cell(PresetPlaceX)));

        Assert.Equal(9000, mark.BearingCentiDegrees);
        Assert.Equal(1250, mark.DistanceMetres);
        Assert.Equal((byte)Channels.Sound, mark.Channels);
    }

    [Fact]
    public void OnlyEveryTwentiethTurnSendsAnything()
    {
        var cell = Cell(PresetPlaceX);

        Assert.Single(cell.CoarseToSend(40).Single().Message.Marks);
        Assert.Empty(cell.CoarseToSend(19));
        Assert.Empty(cell.CoarseToSend(21));
    }

    [Fact]
    public void ThePlayerAtTheCrestGetsAnEmptyMessage()
    {
        var sent = Cell(121_000).CoarseToSend(20).Single();

        Assert.Equal(1, sent.PlayerId);
        Assert.Empty(sent.Message.Marks);
    }

    [Theory]
    [InlineData(100_000, 0)]
    [InlineData(100_001, 1)]
    public void ASiteAtExactlyAKilometreGivesNoMarkAndJustBeyondItGivesOne(int distanceCm, int expected)
    {
        // The player stands west of the site at x = 45 000, where the line to the site is blocked by the ridge;
        // blocked sound still carries 1500 m, so only the range edge decides.
        var cell = Cell(SiteX - distanceCm);

        Assert.Equal(expected, Marks(cell).Length);
    }

    [Theory]
    [InlineData("10:00", Weather.Clear, 1)]
    [InlineData("10:00", Weather.Rain, 0)]
    [InlineData("02:00", Weather.Clear, 1)]
    [InlineData("10:00", Weather.Fog, 0)]
    public void TheWeatherAndTheNightChangeWhatReaches(string face, Weather weather, int expected) =>
        Assert.Equal(expected, Marks(Cell(PresetPlaceX, face, weather)).Length);

    [Fact]
    public void WithoutWorkSitesTheMessageIsEmptyAndTheWelcomeSaysSo()
    {
        var off = Cell(PresetPlaceX, sites: false);
        var on = Cell(PresetPlaceX);

        Assert.Empty(Marks(off));
        Assert.Single(Marks(on));
        Assert.False(off.Join(2, new State(0, 0, 0), "abc").WorkSites);
        Assert.True(on.Join(2, new State(0, 0, 0), "abc").WorkSites);
    }

    [Fact]
    public void EveryMemberIsSentItsOwnMessage()
    {
        var cell = Cell(PresetPlaceX);
        cell.Join(2, new State(121_000, 0, 9000), "abc");
        cell.Tick(20);

        var sent = cell.CoarseToSend(20).ToDictionary(s => s.PlayerId, s => s.Message.Marks.Length);

        Assert.Equal(1, sent[1]);
        Assert.Equal(0, sent[2]);
    }

    [Fact]
    public void ACellWithoutGroundHasAClearLine()
    {
        var cell = new Cell { WorkSites = true };
        cell.SetDay(Pinned("10:00", Weather.Clear), Origin);
        cell.Join(1, new State(PresetPlaceX, 0, 9000), "abc");

        // Clear line: the sound is not halved, so 3000 m of it reaches the 1250 m, and so does the vibration.
        var mark = Assert.Single(cell.CoarseToSend(20).Single().Message.Marks);
        Assert.NotEqual(0, mark.Channels & (byte)Channels.Sound);
    }
}
