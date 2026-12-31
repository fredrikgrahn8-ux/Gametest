using Gametest.Rules.Protocol;

namespace Gametest.Rules.Solids;

/// <summary>
/// Which places are hidden from each other, for as long as one tick: each two of those who stand near each other are asked about up to
/// four times in one, and that costs. It is kept by the two places and not by who stands there, so that whoever moves is judged anew.
/// </summary>
internal sealed class HiddenPairs
{
    private readonly Dictionary<(int XCm, int ZCm, int OtherXCm, int OtherZCm), bool> isHidden = [];

    /// <summary>How many times a line has been reckoned since the last <see cref="Forget"/>: once for each two places, however often they are asked about.</summary>
    public int Reckoned { get; private set; }

    /// <summary>Whether two places are hidden from each other: as it was found, or reckoned now.</summary>
    /// <param name="one">The one place.</param>
    /// <param name="other">The other. It is the same line from both.</param>
    /// <param name="reckon">Reckons it for two places.</param>
    public bool Ask(State one, State other, Func<State, State, bool> reckon)
    {
        var isFirst = (one.XCm, one.ZCm).CompareTo((other.XCm, other.ZCm)) <= 0;
        var line = isFirst ? (one.XCm, one.ZCm, other.XCm, other.ZCm) : (other.XCm, other.ZCm, one.XCm, one.ZCm);
        if (!isHidden.TryGetValue(line, out var found))
        {
            found = reckon(one, other);
            Reckoned++;
            isHidden[line] = found;
        }

        return found;
    }

    /// <summary>Lets go of all of it.</summary>
    public void Forget()
    {
        isHidden.Clear();
        Reckoned = 0;
    }
}
