using Gametest.Logic.Fights;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Tests.Fights;

public class FightFileTests
{
    // Figures of the tests' own, all unlike those of cluster/fight.json.
    private const string Ours = """
        {
          "pauseSeconds": 1.0, // a comment may stand in the file
          "betweenRepliesSeconds": 0.8,
          "pressKeptSeconds": 0.4,
          "suitPoints": 200,
          "bodyPoints": 50,
          "harmVariesPercent": 20,
          "heat": {
            "coolsPerSecond": 3,
            "costsFrom": 40,
            "costsPercentAtFull": 40,
            "overheatedFrom": 60,
            "heavyHarmPercentWhenOverheated": 125
          },
          "lock": {
            "growsPercentPerSecond": 80,
            "growsPercentPerSecondOnOneStillAndSilent": 20,
            "showsSecondsAfterAShot": 4.0,
            "losesPercentPerPoint": 0.5
          },
          "stopped": {
            "costsPercentOfHeat": 30,
            "costsPercentOfRecovery": 60
          },
          "abilities": {
            "controlledBurst": { "kind": "action", "harm": 21, "heat": 9, "recoverySeconds": 0 },
            "coveringFire": { "kind": "heavy", "aimSeconds": 0.6, "harm": 100, "heat": 25, "recoverySeconds": 5.5 },
            "coolingPulse": { "kind": "reply", "harm": 0, "heat": -20, "recoverySeconds": 9, "goesWhenOverheated": true }
          }
        }
        """;

    private const string Pause = "\"pauseSeconds\": 1.0,";
    private const string Kept = "\"pressKeptSeconds\": 0.4,";
    private const string Body = "\"bodyPoints\": 50";
    private const string Varies = "\"harmVariesPercent\": 20,";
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
        Assert.Equal(new FightAbilityFigures(FightKind.Heavy, 6, 1000, 2500, 55, false), figures.Of(FightAbility.CoveringFire));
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

    // It says no value: a turned figure breaks no test.
    [Fact]
    public void TheGamesOwnFileIsWhole() => Assert.NotNull(FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json")));
}
