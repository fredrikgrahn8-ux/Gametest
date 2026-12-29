using Gametest.Logic.Fights;
using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Client to server, reliable, in a world with a fight: the player presses an ability, once. What it is fired at is whom the player
/// has marked. Each press is answered with a <see cref="PressAnswer"/>, but for a flood of them, and for one that is lost since the
/// player goes to another cell server while it waits or is on its way: that one never went. In every other world it is ignored.
/// </summary>
/// <param name="Ability">A <see cref="FightAbility"/> as a byte; a number nobody knows is refused.</param>
/// <param name="Number">The player's own number of the press, which comes back in the answer. It may go round.</param>
[MessagePackObject]
public sealed record PressAbility(
    [property: Key(0)] byte Ability,
    [property: Key(1)] byte Number) : IMessage;

/// <summary>
/// Server to client, reliable, to the presser only: whether a press went. It comes in the turn that is decided in: at once, or, for a
/// press that is kept since it came a little too early or since its player was still seen to run, when it goes or is given up.
/// </summary>
/// <param name="Number">The number of the press.</param>
/// <param name="Why">Why it did not go, a <see cref="FightRefusal"/> as a byte; 0 when it went.</param>
/// <param name="TurnsLeft">Server turns until this ability can go again, as far as waiting goes; 0 when it can now, or never.</param>
[MessagePackObject]
public sealed record PressAnswer(
    [property: Key(0)] byte Number,
    [property: Key(1)] byte Why,
    [property: Key(2)] ushort TurnsLeft) : IMessage;

/// <summary>
/// A shot that did harm to a player on another cell server. It goes there with the copies (<see cref="ShadowCopies.Shots"/>) for some
/// turns, since a list may be lost on its way, and is taken once: <paramref name="Who"/>, <paramref name="Number"/> and
/// <paramref name="Turn"/> together are one shot. The turn is among them because a server that starts from a save gives the numbers of
/// the last seconds again. It never goes to a client.
/// </summary>
/// <param name="Who">The player who fired it.</param>
/// <param name="Number">Which of the player's events it is (<see cref="FightEvent.Number"/>).</param>
/// <param name="Turn">The server turn it was fired in.</param>
/// <param name="At">The player it hit.</param>
/// <param name="HarmTenths">What it was worth, in tenths of a point.</param>
/// <param name="Ability">What was fired, a <see cref="FightAbility"/> as a byte.</param>
/// <param name="Heft">Whether it was a graze, a hit or a bite, a <see cref="FightHeft"/> as a byte.</param>
[MessagePackObject]
public readonly record struct FightShot(
    [property: Key(0)] int Who,
    [property: Key(1)] uint Number,
    [property: Key(2)] uint Turn,
    [property: Key(3)] int At,
    [property: Key(4)] int HarmTenths,
    [property: Key(5)] byte Ability,
    [property: Key(6)] byte Heft)
{
    /// <summary>Whether it can be a shot that did harm: players, harm, ability and heft are such as there are.</summary>
    /// <returns>Whether it can.</returns>
    public bool IsValid() =>
        Who > 0 && At > 0 && HarmTenths is >= 1 and <= FightFigures.MostTenths && Enum.IsDefined((FightAbility)Ability) && Enum.IsDefined((FightHeft)Heft);
}

/// <summary>
/// All of a <see cref="Fighter"/> as it travels between the cell servers and lies in a save (<see cref="HandOver.Fight"/>): a
/// <see cref="FighterSaved"/>. It never goes to a client, for it says how hot a player is and what is left of it to the tenth.
/// Two of them are equal when all in them is, the list too.
/// </summary>
/// <param name="SuitTenths">What the suit has left, in tenths of a point.</param>
/// <param name="BodyTenths">What the body has left, in tenths of a point.</param>
/// <param name="Heat">The heat, in hundredths of a point.</param>
/// <param name="Reckoned">The server turn the heat and the lock are reckoned to.</param>
/// <param name="ActsFrom">The server turn from which an action goes again.</param>
/// <param name="RepliesFrom">The server turn from which a reply goes again.</param>
/// <param name="ShowsUntil">A shot shows the player before this server turn.</param>
/// <param name="Told">The number of the last event the player has caused.</param>
/// <param name="ReadyFrom">The server turn from which each ability is ready, the first for ability 1; fewer than there are from before a new one.</param>
/// <param name="Marked">The player it has marked, or 0 for nobody.</param>
/// <param name="Lock">The lock on that one, in hundredths of a percent.</param>
[MessagePackObject]
public sealed record SavedFight(
    [property: Key(0)] int SuitTenths,
    [property: Key(1)] int BodyTenths,
    [property: Key(2)] int Heat,
    [property: Key(3)] uint Reckoned,
    [property: Key(4)] uint ActsFrom,
    [property: Key(5)] uint RepliesFrom,
    [property: Key(6)] uint ShowsUntil,
    [property: Key(7)] uint Told,
    [property: Key(8)] uint[] ReadyFrom,
    [property: Key(9)] int Marked,
    [property: Key(10)] int Lock) : IInternalMessage
{
    private static readonly int Abilities = Enum.GetValues<FightAbility>().Length;

    /// <summary>What goes along of a fighter.</summary>
    /// <param name="saved">All of the fighter, from <see cref="Fighter.Save"/>.</param>
    /// <returns>The same, as it travels.</returns>
    public static SavedFight Of(FighterSaved saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        return new(saved.SuitTenths, saved.BodyTenths, saved.Heat, saved.Reckoned, saved.ActsFrom, saved.RepliesFrom, saved.ShowsUntil, saved.Told, [.. saved.ReadyFrom], saved.Marked, saved.Lock);
    }

    /// <summary>What <see cref="Fighter.From"/> makes the fighter from.</summary>
    /// <returns>The same, as the rules have it.</returns>
    public FighterSaved ToFighterSaved() => new(SuitTenths, BodyTenths, Heat, Reckoned, ActsFrom, RepliesFrom, ShowsUntil, Told, ReadyFrom, Marked, Lock);

    /// <summary>Whether a number can be what a body has left, in tenths of a point.</summary>
    /// <param name="tenths">The number; null, for not known, can be too.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsBody(int? tenths) => tenths is null or (>= 0 and <= FightFigures.MostTenths);

    /// <inheritdoc/>
    public bool IsValid() =>
        SuitTenths is >= 0 and <= FightFigures.MostTenths && IsBody(BodyTenths) && Heat is >= 0 and <= FightHeat.Full && Lock is >= 0 and <= FightLock.Full
        && Marked >= 0 && ReadyFrom is not null && ReadyFrom.Length <= Abilities;

    /// <summary>Equal when every field is, the turns of the abilities in the same order.</summary>
    /// <param name="other">The other.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals(SavedFight? other) =>
        other is not null
        && (SuitTenths, BodyTenths, Heat, Reckoned, ActsFrom, RepliesFrom) == (other.SuitTenths, other.BodyTenths, other.Heat, other.Reckoned, other.ActsFrom, other.RepliesFrom)
        && (ShowsUntil, Told, Marked, Lock) == (other.ShowsUntil, other.Told, other.Marked, other.Lock)
        && ReadyFrom.AsSpan().SequenceEqual(other.ReadyFrom);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var turn in ReadyFrom ?? [])
        {
            hash.Add(turn);
        }

        hash.Add((SuitTenths, BodyTenths, Heat, Reckoned, ActsFrom, RepliesFrom));
        hash.Add((ShowsUntil, Told, Marked, Lock));
        return hash.ToHashCode();
    }
}
