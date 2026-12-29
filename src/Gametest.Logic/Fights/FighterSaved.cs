namespace Gametest.Logic.Fights;

/// <summary>
/// All of a <see cref="Fighter"/> that goes along to another server or into a save. Turns are the numbers of turns, never what is left
/// of a wait. An aim is not among it: whoever takes aim when he is saved has let go of it when he is read back. How he moves is not
/// either: it is set anew each turn. Two of them are equal only when they hold the same list, not when their lists say the same.
/// </summary>
/// <param name="SuitTenths">What his suit has left, in tenths of a point.</param>
/// <param name="BodyTenths">What his body has left, in tenths of a point.</param>
/// <param name="Heat">The heat of his suit, in hundredths of a point.</param>
/// <param name="Reckoned">The turn his heat and his lock are reckoned to.</param>
/// <param name="ActsFrom">The turn from which an action goes again.</param>
/// <param name="RepliesFrom">The turn from which a reply goes again.</param>
/// <param name="ShowsUntil">A shot shows him before this turn.</param>
/// <param name="Told">The number of the last event he has caused.</param>
/// <param name="ReadyFrom">The turn from which each ability is ready, in the order of their numbers: the first is ability 1.</param>
/// <param name="Marked">The one he has marked, or 0 for nobody.</param>
/// <param name="Lock">His lock on that one, in hundredths of a percent.</param>
public sealed record FighterSaved(
    int SuitTenths,
    int BodyTenths,
    int Heat,
    uint Reckoned,
    uint ActsFrom,
    uint RepliesFrom,
    uint ShowsUntil,
    uint Told,
    IReadOnlyList<uint> ReadyFrom,
    int Marked,
    int Lock);
