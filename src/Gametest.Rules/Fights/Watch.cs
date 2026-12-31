using System.Globalization;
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

/// <summary>What the one who keeps watch has done, for the log (<see cref="Cell.WatchToLog"/>).</summary>
public enum WatchDid
{
    /// <summary>He was born here.</summary>
    Born,

    /// <summary>He was let go, for he is another server's.</summary>
    LetGo,

    /// <summary>He stops and looks at somebody.</summary>
    Looks,

    /// <summary>He has somebody marked, and so the weapon goes up at that one.</summary>
    Raises,

    /// <summary>That one is no longer marked: he let go, or the rules did.</summary>
    Lowers,

    /// <summary>He has come to a post of his round.</summary>
    AtPost,

    /// <summary>What he sent of where he goes was refused, and he stands where he stood. It is said once until something of his is taken again.</summary>
    Refused,
}

/// <summary>One thing that the one who keeps watch has done.</summary>
/// <param name="Did">What.</param>
/// <param name="Whom">At whom, by the player's number; 0 for what is at nobody.</param>
public readonly record struct WatchSaid(WatchDid Did, int Whom)
{
    /// <summary>What the log says of it. A thing that has no line here is said by its name: a word that is missing stops no server.</summary>
    /// <returns>The line, without whose it is.</returns>
    public string Line() => Did switch
    {
        WatchDid.Born => "born",
        WatchDid.LetGo => "let go",
        WatchDid.Looks => string.Create(CultureInfo.InvariantCulture, $"looks at player {Whom}"),
        WatchDid.Raises => string.Create(CultureInfo.InvariantCulture, $"raises the weapon at player {Whom}"),
        WatchDid.Lowers => string.Create(CultureInfo.InvariantCulture, $"lowers the weapon, from player {Whom}"),
        WatchDid.AtPost => "comes to a post",
        WatchDid.Refused => "a step of his is refused",
        _ => string.Create(CultureInfo.InvariantCulture, $"{Did}, player {Whom}"),
    };
}
