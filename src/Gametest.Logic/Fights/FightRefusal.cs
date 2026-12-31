namespace Gametest.Logic.Fights;

/// <summary>
/// Why a press does not go, or why an aim came to nothing. The numbers stay for good: they go on the wire. Those up to <see cref="Recovers"/>
/// stand in the order a fighter is asked (<see cref="Fighter.MayPress"/>), and the first that holds is the answer. <see cref="HandsBusy"/>
/// and <see cref="Moves"/> came later: only the cell knows of them. The hands are said before all else but <see cref="NoSuchAbility"/> and
/// <see cref="Down"/>, and that he moves instead of <see cref="Runs"/>, <see cref="Pause"/> and <see cref="Recovers"/>, for a heavy. Before
/// the fighter or the hands are asked at all, the cell answers <see cref="Pause"/> to one who has just come back, and
/// <see cref="NobodyMarked"/> in town.
/// </summary>
public enum FightRefusal
{
    /// <summary>It goes.</summary>
    None = 0,

    /// <summary>There is no ability with that number.</summary>
    NoSuchAbility = 1,

    /// <summary>He is down.</summary>
    Down = 2,

    /// <summary>His suit is overheated, and this reply does not go then. The weapon always goes.</summary>
    Overheated = 3,

    /// <summary>He takes aim. Only a reply goes meanwhile.</summary>
    Aims = 4,

    /// <summary>He runs. Only a reply goes at a run.</summary>
    Runs = 5,

    /// <summary>He has nobody marked to fire at. A reply needs nobody.</summary>
    NobodyMarked = 6,

    /// <summary>Too soon after his last action, or for a reply after his last reply.</summary>
    Pause = 7,

    /// <summary>The ability is not ready again.</summary>
    Recovers = 8,

    /// <summary>His hands are at work, or in something he has open. Nothing is fired from them, and an aim is let go of.</summary>
    HandsBusy = 9,

    /// <summary>He moves, and nobody takes aim while he does. It is the server's to say, not <see cref="Fighter.MayPress"/>'s.</summary>
    Moves = 10,

    /// <summary>His own step broke his aim. It is said of an aim and never of a press.</summary>
    Broke = 11,

    /// <summary>His aim was done and nothing could get there. It is said of an aim and never of a press.</summary>
    Stopped = 12,
}
