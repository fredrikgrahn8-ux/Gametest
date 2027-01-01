using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;

namespace Gametest.Logic.Fights;

/// <summary>
/// Every figure of a fight, in whole numbers: time in turns (ten a second), suit, body and harm in tenths of a point, heat in
/// hundredths of a point and lock in hundredths of a percent (both 0 to 10 000), shares in thousandths. The rules are handed it
/// and hold no figure of their own. A figure outside its limits is refused by its name.
/// </summary>
public sealed record FightFigures
{
    /// <summary>The longest any count of turns may be: an hour.</summary>
    internal const int MostTurns = 36_000;

    /// <summary>The most tenths of a point a suit, a body or a hit may have.</summary>
    public const int MostTenths = 100_000;

    /// <summary>All of a heat or a lock: 100, in hundredths.</summary>
    internal const int FullHundredths = 10_000;

    /// <summary>The pause after an action before the next one goes, in turns, 1 to 36 000.</summary>
    public required int PauseTurns { get; init => field = Within(value, 1, MostTurns); }

    /// <summary>How long after a reply the next one goes, in turns, 1 to 36 000.</summary>
    public required int BetweenRepliesTurns { get; init => field = Within(value, 1, MostTurns); }

    /// <summary>How long a press that comes too early may be kept until it goes, in turns, 0 to 50. The rules themselves keep none: the caller does.</summary>
    public required int PressKeptTurns { get; init => field = Within(value, 0, 50); }

    /// <summary>What a whole suit takes, in tenths of a point, 0 to 100 000.</summary>
    public required int SuitTenths { get; init => field = Within(value, 0, MostTenths); }

    /// <summary>What a whole body takes, in tenths of a point, 1 to 100 000.</summary>
    public required int BodyTenths { get; init => field = Within(value, 1, MostTenths); }

    /// <summary>How much more or less a hit may do by chance, in thousandths of an ordinary one, 0 to 1000.</summary>
    public required int HarmVariesPerMille { get; init => field = Within(value, 0, 1000); }

    /// <summary>How much a suit cools in a turn, in hundredths of a point, 0 to 10 000.</summary>
    public required int HeatCools { get; init => field = Within(value, 0, FullHundredths); }

    /// <summary>The heat above which one's own hits are worth less, in hundredths of a point, 0 to 9 999.</summary>
    public required int HeatCostsFrom { get; init => field = Within(value, 0, FullHundredths - 1); }

    /// <summary>How much less one's own hits are worth at full heat, in thousandths, 0 to 1000.</summary>
    public required int HeatCostsPerMille { get; init => field = Within(value, 0, 1000); }

    /// <summary>The heat from which one is overheated, in hundredths of a point, 1 to 10 000.</summary>
    public required int HeatOverFrom { get; init => field = Within(value, 1, FullHundredths); }

    /// <summary>What a heavy hit on one overheated is worth, in thousandths of an ordinary one, 0 to 10 000.</summary>
    public required int OverHarmPerMille { get; init => field = Within(value, 0, 10_000); }

    /// <summary>How much a lock grows in a turn on one who shows, in hundredths of a percent, 1 to 10 000.</summary>
    public required int LockGrows { get; init => field = Within(value, 1, FullHundredths); }

    /// <summary>How much a lock grows in a turn on one who neither moves nor has fired lately, in hundredths of a percent, 0 to 10 000.</summary>
    public required int LockGrowsSlow { get; init => field = Within(value, 0, FullHundredths); }

    /// <summary>How long a shot shows the one who fired it, in turns, 0 to 36 000.</summary>
    public required int ShowsTurns { get; init => field = Within(value, 0, MostTurns); }

    /// <summary>How much of one's own lock is lost for each tenth of a point one is hit, in hundredths of a percent, 0 to 10 000.</summary>
    public required int LockLostPerTenth { get; init => field = Within(value, 0, FullHundredths); }

    /// <summary>How much of its heat a heavy that came to nothing costs, in thousandths, 0 to 1000.</summary>
    public required int StoppedHeatPerMille { get; init => field = Within(value, 0, 1000); }

    /// <summary>How much of its recovery a heavy that came to nothing costs, in thousandths, 0 to 1000.</summary>
    public required int StoppedRecoveryPerMille { get; init => field = Within(value, 0, 1000); }

    /// <summary>For how long a lock on one who is hidden stands still before it is lost, in turns, 0 to 600.</summary>
    public required int LockKeptTurns { get; init => field = Within(value, 0, 600); }

    /// <summary>How much of a shot gets to one who has something thin in front of him, in thousandths, 0 to 1000.</summary>
    public required int ThinLets { get; init => field = Within(value, 0, 1000); }

    /// <summary>How much of a shot gets to one who has something solid in front of him, in thousandths, 0 to 1000.</summary>
    public required int SolidLets { get; init => field = Within(value, 0, 1000); }

    /// <summary>How close to a thing one has cover of it: 0 to 500 cm from it, and 0 to 200 cm to the side past its corner.</summary>
    public required CoverReach Reach
    {
        get;
        init => field = new(Within(value.NearCm, 0, 500, nameof(CoverReach.NearCm)), Within(value.CornerCm, 0, 200, nameof(CoverReach.CornerCm)));
    }

    /// <summary>The figures of each ability: every ability there is, and no other. What is handed in is copied.</summary>
    public required IReadOnlyDictionary<FightAbility, FightAbilityFigures> Abilities { get; init => field = Whole(value); }

    /// <summary>The figures of the one who keeps watch and fights where one practises; null where nobody has said any. The fight itself never asks.</summary>
    public OpponentFigures? Opponent { get; init; }

    /// <summary>The figures of an ability, or null for a number nobody knows.</summary>
    /// <param name="ability">The ability.</param>
    public FightAbilityFigures? Of(FightAbility ability) => Abilities.GetValueOrDefault(ability);

    /// <summary>How much of a shot gets to one who is covered so, in thousandths of an uncovered one: nothing to one who is hidden.</summary>
    /// <param name="by">How he is covered against the one who fires.</param>
    public int Lets(Covered by) => by switch
    {
        Covered.Open => 1000,
        Covered.Thin => ThinLets,
        Covered.Solid => SolidLets,
        Covered.Hidden => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(by), by, "nobody is covered so"),
    };

    /// <summary>The value, if it is within its limits.</summary>
    /// <exception cref="ArgumentOutOfRangeException">It is not; the exception names the property that asks.</exception>
    internal static int Within(int value, int least, int most, [CallerMemberName] string name = "") => value >= least && value <= most
        ? value
        : throw new ArgumentOutOfRangeException(name, value, $"{name} is {least} to {most}");

    private static FrozenDictionary<FightAbility, FightAbilityFigures> Whole(IReadOnlyDictionary<FightAbility, FightAbilityFigures> given, [CallerMemberName] string name = "")
    {
        ArgumentNullException.ThrowIfNull(given, name);
        foreach (var ability in Enum.GetValues<FightAbility>())
        {
            if (given.GetValueOrDefault(ability) is null)
            {
                throw new ArgumentException($"{ability} has no figures", name);
            }
        }

        foreach (var ability in given.Keys)
        {
            if (!Enum.IsDefined(ability))
            {
                throw new ArgumentException($"there is no ability {ability}", name);
            }
        }

        return given.ToFrozenDictionary();
    }
}
