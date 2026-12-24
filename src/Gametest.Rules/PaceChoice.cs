using Gametest.Logic;

namespace Gametest.Rules;

/// <summary>
/// Which pace a player goes at by the keys: one key goes over between the jog and the calm walk, and stays there until it is
/// pressed again; whoever begins jogs. The keys of the creep and the run have their way for as long as they are held, the creep
/// before the run, and then it is what it was before. Whoever has no keys needs none of this: a pace is a <see cref="Pace"/>, its
/// speed is <see cref="FootSpeeds.Of"/>, and how it is drawn is said by <see cref="Bodies.PersonSeen"/>. Not thread-safe.
/// </summary>
public sealed class PaceChoice
{
    /// <summary>Whether the calm walk is chosen, whatever key is held now.</summary>
    public bool Strolls { get; private set; }

    /// <summary>Goes over to the other of the two.</summary>
    public void Change() => Strolls = !Strolls;

    /// <summary>Whether the server and the eye are to be told that the player strolls: also while one stands or runs, for the speed says that.</summary>
    /// <param name="creeps">Whether the key of the creep is held.</param>
    /// <returns>Whether what goes slowly is a stroll and no creep.</returns>
    public bool Says(bool creeps) => Strolls && !creeps;

    /// <summary>The pace that the keys ask for, whether one goes or stands.</summary>
    /// <param name="creeps">Whether the key of the creep is held.</param>
    /// <param name="runs">Whether the key of the run is held.</param>
    /// <returns>The pace; never <see cref="Pace.Still"/>.</returns>
    public Pace Of(bool creeps, bool runs)
    {
        if (creeps)
        {
            return Pace.Creep;
        }

        if (runs)
        {
            return Pace.Run;
        }

        return Strolls ? Pace.Stroll : Pace.Walk;
    }
}
