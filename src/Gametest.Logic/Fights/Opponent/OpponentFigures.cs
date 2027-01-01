using static Gametest.Logic.Fights.FightFigures;

namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// Every figure of the opponent's mind, in whole numbers: time in turns (ten a second), ways in centimetres and angles in degrees. They
/// say what he does, and never what he can: harm, suit, heat, pause and lock are those of <see cref="FightFigures"/>, as for anybody. A
/// figure outside its limits is refused by its name.
/// </summary>
public sealed record OpponentFigures
{
    /// <summary>The farthest any of his ways may be, in centimetres: a kilometre.</summary>
    private const int MostCm = 100_000;

    /// <summary>How long he stands at each post, in turns, 0 to 36 000.</summary>
    public required int StandsTurns { get; init => field = Within(value, 0, MostTurns); }

    /// <summary>How wide he sees, half of it to each side of where he faces, in degrees, 1 to 360.</summary>
    public required int SeesDegrees { get; init => field = Within(value, 1, 360); }

    /// <summary>How long he looks at what he has noticed, in turns, 1 to 36 000.</summary>
    public required int LooksTurns { get; init => field = Within(value, 1, MostTurns); }

    /// <summary>How long he must not have noticed somebody to look at that one anew, or not have looked at one whom he hears, in turns, 1 to 36 000.</summary>
    public required int LooksAgainTurns { get; init => field = Within(value, 1, MostTurns); }

    /// <summary>How near him one is whom he marks, in centimetres, 1 to 100 000.</summary>
    public required int RaisesWithinCm { get; init => field = Within(value, 1, MostCm); }

    /// <summary>How far from him one is whom he lets go of, in centimetres, 1 to 100 000: farther off than he marks, or he would do both by turns.</summary>
    public required int LowersBeyondCm { get; init => field = Within(value, 1, MostCm); }

    /// <summary>How near the middle of his round one is whom he marks, in centimetres, 1 to 100 000.</summary>
    public required int KeepsWithinCm { get; init => field = Within(value, 1, MostCm); }

    /// <summary>How long ago what he sees was true, in turns, 0 to 100. The mind itself is late with nothing: what it is handed is old.</summary>
    public required int SeesLateTurns { get; init => field = Within(value, 0, 100); }

    /// <summary>How long in all one may be inside what he keeps, under the raised weapon and without going from him, before he fights, in turns, 0 to 36 000.</summary>
    public required int WarnsTurns { get; init => field = Within(value, 0, MostTurns); }

    /// <summary>How long he warns at least, also one who comes close, in turns, 0 to 36 000.</summary>
    public required int WarnsAtLeastTurns { get; init => field = Within(value, 0, MostTurns); }

    /// <summary>How near one is who has only the shortest warning (<see cref="WarnsAtLeastTurns"/>), in centimetres, 1 to 100 000.</summary>
    public required int WarnsUntilCm { get; init => field = Within(value, 1, MostCm); }

    /// <summary>How long he waits with his next press from when the rules let him press, in turns, 0 to 36 000.</summary>
    public required int WaitsTurns { get; init => field = Within(value, 0, MostTurns); }

    /// <summary>How long he stands still before he presses his heavy shot, in turns, 0 to 36 000.</summary>
    public required int StandsBeforeAimTurns { get; init => field = Within(value, 0, MostTurns); }

    /// <summary>How long it is at least from one of his heavy shots to the next, in turns from press to press, 0 to 36 000.</summary>
    public required int HeavyEveryTurns { get; init => field = Within(value, 0, MostTurns); }

    /// <summary>How long he has not seen the one he fights when he goes to find that one, in turns, 1 to 36 000.</summary>
    public required int LooksForTurns { get; init => field = Within(value, 1, MostTurns); }

    /// <summary>How long he has not seen the one he fights when he gives up, in turns, 1 to 36 000.</summary>
    public required int GivesUpTurns { get; init => field = Within(value, 1, MostTurns); }

    /// <summary>How long after one of the two has fallen he lets the other be, when nothing has ended it sooner, in turns, 1 to 36 000.</summary>
    public required int QuietTurns { get; init => field = Within(value, 1, MostTurns); }

    /// <summary>How he gets behind something; null for one who never does.</summary>
    public OpponentCoverFigures? Cover { get; init; }
}

/// <summary>The figures of how the opponent gets behind something. In the same units as <see cref="OpponentFigures"/>, and refused in the same way.</summary>
public sealed record OpponentCoverFigures
{
    /// <summary>How much of a whole suit he has to have lost to get behind something, in percent, 1 to 100.</summary>
    public required int HurtPercent { get; init => field = Within(value, 1, 100); }

    /// <summary>In how long a time he has to have lost it, in turns, 10 to 300.</summary>
    public required int HurtOverTurns { get; init => field = Within(value, 10, 300); }

    /// <summary>How far off the other is, and more, for him to do so, in centimetres, 0 to 10 000: close up he stays and fights.</summary>
    public required int BeyondCm { get; init => field = Within(value, 0, 10_000); }

    /// <summary>How far off a spot is at most, in centimetres, 100 to 5 000.</summary>
    public required int WithinCm { get; init => field = Within(value, 100, 5_000); }

    /// <summary>How long he looks there before he sets out, in turns, 0 to 50.</summary>
    public required int LooksBeforeTurns { get; init => field = Within(value, 0, 50); }

    /// <summary>How long he stands at a spot at most, in turns, 10 to 1 200.</summary>
    public required int StaysTurns { get; init => field = Within(value, 10, 1_200); }

    /// <summary>How long he has the weapon down when somebody has come round and driven him out, in turns, 0 to 300.</summary>
    public required int DrivenOutTurns { get; init => field = Within(value, 0, 300); }

    /// <summary>How long it is at least from when he has left a spot until he goes for one again, in turns, 0 to 1 200.</summary>
    public required int RestsTurns { get; init => field = Within(value, 0, 1_200); }

    /// <summary>How long the other has stayed in one place behind something when he comes round that one, in turns, 10 to 6 000.</summary>
    public required int SitsTurns { get; init => field = Within(value, 10, 6_000); }
}
