using System.Globalization;
using Gametest.Logic.Fights;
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

    /// <summary>What the log says of an answer to a press of his, or to his aim, which has the number 0 (<see cref="Cell.WatchAnswers"/>).</summary>
    /// <param name="answer">The answer, as a window would get it.</param>
    /// <returns>The line, without whose it is.</returns>
    public static string Line(PressAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        var why = (FightRefusal)answer.Why;
        return (answer.Number, why) switch
        {
            (0, FightRefusal.None) => "his aim begins over",
            (0, _) => $"his aim comes to nothing: {why}",
            (_, FightRefusal.None) => string.Create(CultureInfo.InvariantCulture, $"press {answer.Number} goes"),
            _ => string.Create(CultureInfo.InvariantCulture, $"press {answer.Number} is refused: {why}, {answer.TurnsLeft} turns left"),
        };
    }
}

/// <summary>What a cell goes by where somebody keeps watch.</summary>
/// <param name="Round">The round he walks. He is born and stands up at its first corner, which is his first post.</param>
/// <param name="Spots">The spots that he can get behind, as he knows his place; null for one who never does.</param>
public sealed record WatchWorld(WatchRound Round, IReadOnlyList<CoverSpot>? Spots = null)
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

    /// <summary>He begins to fight somebody.</summary>
    Fights,

    /// <summary>He presses the key of an ability. What came of it is said by its answer (<see cref="Cell.WatchAnswers"/>).</summary>
    Presses,

    /// <summary>He lets one who goes from him go, with the weapon up, and fires no more.</summary>
    HoldsFire,

    /// <summary>He fights that one no more, and both stand.</summary>
    GivesUp,

    /// <summary>He fights that one no more, for one of them fell, and does not raise the weapon at it until it has been outside, begins again, or has been let be for long enough.</summary>
    Quiet,

    /// <summary>He goes to get behind something. It is said when he begins to look at the spot, and the weapon goes down.</summary>
    TakesCover,

    /// <summary>He leaves a spot, or the way to it, whatever ended it but that he got nowhere (<see cref="Stuck"/>).</summary>
    LeavesCover,

    /// <summary>He sets out to come round one who stays behind something, at a run, or a few steps with the weapon up.</summary>
    ComesRound,

    /// <summary>He gives up the way to a spot or round somebody, for he has got nowhere on it.</summary>
    Stuck,
}

/// <summary>One thing that the one who keeps watch has done.</summary>
/// <param name="Did">What.</param>
/// <param name="Whom">At whom, by the player's number; 0 for what is at nobody.</param>
/// <param name="Ability">What he pressed; null for all else.</param>
/// <param name="Number">His own number of the press, by which its answer is known; 0 for all else.</param>
/// <param name="At">The name of the spot; null for what is at none.</param>
public readonly record struct WatchSaid(WatchDid Did, int Whom, FightAbility? Ability = null, byte Number = 0, string? At = null)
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
        WatchDid.Fights => string.Create(CultureInfo.InvariantCulture, $"fights player {Whom}"),
        WatchDid.Presses => string.Create(CultureInfo.InvariantCulture, $"press {Number}, {Ability} at player {Whom}"),
        WatchDid.HoldsFire => string.Create(CultureInfo.InvariantCulture, $"holds his fire at player {Whom}, who goes"),
        WatchDid.GivesUp => string.Create(CultureInfo.InvariantCulture, $"gives up player {Whom}"),
        WatchDid.Quiet => string.Create(CultureInfo.InvariantCulture, $"lets player {Whom} be, for one of them fell"),
        WatchDid.TakesCover => $"takes cover at {At}",
        WatchDid.LeavesCover => $"leaves cover at {At}",
        WatchDid.ComesRound => string.Create(CultureInfo.InvariantCulture, $"comes round player {Whom}, who stays behind something"),
        WatchDid.Stuck => At is null ? "gets nowhere, and gives it up" : $"gets nowhere on the way to {At}",
        _ => string.Create(CultureInfo.InvariantCulture, $"{Did}, player {Whom}"),
    };
}
