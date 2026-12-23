using Godot;

namespace Gametest.Client;

/// <summary>What somebody of the match has on, as whoever put it on keeps it.</summary>
internal interface IPersonDress
{
    /// <summary>How far out from the chest's joint what is on the back reaches, in metres: a weapon that hangs there hangs outside it. 0.105 with nothing on the back but cloth.</summary>
    float BackMetres { get; }

    /// <summary>The weather it is in now: how wet it is, from 0 to 1, and the wind in metres a second. It is told when it has changed.</summary>
    void Feel(float wet, Vector3 wind);
}

/// <summary>
/// The one place where a person of the match is dressed. Whoever has suits to put on writes it in here and nowhere else.
/// <para>
/// What is promised to it: it is called once for each person, when the body is in the tree and before the modifiers of the hands and of the weapon are added, so a suit's own bones and modifiers may be added to
/// <see cref="PlaceholderBody.Skeleton"/> then. The body is one of the two people (<see cref="PlaceholderBody.Who"/>), with the three levels of detail of <see cref="PersonLook"/>: the parts are
/// <c>Head</c>, <c>Hands</c>, <c>Undersuit</c>, <c>Hair</c> and <c>Eyes</c>, the same with <c>1</c> after the name, and <c>Far</c>; a part is hidden with <c>Visible</c>. The feet are put on the ground from the ankle as the
/// clip has it over the body's own ground, so a sole is made by raising the body's form as much as the sole is thick, and nothing else has to be told.
/// </para>
/// <para>
/// What is asked of it: no part that moves the bones of the body itself; and what it makes for somebody is a child of the body, so that it goes when the body goes.
/// </para>
/// </summary>
internal static class PersonDress
{
    /// <summary>Dresses a person; null for one who has the undersuit alone.</summary>
    /// <param name="body">The body, in the tree.</param>
    /// <param name="number">The player's number, which is all that tells what he has on: 1 is the man and 2 the woman.</param>
    public static IPersonDress? PutOn(PlaceholderBody body, int number)
    {
        ArgumentNullException.ThrowIfNull(body);
        // Both have the long coat, each a cut, colours and marks of their own.
        _ = number;
        return body.Who.IsPerson ? WornSuit.PutOn(body, Suit.Coat) : null;
    }
}
