namespace Gametest.Logic.Fights;

/// <summary>
/// How a shot that did harm struck, by its throw alone: neither the lock, the heat nor what stood between counts. It is all a player
/// is told of the throw. The numbers stay for good: they will go on the wire.
/// </summary>
public enum FightHeft : byte
{
    /// <summary>It did no harm.</summary>
    None = 0,

    /// <summary>One of the lowest third of the throws: it slides off.</summary>
    Graze = 1,

    /// <summary>One of the third in the middle.</summary>
    Hit = 2,

    /// <summary>One of the highest third: it breaks something.</summary>
    Bite = 3,
}
