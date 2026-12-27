using static Gametest.Logic.Fights.FightFigures;

namespace Gametest.Logic.Fights;

/// <summary>The figures of one ability in a fight. A figure outside its limits is refused by its name, also in a copy.</summary>
/// <param name="Kind">What kind of ability it is. A copy keeps its kind, since the limits of the others go by it.</param>
/// <param name="AimTurns">How long it takes aim, in turns: a heavy 1 to 36 000, the others 0.</param>
/// <param name="HarmTenths">What it takes from the one it hits, in tenths of a point, 0 to 100 000.</param>
/// <param name="Heat">How much it heats one's own suit, in hundredths of a point, 0 to 10 000; a reply may cool it, down to -10 000.</param>
/// <param name="RecoveryTurns">How long until it is ready again, in turns from the press, 0 to 36 000.</param>
/// <param name="GoesWhenOver">Whether a reply goes also when one is overheated. For the others false: an action and a heavy always do.</param>
public sealed record FightAbilityFigures(FightKind Kind, int AimTurns, int HarmTenths, int Heat, int RecoveryTurns, bool GoesWhenOver)
{
    /// <summary>What kind of ability it is.</summary>
    public FightKind Kind { get; } = Enum.IsDefined(Kind)
        ? Kind
        : throw new ArgumentOutOfRangeException(nameof(Kind), Kind, "no such kind of ability");

    /// <summary>How long it takes aim, in turns: a heavy at least 1, the others 0.</summary>
    public int AimTurns { get; init => field = Aim(value, Kind); } = Aim(AimTurns, Kind);

    /// <summary>What it takes from the one it hits, in tenths of a point.</summary>
    public int HarmTenths { get; init => field = Within(value, 0, MostTenths); } = Within(HarmTenths, 0, MostTenths, nameof(HarmTenths));

    /// <summary>How much it heats one's own suit, in hundredths of a point; below 0 it cools it, as only a reply may.</summary>
    public int Heat { get; init => field = Within(value, LeastHeat(Kind), FullHundredths); } = Within(Heat, LeastHeat(Kind), FullHundredths, nameof(Heat));

    /// <summary>How long until it is ready again, in turns from the press.</summary>
    public int RecoveryTurns { get; init => field = Within(value, 0, MostTurns); } = Within(RecoveryTurns, 0, MostTurns, nameof(RecoveryTurns));

    /// <summary>Whether a reply goes also when one is overheated; for the others false.</summary>
    public bool GoesWhenOver { get; init => field = Over(value, Kind); } = Over(GoesWhenOver, Kind);

    private static int Aim(int turns, FightKind kind, string name = nameof(AimTurns)) => kind == FightKind.Heavy
        ? Within(turns, 1, MostTurns, name)
        : turns == 0 ? 0 : throw new ArgumentOutOfRangeException(name, turns, "only a heavy takes aim");

    private static bool Over(bool goes, FightKind kind, string name = nameof(GoesWhenOver)) => !goes || kind == FightKind.Reply
        ? goes
        : throw new ArgumentOutOfRangeException(name, goes, "only a reply is said to go when overheated; the others always do");

    private static int LeastHeat(FightKind kind) => kind == FightKind.Reply ? -FullHundredths : 0;
}
