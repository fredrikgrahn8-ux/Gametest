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

    // Whether the mouse button was down already when OK was said, with Enter: that it comes up is no click then.
    private bool isDownFromBefore;

    /// <summary>What is asked, or null. Never while something hangs.</summary>
    public StackAsk? Asks { get; private set; }

    /// <summary>The square that what hangs at the pointer is of, and how much of it hangs; or null. Never while something is asked.</summary>
    public (int Spot, int Count)? Hangs { get; private set; }

    /// <summary>The square of what is asked or hangs, or null for neither.</summary>
    public int? Spot => Asks?.Spot ?? Hangs?.Spot;

    /// <summary>Whether the slider is held, and follows the pointer wherever that goes.</summary>
    public bool IsSliding { get; private set; }

    /// <summary>It is asked how many of what lies in a square, which is read here. Nothing is asked where nothing may go over.</summary>
    /// <param name="sees">What the client knows, less what of that square is on its way (<see cref="CrossingLine.AsItLands"/>).</param>
    /// <param name="spot">The stack's square, by <see cref="Spots"/>.</param>
    public void Opens(ClientSees sees, int spot)
    {
        LetGo();
        var state = GuiMatch.StateOf(sees);
        if (GuiNow.LiesAt(state, spot) is { } lies && GuiNow.MostOver(state, lies) is > 0 and var most)
        {
            Opens(spot, lies.Count, most);
            Look(sees);
        }
    }

    /// <summary>It is asked how many. The number begins at half of the stack, or at what may go over when that is less.</summary>
    /// <param name="spot">The stack's square, by <see cref="Spots"/>.</param>
    /// <param name="there">How many lie there.</param>
    /// <param name="most">How many of them may go over (<see cref="GuiNow.MostOver"/>).</param>
    public void Opens(int spot, int there, int most)
    {
        LetGo();
        (Asks, isUntyped) = (new(spot, most, Text(Math.Min(Silo.HalfOf(there), most))), true);
    }

    /// <summary>The digit of a key that was pressed. With Ctrl down, which may be so since the click, a key gives no character, and is told by its name.</summary>
    /// <param name="character">The character that the key gave, 0 or a control character for none.</param>
    /// <param name="key">The key's name by what stands on it: "Key5", or "Kp5" on the number pad.</param>
    /// <param name="physicalKey">Its name by where it sits.</param>
    /// <returns>The digit, or null for a key that is none.</returns>
    public static char? DigitOf(long character, string key, string physicalKey)
    {
        return character >= ' ' ? (character is >= '0' and <= '9' ? (char)character : null) : Named(key) ?? Named(physicalKey);

        static char? Named(string name) => (name is ['K', 'e', 'y', _] or ['K', 'p', _]) && char.IsAsciiDigit(name[^1]) ? name[^1] : null;
    }

    /// <summary>The mouse button goes down. Only on the slider does it hold that.</summary>
    /// <param name="on">The place under the pointer, by <see cref="Spots"/>, or null for none.</param>
    public void Presses(int? on) => IsSliding = Asks is not null && on == Spots.Slider;

    /// <summary>The mouse button is up: the slider is let go. What hangs is asked first (<see cref="Lays"/>).</summary>
    public void Releases() => (IsSliding, isDownFromBefore) = (false, false);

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
    /// <param name="isButtonDown">Whether the mouse button is down, as it can be when Enter says it: it lays nothing down when it comes up.</param>
    /// <returns>Whether it does; false when no number that can go over stands there, and then nothing has changed.</returns>
    public bool Accepts(bool isButtonDown = false)
    {
        if (Asks is not { IsNumber: true } asks)
        {
            return false;
        }

        (Asks, Hangs, IsSliding, isDownFromBefore) = (null, (asks.Spot, asks.Count), false, isButtonDown);
        return true;
    }

    /// <summary>The mouse button came up while something hangs. On the other side it is laid down, on any square; on its own side it is let go; anywhere else it hangs on.</summary>
    /// <param name="upOn">The place under the pointer, by <see cref="Spots"/>, or null for none.</param>
    /// <returns>What is to go over (<see cref="GuiMatch.ToCross"/>), or null.</returns>
    public (int Spot, int Count)? Lays(int? upOn)
    {
        if (isDownFromBefore)
        {
            isDownFromBefore = false;
            return null;
        }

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
        if (Spot is not { } spot)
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
    public void LetGo() => (Asks, Hangs, was, IsSliding, isDownFromBefore) = (null, null, null, false, false);

    private void Says(StackAsk asks, string typed, bool untyped) => (Asks, isUntyped) = (asks with { Typed = typed }, untyped);

    private static string Text(int count) => count.ToString(CultureInfo.InvariantCulture);
}
