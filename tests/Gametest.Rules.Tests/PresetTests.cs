using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PresetTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir.FullName;
    }

    private static Preset Load(string name) =>
        Preset.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "cluster", "presets", $"{name}.json")));

    private static Preset TwoClose() => Load("two-close");

    [Fact]
    public void TwoCloseHasTwoPlacesFiveMetresApart()
    {
        var preset = TwoClose();
        Assert.Equal("two-close", preset.Name);
        Assert.Equal(2, preset.Places.Count);
        Assert.Equal(500, preset.Places[1].XCm - preset.Places[0].XCm);
        Assert.Equal(preset.Places[0].ZCm, preset.Places[1].ZCm);
        Assert.Equal(new State(-250, 0, 9000), preset.PlaceFor(0));
        Assert.Equal(new State(250, 0, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void TwoCloseWithTimelineParses()
    {
        // The scene frames' timeline and checkpoints sit in two-close beside its places; the preset reader that
        // the service host and the cell servers use must still read the file, and the timeline reader its script.
        var json = File.ReadAllText(Path.Combine(RepoRoot(), "cluster", "presets", "two-close.json"));

        var preset = Preset.Parse(json);
        Assert.Equal(2, preset.Places.Count);

        var timeline = Timeline.Parse(json);
        Assert.Equal(4, timeline.Steps.Count);
        Assert.Equal(
            ["after-loading", "after-walking", "after-strafing"],
            timeline.Checkpoints.Select(c => c.Name).ToArray());
    }

    [Fact]
    public void ASiloFlagGivesASiloAndAPresetWithoutOneHasNone()
    {
        Assert.True(Preset.Parse("{ \"name\": \"x\", \"silo\": true, \"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ] }").Silo);
        Assert.False(Preset.Parse("{ \"name\": \"x\", \"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ] }").Silo);
    }

    [Fact]
    public void ThePresetSaysHowManyOfTheSilosStepsAreDone()
    {
        Assert.Equal(2, Preset.Parse("{" + OnePlace + """, "silo": true, "siloSteps": 2 }""").SiloSteps);
        Assert.Equal(0, Preset.Parse("{" + OnePlace + """, "silo": true }""").SiloSteps);

        var begun = Directory.GetFiles(Path.Combine(RepoRoot(), "cluster", "presets"), "*.json")
            .Where(file => Preset.Parse(File.ReadAllText(file)).SiloSteps != 0)
            .Select(Path.GetFileNameWithoutExtension)
            .Order(StringComparer.Ordinal);
        Assert.Equal(["mouse", "silo-freed"], begun);
    }

    [Theory]
    [InlineData(""" "siloSteps": 1 """, 1)]
    [InlineData(""" "silo": false, "siloSteps": 3 """, 3)]
    [InlineData(""" "silo": true, "siloSteps": 4 """, 4)]
    [InlineData(""" "silo": true, "siloSteps": -1 """, -1)]
    public void StepsWithoutASiloIsRefused(string rest, int steps) =>
        Assert.Equal(
            $"The preset begins with {steps} of the silo's steps done; it can be 0 to 3, and needs the silo they are of.",
            Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + "," + rest + "}")).Message);

    // The second's place is that of silo-two, two metres from the silo's centre. The first begins a step outside the silo's reach, with both
    // tools at its side: within reach the key is the lift's, and nothing could be picked up before it.
    [Fact]
    public void SiloFreedIsSiloTwoWithTheLiftLeftAndBothToolsAtTheFirst()
    {
        var two = Load("silo-two");
        var freed = Load("silo-freed");

        Assert.Equal(("silo-freed", true, 3), (freed.Name, freed.Silo, freed.SiloSteps));
        Assert.Equal(two.PlaceFor(1), freed.PlaceFor(1));
        Assert.Equal(two.PlaceFor(0) with { XCm = two.PlaceFor(0).XCm - 250 }, freed.PlaceFor(0));
        Assert.Equal((two.Clock, two.Repair, two.Outpost, two.StartOre), (freed.Clock, freed.Repair, freed.Outpost, freed.StartOre));
        Assert.False(Gametest.Logic.Work.Silo.InReach(freed.PlaceFor(0).XCm, freed.PlaceFor(0).ZCm));
        Assert.True(Gametest.Logic.Work.Silo.InReach(freed.PlaceFor(0).XCm + 150, freed.PlaceFor(0).ZCm));
        Assert.True(Gametest.Logic.Work.Silo.InReach(freed.PlaceFor(1).XCm, freed.PlaceFor(1).ZCm));
        Assert.Equal([GearThings.CuttingTorch, GearThings.TestTool], freed.Crates.Select(c => c.Recipe));
        Assert.All(freed.Crates, c => Assert.True(Distance(freed.PlaceFor(0), c.XCm, c.ZCm) <= Cell.PickUpReachCm));
        Assert.All(freed.Crates, c => Assert.True(Distance(freed.PlaceFor(1), c.XCm, c.ZCm) > Cell.PickUpReachCm));
    }

    // The first stands three metres from the other, so that no name hangs over a head and it is the pointer that says it, and has the breaching
    // tool nearest: with nothing marked E is for that one. The other stands at the silo, and both look along its side, with open ground behind them for the camera.
    [Fact]
    public void MouseIsSiloFreedAlongTheSilosSideWithTheWayOut()
    {
        var freed = Load("silo-freed");
        var mouse = Load("mouse");
        var (first, second) = (mouse.PlaceFor(0), mouse.PlaceFor(1));

        Assert.Equal(("mouse", true, true), (mouse.Name, mouse.Silo, mouse.LogOut));
        Assert.Equal((freed.Clock, freed.SiloSteps, freed.Repair, freed.Outpost, freed.StartOre), (mouse.Clock, mouse.SiloSteps, mouse.Repair, mouse.Outpost, mouse.StartOre));
        Assert.Equal((0, 18000), (first.HeadingCentiDegrees, second.HeadingCentiDegrees));
        Assert.InRange(Distance(first, second.XCm, second.ZCm), 280, Gametest.Rules.Gui.NamesOver.PlayerFromCm);
        Assert.False(Gametest.Logic.Work.Silo.InReach(first.XCm, first.ZCm));
        Assert.True(Gametest.Logic.Work.Silo.InReach(second.XCm, second.ZCm));
        Assert.Equal([GearThings.TestTool, GearThings.CuttingTorch], mouse.Crates.Select(c => c.Recipe));
        Assert.All(mouse.Crates, c => Assert.True(Distance(first, c.XCm, c.ZCm) <= Cell.PickUpReachCm));
        Assert.True(Distance(first, mouse.Crates[0].XCm, mouse.Crates[0].ZCm) < Distance(first, mouse.Crates[1].XCm, mouse.Crates[1].ZCm));
    }

    [Fact]
    public void ACarFlagGivesTheCarAndEveryOtherPresetHasNone()
    {
        Assert.True(Preset.Parse("{" + OnePlace + """, "car": true }""").Car);
        Assert.False(Preset.Parse("{" + OnePlace + "}").Car);

        var withCar = Directory.GetFiles(Path.Combine(RepoRoot(), "cluster", "presets"), "*.json")
            .Where(file => Preset.Parse(File.ReadAllText(file)).Car)
            .Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal);
        Assert.Equal(["fight-alone", "fight-car"], withCar);
    }

    [Fact]
    public void TheRepairNeedsTheSilo()
    {
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{ \"name\": \"x\", \"repair\": true, \"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ] }"));
        Assert.True(Preset.Parse("{ \"name\": \"x\", \"silo\": true, \"repair\": true, \"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ] }").Repair);
        Assert.False(Preset.Parse("{ \"name\": \"x\", \"silo\": true, \"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ] }").Repair);
    }

    [Fact]
    public void AnOlderPresetHasNoWorkSites()
    {
        var json = File.ReadAllText(Path.Combine(RepoRoot(), "cluster", "presets", "two-close.json"));

        Assert.False(Preset.Parse(json).WorkSites);
    }

    [Fact]
    public void TwoApartHasTwoPlacesSixtyMetresApartOnOneServer()
    {
        var preset = Load("two-apart");
        Assert.Equal("two-apart", preset.Name);
        Assert.Equal(2, preset.Places.Count);
        Assert.Equal(6000, preset.Places[1].XCm - preset.Places[0].XCm);
        Assert.Equal(preset.Places[0].ZCm, preset.Places[1].ZCm);
        Assert.Equal(new State(-3000, 0, 9000), preset.PlaceFor(0));
        Assert.Equal(new State(3000, 0, -9000), preset.PlaceFor(1));
        Assert.False(preset.ShowBorder);
        Assert.Equal(new HashSet<int> { 1 }, preset.Partition.Servers);
    }

    [Fact]
    public void AThirdPlayerStandsOneMetreBehindTheLast() =>
        Assert.Equal(new State(350, 0, -9000), TwoClose().PlaceFor(2));

    [Fact]
    public void AFourthPlayerStandsTwoMetresBehindTheLast() =>
        Assert.Equal(new State(450, 0, -9000), TwoClose().PlaceFor(3));

    [Fact]
    public void BackFollowsTheHeadingNotTheXAxis()
    {
        // Heading 0 faces -Z, so back is +Z.
        var preset = new Preset("one", [new State(0, 0, 0)]);
        Assert.Equal(new State(0, 100, 0), preset.PlaceFor(1));
    }

    [Fact]
    public void APresetWithoutPlacesIsRefused()
    {
        Assert.Throws<InvalidDataException>(() => Preset.Parse("""{ "name": "x", "places": [] }"""));
        Assert.Throws<InvalidDataException>(() => Preset.Parse("""{ "name": "x" }"""));
    }

    [Fact]
    public void AcrossTheBorderParses()
    {
        var preset = Load("across-the-border");
        Assert.Equal(new HashSet<int> { 1, 2 }, preset.Partition.Servers);
        Assert.True(preset.ShowBorder);
        Assert.Equal(2, preset.Places.Count);
        Assert.Equal(1000, preset.Places[1].XCm - preset.Places[0].XCm);
        Assert.Equal(1, preset.Partition.OwnerOf(preset.Places[0].XCm, preset.Places[0].ZCm));
        Assert.Equal(2, preset.Partition.OwnerOf(preset.Places[1].XCm, preset.Places[1].ZCm));
    }

    [Fact]
    public void APresetWithoutABorderIsOneServer()
    {
        var preset = TwoClose();
        Assert.Equal(new HashSet<int> { 1 }, preset.Partition.Servers);
        Assert.False(preset.ShowBorder);
    }

    [Fact]
    public void ABorderOffTheGridIsRefused() =>
        Assert.Throws<InvalidDataException>(() => Preset.Parse(
            """{ "name": "x", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ], "border": { "xCm": 100, "west": 1, "east": 2 } }"""));

    [Fact]
    public void TheCellManagerBlockIsOptional()
    {
        Assert.Equal(new CellManagerSettings(), TwoClose().CellManager);
        Assert.Equal(8, TwoClose().CellManager.SplitAbove);
        Assert.Equal(4, TwoClose().CellManager.MergeAtMost);
        Assert.Equal(20, TwoClose().CellManager.ServerCeiling);
        Assert.Equal(10, TwoClose().CellManager.ServerFloor);
        Assert.Equal(TimeSpan.FromSeconds(5), TwoClose().CellManager.Pace);

        var some = Preset.Parse(
            """{ "name": "x", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ], "cellManager": { "splitAbove": 6, "paceSeconds": 2 } }""");
        Assert.Equal(new CellManagerSettings { SplitAbove = 6, Pace = TimeSpan.FromSeconds(2) }, some.CellManager);
    }

    [Theory]
    [InlineData("""{ "splitAbove": -1 }""")]
    [InlineData("""{ "mergeAtMost": -1 }""")]
    [InlineData("""{ "paceSeconds": -1 }""")]
    [InlineData("""{ "serverCeiling": 20, "serverFloor": 20 }""")]
    [InlineData("""{ "splitAbove": 4, "mergeAtMost": 4 }""")]
    [InlineData("""{ "serverFloor": 11 }""")]
    [InlineData("""{ "serverCeiling": 20, "serverFloor": 15 }""")]
    public void ABadCellManagerBlockIsRefused(string block) =>
        Assert.Throws<InvalidDataException>(() => Preset.Parse(
            $$"""{ "name": "x", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ], "cellManager": {{block}} }"""));

    [Fact]
    public void PresetReadsTheCorner()
    {
        var preset = Load("three-corner");

        Assert.Equal("three-corner", preset.Name);
        Assert.True(preset.ShowBorder);
        Assert.Equal(new State(-500, 500, 9000), preset.PlaceFor(0));
        Assert.Equal(new State(500, -500, -9000), preset.PlaceFor(1));
        Assert.Equal(new HashSet<int> { 1, 2, 3 }, preset.Partition.Servers);
        Assert.Equal(1, preset.Partition.OwnerOf(-500, 500));
        Assert.Equal(2, preset.Partition.OwnerOf(500, -500));
        Assert.Equal(3, preset.Partition.OwnerOf(500, 500));
    }

    [Fact]
    public void PresetWithBorderAndCornerIsRefused()
    {
        const string json = """
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ],
              "border": { "xCm": 0, "west": 1, "east": 2 },
              "corner": { "xCm": 0, "zCm": 0, "west": 1, "southEast": 2, "northEast": 3 } }
            """;

        Assert.Throws<InvalidDataException>(() => Preset.Parse(json));
    }

    [Fact]
    public void PresetWithACornerOffACellEdgeIsRefused()
    {
        const string json = """
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ],
              "corner": { "xCm": 5, "zCm": 0, "west": 1, "southEast": 2, "northEast": 3 } }
            """;

        Assert.Throws<InvalidDataException>(() => Preset.Parse(json));
    }

    [Fact]
    public void TwoApartGivesBothPlacesASimpleHelmet() =>
        Assert.Equal([HelmetKind.Simple, HelmetKind.Simple], Load("two-apart").Helmets);

    [Fact]
    public void TwoApartSensorHasTwoApartsPlacesWithASensorHelmetOnPlaceTwo()
    {
        var sensor = Load("two-apart-sensor");
        var apart = Load("two-apart");

        Assert.Equal("two-apart-sensor", sensor.Name);
        Assert.Equal(apart.Places, sensor.Places);
        Assert.Equal(apart.Partition.Servers, sensor.Partition.Servers);
        Assert.False(sensor.ShowBorder);
        Assert.Equal(HelmetKind.Simple, sensor.HelmetFor(0));
        Assert.Equal(HelmetKind.Sensor, sensor.HelmetFor(1));
    }

    [Fact]
    public void APlaceWithoutAHelmetAndAPlayerPastTheLastPlaceWearASimpleOne()
    {
        var preset = TwoClose();

        Assert.Equal([HelmetKind.Simple, HelmetKind.Simple], preset.Helmets);
        Assert.Equal(HelmetKind.Simple, Load("two-apart-sensor").HelmetFor(2));
        Assert.Equal(HelmetKind.Simple, new Preset("bare", [new State(0, 0, 0)]).HelmetFor(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => preset.HelmetFor(-1));
    }

    [Theory]
    [InlineData("hat")]
    [InlineData("Sensor")]
    [InlineData("")]
    public void AnUnknownHelmetIsRefused(string helmet)
    {
        var json = $$"""
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0, "helmet": "sensor" },
                          { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0, "helmet": "{{helmet}}" } ] }
            """;

        var refusal = Assert.Throws<InvalidDataException>(() => Preset.Parse(json));
        Assert.Contains("Place 2", refusal.Message, StringComparison.Ordinal);
        Assert.Contains($"\"{helmet}\"", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void APresetWithoutAClockStartsAtTenAndRuns()
    {
        var preset = Preset.Parse("""{ "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""");
        Assert.Equal(6_000_000u, preset.Clock.StartAtMs);
        Assert.False(preset.Clock.Fixed);
        Assert.Equal(new PresetClock(DayClock.DefaultStartAtMs, false), new Preset("bare", [new State(0, 0, 0)]).Clock);
    }

    [Fact]
    public void AClockIsReadFromTheJson()
    {
        var preset = Preset.Parse("""
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ],
              "clock": { "startAt": "18:00", "fixed": true } }
            """);
        Assert.Equal(10_800_000u, preset.Clock.StartAtMs);
        Assert.True(preset.Clock.Fixed);
    }

    [Fact]
    public void AClockWithOnlyStartAtRunsAndOneWithOnlyFixedStartsAtTen()
    {
        var running = Preset.Parse("""
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ], "clock": { "startAt": "17:40" } }
            """);
        Assert.Equal(10_600_000u, running.Clock.StartAtMs);
        Assert.False(running.Clock.Fixed);

        var pinned = Preset.Parse("""
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ], "clock": { "fixed": true } }
            """);
        Assert.Equal(6_000_000u, pinned.Clock.StartAtMs);
        Assert.True(pinned.Clock.Fixed);
    }

    [Theory]
    [InlineData("25:00")]
    [InlineData("noon")]
    [InlineData("")]
    public void ABadClockTimeRefusesThePreset(string face)
    {
        var json = $$"""
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ], "clock": { "startAt": "{{face}}" } }
            """;

        var refusal = Assert.Throws<InvalidDataException>(() => Preset.Parse(json));
        Assert.Contains($"\"{face}\"", refusal.Message, StringComparison.Ordinal);
    }

    private const string OnePlace = """ "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] """;

    [Fact]
    public void APresetWithoutWeatherIsClearAndDoesNotTurn()
    {
        var preset = Preset.Parse("{" + OnePlace + "}");

        Assert.Equal(Weather.Clear, preset.Clock.StartWeather);
        Assert.False(preset.Clock.WeatherTurns);
        Assert.Equal(Weather.Clear, PresetClock.Default.StartWeather);
        Assert.False(PresetClock.Default.WeatherTurns);
    }

    [Fact]
    public void AWeatherIsReadFromTheJson()
    {
        var preset = Preset.Parse("{" + OnePlace + """, "weather": { "is": "rain", "turns": true } }""");

        Assert.Equal(Weather.Rain, preset.Clock.StartWeather);
        Assert.True(preset.Clock.WeatherTurns);
    }

    [Theory]
    [InlineData("clear", Weather.Clear)]
    [InlineData("fog", Weather.Fog)]
    [InlineData("rain", Weather.Rain)]
    public void EachWeatherNameIsRead(string name, Weather expected)
    {
        var preset = Preset.Parse("{" + OnePlace + ", \"weather\": { \"is\": \"" + name + "\" }, \"clock\": { \"fixed\": true } }");

        Assert.Equal(expected, preset.Clock.StartWeather);
        Assert.False(preset.Clock.WeatherTurns);
        Assert.True(preset.Clock.Fixed);
    }

    [Fact]
    public void ABadWeatherNameIsRefusedByName()
    {
        var refusal = Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + """, "weather": { "is": "snow" } }"""));

        Assert.Contains("\"snow\"", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWeatherWithoutAnIsIsRefused()
    {
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + """, "weather": { "turns": true } }"""));
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + """, "weather": { } }"""));
    }

    [Theory]
    [InlineData("bots-crates", "across-the-border")]
    [InlineData("bots-crates-corner", "three-corner")]
    public void TheBotCratePresetsAreTheirBorderPresetsWithACrateAtEachEvenBotsPlace(string name, string from)
    {
        // The bot check's 30 bots: bot i joins at place i (Preset.PlaceFor), the even ones (0, 2, ... 28) pick up.
        const int bots = 30;
        var preset = Load(name);
        var original = Load(from);

        Assert.Equal(name, preset.Name);
        Assert.Equal(original.Places, preset.Places);
        Assert.Equal(WithoutWhatIsTheBots(from), WithoutWhatIsTheBots(name));
        Assert.Equal((bots / 2) + 4, preset.Crates.Count);
        Assert.All(preset.Crates.Take(bots / 2), c => Assert.Equal(CrateRecipe.First, c.Recipe));
        Assert.Equal(CellThings.Pack, preset.Crates[15].Recipe);
        Assert.Equal(CellThings.Cassette, preset.Crates[16].Recipe);
        Assert.Equal(CellThings.Pack, preset.Crates[17].Recipe);
        Assert.Equal(CellThings.Pack, preset.Crates[18].Recipe);
        Assert.Equal([(16, 1000), (17, 10_000), (18, 1000), (19, 20)], preset.Charges);
        var z = name == "bots-crates" ? -3000 : 3000;
        Assert.Equal((-1000, z), (preset.Crates[15].XCm, preset.Crates[15].ZCm));
        Assert.Equal((1000, z), (preset.Crates[16].XCm, preset.Crates[16].ZCm));
        for (var bot = 0; bot < bots; bot++)
        {
            var place = preset.PlaceFor(bot);
            foreach (var cell in preset.Crates.Skip(bots / 2).Take(2))
            {
                Assert.True(Distance(place, cell.XCm, cell.ZCm) > 1000, $"thing {cell.Id} is reachable from bot {bot}");
            }
        }

        foreach (var cell in preset.Crates.Skip(bots / 2).Take(2))
        {
            Assert.All(preset.Crates.Where(c => c.Id != cell.Id), c => Assert.True(Distance(new State(cell.XCm, cell.ZCm, 0), c.XCm, c.ZCm) > 1000));
        }

        for (var bot = 0; bot < bots; bot++)
        {
            var place = preset.PlaceFor(bot);
            if (bot % 2 == 0)
            {
                var crate = preset.Crates[bot / 2];
                Assert.Equal((bot / 2) + 1, crate.Id);
                Assert.True(Distance(place, crate.XCm, crate.ZCm) <= 200, $"bot {bot}'s crate is too far from its place");
            }
            else
            {
                Assert.DoesNotContain(preset.Crates.Take(bots / 2), c => Distance(place, c.XCm, c.ZCm) <= 50);
            }
        }

        // The lamp bots' packs: thing 18 at bot 1's place, thing 19 at bot 3's; each lamp bot's nearest thing in reach is its own.
        Assert.Equal((preset.PlaceFor(1).XCm, preset.PlaceFor(1).ZCm), (preset.Crates[17].XCm, preset.Crates[17].ZCm));
        Assert.Equal((preset.PlaceFor(3).XCm, preset.PlaceFor(3).ZCm), (preset.Crates[18].XCm, preset.Crates[18].ZCm));
        Assert.Equal(18, NearestInReach(preset, 1));
        Assert.Equal(19, NearestInReach(preset, 3));
        for (var bot = 0; bot < bots; bot += 2)
        {
            Assert.Equal((bot / 2) + 1, NearestInReach(preset, bot));
            Assert.Equal(0, Distance(preset.PlaceFor(bot), preset.Crates[bot / 2].XCm, preset.Crates[bot / 2].ZCm), 3);
        }
    }

    private static int NearestInReach(Preset preset, int bot)
    {
        var place = preset.PlaceFor(bot);
        var seen = preset.Crates.Select(c => new ThingSeen(c.Id, c.XCm, c.ZCm, CrateRecipeWire.Of(CrateRecipe.First))).ToList();
        return ThingPick.NearestCrate(seen, place.XCm, place.ZCm, Cell.PickUpReachCm);
    }

    // A preset file as JSON text without its "name" and "crates": the rest must be the same as the preset it copies.
    private static string WithoutWhatIsTheBots(string name)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "cluster", "presets", $"{name}.json")))!.AsObject();
        node.Remove("name");
        node.Remove("crates");
        node.Remove("handToHand");
        return node.ToJsonString();
    }

    private static double Distance(State place, int xCm, int zCm) =>
        Math.Sqrt(Math.Pow(place.XCm - xCm, 2) + Math.Pow(place.ZCm - zCm, 2));

    [Fact]
    public void AToolAndASuitParseToTheirRecipesWithNoCharge()
    {
        var preset = Preset.Parse("{" + OnePlace + """, "crates": [ { "xCm": 1, "zCm": 2, "recipe": "tool" }, { "xCm": 3, "zCm": 4, "recipe": "suit" } ] }""");

        Assert.Equal(GearThings.TestTool, preset.Crates[0].Recipe);
        Assert.Equal(GearThings.TestSuit, preset.Crates[1].Recipe);
        Assert.Empty(preset.Charges);
    }

    [Theory]
    [InlineData("tool")]
    [InlineData("suit")]
    [InlineData("torch")]
    public void AChargeOnAToolOrASuitIsRefused(string recipe) =>
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + $$""", "crates": [ { "xCm": 1, "zCm": 2, "recipe": "{{recipe}}", "chargeWh": 5 } ] }"""));

    [Fact]
    public void ATorchRecipeParses()
    {
        var preset = Preset.Parse("{" + OnePlace + """, "crates": [ { "xCm": 1, "zCm": 2, "recipe": "torch" } ] }""");

        Assert.Equal(GearThings.CuttingTorch, preset.Crates[0].Recipe);
    }

    [Fact]
    public void AnUnknownRecipeIsRefusedWithTheNewList()
    {
        var refusal = Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + """, "crates": [ { "xCm": 1, "zCm": 2, "recipe": "spade" } ] }"""));

        Assert.Contains("\"spade\"", refusal.Message, StringComparison.Ordinal);
        Assert.EndsWith("it can be first, heavy, pack, cassette, tool, suit or torch.", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWeatherOfAPresetMayChangeOnce()
    {
        var clock = Preset.Parse("{" + OnePlace + """, "clock": { "startAt": "16:40" }, "weather": { "is": "rain", "until": "17:10", "then": "clear" } }""").Clock;

        Assert.Equal(new PresetClock(DayClock.Parse("16:40"), false, Weather.Rain, false, Weather.Clear, DayClock.Parse("17:10")), clock);
    }

    [Theory]
    [InlineData(""" "weather": { "is": "rain", "until": "17:10" } """)]
    [InlineData(""" "weather": { "is": "rain", "then": "clear" } """)]
    [InlineData(""" "weather": { "is": "rain", "until": "17:10", "then": "snow" } """)]
    [InlineData(""" "weather": { "is": "rain", "until": "25:10", "then": "clear" } """)]
    [InlineData(""" "weather": { "is": "rain", "turns": true, "until": "17:10", "then": "clear" } """)]
    [InlineData(""" "clock": { "fixed": true }, "weather": { "is": "rain", "until": "17:10", "then": "clear" } """)]
    public void AChangeOfWeatherIsWholeOrRefused(string rest) =>
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + "," + rest + "}"));

    [Fact]
    public void APresetMaySayWhatThePlayersWearAndWithoutItNobodyHasBeenGivenAnything()
    {
        Assert.Equal(["medium", "heavy"], Preset.Parse("{" + OnePlace + """, "clothes": [ "medium", "heavy" ] }""").Clothes);
        Assert.Empty(Preset.Parse("{" + OnePlace + "}").Clothes);
    }

    [Theory]
    [InlineData("Medium")]
    [InlineData("counter")]
    [InlineData("")]
    public void ASuitThatNobodyHasMadeIsRefused(string suit)
    {
        var refusal = Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + $$""", "clothes": [ "{{suit}}" ] }"""));

        Assert.EndsWith("it can be coat, hunter, light, medium, heavy.", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyTheTwoPresetsForTheSuitsGiveAnybodyClothesAndTheyShowAllThree()
    {
        var given = Directory.GetFiles(Path.Combine(RepoRoot(), "cluster", "presets"), "*.json").Select(Path.GetFileNameWithoutExtension)
            .Select(name => (Name: name!, Load(name!).Clothes)).Where(p => p.Clothes.Count > 0).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();

        Assert.Equal(["clothes-light", "clothes-medium"], given.Select(p => p.Name));
        Assert.All(given, p => Assert.Equal(2, p.Clothes.Count));
        Assert.Equal(["heavy", "light", "medium"], given.SelectMany(p => p.Clothes).Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void WithTheHeavySuitTheSunSetsFiveMinutesAfterSomebodyHasLeftTown()
    {
        var clock = Load("clothes-medium").Clock;

        Assert.True(clock.Waits);
        Assert.Equal(5 * 60_000u, DayClock.SunsetMs - clock.StartAtMs);
    }

    [Fact]
    public void LogOutIsFalseWhenLeftOut() =>
        Assert.False(Preset.Parse("{" + OnePlace + "}").LogOut);

    [Fact]
    public void LogOutIsRead() =>
        Assert.True(Preset.Parse("{" + OnePlace + """, "logOut": true }""").LogOut);

    [Theory]
    [InlineData(""" "logOut": "yes" """)]
    [InlineData(""" "logOut": 1 """)]
    [InlineData(""" "logOut": null """)]
    public void LogOutThatIsNotTrueOrFalseIsRefused(string rest) =>
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + "," + rest + "}"));

    [Fact]
    public void WhereOneFightsAtTheCarIsATrial() =>
        Assert.All(["fight-car", "fight-alone"], name => Assert.Equal(new TrialRules(60, 100), Load(name).Trial));

    [Fact]
    public void NoOtherPresetIsATrial()
    {
        var trials = Directory.GetFiles(Path.Combine(RepoRoot(), "cluster", "presets"), "*.json")
            .Where(file => Preset.Parse(File.ReadAllText(file)).Trial is not null)
            .Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal);

        Assert.Equal(["fight-alone", "fight-car"], trials);
        Assert.Null(Preset.Parse("{" + OnePlace + "}").Trial);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(59, 60)]
    public void ATrialIsReadInTurnsFromItsSeconds(int up, int whole) =>
        Assert.Equal(new TrialRules((uint)up * 10, (uint)whole * 10), Preset.Parse("{" + OnePlace + $$""", "trial": { "upAfterSeconds": {{up}}, "wholeAfterSeconds": {{whole}} } }""").Trial);

    [Theory]
    [InlineData(""" "outpost": true, "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 10 } """, "The preset is a trial and has the outpost; in a world with the outpost a fall has its price.")]
    [InlineData(""" "outpost": true, "distress": true, "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 10 } """, "The preset is a trial and has the outpost; in a world with the outpost a fall has its price.")]
    [InlineData(""" "distress": true, "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 10 } """, "The preset has the distress signal but no outpost; the outpost is where one wakes.")]
    [InlineData(""" "trial": { "wholeAfterSeconds": 10 } """, "The preset's trial stands up after 0 and is whole after 10 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    [InlineData(""" "trial": { "upAfterSeconds": 6 } """, "The preset's trial stands up after 6 and is whole after 0 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    [InlineData(""" "trial": { "upAfterSeconds": 0, "wholeAfterSeconds": 10 } """, "The preset's trial stands up after 0 and is whole after 10 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    [InlineData(""" "trial": { "upAfterSeconds": -1, "wholeAfterSeconds": 10 } """, "The preset's trial stands up after -1 and is whole after 10 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    [InlineData(""" "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 61 } """, "The preset's trial stands up after 6 and is whole after 61 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    [InlineData(""" "trial": { "upAfterSeconds": 61, "wholeAfterSeconds": 62 } """, "The preset's trial stands up after 61 and is whole after 62 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    [InlineData(""" "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 6 } """, "The preset's trial stands up after 6 and is whole after 6 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    [InlineData(""" "trial": { "upAfterSeconds": 10, "wholeAfterSeconds": 6 } """, "The preset's trial stands up after 10 and is whole after 6 seconds; whole seconds from 1 to 60 are needed, the second the larger.")]
    public void ABadTrialIsRefused(string rest, string says) =>
        Assert.Equal(says, Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + "," + rest + "}")).Message);

    [Fact]
    public void ATrialMayHaveABorder()
    {
        var preset = Preset.Parse("{" + OnePlace + """, "border": { "xCm": 0, "west": 1, "east": 2 }, "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 10 } }""");

        Assert.Equal(new TrialRules(60, 100), preset.Trial);
        Assert.Equal(new HashSet<int> { 1, 2 }, preset.Partition.Servers);
    }

    [Fact]
    public void OnlyTheTwoAtTheCarAreAFight()
    {
        var files = Directory.GetFiles(Path.Combine(RepoRoot(), "cluster", "presets"), "*.json");
        var fights = files.Where(file => Preset.Parse(File.ReadAllText(file)).Fight).Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal);

        Assert.True(files.Length > 40, $"only {files.Length} presets were read");
        Assert.Equal(["fight-alone", "fight-car"], fights);
        Assert.False(Preset.Parse("{" + OnePlace + "}").Fight);
        Assert.False(Preset.Parse("{" + OnePlace + """, "fight": false }""").Fight);
    }

    [Theory]
    [InlineData(""" "border": { "xCm": 0, "west": 1, "east": 2 }, "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 10 } """, true, false)]
    [InlineData(""" "border": { "xCm": 0, "west": 1, "east": 2 }, "outpost": true, "distress": true, "logOut": true """, false, true)]
    public void AFightMayHaveABorderATrialAndTheOutpost(string rest, bool trial, bool outpost)
    {
        var preset = Preset.Parse("{" + OnePlace + ", \"fight\": true," + rest + "}");

        Assert.True(preset.Fight);
        Assert.Equal(new HashSet<int> { 1, 2 }, preset.Partition.Servers);
        Assert.Equal((trial, outpost), (preset.Trial is not null, preset.Outpost));
    }

    [Theory]
    [InlineData(""" "fight": "yes" """)]
    [InlineData(""" "fight": 1 """)]
    [InlineData(""" "fight": null """)]
    public void AFightThatIsNotTrueOrFalseIsRefused(string rest) =>
        Assert.Throws<InvalidDataException>(() => Preset.Parse("{" + OnePlace + "," + rest + "}"));

    private const string ACar = """ "car": true """;
    private const string AFight = """ "fight": true """;
    private const string ATrial = """ "trial": { "upAfterSeconds": 6, "wholeAfterSeconds": 10 } """;

    [Theory]
    [InlineData("the car", AFight, ATrial)]
    [InlineData("the fight", ACar, ATrial)]
    [InlineData("the trial", ACar, AFight)]
    public void AnOpponentNeedsTheCarTheFightAndTheTrial(string missing, params string[] has)
    {
        Assert.Equal("first", WithOpponent("\"first\"", ACar, AFight, ATrial).Opponent);
        Assert.Equal($"The preset has an opponent and not {missing}: he walks round the car, fights by the fight's figures, and stands up as the trial says.", Assert.Throws<InvalidDataException>(() => WithOpponent("\"first\"", has)).Message);
    }

    // By the rules of the silo he would be a hand to it, and by those of the signal he would wake in town. In the outpost a buoy would call him out by his number.
    [Theory]
    [InlineData(""" "silo": true """, "the silo")]
    [InlineData(""" "distress": true """, "the distress signal")]
    [InlineData(""" "outpost": true """, "the outpost")]
    [InlineData(""" "outpost": true, "distress": true """, "the distress signal")]
    public void NothingThatWouldTakeAnOpponentForAPlayerStandsBesideHim(string beside, string named) =>
        Assert.Equal($"The preset has an opponent and {named}; its rules would take him for a player.", Assert.Throws<InvalidDataException>(() => WithOpponent("\"first\"", ACar, AFight, ATrial, beside)).Message);

    [Theory]
    [InlineData("second")]
    [InlineData("First")]
    [InlineData("")]
    public void AnotherWordForHimIsRefused(string word) =>
        Assert.Equal($"The preset has the opponent \"{word}\"; it can be first.", Assert.Throws<InvalidDataException>(() => WithOpponent($"\"{word}\"", ACar, AFight, ATrial)).Message);

    [Fact]
    public void OnlyFightAloneHasAnOpponent()
    {
        var files = Directory.GetFiles(Path.Combine(RepoRoot(), "cluster", "presets"), "*.json");
        var with = files.Select(file => Preset.Parse(File.ReadAllText(file))).Where(p => p.Opponent is not null || p.Watch is not null);

        Assert.Equal(["fight-alone"], with.Select(p => p.Name));
        Assert.Null(WithOpponent("null", ACar, AFight, ATrial).Opponent);
    }

    // The same world but for him, and one place: a second window stands a metre behind the first.
    [Fact]
    public void FightAloneIsFightCarWithHimInTheOthersPlace()
    {
        var (alone, car) = (Load("fight-alone"), Load("fight-car"));

        Assert.Equal(("fight-alone", "first"), (alone.Name, alone.Opponent));
        Assert.Equal([car.Places[0]], alone.Places);
        Assert.Equal(car.Places[0] with { XCm = car.Places[0].XCm - 100 }, alone.PlaceFor(1));
        Assert.Equal((car.Clock, car.Car, car.Fight, car.Trial, car.LogOut), (alone.Clock, alone.Car, alone.Fight, alone.Trial, alone.LogOut));
        Assert.Equal(car.Partition.Leaves, alone.Partition.Leaves);
    }

    [Fact]
    public void HisStartIsHisFirstPost()
    {
        var alone = Load("fight-alone");
        var (xCm, zCm) = TheCar.Watch.Corners[0];

        // Facing out: east, and a little south as the post lies.
        Assert.Equal(new State(xCm, zCm, 9_395), alone.StartOf(Watch.Place - 1));
        Assert.Equal(alone.Watch!.FirstPost, alone.StartOf(Watch.Place - 1));
        Assert.Equal((TheCar.Watch, TheCar.Spots), (alone.Watch.Round, alone.Watch.Spots));
        Assert.Equal((alone.PlaceFor(0), alone.PlaceFor(1), alone.PlaceFor(253)), (alone.StartOf(0), alone.StartOf(1), alone.StartOf(253)));

        // Where he is not, that number is a player's like any other.
        Assert.Equal(Load("fight-car").PlaceFor(254), Load("fight-car").StartOf(254));
        Assert.Contains("Trial = preset.Trial is { } trial ? new TrialWorld(trial, preset.StartOf) : null, Watch = preset.Watch,", ClientProject.RepoFile("src", "Gametest.CellServer", "Program.cs"), StringComparison.Ordinal);
    }

    private static Preset WithOpponent(string opponent, params string[] rest) =>
        Preset.Parse("{" + string.Join(",", [OnePlace, $" \"opponent\": {opponent} ", .. rest]) + "}");
}
