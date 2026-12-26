using System.Globalization;

namespace Gametest.Rules;

/// <summary>What the two windows of a test match say to each other about coming along.</summary>
public enum ComradeWord
{
    /// <summary>Come along.</summary>
    Come = 1,

    /// <summary>Stay there.</summary>
    Stay,

    /// <summary>I am here: x and z in centimetres, and the pace.</summary>
    Here,

    /// <summary>I come along: metres behind.</summary>
    Coming,

    /// <summary>I no longer come along, or do not: why.</summary>
    Ended,

    /// <summary>
    /// My distress signal: how it is with me now, a <see cref="Protocol.DistressState"/>, and when I am up what that is, a
    /// <see cref="UpIs"/>; and never where.
    /// </summary>
    Distress,
}

/// <summary>Why the other window's player does not come along any more.</summary>
public enum ComradeEnd
{
    /// <summary>It was told to stay.</summary>
    Told = 1,

    /// <summary>Its own window has the controls.</summary>
    ControlsTaken,

    /// <summary>It works.</summary>
    Works,

    /// <summary>It is downed.</summary>
    Downed,

    /// <summary>It cannot get any nearer.</summary>
    CannotReach,

    /// <summary>It does not stand in the world yet, or has lost it.</summary>
    NotReady,

    /// <summary>Nothing has been heard from the other window for a while.</summary>
    Silent,
}

/// <summary>One such word with its figures, as a line of plain text between the two processes on one machine.</summary>
/// <param name="Word">The word.</param>
/// <param name="A">Its first figure.</param>
/// <param name="B">Its second figure.</param>
/// <param name="C">Its third figure.</param>
public readonly record struct ComradeSaid(ComradeWord Word, int A = 0, int B = 0, int C = 0)
{
    private const string Mark = "comrade";

    /// <summary>The word as a line of text.</summary>
    /// <returns>The line.</returns>
    public string ToLine() => string.Create(CultureInfo.InvariantCulture, $"{Mark} {(int)Word} {A} {B} {C}");

    /// <summary>Reads a line of text.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The word, or null for a line that is none.</returns>
    public static ComradeSaid? Read(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var parts = line.Split(' ');
        if (parts.Length != 5 || parts[0] != Mark)
        {
            return null;
        }

        var figures = new int[4];
        for (var i = 0; i < figures.Length; i++)
        {
            if (!int.TryParse(parts[i + 1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out figures[i]))
            {
                return null;
            }
        }

        return Enum.IsDefined((ComradeWord)figures[0]) ? new((ComradeWord)figures[0], figures[1], figures[2], figures[3]) : null;
    }
}
