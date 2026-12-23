using System.Globalization;

namespace Gametest.Rules;

/// <summary>
/// The two loopback ports the two windows of a test match reach each other on: a pair, the first window's and the next.
/// The first window takes the first free pair and tells the second, so that two test matches on one machine keep apart.
/// </summary>
public static class HandoffPorts
{
    /// <summary>The first pair's first port, which windows started by hand use.</summary>
    public const int First = 7_779;

    /// <summary>The last pair's first port.</summary>
    public const int Last = First + (2 * 15);

    /// <summary>The port a window listens on.</summary>
    /// <param name="slot">Its slot, 1 or 2.</param>
    /// <param name="pair">The pair's first port.</param>
    /// <returns>The port.</returns>
    public static int Of(int slot, int pair) => slot == 1 ? pair : pair + 1;

    /// <summary>The first pair with both ports free; <see cref="First"/> when none is, so that the window says that it is taken.</summary>
    /// <param name="isFree">Whether a port is free.</param>
    /// <returns>The pair's first port.</returns>
    public static int Choose(Func<int, bool> isFree)
    {
        ArgumentNullException.ThrowIfNull(isFree);
        for (var pair = First; pair <= Last; pair += 2)
        {
            if (isFree(pair) && isFree(pair + 1))
            {
                return pair;
            }
        }

        return First;
    }

    /// <summary>Reads a pair's first port.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The port, or <see cref="First"/> for anything <see cref="Choose"/> would not give.</returns>
    public static int Read(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is >= First and <= Last && (port - First) % 2 == 0
            ? port
            : First;
}
