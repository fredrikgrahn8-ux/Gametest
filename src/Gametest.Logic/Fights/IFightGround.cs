namespace Gametest.Logic.Fights;

/// <summary>
/// What the ground and everything outside these rules say of two people. Asked at most once for each lock and once for each
/// shot in a turn. It changes nobody.
/// </summary>
public interface IFightGround
{
    /// <summary>How the lock from the one on the other fares now.</summary>
    /// <param name="from">The number of the one who has marked.</param>
    /// <param name="at">The number of the one he has marked.</param>
    FightSight Sight(int from, int at);

    /// <summary>How many thousandths of a shot get there, 0 to 1000; 0 is nothing, whatever the reason.</summary>
    /// <param name="from">The number of the one who shoots.</param>
    /// <param name="at">The number of the one he shoots at.</param>
    int GetsThere(int from, int at);
}
