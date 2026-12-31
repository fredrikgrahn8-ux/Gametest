namespace Gametest.Logic.Fights;

/// <summary>How it stands between one who has marked and the one he has marked: what becomes of the lock.</summary>
public enum FightSight
{
    /// <summary>The marked one is gone, and the lock is lost.</summary>
    Gone = 0,

    /// <summary>The marked one is hidden: the lock is kept as it is for a while, and is then lost (<see cref="FightLock.Hidden"/>).</summary>
    Still = 1,

    /// <summary>The lock grows.</summary>
    Clear = 2,
}
