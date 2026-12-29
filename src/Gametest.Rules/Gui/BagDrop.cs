using Gametest.Logic.Things;

namespace Gametest.Rules.Gui;

/// <summary>What comes of letting go of what is held.</summary>
public enum DropDoes
{
    /// <summary>Nothing: it stays where it lay.</summary>
    Nothing,

    /// <summary>It has another square in the bag (<see cref="BagSlots.Move"/>). Nobody is told.</summary>
    MovesInBag,

    /// <summary>It goes over to the other side, bag or box, into the first free square there (<see cref="GuiMatch.ToCross"/>).</summary>
    Crosses,

    /// <summary>Whether it is to be thrown away is asked, and nothing is sent before the yes (<see cref="BagHand.Asks"/>).</summary>
    AsksToThrow,
}

/// <summary>What a drag from one square to another does.</summary>
/// <param name="Does">What it does.</param>
/// <param name="From">The square it came from, by <see cref="Spots"/>.</param>
/// <param name="To">The square it was let go on.</param>
public readonly record struct BagDrop(DropDoes Does, int From = 0, int To = 0)
{
    /// <summary>
    /// What a drag does. What does not go over by E does not by a drag either, and the chosen thing's line says why; and nothing in the
    /// box is thrown away or put in order there.
    /// </summary>
    /// <param name="sees">What the client knows, as the screen shows it.</param>
    /// <param name="from">The square that the button went down on.</param>
    /// <param name="to">The square that it came up on.</param>
    public static BagDrop Of(ClientSees sees, int from, int to)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return new(DoesOf(GuiMatch.StateOf(sees), from, to), from, to);
    }

    private static DropDoes DoesOf(GuiState state, int from, int to)
    {
        if (from == to || GuiNow.LiesAt(state, from) is not { } held)
        {
            return DropDoes.Nothing;
        }

        var isAcross = Spots.IsInBag(from) ? Spots.IsBeside(to) : Spots.IsInBag(to);
        return isAcross ? (GuiNow.MayCross(state, held) ? DropDoes.Crosses : DropDoes.Nothing)
            : to == Spots.Throw ? (GuiNow.MayThrow(state, held) ? DropDoes.AsksToThrow : DropDoes.Nothing)
            : Spots.IsInBag(from) && to is >= 0 and < Backpack.Slots ? DropDoes.MovesInBag
            : DropDoes.Nothing;
    }
}
