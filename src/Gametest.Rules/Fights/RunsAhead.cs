using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>
/// Which way the others are told that somebody faces in a world with a fight: whoever runs faces the way he runs, since nobody runs backward
/// (<see cref="BackwardWay"/>). At a jog and slower he may go backward, with his front to the one he fires at. It is for the others alone:
/// his own state stays as he sent it.
/// </summary>
public static class RunsAhead
{
    // Whoever is faster runs.
    private static readonly int FastestJogCmPerSecond = StepCheck.LimitFor(FootSpeeds.WalkCmPerSecond);

    /// <summary>
    /// The heading that the others are told, from the last two states he sent. The way he went is the whole step's, and his view may have turned
    /// during it: so it is backward only if it is so both of where he faced before the step and of where he faces after it.
    /// </summary>
    /// <param name="from">The state before.</param>
    /// <param name="to">The state he is in.</param>
    /// <param name="clientTurns">The client turns between them.</param>
    /// <returns>In hundredths of a degree, the way he went if he ran and it is backward of both his headings, and else his own heading.</returns>
    public static int Heading(State from, State to, uint clientTurns)
    {
        if (clientTurns == 0 || Cell.SpeedCmPerSecond(from, to, clientTurns) <= FastestJogCmPerSecond)
        {
            return to.HeadingCentiDegrees;
        }

        // Heading h faces (sin h, -cos h) on the ground.
        var way = Math.Atan2((double)to.XCm - from.XCm, (double)from.ZCm - to.ZCm) * 180 / Math.PI;
        return IsBackwardOf(from, way) && IsBackwardOf(to, way)
            ? Rules.Heading.Normalise((int)Math.Round(way * 100))
            : to.HeadingCentiDegrees;
    }

    private static bool IsBackwardOf(State state, double way) => BackwardWay.Is(way - (state.HeadingCentiDegrees / 100.0), was: false);
}
