namespace Gametest.Logic.Fights;

/// <summary>The kind of an ability in a fight: it says what one must wait for, and what one may do meanwhile.</summary>
public enum FightKind
{
    /// <summary>Goes the moment it is pressed, and then comes the pause.</summary>
    Action = 1,

    /// <summary>An action that takes aim first and goes when the aim is done.</summary>
    Heavy = 2,

    /// <summary>Goes the moment it is pressed, also in the pause and while one takes aim.</summary>
    Reply = 3,
}
