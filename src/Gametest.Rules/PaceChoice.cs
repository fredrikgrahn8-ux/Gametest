using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>What the keys of the paces are like in this frame.</summary>
/// <param name="Plays">Whether what is pressed in this window does anything.</param>
/// <param name="Changes">Whether the key that goes over between the jog and the walk was pressed since the last frame.</param>
/// <param name="Creeps">Whether the key of the creep is held.</param>
/// <param name="Runs">Whether the key of the run is held.</param>
/// <param name="IsDowned">Whether the player is down, and has no pace to choose.</param>
/// <param name="Way">Which way the keys ask to go, in degrees to the right of where the player faces; null when they ask for none.</param>
/// <param name="OnlyWalks">Whether a shot has slowed the player, who can only walk (<see cref="You.OnlyWalksTurns"/>).</param>
public readonly record struct PaceKeys(
    bool Plays, bool Changes = false, bool Creeps = false, bool Runs = false, bool IsDowned = false, double? Way = null, bool OnlyWalks = false);

/// <summary>What the screen needs to know of the choice.</summary>
/// <param name="Walks">Whether the calm walk is chosen, and not the jog.</param>
/// <param name="ChangedAtMs">When the key went over last, or null when it has not.</param>
public sealed record PaceShown(bool Walks, long? ChangedAtMs);

/// <summary>
/// Which pace a player goes at by the keys: one key goes over between the jog and the calm walk, and stays there until it is
/// pressed again; whoever begins jogs. The keys of the creep and the run have their way for as long as they are held, the creep
/// before the run, and then it is what it was before. Nobody runs backward (<see cref="BackwardWay"/>): there the key of the run
/// gives the jog. It is the keys' way that counts, which goes with the view, so that who turns round while running ahead runs
/// all the time. Whoever a shot has slowed goes at the calm walk whatever is chosen or held, but for the creep; what was chosen
/// stands meanwhile, and is there again after. It also says so in every state that goes to the server
/// (<see cref="Tell"/>), since no speed does. Whoever has no keys needs none of this: a pace is a <see cref="Pace"/>, its speed
/// is <see cref="FootSpeeds.Of"/>, and how it is drawn is said by <see cref="Bodies.PersonSeen"/>. Not thread-safe.
/// </summary>
public sealed class PaceChoice
{
    private PaceKeys held;
    private bool goesBackward;

    /// <summary>What the screen shows of it.</summary>
    public PaceShown Shown { get; private set; } = new(false, null);

    /// <summary>
    /// Whether the server and the eye are to be told that the player strolls: also while one stands or runs, for the speed says
    /// that; and not in a window without the keys, whose player only comes along.
    /// </summary>
    public bool Strolls => (Shown.Walks || held.OnlyWalks) && held is { Plays: true, Creeps: false };

    /// <summary>The pace that the keys ask for, whether one goes or stands; never <see cref="Pace.Still"/>.</summary>
    public Pace Now => held switch
    {
        { Creeps: true } => Pace.Creep,
        { OnlyWalks: true } => Pace.Stroll,
        { Runs: true } => goesBackward ? Pace.Walk : Pace.Run,
        _ => Shown.Walks ? Pace.Stroll : Pace.Walk,
    };

    /// <summary>Looks at the keys, once a frame.</summary>
    /// <param name="keys">The keys.</param>
    /// <param name="nowMs">The time in milliseconds, on the clock of the screen.</param>
    /// <returns>Whether the choice went over to the other of the two.</returns>
    public bool Look(PaceKeys keys, long nowMs)
    {
        held = keys;
        goesBackward = keys.Way is { } way && BackwardWay.Is(way, goesBackward);
        if (keys is not { Plays: true, Changes: true, IsDowned: false })
        {
            return false;
        }

        Shown = new(!Shown.Walks, nowMs);
        return true;
    }

    /// <summary>The state that is sent, with the word of the stroll in it.</summary>
    /// <param name="turn">The client's turn.</param>
    /// <param name="state">Where the player is.</param>
    /// <param name="lamp">Whether the lamp is wanted on.</param>
    /// <param name="working">Whether the work key is held.</param>
    /// <param name="way">The wanted way.</param>
    /// <param name="press">The number of the press of the work key.</param>
    /// <returns>The state to send.</returns>
    public PlayerState Tell(uint turn, State state, bool lamp, bool working, byte way, int press) =>
        PlayerState.Of(turn, state, lamp, working, way, press, Strolls);
}
