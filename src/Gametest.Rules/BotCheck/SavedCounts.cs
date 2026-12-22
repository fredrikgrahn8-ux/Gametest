namespace Gametest.Rules.BotCheck;

/// <summary>
/// What the saving service holds when the bot check ends: the players with a saved state, and the cell servers that
/// saved them.
/// </summary>
public sealed record SavedCounts(int Players, int Servers);
