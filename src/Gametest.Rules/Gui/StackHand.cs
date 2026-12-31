using System.Globalization;
using Gametest.Logic.Work;

namespace Gametest.Rules.Gui;

/// <summary>The question how many of a stack are to go over.</summary>
/// <param name="Spot">The stack's square, by <see cref="Spots"/>.</param>
/// <param name="Most">How many of it may go over.</param>
/// <param name="Typed">The number as it stands there; nothing for none.</param>
public sealed record StackAsk(int Spot, int Most, string Typed)
{
    /// <summary>The number, 0 for none.</summary>
    public int Count => int.TryParse(Typed, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? count : 0;

    /// <summary>Whether it is a number that can go over, from 1 to <see cref="Most"/>.</summary>
    public bool IsNumber => Count >= 1 && Count <= Most;
}

/// <summary>
/// A part of a stack, for every window with things: first how many is asked, and then they hang at the pointer until they are laid down on the
/// other side or let go. It knows sides, squares and numbers, and nothing of what stands beside the bag. Nothing is sent, booked or kept from
/// anybody before it is laid down. Not thread-safe.
/// </summary>
public sealed class StackHand
{
    // Whether the number is one that nobody has typed: a digit takes its place then, and is not added to it.
    private bool isUntyped;

    // What lay in the square when it was first seen after the question; null until then.
    private BagSlot? was;

    /// <summary>What is asked, or null. Never while something hangs.</summary>
    public StackAsk? Asks { get; private set; }

    /// <summary>The square that what hangs at the pointer is of, and how much of it hangs; or null. Never while something is asked.</summary>
    public (int Spot, int Count)? Hangs { get; private set; }

    /// <summary>It is asked how many. The number begins at half of the stack, or at what may go over when that is less.</summary>
    /// <param name="spot">The stack's square, by <see cref="Spots"/>.</param>
    /// <param name="there">How many lie there.</param>
    /// <param name="most">How many of them may go over (<see cref="GuiNow.MostOver"/>).</param>
    public void Opens(int spot, int there, int most) => (Asks, Hangs, was, isUntyped) = (new(spot, most, Text(Math.Min(Silo.HalfOf(there), most))), null, null, true);

    /// <summary>A key with a character. Only the digits do anything: the first takes the place of what stood there, and more than may go over becomes what may.</summary>
    /// <param name="digit">The character.</param>
    public void Types(char digit)
    {
        if (Asks is { } asks && char.IsAsciiDigit(digit))
        {
            var before = isUntyped ? 0L : asks.Count;
            Says(asks, Text((int)Math.Min((before * 10) + (digit - '0'), asks.Most)), false);
        }
    }

    /// <summary>The last digit goes, or all of a number that nobody has typed.</summary>
    public void Erases()
    {
        if (Asks is { } asks)
        {
            Says(asks, isUntyped || asks.Typed.Length == 0 ? string.Empty : asks.Typed[..^1], false);
        }
    }

    /// <summary>The slider is somewhere. The next digit takes the place of its number.</summary>
    /// <param name="share">Where, from 0 for one to 1 for all that may go over; what is beyond is the end.</param>
    public void Slides(float share)
    {
        if (Asks is { } asks)
        {
            Says(asks, Text(1 + (int)MathF.Round(Math.Clamp(share, 0f, 1f) * (asks.Most - 1))), true);
        }
    }

    /// <summary>OK: the number hangs at the pointer, and nothing is asked any more.</summary>
    /// <returns>Whether it does; false when no number that can go over stands there, and then nothing has changed.</returns>
    public bool Accepts()
    {
        if (Asks is not { IsNumber: true } asks)
        {
            return false;
        }

        (Asks, Hangs) = (null, (asks.Spot, asks.Count));
        return true;
    }

    /// <summary>The mouse button came up while something hangs. On the other side it is laid down, on any square; on its own side it is let go; anywhere else it hangs on.</summary>
    /// <param name="upOn">The place under the pointer, by <see cref="Spots"/>, or null for none.</param>
    /// <returns>What is to go over (<see cref="GuiMatch.ToCross"/>), or null.</returns>
    public (int Spot, int Count)? Lays(int? upOn)
    {
        if (Hangs is not { } hangs || upOn is not { } on || !(Spots.IsInBag(on) || Spots.IsBeside(on)))
        {
            return null;
        }

        LetGo();
        return Spots.IsInBag(on) == Spots.IsInBag(hangs.Spot) ? null : hangs;
    }

    /// <summary>
    /// Once a picture: what is asked for and what hangs is never more than what lies there and may go over now, and it does not become more
    /// again. Both are let go when that is nothing: it is gone or something else lies there, or the box or the bag has shut.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    public void Look(ClientSees sees)
    {
        if ((Asks?.Spot ?? Hangs?.Spot) is not { } spot)
        {
            return;
        }

        var state = GuiMatch.StateOf(sees);
        var most = GuiNow.LiesAt(state, spot) is { } here ? GuiNow.MostOver(state, here) : 0;
        var lies = GuiMatch.LiesAt(sees, spot);
        was ??= lies;
        if (most < 1 || was is null || lies is null || !BagHand.IsSomeOf(was, lies))
        {
            LetGo();
        }
        else if (Asks is { } asks)
        {
            Asks = asks with { Most = most, Typed = asks.Count > most ? Text(most) : asks.Typed };
        }
        else if (Hangs is { } hangs)
        {
            Hangs = hangs with { Count = Math.Min(hangs.Count, most) };
        }
    }

    /// <summary>Nothing is asked and nothing hangs any more: it lies where it lay. Nothing was moved.</summary>
    public void LetGo() => (Asks, Hangs, was) = (null, null, null);

    private void Says(StackAsk asks, string typed, bool untyped) => (Asks, isUntyped) = (asks with { Typed = typed }, untyped);

    private static string Text(int count) => count.ToString(CultureInfo.InvariantCulture);
}
