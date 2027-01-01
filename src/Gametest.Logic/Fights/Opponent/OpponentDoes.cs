namespace Gametest.Logic.Fights.Opponent;

/// <summary>How the opponent goes along his round.</summary>
public enum OpponentGoes
{
    /// <summary>He stands where he is.</summary>
    Stands,

    /// <summary>The calm walk.</summary>
    Strolls,

    /// <summary>The jog.</summary>
    Jogs,
}

/// <summary>What the opponent wants to do in a turn. Whether it comes about is for the rules to say, as for anybody.</summary>
/// <param name="Goes">How he goes along the round, from <see cref="OpponentMemory.Spot"/>.</param>
/// <param name="Back">Whether he goes the other way round.</param>
/// <param name="HeadingCentiDegrees">Which way he wants to face, in hundredths of a degree, above -18 000 to 18 000. How fast he turns there is not said.</param>
/// <param name="Marks">Whom he wants marked, 0 for nobody. It is said anew in each turn.</param>
/// <param name="Presses">The ability he presses the key of, null for none.</param>
public readonly record struct OpponentDoes(OpponentGoes Goes, bool Back, int HeadingCentiDegrees, int Marks, FightAbility? Presses = null);
