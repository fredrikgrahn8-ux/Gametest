using System.Text.Json.Nodes;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// The presets of the outpost, one for each step.
public class OutpostPresetTests
{
    private static double Distance(State from, int xCm, int zCm) => Math.Sqrt(Math.Pow(xCm - from.XCm, 2) + Math.Pow(zCm - from.ZCm, 2));

    // How far to the side of where one looks the other stands, in degrees. A heading h faces (sin h, -cos h).
    private static double FromAhead(State from, State to)
    {
        var bearing = Math.Atan2(to.XCm - from.XCm, from.ZCm - to.ZCm) * 180 / Math.PI;
        return Math.Abs(Math.IEEERemainder(bearing - (from.HeadingCentiDegrees / 100.0), 360));
    }

    internal static Preset Load(string name) => Preset.Parse(Text(name));

    private static JsonObject Json(string name) => JsonNode.Parse(Text(name))!.AsObject();

    private static string Text(string name) => File.ReadAllText(PathOf(name));

    private static string PathOf(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "cluster", "presets", name + ".json");
    }

    [Theory]
    [InlineData("outpost-line")]
    [InlineData("outpost-sell")]
    [InlineData("outpost-order")]
    [InlineData("outpost-locker")]
    [InlineData("expedition")]
    [InlineData("evening")]
    [InlineData("outpost-bank")]
    public void EachHasTheOutpostOnServerOneAndTheSiloOnServerTwo(string name)
    {
        var preset = Load(name);

        Assert.Equal(name, preset.Name);
        Assert.True(preset.Outpost);
        Assert.Equal(2, preset.Places.Count);
        Assert.Equal(1, preset.Partition.OwnerOf(Outpost.XCm, Outpost.ZCm));
        Assert.Equal(2, preset.Partition.OwnerOf(Silo.XCm, Silo.ZCm));
        foreach (var place in preset.Places)
        {
            Assert.True(Ground.SmallWorld.Passable(place.XCm, place.ZCm));
            Assert.Equal(1, preset.Partition.OwnerOf(place.XCm, place.ZCm));
        }
    }

    [Fact]
    public void TheLineStartsOneOnEachSideOfTheGate()
    {
        var preset = Load("outpost-line");

        Assert.Equal(Zone.FreeLand, Outpost.ZoneAt(preset.Places[0].XCm, preset.Places[0].ZCm));
        Assert.Equal(Zone.Town, Outpost.ZoneAt(preset.Places[1].XCm, preset.Places[1].ZCm));
    }

    [Fact]
    public void TheSaleStartsWithOreInTheHandsNearTheCounter()
    {
        var preset = Load("outpost-sell");

        Assert.Equal(450, preset.StartOre);
        Assert.All(preset.Places, p => Assert.Equal(OutpostPlace.None, Outpost.Nearest(p.XCm, p.ZCm)));
        Assert.All(preset.Places, p => Assert.InRange(Outpost.Of(OutpostPlace.Counter).ZCm - p.ZCm, 500, 1_000));
    }

    [Fact]
    public void TheExpeditionStartsAtTheBoardInTheRainAndTheNightComesUnderAClearSky()
    {
        var preset = Load("expedition");

        Assert.Equal(0, preset.StartOre);
        Assert.Empty(preset.Crates);
        Assert.Equal(new PresetClock(DayClock.Parse("17:10"), false, Weather.Rain, false, Weather.Clear, DayClock.Parse("17:25"), Waits: true), preset.Clock);
        Assert.All(preset.Places, p => Assert.InRange(Outpost.Of(OutpostPlace.Board).XCm - p.XCm, 300, 1_000));
    }

    // The evening is the expedition where a fall is no end: whoever is down calls for help.
    [Fact]
    public void TheEveningIsTheExpeditionWithTheDistressSignal()
    {
        var (evening, expedition) = (Json("evening"), Json("expedition"));

        Assert.True(Load("evening").Distress);
        Assert.True(evening.Remove("distress"));
        foreach (var one in new[] { evening, expedition })
        {
            one.Remove("name");
            one.Remove("checkpoints");
        }

        Assert.Equal(expedition.ToJsonString(), evening.ToJsonString());
    }

    // Every other world is as it was: a body goes with its window, and nothing more is saved or asked.
    [Fact]
    public void ABodyOutlivesItsWindowOnlyInTheEveningsThatArePlayedInItsOwnTestAndInItsOwnBotCheck()
    {
        var folder = Path.GetDirectoryName(PathOf("evening"))!;
        var names = Directory.GetFiles(folder, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!).Order(StringComparer.Ordinal).ToList();
        Assert.True(names.Count > 30, "the presets were not found");

        Assert.Equal(["bots-log-out", "evening", "expedition", "log-out", "mouse"], names.Where(n => Load(n).LogOut));
    }

    // What a player does not want goes into the silo or away. Only the bots put things on the ground, for the ledger's sake.
    [Fact]
    public void TheFiveBotPresetsMay()
    {
        var folder = Path.GetDirectoryName(PathOf("evening"))!;
        var names = Directory.GetFiles(folder, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!).Order(StringComparer.Ordinal);

        Assert.Equal(["bots-crates", "bots-crates-corner", "bots-distress", "bots-log-out", "bots-town"], names.Where(n => Load(n).HandToHand));
    }

    // The evening at half past five on a clear day that stands still, with both at the silo and a torch each: one goes on with the
    // step that the other left, and that takes the torch.
    [Fact]
    public void TheLogOutPresetBeginsAtTheSilo()
    {
        var (preset, evening, logOut) = (Load("log-out"), Json("evening"), Json("log-out"));

        Assert.Equal("log-out", preset.Name);
        Assert.Equal(new PresetClock(DayClock.Parse("17:30"), true), preset.Clock);
        Assert.Equal(100, preset.StartOre);
        Assert.Equal(2, preset.Places.Count);
        foreach (var place in preset.Places)
        {
            Assert.True(Silo.InReach(place.XCm, place.ZCm));
            Assert.True(Ground.SmallWorld.Passable(place.XCm, place.ZCm));
            Assert.Equal(Zone.FreeLand, Outpost.ZoneAt(place.XCm, place.ZCm));
            Assert.Equal(GearThings.CuttingTorch, Assert.Single(preset.Crates, c => Distance(place, c.XCm, c.ZCm) <= Cell.PickUpReachCm).Recipe);
        }

        Assert.InRange(Distance(preset.Places[0], preset.Places[1].XCm, preset.Places[1].ZCm), 200, 500);

        // Each has the other beside its own body in the picture: straight ahead, one's own back hides the "is leaving" one is to see.
        Assert.InRange(FromAhead(preset.Places[0], preset.Places[1]), 20, 40);
        Assert.InRange(FromAhead(preset.Places[1], preset.Places[0]), 20, 40);
        foreach (var name in new[] { "name", "clock", "weather", "startOre", "places", "crates", "checkpoints" })
        {
            evening.Remove(name);
            logOut.Remove(name);
        }

        Assert.Equal(evening.ToJsonString(), logOut.ToJsonString());
    }

    [Theory]
    [InlineData("""{ "startOre": 10, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""")]
    [InlineData("""{ "startOre": 1001, "silo": true, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""")]
    [InlineData("""{ "startOre": -1, "silo": true, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""")]
    public void OreIsHandedOutOnlyOfASiloThatHoldsIt(string json) => Assert.Throws<InvalidDataException>(() => Preset.Parse(json));

    [Fact]
    public void APresetThatDoesNotSaySoHasNoOutpost() => Assert.False(Load("silo-two").Outpost);

    [Theory]
    [InlineData("""{ "clock": { "startAt": "17:10", "waits": true }, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""")]
    [InlineData("""{ "outpost": true, "clock": { "startAt": "17:10", "waits": true, "fixed": true }, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""")]
    public void AClockWaitsOnlyWhereThereIsATownToLeaveAndADayToGo(string json) => Assert.Throws<InvalidDataException>(() => Preset.Parse(json));
}
