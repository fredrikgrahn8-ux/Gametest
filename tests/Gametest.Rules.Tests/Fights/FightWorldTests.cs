using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

/// <summary>What a cell server makes of the fight it is given, and what it tells of it.</summary>
public class FightWorldTests
{
    private const ulong Seed = 0x9E37_79B9_7F4A_7C15;
    private const string Places = "\"name\": \"x\", \"places\": [ { \"xCm\": 0, \"zCm\": 0, \"headingCentiDegrees\": 0 } ]";

    private static readonly Preset WithAFight = Preset.Parse("{" + Places + ", \"fight\": true }");
    private static readonly Preset WithoutOne = Preset.Parse("{" + Places + "}");

    [Fact]
    public void TheWelcomeHasTheFilesText()
    {
        var cell = new Cell { Fight = FightWorld.Of(WithAFight, Given(OurFight.Json, Seed)) };
        cell.Join(2, new State(500, 0, 0), "abc");

        // Whoever comes in, and whoever is back at a body that stood.
        foreach (var welcome in new[] { cell.Join(1, default, "abc"), cell.WelcomeOf(2, "abc")! })
        {
            var told = Assert.IsType<Welcome>(Codec.Decode(Codec.Encode(welcome))).Fight!;
            Assert.Equal(OurFight.Json, told);
            Assert.Equivalent(cell.Fight!.Figures, FightFile.Parse(told), strict: true);
        }
    }

    [Fact]
    public void AWorldWithoutAFightTellsOfNone() => Assert.Null(new Cell().Join(1, default, "abc").Fight);

    [Fact]
    public void AServerFightsWithWhatItWasGiven()
    {
        var fight = FightWorld.Of(WithAFight, Given(OurFight.Json, Seed))!;

        Assert.Equal((OurFight.Json, Seed), (fight.Json, fight.Seed));
        Assert.Equal((2000, 500), (fight.Figures.SuitTenths, fight.Figures.BodyTenths));
    }

    // The key decides, whatever came with it.
    [Fact]
    public void WithoutTheKeyThereIsNoFight()
    {
        Assert.Null(FightWorld.Of(WithoutOne, Given(null, 0)));
        Assert.Null(FightWorld.Of(WithoutOne, Given(OurFight.Json, Seed)));
    }

    // It never goes on with the shot of before in a world that was to have the fight.
    [Fact]
    public void AFightWithoutItsFileIsRefused()
    {
        var missing = Assert.Throws<InvalidDataException>(() => FightWorld.Of(WithAFight, Given(null, 0)));
        Assert.Equal("the preset has a fight, and no file came with it", missing.Message);
        Assert.Throws<InvalidDataException>(() => FightWorld.Of(WithAFight, Given("{ }", Seed)));
    }

    [Fact]
    public void NeitherSaysItsSeedWhenItIsWrittenDown()
    {
        var given = Given(OurFight.Json, Seed);
        foreach (var said in new[] { given.ToString(), FightWorld.Of(WithAFight, given)!.ToString() })
        {
            Assert.Contains("Fight", said, StringComparison.Ordinal);
            Assert.DoesNotContain("Seed", said, StringComparison.Ordinal);
            Assert.DoesNotContain($"{Seed}", said, StringComparison.Ordinal);
        }
    }

    private static AssignmentReply Given(string? json, ulong seed) => new("{}", 1, new PartitionMap(1, [], 1, []), default, json, seed);
}
