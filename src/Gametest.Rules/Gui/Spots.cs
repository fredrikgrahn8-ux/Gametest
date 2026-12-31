namespace Gametest.Rules.Gui;

/// <summary>What the two buttons of a question answer. No key gives the first (<see cref="Spots.AnswerOf"/>).</summary>
public enum BoxAnswer
{
    /// <summary>Yes: what cannot be taken back is done.</summary>
    Confirm,

    /// <summary>No: everything is as it was.</summary>
    Decline,
}

/// <summary>
/// The squares that can be pointed at while the bag is open, in one count, so that what is under the pointer, what is chosen and
/// what is held is always one number. From 0 up they are the bag's own (<see cref="BagSlots"/>). The places on the body have -3 and
/// -14 to -100, which are kept.
/// </summary>
public static class Spots
{
    /// <summary>The first square of what stands open beside the bag. In the silo it is the ore's, and the things have those after it.</summary>
    public const int BoxFirst = -201;

    /// <summary>The last square that anything beside the bag can have; the count goes down.</summary>
    public const int BoxLast = -224;

    /// <summary>The line under the bag that throws away what is let go there.</summary>
    public const int Throw = -300;

    /// <summary>The button that says yes to a question. The buttons have the places from here down.</summary>
    public const int Confirm = -301;

    /// <summary>The button that says no.</summary>
    public const int Decline = -302;

    /// <summary>The button that takes all that fits out of what stands beside the bag. It answers no question.</summary>
    public const int TakeAll = -303;

    /// <summary>The button under the number that is asked for, which lets it hang at the pointer. It answers no question either.</summary>
    public const int Ok = -304;

    /// <summary>The button beside it, which shuts that window.</summary>
    public const int Cancel = -305;

    /// <summary>The slider in that window. It counts among the buttons: nothing is lifted from it.</summary>
    public const int Slider = -306;

    /// <summary>What a click answers the question whether something is thrown away: the only way to a yes to it.</summary>
    /// <param name="clicked">The button that was clicked (<see cref="BagHand.Clicked"/>), or null for none.</param>
    /// <returns>The answer; null for what is none of the question's two buttons.</returns>
    public static BoxAnswer? AnswerOf(int? clicked) => clicked switch
    {
        Confirm => BoxAnswer.Confirm,
        Decline => BoxAnswer.Decline,
        _ => null,
    };

    /// <summary>Whether a place is a button, which is clicked and never lifted.</summary>
    /// <param name="spot">The place.</param>
    public static bool IsButton(int spot) => spot <= Confirm;

    /// <summary>Whether a square is one of the bag's own.</summary>
    /// <param name="spot">The square.</param>
    public static bool IsInBag(int spot) => spot >= 0;

    /// <summary>Whether a square is one of what stands beside the bag.</summary>
    /// <param name="spot">The square.</param>
    public static bool IsBeside(int spot) => spot is <= BoxFirst and >= BoxLast;
}
