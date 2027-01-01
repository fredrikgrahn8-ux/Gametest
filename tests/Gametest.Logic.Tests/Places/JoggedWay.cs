namespace Gametest.Logic.Tests.Places;

/// <summary>A straight way as one jogs it, for the tests that ask the walking rule about each step of it.</summary>
internal static class JoggedWay
{
    /// <summary>How many turns a client has in a second.</summary>
    public const int ClientTurnsPerSecond = 15;

    // 5 m a second, the fastest he goes, in one of a client's turns: up to the next whole centimetre.
    private const int StepCm = (FootSpeeds.WalkCmPerSecond + ClientTurnsPerSecond - 1) / ClientTurnsPerSecond;

    /// <summary>The steps of the way from one place to another, the last as short as it has to be.</summary>
    /// <param name="from">Where it begins.</param>
    /// <param name="to">Where it ends.</param>
    public static IEnumerable<((int XCm, int ZCm) From, (int XCm, int ZCm) To)> Steps((int XCm, int ZCm) from, (int XCm, int ZCm) to)
    {
        var lengthCm = Math.Sqrt(Squared(to.XCm - from.XCm) + Squared(to.ZCm - from.ZCm));
        var was = from;
        for (var cm = StepCm; cm < lengthCm; cm += StepCm)
        {
            var next = (Along(from.XCm, to.XCm, cm), Along(from.ZCm, to.ZCm, cm));
            yield return (was, next);
            was = next;
        }

        yield return (was, to);

        int Along(int fromCm, int toCm, int cm) => fromCm + (int)Math.Round((toCm - fromCm) * (cm / lengthCm), MidpointRounding.AwayFromZero);

        static double Squared(double cm) => cm * cm;
    }
}
