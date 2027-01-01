using System.Text.Json;
using System.Text.Json.Nodes;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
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
    private const string KeptHidden = ",\n    \"keptSecondsWhileHidden\": 2.0";
    private const string Thin = "\"thinLetsPercent\": 70, ";
    private const string Solid = "\"solidLetsPercent\": 25, ";
    private const string Near = "\"nearMetres\": 1.3, ";
    private const string Corner = ", \"cornerMetres\": 0.6";
    private const string Pulse = ",\n    \"coolingPulse\": { \"kind\": \"reply\", \"harm\": 0, \"heat\": -20, \"recoverySeconds\": 9, \"goesWhenOverheated\": true }";

    // What the plan says of him.
    private static readonly string AsPlanned = Ours[..Ours.IndexOf("\"opponent\"", StringComparison.Ordinal)] + """
        "opponent": {
          "post": { "standsSeconds": 6, "seesDegrees": 200, "looksSeconds": 4, "looksAgainSeconds": 12, "raisesWithinMetres": 40, "lowersBeyondMetres": 42, "keepsWithinMetres": 36 },
          "grades": { "first": { "seesLateSeconds": 1.2, "warnsSeconds": 5, "warnsAtLeastSeconds": 3, "warnsUntilMetres": 10, "waitsSeconds": 2.4, "standsBeforeAimSeconds": 0.8, "heavyEverySeconds": 16, "looksForSeconds": 3, "givesUpSeconds": 14, "quietSeconds": 15,
            "cover": { "hurtPercent": 13, "hurtOverSeconds": 4, "beyondMetres": 12, "withinMetres": 15, "looksBeforeSeconds": 0.5, "staysSeconds": 8, "drivenOutSeconds": 3, "restsSeconds": 14, "sitsSeconds": 14 } } }
        }
        }
        """;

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
        Assert.Equal(20, figures.LockKeptTurns);
        Assert.Equal((700, 250), (figures.ThinLets, figures.SolidLets));
        Assert.Equal(new CoverReach(130, 60), figures.Reach);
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
    [InlineData(KeptHidden, "", "keptSecondsWhileHidden")]
    [InlineData(KeptHidden, ", \"keptSecondWhileHidden\": 2.0", "keptSecondWhileHidden")]
    [InlineData(KeptHidden, ", \"keptSecondsWhileHidden\": 2.05", "lock.keptSecondsWhileHidden", "turn")]
    [InlineData(KeptHidden, ", \"keptSecondsWhileHidden\": 60.1", "LockKeptTurns")]
    [InlineData(Thin, "", "thinLetsPercent")]
    [InlineData(Thin, "\"thinLetPercent\": 70, ", "thinLetPercent")]
    [InlineData(Thin, "\"thinLetsPercent\": 100.1, ", "ThinLets", "1001")]
    [InlineData(Thin, "\"thinLetsPercent\": 70.05, ", "cover.thinLetsPercent", "thousandth")]
    [InlineData(Solid, "", "solidLetsPercent")]
    [InlineData(Solid, "\"solidLetPercent\": 25, ", "solidLetPercent")]
    [InlineData(Solid, "\"solidLetsPercent\": -0.1, ", "SolidLets")]
    [InlineData(Near, "", "nearMetres")]
    [InlineData(Near, "\"nearMeters\": 1.3, ", "nearMeters")]
    [InlineData(Near, "\"nearMetres\": 1.305, ", "cover.nearMetres", "centimetre")]
    [InlineData(Near, "\"nearMetres\": 5.01, ", "NearCm")]
    [InlineData(Corner, "", "cornerMetres")]
    [InlineData(Corner, ", \"cornerMeters\": 0.6", "cornerMeters")]
    [InlineData(Corner, ", \"cornerMetres\": 2.01", "CornerCm")]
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

    // What the owner has said yes to: what gets through and how long a lock is kept. These are the only values of the file that a test
    // names: whoever turns one of them turns it here too.
    [Fact]
    public void TheFiguresAreRead()
    {
        var game = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));
        Assert.Equal((600, 370, new CoverReach(150, 75), 50), (game.ThinLets, game.SolidLets, game.Reach, game.LockKeptTurns));
    }

    // What the plan says, and what our own file does: neither is asked of the game's, whose figures may be turned.
    [Fact]
    public void TheOpponentsFiguresAreRead()
    {
        Assert.Equal((60, 200, 40, 120, 4_000, 4_200, 3_600, 12), Said(AsPlanned));
        Assert.Equal((50, 180, 30, 100, 3_000, 3_300, 2_500, 9), Said(Ours));

        static (int, int, int, int, int, int, int, int) Said(string json)
        {
            var his = FightFile.Parse(json).Opponent!;
            return (his.StandsTurns, his.SeesDegrees, his.LooksTurns, his.LooksAgainTurns, his.RaisesWithinCm, his.LowersBeyondCm, his.KeepsWithinCm, his.SeesLateTurns);
        }
    }

    // How he fights, read off the same two.
    [Fact]
    public void TheFiguresOfTheFirstGradeAreRead()
    {
        Assert.Equal((12, 50, 30, 1_000, 24, 8, 160, 30, 140, 150), Said(AsPlanned));
        Assert.Equal((9, 450, 400, 800, 20, 6, 130, 25, 110, 120), Said(Ours));

        static (int, int, int, int, int, int, int, int, int, int) Said(string json)
        {
            var his = FightFile.Parse(json).Opponent!;
            return (
                his.SeesLateTurns, his.WarnsTurns, his.WarnsAtLeastTurns, his.WarnsUntilCm, his.WaitsTurns,
                his.StandsBeforeAimTurns, his.HeavyEveryTurns, his.LooksForTurns, his.GivesUpTurns, his.QuietTurns);
        }
    }

    [Theory]
    [InlineData("opponent")]
    [InlineData("post")]
    [InlineData("standsSeconds")]
    [InlineData("seesDegrees")]
    [InlineData("looksSeconds")]
    [InlineData("looksAgainSeconds")]
    [InlineData("raisesWithinMetres")]
    [InlineData("lowersBeyondMetres")]
    [InlineData("keepsWithinMetres")]
    [InlineData("grades")]
    [InlineData("first")]
    [InlineData("seesLateSeconds")]
    [InlineData("warnsSeconds")]
    [InlineData("warnsAtLeastSeconds")]
    [InlineData("warnsUntilMetres")]
    [InlineData("waitsSeconds")]
    [InlineData("standsBeforeAimSeconds")]
    [InlineData("heavyEverySeconds")]
    [InlineData("looksForSeconds")]
    [InlineData("givesUpSeconds")]
    [InlineData("quietSeconds")]
    public void AMissingOrMisspeltNameOfHisIsRefused(string name)
    {
        ABadFileIsRefusedByName($"\"{name}\"", $"\"{name}s\"", $"'{name}s'");

        var parts = JsonNode.Parse(Ours, documentOptions: new() { CommentHandling = JsonCommentHandling.Skip })!;
        Assert.NotNull(FightFile.Parse(parts.ToJsonString()));
        var holder = new[] { parts, parts["opponent"]!, parts["opponent"]!["post"]!, parts["opponent"]!["grades"]!, parts["opponent"]!["grades"]!["first"]! }.Single(p => p[name] is not null).AsObject();
        Assert.True(holder.Remove(name));
        Assert.Contains($"'{name}'", Assert.Throws<InvalidDataException>(() => FightFile.Parse(parts.ToJsonString())).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"standsSeconds\": 5", "\"standsSeconds\": 5.05", "opponent.post.standsSeconds", "turns")]
    [InlineData("\"standsSeconds\": 5", "\"standsSeconds\": -0.1", "StandsTurns")]
    [InlineData("\"seesDegrees\": 180", "\"seesDegrees\": 180.5", "opponent.post.seesDegrees", "degrees")]
    [InlineData("\"seesDegrees\": 180", "\"seesDegrees\": 361", "SeesDegrees")]
    [InlineData("\"seesDegrees\": 180", "\"seesDegrees\": 0", "SeesDegrees")]
    [InlineData("\"looksSeconds\": 3", "\"looksSeconds\": 0", "LooksTurns")]
    [InlineData("\"looksSeconds\": 3", "\"looksSeconds\": 0.01", "opponent.post.looksSeconds")]
    [InlineData("\"looksAgainSeconds\": 10", "\"looksAgainSeconds\": 0", "LooksAgainTurns")]
    [InlineData("\"looksAgainSeconds\": 10", "\"looksAgainSeconds\": 0.01", "opponent.post.looksAgainSeconds")]
    [InlineData("\"raisesWithinMetres\": 30", "\"raisesWithinMetres\": 0", "RaisesWithinCm")]
    [InlineData("\"raisesWithinMetres\": 30", "\"raisesWithinMetres\": 1.001", "opponent.post.raisesWithinMetres", "centimetres")]
    [InlineData("\"lowersBeyondMetres\": 33", "\"lowersBeyondMetres\": 1001", "LowersBeyondCm")]
    [InlineData("\"lowersBeyondMetres\": 33", "\"lowersBeyondMetres\": 33.001", "opponent.post.lowersBeyondMetres")]
    [InlineData("\"keepsWithinMetres\": 25", "\"keepsWithinMetres\": 0", "KeepsWithinCm")]
    [InlineData("\"keepsWithinMetres\": 25", "\"keepsWithinMetres\": 25.001", "opponent.post.keepsWithinMetres")]
    [InlineData("\"seesLateSeconds\": 0.9", "\"seesLateSeconds\": 10.1", "SeesLateTurns")]
    [InlineData("\"seesLateSeconds\": 0.9", "\"seesLateSeconds\": 0.95", "opponent.grades.first.seesLateSeconds")]
    [InlineData("\"warnsSeconds\": 45", "\"warnsSeconds\": -0.1", "WarnsTurns")]
    [InlineData("\"warnsSeconds\": 45", "\"warnsSeconds\": 45.05", "opponent.grades.first.warnsSeconds")]
    [InlineData("\"warnsAtLeastSeconds\": 40", "\"warnsAtLeastSeconds\": -0.1", "WarnsAtLeastTurns")]
    [InlineData("\"warnsAtLeastSeconds\": 40", "\"warnsAtLeastSeconds\": 40.05", "opponent.grades.first.warnsAtLeastSeconds")]
    [InlineData("\"warnsUntilMetres\": 8", "\"warnsUntilMetres\": 0", "WarnsUntilCm")]
    [InlineData("\"warnsUntilMetres\": 8", "\"warnsUntilMetres\": 8.001", "opponent.grades.first.warnsUntilMetres")]
    [InlineData("\"waitsSeconds\": 2", "\"waitsSeconds\": -0.1", "WaitsTurns")]
    [InlineData("\"waitsSeconds\": 2", "\"waitsSeconds\": 2.05", "opponent.grades.first.waitsSeconds")]
    [InlineData("\"standsBeforeAimSeconds\": 0.6", "\"standsBeforeAimSeconds\": -0.1", "StandsBeforeAimTurns")]
    [InlineData("\"standsBeforeAimSeconds\": 0.6", "\"standsBeforeAimSeconds\": 0.65", "opponent.grades.first.standsBeforeAimSeconds")]
    [InlineData("\"heavyEverySeconds\": 13", "\"heavyEverySeconds\": -0.1", "HeavyEveryTurns")]
    [InlineData("\"heavyEverySeconds\": 13", "\"heavyEverySeconds\": 13.05", "opponent.grades.first.heavyEverySeconds")]
    [InlineData("\"looksForSeconds\": 2.5", "\"looksForSeconds\": 0", "LooksForTurns")]
    [InlineData("\"looksForSeconds\": 2.5", "\"looksForSeconds\": 2.55", "opponent.grades.first.looksForSeconds")]
    [InlineData("\"givesUpSeconds\": 11", "\"givesUpSeconds\": 0", "GivesUpTurns")]
    [InlineData("\"givesUpSeconds\": 11", "\"givesUpSeconds\": 11.05", "opponent.grades.first.givesUpSeconds")]
    [InlineData("\"quietSeconds\": 12", "\"quietSeconds\": 0", "QuietTurns")]
    [InlineData("\"quietSeconds\": 12", "\"quietSeconds\": 12.05", "opponent.grades.first.quietSeconds")]
    public void AFigureOfHisOutsideItsLimitsIsRefused(string was, string becomes, params string[] named) => ABadFileIsRefusedByName(was, becomes, named);

    [Fact]
    public void HisCoverFiguresAreRead()
    {
        Assert.Equal((13, 40, 1_200, 1_500, 5, 80, 30, 140, 140), Said(AsPlanned));
        Assert.Equal((17, 30, 1_100, 1_400, 4, 70, 20, 120, 130), Said(Ours));

        static (int, int, int, int, int, int, int, int, int) Said(string json)
        {
            var his = FightFile.Parse(json).Opponent!.Cover!;
            return (his.HurtPercent, his.HurtOverTurns, his.BeyondCm, his.WithinCm, his.LooksBeforeTurns, his.StaysTurns, his.DrivenOutTurns, his.RestsTurns, his.SitsTurns);
        }
    }

    // What covers anybody has the same name at the top of the file, so it is the one of his that is looked up.
    [Theory]
    [InlineData("cover")]
    [InlineData("hurtPercent")]
    [InlineData("hurtOverSeconds")]
    [InlineData("beyondMetres")]
    [InlineData("withinMetres")]
    [InlineData("looksBeforeSeconds")]
    [InlineData("staysSeconds")]
    [InlineData("drivenOutSeconds")]
    [InlineData("restsSeconds")]
    [InlineData("sitsSeconds")]
    public void AMissingOrMisspeltCoverNameIsRefused(string name)
    {
        foreach (var misspelt in new[] { false, true })
        {
            var parts = JsonNode.Parse(Ours, documentOptions: new() { CommentHandling = JsonCommentHandling.Skip })!;
            var first = parts["opponent"]!["grades"]!["first"]!;
            var holder = (name == "cover" ? first : first["cover"]!).AsObject();
            var was = holder[name]!.DeepClone();
            Assert.True(holder.Remove(name));
            if (misspelt)
            {
                holder.Add(name + "s", was);
            }

            var refused = Assert.Throws<InvalidDataException>(() => FightFile.Parse(parts.ToJsonString())).Message;
            Assert.StartsWith("fight.json", refused, StringComparison.Ordinal);
            Assert.Contains(misspelt ? $"'{name}s'" : $"'{name}'", refused, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("\"hurtPercent\": 17", "\"hurtPercent\": 0", "HurtPercent")]
    [InlineData("\"hurtPercent\": 17", "\"hurtPercent\": 17.5", "opponent.grades.first.cover.hurtPercent", "percent")]
    [InlineData("\"hurtOverSeconds\": 3", "\"hurtOverSeconds\": 30.1", "HurtOverTurns")]
    [InlineData("\"hurtOverSeconds\": 3", "\"hurtOverSeconds\": 3.05", "opponent.grades.first.cover.hurtOverSeconds")]
    [InlineData("\"beyondMetres\": 11", "\"beyondMetres\": -0.01", "BeyondCm")]
    [InlineData("\"beyondMetres\": 11", "\"beyondMetres\": 11.001", "opponent.grades.first.cover.beyondMetres")]
    [InlineData("\"withinMetres\": 14", "\"withinMetres\": 0.9", "WithinCm")]
    [InlineData("\"withinMetres\": 14", "\"withinMetres\": 14.001", "opponent.grades.first.cover.withinMetres")]
    [InlineData("\"looksBeforeSeconds\": 0.4", "\"looksBeforeSeconds\": 5.1", "LooksBeforeTurns")]
    [InlineData("\"looksBeforeSeconds\": 0.4", "\"looksBeforeSeconds\": 0.45", "opponent.grades.first.cover.looksBeforeSeconds")]
    [InlineData("\"staysSeconds\": 7", "\"staysSeconds\": 0.9", "StaysTurns")]
    [InlineData("\"staysSeconds\": 7", "\"staysSeconds\": 7.05", "opponent.grades.first.cover.staysSeconds")]
    [InlineData("\"drivenOutSeconds\": 2", "\"drivenOutSeconds\": 30.1", "DrivenOutTurns")]
    [InlineData("\"drivenOutSeconds\": 2", "\"drivenOutSeconds\": 2.05", "opponent.grades.first.cover.drivenOutSeconds")]
    [InlineData("\"restsSeconds\": 12", "\"restsSeconds\": 120.1", "RestsTurns")]
    [InlineData("\"restsSeconds\": 12", "\"restsSeconds\": 12.05", "opponent.grades.first.cover.restsSeconds")]
    [InlineData("\"sitsSeconds\": 13", "\"sitsSeconds\": 0.9", "SitsTurns")]
    [InlineData("\"sitsSeconds\": 13", "\"sitsSeconds\": 13.05", "opponent.grades.first.cover.sitsSeconds")]
    public void ACoverFigureOfHisOutsideItsLimitsIsRefused(string was, string becomes, params string[] named) => ABadFileIsRefusedByName(was, becomes, named);

    // Else he would raise and lower by turns at one who stands between the two.
    [Fact]
    public void HeLowersFartherOffThanHeRaises()
    {
        const string Lowers = "\"lowersBeyondMetres\": 33";
        ABadFileIsRefusedByName(Lowers, "\"lowersBeyondMetres\": 30", "opponent.post.lowersBeyondMetres", "opponent.post.raisesWithinMetres");
        ABadFileIsRefusedByName(Lowers, "\"lowersBeyondMetres\": 29.99", "opponent.post.lowersBeyondMetres", "opponent.post.raisesWithinMetres");
        Assert.Equal(3_001, FightFile.Parse(Ours.Replace(Lowers, "\"lowersBeyondMetres\": 30.01", StringComparison.Ordinal)).Opponent!.LowersBeyondCm);
    }

    // It says no value: a turned figure breaks no test.
    [Fact]
    public void TheGamesOwnFileIsWhole() => Assert.NotNull(FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json")));

    // Else he would raise the weapon at somebody who is still getting well, or is that himself.
    [Theory]
    [InlineData("fight-alone.json")]
    [InlineData("fight-car.json")]
    public void HeIsQuietForLongerThanItTakesToBeWholeAgain(string preset)
    {
        var his = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json")).Opponent!;
        var trial = Preset.Parse(ClientProject.RepoFile("cluster", "presets", preset)).Trial!;
        Assert.True(his.QuietTurns > trial.WholeAfterTurns, $"{his.QuietTurns} turns of quiet, and whole after {trial.WholeAfterTurns}");
    }
}
