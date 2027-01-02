using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>What somebody of the match has on, as whoever put it on keeps it.</summary>
internal interface IPersonDress
{
    /// <summary>How far out from the chest's joint what is on the back reaches, in metres: a weapon that hangs there hangs outside it. 0.105 with nothing on the back but cloth.</summary>
    float BackMetres { get; }

    /// <summary>How far before the lips the front of what covers nose and mouth is, in metres; 0 where the mouth is bare. The breath comes out through it.</summary>
    float MouthMetres { get; }

    /// <summary>How much farther out than on the hunter's coat a weapon's butt is held: a plate does not give way as cloth does.</summary>
    StockRoom Stock { get; }

    /// <summary>The weather it is in now: how wet it is, from 0 to 1, and the wind in metres a second. It is told when it has changed.</summary>
    void Feel(float wet, Vector3 wind);

    /// <summary>What the rules have said of this person and nothing else: whether the lamp is lit, and how much is left in the cells, from 0 to 1. What is not told is dark.</summary>
    void Tell(bool isLampLit, double charge);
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
    // What people of the match wear. The long coat is still in the wardrobe: with Suit.Coat here they have that again.
    private static readonly Suit Worn = Suit.Hunter;

    // What the server has said that each player has on instead, by number: a trial, until a suit is a thing that is put on.
    private static IReadOnlyList<Suit> given = [];

    // What has been said once in the log of a suit that could not be put on.
    private static readonly HashSet<string> told = [];

    /// <summary>Begins to read what people of the match will have on; it takes some tenths of a second, and nothing stands still meanwhile.</summary>
    public static void Ask() => All.ForEach(SuitFiles.Ask);

    /// <summary>Whether that has come, or will not. Whoever is dressed before it waits for the files.</summary>
    public static bool HasCome => All.TrueForAll(SuitFiles.HasCome);

    // The seller has parts of what is worn if nothing is said, so that is read too.
    private static List<Suit> All => [.. given.Append(Worn).Distinct()];

    /// <summary>What the server says that the players have on, by number, before any of them is dressed: a suit that this client has not got is left out, and that one has what all have.</summary>
    public static void Wear(IReadOnlyList<string> words)
    {
        given = [.. words.Select(word => Suit.All.FirstOrDefault(s => s.Word == word) ?? Worn)];
        GD.Print($"match: the players wear {string.Join(", ", given.Select(s => s.Word))}");
        Ask();
    }

    /// <summary>What has been said that they have on, as <see cref="Wear"/> takes it: for whoever says something else for a while.</summary>
    internal static IReadOnlyList<string> Said => [.. given.Select(suit => suit.Word)];

    // If nothing is said both have the same suit, each a cut, colours and marks of their own.
    private static Suit WornBy(int number) => number >= 1 && number <= given.Count ? given[number - 1] : Worn;

    /// <summary>Dresses a person; null for one who has the undersuit alone.</summary>
    /// <param name="body">The body, in the tree.</param>
    /// <param name="number">The player's number, which is all that tells what he has on: 1 is the man and 2 the woman.</param>
    public static IPersonDress? PutOn(PlaceholderBody body, int number)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (!body.Who.IsPerson)
        {
            return null;
        }

        try
        {
            var worn = WornSuit.PutOn(body, WornBy(number));
            worn.State = SuitState.Untold;
            return worn;
        }
        catch (Exception e)
        {
            // Whoever has no suit has the undersuit, and is as good a person for the rest.
            if (told.Add($"{body.Who.Word}: {e.Message}"))
            {
                GD.PrintErr($"match: the {body.Who.Word}'s suit could not be put on: {e.GetType().Name}: {e.Message}");
            }

            return null;
        }
    }
}
