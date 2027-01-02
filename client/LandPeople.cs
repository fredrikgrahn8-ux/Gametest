using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Camera;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The match's people while the highland is shown: each player's plain body is hidden from the first moment, and a person stands in its place as soon as there is one to be seen (<see cref="PersonFigure"/>); with the old look every plain body is back as it was. Nothing of the rules
/// asks which of them is seen.
/// </summary>
internal sealed class LandPeople : IDisposable
{
    // Half the width of what one works on at the silo.
    private const float SiloHalf = 1.27f;

    // So near another is worth a look.
    private const float LooksWithin = 8;

    private const int FramesUnseen = 3;

    private static readonly Vector3 Windward = new Vector3(0.92f, 0, 0.39f);

    private readonly PersonArmoury armoury = new();
    private readonly PersonTools tools;
    private readonly Dictionary<Player, PersonFigure> people = [];
    private float wet = -1;

    /// <summary>For people who stand on ground like this.</summary>
    /// <param name="parent">A node that is there as long as they are.</param>
    /// <param name="ground">The ground's material.</param>
    public LandPeople(Node parent, Material ground) => tools = new PersonTools(parent, ground);

    /// <summary>Whether all of them have what they carry.</summary>
    public bool IsReady => people.Values.All(p => p.IsArmed);

    /// <summary>Whether there is anybody, and all of them stand as they are to be seen.</summary>
    public bool IsSeen => people.Count > 0 && people.Where(p => GodotObject.IsInstanceValid(p.Key)).All(p => p.Value.Visible || !p.Key.Visible);

    /// <summary>Whether this player would be drawn as the plain body, or as a person with nothing on.</summary>
    public bool IsBare(Player player) => player.IsPlain || (people.TryGetValue(player, out var person) && person.Visible && !PersonLook.IsClad(person.Body));

    /// <summary>The person of a player, or null.</summary>
    public PersonFigure? Of(Player player) => people.GetValueOrDefault(player);

    /// <summary>One frame more: who has come gets a person, and each does what its player does.</summary>
    /// <param name="players">All who are drawn.</param>
    /// <param name="silo">The silo's middle, on the ground.</param>
    /// <param name="weather">What it is like out of doors.</param>
    /// <param name="cold">How cold the air is, 0 to 1.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Follow(IReadOnlyList<Player> players, Vector3 silo, LandWeather weather, double cold, double delta)
    {
        if (Math.Abs(weather.Wet - wet) > 0.01f)
        {
            tools.ShowWet(wet = weather.Wet);
        }

        foreach (var gone in people.Keys.Where(p => !GodotObject.IsInstanceValid(p) || !players.Contains(p)).ToArray())
        {
            people.Remove(gone);
        }

        foreach (var player in players)
        {
            if (!people.TryGetValue(player, out var person))
            {
                people[player] = player.Person = person = PersonFigure.StandIn(player, player.Number, player.Ground, armoury, tools);
                // The plain body has nothing on, and is not what is seen while the person gets ready.
                (person.Visible, player.IsPlain) = (false, false);
                // What was done before there was anybody to show it is over.
                player.Forget();
            }

            if (!player.Visible)
            {
                continue;
            }

            Tell(player, person);
            var seen = player.Seen;
            var at = player.GlobalPosition;
            WorkPlace? work = null;
            if (seen.Deed is not (Deed.None or Deed.Lies))
            {
                work = WorkPlace.For(at, silo, SiloHalf);
            }

            var marked = player.Marks is { } other && GodotObject.IsInstanceValid(other) ? other : null;
            Vector3? worth = marked is not null ? marked.GlobalPosition + (1.5f * Vector3.Up) : Near(players, player, at);
            person.Show(seen with { Speed = player.ShownSpeed, Way = player.ShownWay, Rain = weather.Rain > 0.3f, Cold = cold }, new PersonSurroundings(4 * weather.Wind * Windward, weather.Wet, work, worth, player.Lies, marked?.ChestNow, marked?.GetInstanceId() ?? 0), delta);
            // The first picture of somebody new would be of arms straight out, and it can stand long while the card gets ready.
            if (!person.Visible && person.FramesShown > FramesUnseen)
            {
                person.Visible = true;
            }
        }
    }

    /// <summary>Whoever the camera is in is not seen by it; the shadow stays.</summary>
    public void LeaveRoom(Vector3 camera)
    {
        foreach (var (player, person) in people)
        {
            var at = player.GlobalPosition;
            person.IsUnseen = CameraInBody.Is(new(camera.X, camera.Y, camera.Z), new(at.X, at.Y, at.Z), person.IsUnseen);
        }
    }

    /// <summary>Every plain body is back.</summary>
    public void Undress()
    {
        foreach (var (player, person) in people.Where(p => GodotObject.IsInstanceValid(p.Key)))
        {
            person.Free();
            player.Person = null;
            player.IsPlain = true;
        }

        people.Clear();
    }

    public void Dispose()
    {
        Undress();
        tools.Dispose();
        armoury.Dispose();
    }

    private static void Tell(Player player, PersonFigure person)
    {
        if (player.Take(PersonAct.Press))
        {
            person.Press();
        }

        if (player.Take(PersonAct.Stoop))
        {
            person.Stoop();
        }

        if (player.Take(PersonAct.Flinch))
        {
            person.Flinch();
        }
    }

    private Vector3? Near(IReadOnlyList<Player> players, Player self, Vector3 at)
    {
        var nearest = players.Where(p => p != self && p.Visible && p.GlobalPosition.DistanceTo(at) < LooksWithin && people.ContainsKey(p)).MinBy(p => p.GlobalPosition.DistanceTo(at));
        return nearest is null ? null : people[nearest].Eyes;
    }
}
