using Gametest.Logic.Fights;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Tests.Fights;

public class FightFileTests
{
    private const string Ours = OurFight.Json;

    private const string Pause = "\"pauseSeconds\": 1.0,";
    private const string Kept = "\"pressKeptSeconds\": 0.4,";
    private const string Body = "\"bodyPoints\": 50";
    private const string Varies = "\"harmVariesPercent\": 20,";
    private const string Walks = "\"onlyWalksSeconds\": 1.5";
    private const string Rests = ", \"onlyWalksRestSeconds\": 1.5";
    private const string Pulse = ",\n    \"coolingPulse\": { \"kind\": \"reply\", \"harm\": 0, \"heat\": -20, \"recoverySeconds\": 9, \"goesWhenOverheated\": true }";

    [Fact]
    public void AFileBecomesWholeUnits()
    {
        var figures = FightFile.Parse(Ours);
        Assert.Equal(10, figures.PauseTurns);
        Assert.Equal(8, figures.BetweenRepliesTurns);
        Assert.Equal(4, figures.PressKeptTurns);
        Assert.Equal(2000, figures.SuitTenths);
        Assert.Equal(500, figures.BodyTenths);
        Assert.Equal(200, figures.HarmVariesPerMille);
        Assert.Equal(30, figures.HeatCools);
        Assert.Equal(4000, figures.HeatCostsFrom);
        Assert.Equal(400, figures.HeatCostsPerMille);
        Assert.Equal(6000, figures.HeatOverFrom);
        Assert.Equal(1250, figures.OverHarmPerMille);
        Assert.Equal(800, figures.LockGrows);
        Assert.Equal(200, figures.LockGrowsSlow);
        Assert.Equal(40, figures.ShowsTurns);
        Assert.Equal(5, figures.LockLostPerTenth);
        Assert.Equal(300, figures.StoppedHeatPerMille);
        Assert.Equal(600, figures.StoppedRecoveryPerMille);
        Assert.Equal(new FightAbilityFigures(FightKind.Action, 0, 210, 900, 0, false), figures.Of(FightAbility.ControlledBurst));
        Assert.Equal(new FightAbilityFigures(FightKind.Heavy, 6, 1000, 2500, 55, false, 15, 15), figures.Of(FightAbility.CoveringFire));
        Assert.Equal(new FightAbilityFigures(FightKind.Reply, 0, 0, -2000, 90, true), figures.Of(FightAbility.CoolingPulse));
    }

