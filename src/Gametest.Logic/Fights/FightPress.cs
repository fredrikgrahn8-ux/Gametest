namespace Gametest.Logic.Fights;

/// <summary>One press in a turn. It goes at the one the presser has marked when the shot goes.</summary>
/// <param name="Who">The number of the one who presses.</param>
/// <param name="Ability">What he presses. It may be a number nobody knows: the turn refuses it.</param>
public readonly record struct FightPress(int Who, FightAbility Ability);
