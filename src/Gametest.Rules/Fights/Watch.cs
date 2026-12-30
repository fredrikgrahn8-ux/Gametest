using Gametest.Logic.Fights.Opponent;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>
/// The one who keeps watch where one practises: a member of a cell like any other, but for that no window steers him. These two numbers
/// are his in every world that has him, so that nothing else has to be told of him.
/// </summary>
public static class Watch
{
    /// <summary>His player number. Players are counted up from 1, and he is in no save and no ledger, so that nobody's begins above his.</summary>
    public const int Id = int.MaxValue;

    /// <summary>The number of his place in the preset, by which others tell who he is. No player's place has it (<see cref="World.Join"/>).</summary>
    public const byte Place = byte.MaxValue;
}

/// <summary>What a cell goes by where somebody keeps watch.</summary>
/// <param name="Round">The round he walks. He is born and stands up at its first corner, which is his first post.</param>
public sealed record WatchWorld(WatchRound Round)
{
    /// <summary>His first post, and which way he looks there: away from what the round goes round.</summary>
    public State FirstPost
    {
        get
        {
            var (xCm, zCm) = Round.Corners[0];
            var turn = Math.Atan2((double)xCm - Round.MiddleXCm, (double)Round.MiddleZCm - zCm) * 18_000 / Math.PI;
            return new(xCm, zCm, (short)Math.Round(turn));
        }
    }
}
