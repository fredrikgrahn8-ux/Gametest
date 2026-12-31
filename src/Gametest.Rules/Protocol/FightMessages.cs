using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Client to server, reliable, in a world with a fight: the player presses an ability, once. What it is fired at is whom the player
/// has marked. Each press is answered with a <see cref="PressAnswer"/>, but for a flood of them, and for one that is lost since the
/// player goes to another cell server while it waits or is on its way: that one never went. In every other world it is ignored.
/// </summary>
/// <param name="Ability">A <see cref="FightAbility"/> as a byte; a number nobody knows is refused.</param>
/// <param name="Number">The player's own number of the press, from 1, which comes back in the answer. It may go round, from 255 to 1.</param>
[MessagePackObject]
public sealed record PressAbility(
    [property: Key(0)] byte Ability,
    [property: Key(1)] byte Number) : IMessage;

/// <summary>
/// Server to client, reliable, to the presser only: whether a press went. It comes in the turn that is decided in: at once, or, for a
/// press that is kept since it came a little too early or since its player was still seen to run or to move, when it goes or is given up.
/// A heavy shot goes when its aim begins. If that aim comes to nothing by a step of the player's own, by hands that are put to work or for
/// want of anybody to hit, this comes a second time, with the number 0. So it does, and says that it goes, when the aim begins over at
/// whoever the player has marked now: then the whole of the aim is left again, and of the recovery. That the shot went is told by the shot (<see cref="ShotsTold"/>), and an aim that ends
/// since its player falls, is made whole or asks to log out is not told of here.
/// </summary>
/// <param name="Number">The number of the press, from 1; 0 for the player's aim.</param>
/// <param name="Why">Why it did not go, a <see cref="FightRefusal"/> as a byte; 0 when it went. Of an aim <see cref="FightRefusal.Broke"/>, <see cref="FightRefusal.Stopped"/> or <see cref="FightRefusal.HandsBusy"/>.</param>
/// <param name="TurnsLeft">Server turns until this ability can go again, as far as waiting goes; 0 when it can now, or never.</param>
[MessagePackObject]
public sealed record PressAnswer(
    [property: Key(0)] byte Number,
    [property: Key(1)] byte Why,
    [property: Key(2)] ushort TurnsLeft) : IMessage;

/// <summary>
/// Server to client, reliable, in a world with a fight: the shots that the receiver sees fired, or sees hit somebody, each once. What it
/// only hears of a shot is a <see cref="Heard"/>, as in every other world.
/// </summary>
/// <param name="Turn">The server turn it is told in.</param>
/// <param name="Shots">The shots.</param>
[MessagePackObject]
public sealed record ShotsTold(
    [property: Key(0)] uint Turn,
    [property: Key(1)] ToldShot[] Shots) : IMessage;

/// <summary>
/// One shot as a client is told of it: what can be seen of it, and neither what it was worth nor what it was thrown from. Shooter
/// and the turn it was fired in are one shot, so whoever changes server and is told by both knows it again, also when only one of them
/// names the target; one without a shooter is not known by them, for two unseen can hit the same target in a turn.
/// </summary>
/// <param name="Shooter">The player who fired it, when the receiver sees that one or fired it itself; else 0, and then the receiver has a <see cref="Heard"/> of it too, if it is near enough to hear it.</param>
/// <param name="Target">The player it was fired at, when the receiver sees that one, is that one or fired it itself; else 0, and then no heft is said.</param>
/// <param name="Ability">What was fired, a <see cref="FightAbility"/> as a byte.</param>
/// <param name="Heft">
/// Whether it was a graze, a hit or a bite, a <see cref="FightHeft"/> as a byte. It is said only of harm that the target's own server
/// has taken from the target. 0 is all else: what stands between took all of it, or nobody took it, or its server has not said so in time.
/// </param>
/// <param name="Ago">How many turns before <see cref="ShotsTold.Turn"/> it was fired.</param>
/// <param name="By">
/// How the target was covered against the shooter in the turn it was fired, a <see cref="Covered"/> as a byte: what stands between took none
/// of it, some, most or all. It is said to whoever is told both of them, and else it is 0, as for a shot whose harm nobody has said to be taken.
/// </param>
[MessagePackObject]
public readonly record struct ToldShot(
    [property: Key(0)] int Shooter,
    [property: Key(1)] int Target,
    [property: Key(2)] byte Ability,
    [property: Key(3)] byte Heft,
    [property: Key(4)] byte Ago,
    [property: Key(5)] byte By = 0);

