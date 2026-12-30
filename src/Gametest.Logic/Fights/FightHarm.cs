using static Gametest.Logic.Fights.FightFigures;

namespace Gametest.Logic.Fights;

/// <summary>
/// What a shot does, in tenths of a point. Nothing is thrown here: the same numbers always give the same. The chance in a hit is
/// <see cref="FightChance"/>, and the caller multiplies its throw into how much of the shot gets there.
/// </summary>
public static class FightHarm
{
    /// <summary>What a shot takes from the one it hits: by the lock, the heat of the one who shoots, how much of it gets there, and for a heavy whether the one hit is overheated.</summary>
    /// <param name="ability">The figures of what is fired.</param>
    /// <param name="lockNow">The lock of the one who shoots, in hundredths of a percent, 0 to 10 000.</param>
    /// <param name="shooterHeat">The heat of the one who shoots, with what this very shot heats him, in hundredths of a point, 0 to 10 000.</param>
    /// <param name="targetHeat">The heat of the one hit, in hundredths of a point, 0 to 10 000.</param>
    /// <param name="gets">How much of the shot gets there. Whatever else shall count, the throw too, is multiplied into it by the caller: there is room for a few factors in thousandths, not for many.</param>
    /// <param name="figures">The figures of the fight.</param>
    /// <exception cref="OverflowException">So many factors in <paramref name="gets"/> that the exact fraction no longer has room.</exception>
    public static int Of(FightAbilityFigures ability, int lockNow, int shooterHeat, int targetHeat, FightShare gets, FightFigures figures)
    {
        _ = Within(lockNow, 0, FightLock.Full, nameof(lockNow));
        _ = Within(shooterHeat, 0, FightHeat.Full, nameof(shooterHeat));
        _ = Within(targetHeat, 0, FightHeat.Full, nameof(targetHeat));
        var share = gets.Times(lockNow, FightLock.Full).Times(FightHeat.Worth(shooterHeat, figures));
        return share.Times(WorthOn(targetHeat, ability, figures)).Of(ability.HarmTenths);
    }

    /// <summary>What a shot is worth to one so hot: more when it is a heavy and he is overheated, and else all.</summary>
    /// <param name="targetHeat">The heat of the one hit, in hundredths of a point, 0 to 10 000.</param>
    /// <param name="ability">The figures of what is fired.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static FightShare WorthOn(int targetHeat, FightAbilityFigures ability, FightFigures figures) =>
        FightHeat.IsOver(targetHeat, figures) && ability.Kind == FightKind.Heavy ? FightShare.Whole.Times(figures.OverHarmPerMille) : FightShare.Whole;

    /// <summary>What suit and body have left after a hit: the suit takes it first, and what it cannot take goes on into the body. Neither goes below 0.</summary>
    /// <param name="suitTenths">What the suit has, in tenths of a point, 0 or more.</param>
    /// <param name="bodyTenths">What the body has, in tenths of a point, 0 or more.</param>
    /// <param name="harmTenths">What the hit does, in tenths of a point, 0 or more.</param>
    public static (int SuitTenths, int BodyTenths) Taken(int suitTenths, int bodyTenths, int harmTenths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(suitTenths);
        ArgumentOutOfRangeException.ThrowIfNegative(bodyTenths);
        ArgumentOutOfRangeException.ThrowIfNegative(harmTenths);
        var bySuit = Math.Min(suitTenths, harmTenths);
        return (suitTenths - bySuit, Math.Max(0, bodyTenths - (harmTenths - bySuit)));
    }
}
