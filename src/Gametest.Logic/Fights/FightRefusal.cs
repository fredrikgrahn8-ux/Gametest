namespace Gametest.Logic.Fights;

/// <summary>
/// Why a press does not go. The numbers stay for good: they go on the wire. Those up to <see cref="Recovers"/> stand in the order a
/// fighter is asked (<see cref="Fighter.MayPress"/>), and the first that holds is the answer. <see cref="HandsBusy"/> came later: only
/// the cell knows of it, and it is said before all of them but <see cref="NoSuchAbility"/> and <see cref="Down"/>. Before the fighter or the
/// hands are asked at all, the cell answers <see cref="Pause"/> to one who has just come back, and <see cref="NobodyMarked"/> in town.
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

    /// <summary>His hands are at work, or in something he has open. Nothing is fired from them.</summary>
    HandsBusy = 9,
}