/// <summary>
/// A shot, for another cell server: with its harm for the one where the player it hits stands, which takes it from that player, and
/// without for every other whose players may see it (<see cref="ToldShot"/>). It goes there with the copies
/// (<see cref="ShadowCopies.Shots"/>) for some turns, since a list may be lost on its way, and is taken once: <paramref name="Who"/>,
/// <paramref name="Number"/> and <paramref name="Turn"/> together are one shot. The turn is among them because a server that starts
/// from a save gives the numbers of the last seconds again. It never goes to a client.
/// </summary>
/// <param name="Who">The player who fired it.</param>
/// <param name="Number">Which of the player's events it is (<see cref="FightEvent.Number"/>).</param>
/// <param name="Turn">The server turn it was fired in.</param>
/// <param name="At">The player it was fired at, whether it got there or not.</param>
/// <param name="HarmTenths">What it was worth, in tenths of a point; 0 when the receiver has none to take.</param>
/// <param name="Ability">What was fired, a <see cref="FightAbility"/> as a byte.</param>
/// <param name="Heft">
/// Whether it was a graze, a hit or a bite, a <see cref="FightHeft"/> as a byte. Without harm it says that the harm has been taken, and
/// 0 that there was none, or that the sender does not know whether it will be.
/// </param>
/// <param name="By">
/// How the target was covered against the shooter in the turn it was fired, a <see cref="Covered"/> as a byte, by the server it was fired on,
/// which has taken it off the harm. No other reckons it. 0 also when the sender does not know whether the harm will be taken.
/// </param>
[MessagePackObject]
public readonly record struct FightShot(
    [property: Key(0)] int Who,
    [property: Key(1)] uint Number,
    [property: Key(2)] uint Turn,
    [property: Key(3)] int At,
    [property: Key(4)] int HarmTenths,
    [property: Key(5)] byte Ability,
    [property: Key(6)] byte Heft,
    [property: Key(7)] byte By = 0)
{
    /// <summary>Whether it can be a shot: players, harm, ability, heft and cover are such as there are.</summary>
    /// <returns>Whether it can.</returns>
    public bool IsValid() =>
        Who > 0 && At > 0 && HarmTenths is >= 0 and <= FightFigures.MostTenths && Enum.IsDefined((FightAbility)Ability) && Enum.IsDefined((FightHeft)Heft)
        && Enum.IsDefined((Covered)By);
}

/// <summary>One shot, as two servers know that they speak of the same: nobody fires twice in a turn.</summary>
/// <param name="Who">The player who fired it.</param>
/// <param name="Turn">The server turn it was fired in.</param>
[MessagePackObject]
public readonly record struct ShotKey(
    [property: Key(0)] int Who,
    [property: Key(1)] uint Turn);

/// <summary>
/// What a player who is handed over has been told of the last turns' shots (<see cref="HandOver.Shots"/>), so that between them the two
/// servers tell him of each once. It never goes to a client. Two of them are equal when all in them is, the lists too.
/// </summary>
/// <param name="Since">
/// The server turn from which each shot is in one of the lists if his old server knew of it. One that is in neither, and was told on the
/// new server before he came there, he has missed.
/// </param>
/// <param name="NotTold">Those that he was not told of yet, without harm: with their heft, or 0 when it was none or was not known.</param>
/// <param name="Told">Those that are done with, whether he saw them, heard them or was too far away.</param>
[MessagePackObject]
public sealed record ShotsBrought(
    [property: Key(0)] uint Since,
    [property: Key(1)] FightShot[] NotTold,
    [property: Key(2)] ShotKey[] Told) : IInternalMessage
{
    // More than all on two servers can fire in the turns it is about.
    private const int Most = 10_000;

    /// <inheritdoc/>
    public bool IsValid() =>
        NotTold is { Length: <= Most } && NotTold.All(s => s.HarmTenths == 0 && s.IsValid()) && Told is { Length: <= Most } && Told.All(k => k.Who > 0);

    /// <summary>Equal when the turn is and both lists are, in the same order.</summary>
    /// <param name="other">The other.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals(ShotsBrought? other) =>
        other is not null && Since == other.Since && NotTold.AsSpan().SequenceEqual(other.NotTold) && Told.AsSpan().SequenceEqual(other.Told);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Since, NotTold?.Length, Told?.Length);
}

