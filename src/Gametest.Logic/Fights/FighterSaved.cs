namespace Gametest.Logic.Fights;

/// <summary>
/// All of a <see cref="Fighter"/> that goes along to another server or into a save. Turns are the numbers of turns, never what is left
/// of a wait. His aim is among it, and goes on where he is read back. How he moves is not: it is set anew each turn. Two of them
/// are equal only when they hold the same list, not when their lists say the same.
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
/// <param name="Aims">The heavy he takes aim for, or null.</param>
/// <param name="AimsFrom">The turn in which he began to take aim; 0 when he takes none.</param>
/// <param name="GoesAt">The turn in which his aim is done; 0 when he takes none.</param>
/// <param name="OnlyWalksUntil">Before this turn he can only walk; 0 for one who was not slowed since he was last whole. It stands when it is over.</param>
/// <param name="AimsAt">The one he began his aim at; 0 when he takes none, or has let go of that one: then it begins over at the one he has marked.</param>
/// <param name="HiddenSince">The turn since which the one he has marked is hidden from him; 0 while that one is seen.</param>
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
    int Lock,
    FightAbility? Aims = null,
    uint AimsFrom = 0,
    uint GoesAt = 0,
    uint OnlyWalksUntil = 0,
    int AimsAt = 0,
    uint HiddenSince = 0);
