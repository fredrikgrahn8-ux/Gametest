namespace Gametest.Logic.Fights;

/// <summary>What kind of thing happened in a fight. The numbers stay for good: they will go on the wire.</summary>
public enum FightEventKind
{
    /// <summary>A press that went at once, or a heavy when its aim was done: whom it was fired at and its harm tell what it did.</summary>
    Went = 1,

    /// <summary>He takes aim.</summary>
    Began = 2,

    /// <summary>A step broke his aim.</summary>
    Broke = 3,

    /// <summary>His aim was done and nothing got there.</summary>
    Stopped = 4,

    /// <summary>A press did not go.</summary>
    Refused = 5,

    /// <summary>He fell: he has no body left.</summary>
    Fell = 6,

    /// <summary>He takes aim, and has marked another than the one he began it at: it begins over, at that one.</summary>
    BeganOver = 7,
}

/// <summary>
/// One thing that happened in a fight. Who and Number together are one event for ever: his count goes with him from server to
/// server, so a thing told twice is known for the same.
/// </summary>
/// <param name="Turn">The turn it happened in.</param>
/// <param name="Who">The number of the one it is about: the one who pressed, or the one who fell.</param>
/// <param name="Number">Which of his events it is: his first is 1, and none is left out.</param>
/// <param name="Kind">What happened.</param>
/// <param name="Ability">The ability it is about, or null for a fall. In a refusal it may be a number nobody knows.</param>
/// <param name="At">Whom it was fired at, when something with harm went, and at whom an aim began over; else null.</param>
/// <param name="HarmTenths">What the shot was worth, in tenths of a point, also when he had less left. It is the server's and never goes to a player, who could reckon the throw of <see cref="FightChance"/> back from it: he is told what the suit has left, and the heft.</param>
/// <param name="Until">When he takes aim, or begins it over: the turn in which the shot goes.</param>
/// <param name="Why">Why a press did not go.</param>
/// <param name="Heft">Whether a shot that did harm was a graze, a hit or a bite.</param>
public readonly record struct FightEvent(
    uint Turn,
    int Who,
    uint Number,
    FightEventKind Kind,
    FightAbility? Ability = null,
    int? At = null,
    int HarmTenths = 0,
    uint Until = 0,
    FightRefusal Why = FightRefusal.None,
    FightHeft Heft = FightHeft.None);