/// <summary>
/// The last time a player was put back for a step that was no walk while it can only walk. It goes along to another cell server, so that
/// neither puts it back for what the other has put it back for already. It never goes to a client.
/// </summary>
/// <param name="To">Where it was put back to; null once it has been heard from there though it was taken to another place meanwhile.</param>
/// <param name="In">The server turn it was put back in.</param>
/// <param name="HeardTurn">The client turn of the last state that came from it since, taken or not.</param>
[MessagePackObject]
public readonly record struct WalkPutBack(
    [property: Key(0)] State? To,
    [property: Key(1)] uint In,
    [property: Key(2)] uint HeardTurn);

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
/// <param name="Aims">The heavy shot the player takes aim for, a <see cref="FightAbility"/> as a byte; 0 for none.</param>
/// <param name="AimsFrom">The server turn in which the aim began; 0 without one.</param>
/// <param name="GoesAt">The server turn in which the shot goes; 0 without an aim.</param>
/// <param name="OnlyWalksUntil">Before this server turn the player can only walk; it stands as it was when that is over.</param>
/// <param name="AimBeganXCm">Where the player stood when the aim began, in centimetres east. Only in a hand-over: an aim is let go of when a save is taken up.</param>
/// <param name="AimBeganZCm">The same in centimetres along the other axis.</param>
/// <param name="SlowedIn">The server turn of the hit that <paramref name="OnlyWalksUntil"/> came with, from which it is counted when the player is held to the walk; 0 for none.</param>
/// <param name="PutBack">Where the player was put back to lately for a step that was no walk; null for nowhere, and in a save.</param>
/// <param name="AimsAt">The player it began the aim at; 0 without an aim, and when it has let go of that one.</param>
/// <param name="HasWorked">Whether its hands have been at work since the last run, while its hand-over waited to be sent. Never in a save.</param>
/// <param name="HiddenSince">The server turn since which the one it has marked is hidden from it, from which it is counted how long the lock is kept; 0 while that one is seen.</param>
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
    [property: Key(10)] int Lock,
    [property: Key(11)] byte Aims = 0,
    [property: Key(12)] uint AimsFrom = 0,
    [property: Key(13)] uint GoesAt = 0,
    [property: Key(14)] uint OnlyWalksUntil = 0,
    [property: Key(15)] int AimBeganXCm = 0,
    [property: Key(16)] int AimBeganZCm = 0,
    [property: Key(17)] uint SlowedIn = 0,
    [property: Key(18)] WalkPutBack? PutBack = null,
    [property: Key(19)] int AimsAt = 0,
    [property: Key(20)] bool HasWorked = false,
    [property: Key(21)] uint HiddenSince = 0) : IInternalMessage
{
    private static readonly int Abilities = Enum.GetValues<FightAbility>().Length;

    /// <summary>What goes along of a fighter.</summary>
    /// <param name="saved">All of the fighter, from <see cref="Fighter.Save"/>.</param>
    /// <returns>The same, as it travels, without what the cell server alone knows: the places, and the turn of the hit.</returns>
    public static SavedFight Of(FighterSaved saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        return new(
            saved.SuitTenths, saved.BodyTenths, saved.Heat, saved.Reckoned, saved.ActsFrom, saved.RepliesFrom, saved.ShowsUntil, saved.Told, [.. saved.ReadyFrom], saved.Marked, saved.Lock,
            saved.Aims is { } aims ? (byte)aims : (byte)0, saved.AimsFrom, saved.GoesAt, saved.OnlyWalksUntil, AimsAt: saved.AimsAt, HiddenSince: saved.HiddenSince);
    }

    /// <summary>What <see cref="Fighter.From"/> makes the fighter from.</summary>
    /// <returns>The same, as the rules have it.</returns>
    public FighterSaved ToFighterSaved() => new(
        SuitTenths, BodyTenths, Heat, Reckoned, ActsFrom, RepliesFrom, ShowsUntil, Told, ReadyFrom, Marked, Lock,
        Aims == 0 ? null : (FightAbility)Aims, AimsFrom, GoesAt, OnlyWalksUntil, AimsAt, HiddenSince);

    /// <summary>Whether a number can be what a body has left, in tenths of a point.</summary>
    /// <param name="tenths">The number; null, for not known, can be too.</param>
    /// <returns>Whether it can.</returns>
    public static bool IsBody(int? tenths) => tenths is null or (>= 0 and <= FightFigures.MostTenths);

    /// <inheritdoc/>
    public bool IsValid() =>
        SuitTenths is >= 0 and <= FightFigures.MostTenths && IsBody(BodyTenths) && Heat is >= 0 and <= FightHeat.Full && Lock is >= 0 and <= FightLock.Full
        && Marked >= 0 && AimsAt >= 0 && ReadyFrom is not null && ReadyFrom.Length <= Abilities
        && (Aims == 0 || (Enum.IsDefined((FightAbility)Aims) && GoesAt > AimsFrom));

    /// <summary>Equal when every field is, the turns of the abilities in the same order.</summary>
    /// <param name="other">The other.</param>
    /// <returns>Whether they are equal.</returns>
    public bool Equals(SavedFight? other) =>
        other is not null
        && (SuitTenths, BodyTenths, Heat, Reckoned, ActsFrom, RepliesFrom) == (other.SuitTenths, other.BodyTenths, other.Heat, other.Reckoned, other.ActsFrom, other.RepliesFrom)
        && (ShowsUntil, Told, Marked, Lock, HiddenSince) == (other.ShowsUntil, other.Told, other.Marked, other.Lock, other.HiddenSince)
        && (Aims, AimsFrom, GoesAt, AimsAt, OnlyWalksUntil) == (other.Aims, other.AimsFrom, other.GoesAt, other.AimsAt, other.OnlyWalksUntil)
        && (AimBeganXCm, AimBeganZCm, SlowedIn, PutBack, HasWorked) == (other.AimBeganXCm, other.AimBeganZCm, other.SlowedIn, other.PutBack, other.HasWorked)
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
        hash.Add((ShowsUntil, Told, Marked, Lock, HiddenSince));
        hash.Add((Aims, AimsFrom, GoesAt, AimsAt, OnlyWalksUntil));
        hash.Add((AimBeganXCm, AimBeganZCm, SlowedIn, PutBack, HasWorked));
        return hash.ToHashCode();
    }
}