    [Theory]
    [InlineData(Pause, "\"pauseSeconds\": 1.25,", "pauseSeconds", "turn")]
    [InlineData(Pause, "\"pauseSeconds\": \"1,2\",", "pauseSeconds")]
    [InlineData(Pause, "", "pauseSeconds")]
    [InlineData(Pause, Pause + "\"pausSeconds\": 1.2,", "pausSeconds")]
    [InlineData(Pause, Pause + Pause, "pauseSeconds")]
    [InlineData(Kept, "", "pressKeptSeconds")]
    [InlineData(Kept, "\"pressKeptSeconds\": 0.45,", "pressKeptSeconds", "turn")]
    [InlineData(Kept, "\"pressKeptSeconds\": 5.1,", "PressKeptTurns")]
    [InlineData(Body, "\"bodyPoints\": 0", "BodyTenths")]
    [InlineData(Body, "\"bodyPoints\": 1e12", "bodyPoints")]
    [InlineData(Body, "\"bodyPoints\": -1e12", "bodyPoints")]
    [InlineData(Body, "\"bodyPoints\": 5e28", "bodyPoints")] // a decimal still, and ten times it is none
    [InlineData(Varies, "", "harmVariesPercent")]
    [InlineData(Varies, "\"harmVarysPercent\": 20,", "harmVarysPercent")]
    [InlineData(Varies, "\"harmVariesPercent\": 101,", "HarmVariesPerMille", "1010")]
    [InlineData("\"heavy\"", "\"heavi\"", "coveringFire", "heavi")]
    [InlineData(Pulse, "", "coolingPulse")]
    [InlineData(Pulse, Pulse + ", \"coolingPuls\": { \"kind\": \"reply\", \"heat\": 0, \"recoverySeconds\": 1 }", "coolingPuls'")]
    [InlineData("\"kind\": \"action\"", "\"kind\": \"action\", \"aimSeconds\": 1", "controlledBurst", "AimTurns")]
    [InlineData("\"harm\": 100", "\"harm\": 100.05", "coveringFire", "harm")]
    [InlineData("\"harm\": 21, ", "", "'harm'")]
    [InlineData("\"harm\": 100, ", "", "'harm'")]
    [InlineData("\"harm\": 0, ", "", "'harm'")]
    [InlineData("\"heat\": 9,", "\"heat\": 9, \"goesWhenOverheated\": true,", "controlledBurst", "GoesWhenOver")]
    [InlineData("\"heat\": 25,", "\"heat\": 25, \"goesWhenOverheated\": true,", "coveringFire", "GoesWhenOver")]
    [InlineData(Walks, "\"onlyWalkSeconds\": 1.5", "onlyWalkSeconds")]
    [InlineData(Walks, "\"onlyWalksSeconds\": 1.55", "coveringFire.onlyWalksSeconds", "turn")]
    [InlineData(Walks, "\"onlyWalksSeconds\": 3601", "coveringFire", "OnlyWalksTurns")]
    [InlineData(Rests, ", \"onlyWalkRestSeconds\": 1.5", "onlyWalkRestSeconds")]
    [InlineData(Rests, ", \"onlyWalksRestSeconds\": 1.55", "coveringFire.onlyWalksRestSeconds", "turn")]
    [InlineData(Rests, ", \"onlyWalksRestSeconds\": 3601", "coveringFire", "OnlyWalksRestTurns")]
    [InlineData(Ours, "not json")]
    [InlineData(Ours, "null")]
    public void ABadFileIsRefusedByName(string was, string becomes, params string[] named)
    {
        var bad = Ours.Replace(was, becomes, StringComparison.Ordinal);
        Assert.NotEqual(Ours, bad);
        var refused = Assert.Throws<InvalidDataException>(() => FightFile.Parse(bad));
        Assert.StartsWith("fight.json", refused.Message, StringComparison.Ordinal);
        Assert.All(named, n => Assert.Contains(n, refused.Message, StringComparison.Ordinal));
    }

    // Which shots slow is said of each by itself, a heavy one no more than another, and what is left out is nought.
    [Fact]
    public void TheWalkIsTheFiles()
    {
        Assert.Equal((15, 15), Said(Ours));
        Assert.Equal((0, 0), Said(Ours.Replace(", " + Walks + Rests, "", StringComparison.Ordinal)));
        Assert.Equal((15, 0), Said(Ours.Replace(Rests, "", StringComparison.Ordinal)));
        Assert.Equal((20, 7), Said(Ours.Replace(Walks + Rests, "\"onlyWalksSeconds\": 2, \"onlyWalksRestSeconds\": 0.7", StringComparison.Ordinal)));
        Assert.Equal(3, FightFile.Parse(Ours.Replace("\"heat\": 9,", "\"heat\": 9, \"onlyWalksSeconds\": 0.3,", StringComparison.Ordinal)).Of(FightAbility.ControlledBurst)!.OnlyWalksTurns);

        static (int, int) Said(string json)
        {
            var heavy = FightFile.Parse(json).Of(FightAbility.CoveringFire)!;
            return (heavy.OnlyWalksTurns, heavy.OnlyWalksRestTurns);
        }
    }

    // It says no value: a turned figure breaks no test.
    [Fact]
    public void TheGamesOwnFileIsWhole() => Assert.NotNull(FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json")));
}
