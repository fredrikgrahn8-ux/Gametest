namespace Gametest.Rules.Gui;

/// <summary>
/// Which of the interface's measurings one run does: all of them, or every other one, so that two runs do them all between them and
/// each takes half as long. Every other one, and not some of the windows each: a measuring takes the longer the larger its window is.
/// </summary>
public sealed class GuiHalf
{
    private readonly int number; // 1 or 2, and 0 for all

    private GuiHalf(int number) => this.number = number;

    /// <summary>How many measurings there have been, those left to the other half too.</summary>
    public int Whole { get; private set; }

    /// <summary>How many of them were to be done here.</summary>
    public int Taken { get; private set; }

    /// <summary>Whether all is measured here.</summary>
    public bool IsWhole => number == 0;

    /// <summary>Whether what is asked once, and not of each moment in each window, is asked here.</summary>
    public bool AsksOnce => number != 2;

    /// <summary>What a half says when it is done, for <c>tools/gui-check.sh</c> to count by; null when all was measured here.</summary>
    public string? Said => IsWhole ? null : $"half {number}/2 took {Taken} of {Whole} measurings";

    /// <summary>What is asked for by <c>1/2</c> or <c>2/2</c>, or by nothing for all.</summary>
    /// <param name="asked">What was written, or null.</param>
    /// <exception cref="ArgumentException">It is neither.</exception>
    public static GuiHalf Of(string? asked) => asked switch
    {
        null => new(0),
        "1/2" => new(1),
        "2/2" => new(2),
        _ => throw new ArgumentException($"\"{asked}\" is neither 1/2 nor 2/2", nameof(asked)),
    };

    /// <summary>Whether the next measuring is to be done here. It is asked once for each, in an order that is the same in both runs.</summary>
    public bool TakesNext()
    {
        Whole++;
        var takes = IsWhole || Whole % 2 == number % 2;
        Taken += takes ? 1 : 0;
        return takes;
    }
}
