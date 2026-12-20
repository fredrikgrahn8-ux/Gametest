namespace Gametest.Logic.Work;

/// <summary>What kind of disturbance breaks into a step. The values are fixed.</summary>
public enum DisturbanceKind : byte
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>The lock's countdown to an alarm.</summary>
    LockCountdown = 1,

    /// <summary>The casing binds on the cut.</summary>
    CasingBinds = 2,
}

/// <summary>Where a member stands to a disturbance in the step being worked.</summary>
public enum DisturbancePhase : byte
{
    /// <summary>Not begun, or not there.</summary>
    Ahead = 0,

    /// <summary>Counting down.</summary>
    Counting = 1,

    /// <summary>Answered with the right ability.</summary>
    Answered = 2,

    /// <summary>Counted to the end unanswered.</summary>
    WentOff = 3,
}

/// <summary>What a look at a disturbance changed.</summary>
public enum DisturbanceChange : byte
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>The countdown began.</summary>
    Came = 1,

    /// <summary>The countdown ended without going off: the work went quiet or turned to a way without it.</summary>
    Gone = 2,

    /// <summary>The countdown ran out.</summary>
    WentOff = 3,
}
