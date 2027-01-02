using System.Globalization;
using System.Text.Json;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;

namespace Gametest.Rules.Fights;

/// <summary>
/// The file cluster/fight.json, where every figure of a fight stands: in seconds, points and percent, as one speaks of them,
/// and from there to the whole units of <see cref="FightFigures"/>. A name that is misspelt, missing or there twice is refused,
/// and so is a figure that does not come out whole.
/// </summary>
public static class FightFile
{
    private const string Name = "fight.json";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>Reads the figures from the file's text.</summary>
    /// <param name="json">The file's text.</param>
    /// <returns>The figures.</returns>
    /// <exception cref="InvalidDataException">The text is not in the form, or a figure is outside its limits; the message says which.</exception>
    public static FightFigures Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            return Figures(JsonSerializer.Deserialize<Said>(json, Options) ?? throw new InvalidDataException($"{Name} says nothing"));
        }
        catch (Exception e) when (e is JsonException or ArgumentOutOfRangeException)
        {
            throw Refused(e.Message, e);
        }
    }

    private static FightFigures Figures(Said said) => new()
    {
        PauseTurns = Turns(said.PauseSeconds, "pauseSeconds"),
        BetweenRepliesTurns = Turns(said.BetweenRepliesSeconds, "betweenRepliesSeconds"),
        PressKeptTurns = Turns(said.PressKeptSeconds, "pressKeptSeconds"),
        SuitTenths = Tenths(said.SuitPoints, "suitPoints"),
        BodyTenths = Tenths(said.BodyPoints, "bodyPoints"),
        HarmVariesPerMille = Thousandths(said.HarmVariesPercent, "harmVariesPercent"),
        HeatCools = HundredthsATurn(said.Heat.CoolsPerSecond, "heat.coolsPerSecond"),
        HeatCostsFrom = Hundredths(said.Heat.CostsFrom, "heat.costsFrom"),
        HeatCostsPerMille = Thousandths(said.Heat.CostsPercentAtFull, "heat.costsPercentAtFull"),
        HeatOverFrom = Hundredths(said.Heat.OverheatedFrom, "heat.overheatedFrom"),
        OverHarmPerMille = Thousandths(said.Heat.HeavyHarmPercentWhenOverheated, "heat.heavyHarmPercentWhenOverheated"),
        LockGrows = HundredthsATurn(said.Lock.GrowsPercentPerSecond, "lock.growsPercentPerSecond"),
        LockGrowsSlow = HundredthsATurn(said.Lock.GrowsPercentPerSecondOnOneStillAndSilent, "lock.growsPercentPerSecondOnOneStillAndSilent"),
        ShowsTurns = Turns(said.Lock.ShowsSecondsAfterAShot, "lock.showsSecondsAfterAShot"),
        LockLostPerTenth = Whole(said.Lock.LosesPercentPerPoint, 10, "hundredths of a percent for each tenth of a point", "lock.losesPercentPerPoint"),
        StoppedHeatPerMille = Thousandths(said.Stopped.CostsPercentOfHeat, "stopped.costsPercentOfHeat"),
        StoppedRecoveryPerMille = Thousandths(said.Stopped.CostsPercentOfRecovery, "stopped.costsPercentOfRecovery"),
        LockKeptTurns = Turns(said.Lock.KeptSecondsWhileHidden, "lock.keptSecondsWhileHidden"),
        ThinLets = Thousandths(said.Cover.ThinLetsPercent, "cover.thinLetsPercent"),
        SolidLets = Thousandths(said.Cover.SolidLetsPercent, "cover.solidLetsPercent"),
        Reach = new(Centimetres(said.Cover.NearMetres, "cover.nearMetres"), Centimetres(said.Cover.CornerMetres, "cover.cornerMetres")),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [FightAbility.ControlledBurst] = Ability(said.Abilities.ControlledBurst, "controlledBurst"),
            [FightAbility.CoveringFire] = Ability(said.Abilities.CoveringFire, "coveringFire"),
            [FightAbility.CoolingPulse] = Ability(said.Abilities.CoolingPulse, "coolingPulse"),
        },
        Opponent = Opponent(said.Opponent.Post, said.Opponent.Grades.First),
    };

    private static OpponentFigures Opponent(SaidPost post, SaidGrade first)
    {
        const string Post = "opponent.post";
        const string First = "opponent.grades.first";
        if (post.LowersBeyondMetres <= post.RaisesWithinMetres)
        {
            throw Refused(string.Create(
                CultureInfo.InvariantCulture,
                $"{Post}.lowersBeyondMetres is {post.LowersBeyondMetres}, and it is to be more than {Post}.raisesWithinMetres, which is {post.RaisesWithinMetres}"));
        }

        return new()
        {
            StandsTurns = Turns(post.StandsSeconds, $"{Post}.standsSeconds"),
            SeesDegrees = Whole(post.SeesDegrees, 1, "degrees", $"{Post}.seesDegrees"),
            LooksTurns = Turns(post.LooksSeconds, $"{Post}.looksSeconds"),
            LooksAgainTurns = Turns(post.LooksAgainSeconds, $"{Post}.looksAgainSeconds"),
            RaisesWithinCm = Centimetres(post.RaisesWithinMetres, $"{Post}.raisesWithinMetres"),
            LowersBeyondCm = Centimetres(post.LowersBeyondMetres, $"{Post}.lowersBeyondMetres"),
            KeepsWithinCm = Centimetres(post.KeepsWithinMetres, $"{Post}.keepsWithinMetres"),
            SeesLateTurns = Turns(first.SeesLateSeconds, $"{First}.seesLateSeconds"),
            WarnsTurns = Turns(first.WarnsSeconds, $"{First}.warnsSeconds"),
            WarnsAtLeastTurns = Turns(first.WarnsAtLeastSeconds, $"{First}.warnsAtLeastSeconds"),
            WarnsUntilCm = Centimetres(first.WarnsUntilMetres, $"{First}.warnsUntilMetres"),
            WaitsTurns = Turns(first.WaitsSeconds, $"{First}.waitsSeconds"),
            StandsBeforeAimTurns = Turns(first.StandsBeforeAimSeconds, $"{First}.standsBeforeAimSeconds"),
            HeavyEveryTurns = Turns(first.HeavyEverySeconds, $"{First}.heavyEverySeconds"),
            LooksForTurns = Turns(first.LooksForSeconds, $"{First}.looksForSeconds"),
            GivesUpTurns = Turns(first.GivesUpSeconds, $"{First}.givesUpSeconds"),
            QuietTurns = Turns(first.QuietSeconds, $"{First}.quietSeconds"),
            Cover = OpponentCover(first.Cover, $"{First}.cover"),
        };
    }

    private static OpponentCoverFigures OpponentCover(SaidHisCover said, string name) => new()
    {
        HurtPercent = Whole(said.HurtPercent, 1, "percent", $"{name}.hurtPercent"),
        HurtOverTurns = Turns(said.HurtOverSeconds, $"{name}.hurtOverSeconds"),
        BeyondCm = Centimetres(said.BeyondMetres, $"{name}.beyondMetres"),
        WithinCm = Centimetres(said.WithinMetres, $"{name}.withinMetres"),
        LooksBeforeTurns = Turns(said.LooksBeforeSeconds, $"{name}.looksBeforeSeconds"),
        StaysTurns = Turns(said.StaysSeconds, $"{name}.staysSeconds"),
        DrivenOutTurns = Turns(said.DrivenOutSeconds, $"{name}.drivenOutSeconds"),
        RestsTurns = Turns(said.RestsSeconds, $"{name}.restsSeconds"),
        SitsTurns = Turns(said.SitsSeconds, $"{name}.sitsSeconds"),
    };

    private static FightAbilityFigures Ability(SaidAbility said, string name)
    {
        var kind = said.Kind switch
        {
            "action" => FightKind.Action,
            "heavy" => FightKind.Heavy,
            "reply" => FightKind.Reply,
            _ => throw Refused($"{name}.kind is \"{said.Kind}\", and there are only action, heavy and reply"),
        };
        try
        {
            return new FightAbilityFigures(
                kind,
                Turns(said.AimSeconds, $"{name}.aimSeconds"),
                Tenths(said.Harm, $"{name}.harm"),
                Hundredths(said.Heat, $"{name}.heat"),
                Turns(said.RecoverySeconds, $"{name}.recoverySeconds"),
                said.GoesWhenOverheated,
                Turns(said.OnlyWalksSeconds, $"{name}.onlyWalksSeconds"),
                Turns(said.OnlyWalksRestSeconds, $"{name}.onlyWalksRestSeconds"));
        }
        catch (ArgumentOutOfRangeException e)
        {
            throw Refused($"{name}: {e.Message}", e);
        }
    }

    private static int Turns(decimal seconds, string name) => Whole(seconds, 10, "turns, ten a second", name);

    private static int Tenths(decimal points, string name) => Whole(points, 10, "tenths of a point", name);

    private static int Hundredths(decimal points, string name) => Whole(points, 100, "hundredths of a point", name);

    // One a second is a hundred hundredths in ten turns: ten a turn.
    private static int HundredthsATurn(decimal perSecond, string name) => Whole(perSecond, 10, "hundredths a turn", name);

    private static int Thousandths(decimal percent, string name) => Whole(percent, 10, "thousandths", name);

    private static int Centimetres(decimal metres, string name) => Whole(metres, 100, "centimetres", name);

    // The one way from what is said to a whole number: nothing is rounded.
    private static int Whole(decimal said, int times, string units, string name)
    {
        if (Math.Abs(said) > int.MaxValue / times)
        {
            throw Refused(string.Create(CultureInfo.InvariantCulture, $"{name} is {said}, which is far outside what it can be"));
        }

        var whole = said * times;
        return decimal.IsInteger(whole)
            ? (int)whole
            : throw Refused(string.Create(CultureInfo.InvariantCulture, $"{name} is {said}, which is no whole number of {units}"));
    }

    private static InvalidDataException Refused(string why, Exception? from = null) => new($"{Name}: {why.ReplaceLineEndings(" ")}", from);

    // The form of the file. What has a value of its own here may be left out in it, and nothing else:
    // not the harm, or a weapon without it would go, heat and do nothing.
    private sealed record Said(
        decimal PauseSeconds, decimal BetweenRepliesSeconds, decimal PressKeptSeconds, decimal SuitPoints, decimal BodyPoints, decimal HarmVariesPercent,
        SaidHeat Heat, SaidLock Lock, SaidStopped Stopped, SaidCover Cover, SaidAbilities Abilities, SaidOpponent Opponent);

    private sealed record SaidHeat(decimal CoolsPerSecond, decimal CostsFrom, decimal CostsPercentAtFull, decimal OverheatedFrom, decimal HeavyHarmPercentWhenOverheated);

    private sealed record SaidLock(
        decimal GrowsPercentPerSecond, decimal GrowsPercentPerSecondOnOneStillAndSilent, decimal ShowsSecondsAfterAShot, decimal LosesPercentPerPoint,
        decimal KeptSecondsWhileHidden);

    private sealed record SaidStopped(decimal CostsPercentOfHeat, decimal CostsPercentOfRecovery);

    private sealed record SaidCover(decimal ThinLetsPercent, decimal SolidLetsPercent, decimal NearMetres, decimal CornerMetres);

    private sealed record SaidAbilities(SaidAbility ControlledBurst, SaidAbility CoveringFire, SaidAbility CoolingPulse);

    private sealed record SaidAbility(
        string Kind, decimal Harm, decimal Heat, decimal RecoverySeconds, decimal AimSeconds = 0, bool GoesWhenOverheated = false,
        decimal OnlyWalksSeconds = 0, decimal OnlyWalksRestSeconds = 0);

    // How he keeps watch, and what sets one grade of him apart from another.
    private sealed record SaidOpponent(SaidPost Post, SaidGrades Grades);

    private sealed record SaidPost(
        decimal StandsSeconds, decimal SeesDegrees, decimal LooksSeconds, decimal LooksAgainSeconds,
        decimal RaisesWithinMetres, decimal LowersBeyondMetres, decimal KeepsWithinMetres);

    private sealed record SaidGrades(SaidGrade First);

    private sealed record SaidGrade(
        decimal SeesLateSeconds, decimal WarnsSeconds, decimal WarnsAtLeastSeconds, decimal WarnsUntilMetres, decimal WaitsSeconds,
        decimal StandsBeforeAimSeconds, decimal HeavyEverySeconds, decimal LooksForSeconds, decimal GivesUpSeconds, decimal QuietSeconds,
        SaidHisCover Cover);

    private sealed record SaidHisCover(
        decimal HurtPercent, decimal HurtOverSeconds, decimal BeyondMetres, decimal WithinMetres, decimal LooksBeforeSeconds,
        decimal StaysSeconds, decimal DrivenOutSeconds, decimal RestsSeconds, decimal SitsSeconds);
}
