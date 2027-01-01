using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>Constants both sides of the wire agree on.</summary>
public static class Protocol
{
    public const int Version = 53;
    public const int Port = 7777;
    public const string DiscoveryMagic = "gametest-discover";

    /// <summary>
    /// How many turns a client counts in a second: <see cref="PlayerState.Turn"/> goes up by this many each second, so
    /// the cell can take a speed from two states. The client sends one state a turn; a bot sends less often and sets
    /// the turn from the time since its welcome.
    /// </summary>
    public const int ClientTurnsPerSecond = 15;
}

/// <summary>A character's place: centimetres on the ground plane, heading in hundredths of a degree.</summary>
[MessagePackObject]
public readonly record struct State(
    [property: Key(0)] int XCm,
    [property: Key(1)] int ZCm,
    [property: Key(2)] short HeadingCentiDegrees);

[MessagePackObject]
[UnionTag(typeof(PlayerState), 0)]
[UnionTag(typeof(Welcome), 1)]
[UnionTag(typeof(WorldState), 2)]
[UnionTag(typeof(PlayerLeft), 3)]
[UnionTag(typeof(TestInfo), 4)]
[UnionTag(typeof(Mark), 5)]
[UnionTag(typeof(ClearMark), 6)]
[UnionTag(typeof(Fire), 7)]
[UnionTag(typeof(ServerFigures), 8)]
[UnionTag(typeof(Positions), 9)]
[UnionTag(typeof(Rarely), 10)]
[UnionTag(typeof(Effect), 11)]
[UnionTag(typeof(OutOfRange), 12)]
[UnionTag(typeof(PutBack), 13)]
[UnionTag(typeof(TracesNear), 14)]
[UnionTag(typeof(CoarseMarks), 15)]
[UnionTag(typeof(ThingsNear), 16)]
[UnionTag(typeof(PickUp), 17)]
[UnionTag(typeof(PutDown), 18)]
[UnionTag(typeof(GiveThing), 19)]
[UnionTag(typeof(BackpackNow), 20)]
[UnionTag(typeof(PlaceThing), 21)]
[UnionTag(typeof(JobNow), 22)]
[UnionTag(typeof(UseAbility), 23)]
[UnionTag(typeof(AbilityUsed), 24)]
[UnionTag(typeof(DoSafely), 25)]
[UnionTag(typeof(Told), 26)]
[UnionTag(typeof(SellOre), 27)]
[UnionTag(typeof(OutpostNow), 28)]
[UnionTag(typeof(TakeOrder), 29)]
[UnionTag(typeof(DeliverOre), 30)]
[UnionTag(typeof(MoveLocker), 31)]
[UnionTag(typeof(LockerNow), 32)]
[UnionTag(typeof(AtBank), 33)]
[UnionTag(typeof(BuoyCalls), 34)]
[UnionTag(typeof(LetInSoon), 35)]
[UnionTag(typeof(Heard), 36)]
[UnionTag(typeof(OrderNow), 37)]
[UnionTag(typeof(CallForHelp), 38)]
[UnionTag(typeof(EmptyBackpack), 39)]
[UnionTag(typeof(DistressNow), 40)]
[UnionTag(typeof(BackpackNear), 41)]
[UnionTag(typeof(Emptied), 42)]
[UnionTag(typeof(Clothes), 43)]
[UnionTag(typeof(LogOutAsk), 44)]
[UnionTag(typeof(LeavingNow), 45)]
[UnionTag(typeof(TrialNow), 46)]
[UnionTag(typeof(BesidePress), 47)]
[UnionTag(typeof(BesideNow), 48)]
[UnionTag(typeof(ThrowAway), 49)]
[UnionTag(typeof(PressAbility), 50)]
[UnionTag(typeof(PressAnswer), 51)]
[UnionTag(typeof(ShotsTold), 52)]
public interface IMessage
{
}

/// <summary>
/// Client to server, unreliable but for the one that lets go of the work (<see cref="ShotWaits.MustArrive"/>): the client's own state. <paramref name="Lamp"/> is whether the player wants the lamp
/// on; false from an older sender. <paramref name="Work"/> holds three values packed in one byte so that a player's
/// state stays within 24 bytes: <c>press * 8 + way * 2 + (working ? 1 : 0)</c>, where <see cref="Working"/> is whether
/// work is held, <see cref="Way"/> is the way the player wants to work, a <c>Gametest.Logic.Work.WorkWay</c> as a byte
/// (0 safe, 1 quiet, 2 fast), and <see cref="Press"/> which press of the work key it is, so that a let-go and a new press
/// are known by the server also when every state between them was lost. <see cref="Strolls"/> adds 128: the player goes at the
/// calm, upright walk, which no speed tells from a creep. It takes one byte more, and a state without it is as it was before
/// there was a stroll. Build one with <see cref="Of"/>.
/// </summary>
[MessagePackObject]
public sealed record PlayerState(
    [property: Key(0)] uint Turn,
    [property: Key(1)] State State,
    [property: Key(2)] bool Lamp = false,
    [property: Key(3)] byte Work = 0) : IMessage
{
    /// <summary>Whether the work key is held.</summary>
    [IgnoreMember]
    public bool Working => (Work & 1) != 0;

    /// <summary>The way the player wants to work, as a byte; a value above 2 is not a way.</summary>
    [IgnoreMember]
    public byte Way => (byte)((Work >> 1) & 3);

    /// <summary>How many presses of the work key there have been, up to this one; it goes round at <see cref="Presses"/>.</summary>
    [IgnoreMember]
    public byte Press => (byte)((Work >> 3) & (Presses - 1));

    /// <summary>
    /// Whether the player strolls. The server makes of it only what gives off more (<c>Gametest.Logic.Paces.Of</c>), so nobody
    /// is quieter for saying it untruly. One who does not say it is judged by the speed alone.
    /// </summary>
    [IgnoreMember]
    public bool Strolls => (Work & StrollBit) != 0;

    private const byte StrollBit = 128;

    /// <summary>How many presses are told apart: without <see cref="Strolls"/> the byte stays below 128, one byte on the wire.</summary>
    public const int Presses = 16;

    /// <summary>A state with the hold, the wanted way, the press and the stroll packed into <see cref="Work"/>.</summary>
    public static PlayerState Of(uint turn, State state, bool lamp, bool working, byte way, int press = 0, bool strolls = false) =>
        new(turn, state, lamp, (byte)(((press & (Presses - 1)) * 8) + (Math.Min(way, (byte)3) * 2) + (working ? 1 : 0) + (strolls ? StrollBit : 0)));
}

/// <summary>
/// Server to client, reliable: the answer to a login. <paramref name="Helmet"/> is the player's own helmet, a
/// <c>Gametest.Logic.HelmetKind</c> as a byte: 0 simple, 1 sensor. <paramref name="DayMs"/> is the time of day, in
/// milliseconds into the four-hour day (<c>Gametest.Rules.DayClock</c>), and <paramref name="DayFixed"/> whether the
/// preset pins it, so the client does not run it on. <paramref name="Outpost"/> is whether the world has the outpost and
/// its zones, <paramref name="BuoyLine"/> whether the line of buoys stands across the valley, and <paramref name="Car"/>
/// whether the world has the fallen lift car.
/// <paramref name="Lamp"/> is whether the body stands there with its lamp lit, for one who comes back to it: the client goes on
/// wanting it.
/// <paramref name="Fight"/> is the text of cluster/fight.json (<c>Gametest.Rules.Fights.FightFile</c> reads it) where one fights
/// by its rules, and null in every other world.
/// </summary>
[MessagePackObject]
public sealed record Welcome(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] uint Turn,
    [property: Key(2)] State Place,
    [property: Key(3)] string ServerCommit,
    [property: Key(4)] byte Helmet = 0,
    [property: Key(5)] uint DayMs = 0,
    [property: Key(6)] bool DayFixed = false,
    [property: Key(7)] byte Weather = 0,
    [property: Key(8)] bool WorkSites = false,
    [property: Key(9)] bool Silo = false,
    [property: Key(10)] bool Outpost = false,
    [property: Key(11)] bool BuoyLine = false,
    [property: Key(12)] bool Car = false,
    [property: Key(13)] bool Lamp = false,
    [property: Key(14)] string? Fight = null) : IMessage;

/// <summary>
/// One other player's state in a <see cref="WorldState"/>: <paramref name="NoticesYou"/> is how this other takes in
/// the receiver (a <c>Gametest.Logic.Perception</c> as a byte, 0 not noticed), and <paramref name="Place"/> the
/// other's preset place number, counted from 1, or 0 when it is not known. Between the servers, in
/// <see cref="ShadowCopies"/>, NoticesYou is 0: each receiver's own cell works it out. <paramref name="YourLock"/> is
/// the receiver's lock on this other in whole percent, rounded down, 0 to 100; 0 when the receiver has not marked it,
/// and always 0 between the servers. <paramref name="Marked"/> is whether the receiver holds a mark on this other, a
/// lock still at 0 % too; always false between the servers. <paramref name="WarnPercent"/> is this other's lock on the
/// receiver in whole percent, rounded down, once it has reached the receiver's helmet's threshold
/// (<c>Gametest.Logic.Helmet.WarnsAt</c>); 0 below it, when this other has no lock on the receiver, and always 0
/// between the servers.
/// <paramref name="Suit"/> is this other's suit, 100 to 0, and <paramref name="Body"/> its body (a
/// <c>Gametest.Logic.BodyState</c> as a byte: 0 healthy, 1 damaged, 2 downed); an other from before the suit is fresh.
/// <para>
/// Keys 7 to 9 and 12 to 17 are for the servers only, and always 0 to a client: <paramref name="Helmet"/> is this
/// other's helmet (a <c>Gametest.Logic.HelmetKind</c> as a byte, 0 simple, 1 sensor), so a lock on it climbs at its
/// rate; <paramref name="LockTarget"/> is the player this other holds a lock on, 0 for none, and
/// <paramref name="LockQuality"/> that lock in tenths of a percent, 0 to 1000, so the target's own cell can warn it.
/// <paramref name="ShotTurn"/> is the server turn of this other's last aimed shot, 0 for none, so a lock on it, on any
/// cell, counts it as running for <c>Gametest.Logic.AimedShot.ShowsForTurns</c> turns after it.
/// <paramref name="ShotTarget"/> and <paramref name="ShotDamage"/> are a shot this other fired in that turn at a
/// player that is not on its own cell: the target, 0 for none, and the damage, 0 to 40. They are sent once, only to
/// the server the target's shadow came from, which applies the hit if the target is its own player.
/// <paramref name="Pace"/> and <paramref name="Ground"/> are this other's pace (a <c>Gametest.Logic.Pace</c> as a
/// byte, 0 still) and the ground under it (a <c>Gametest.Logic.GroundKind</c> as a byte, 0 firm) at its own cell's
/// last verdict, so the receiving cell can work out its signature and whether its own players perceive it.
/// <paramref name="LoadKg"/> (Key 17, for the servers only, 0 to a client and from a server from before the load) is the
/// whole kilograms this other carries, 0 to 255, so the receiving cell works out its sound and vibration with the load.
/// <paramref name="HeardBy"/> (Key 18, likewise for the servers only) is the first buoy that notices this other now, 0 for
/// none, so the receiving cell can tell its own players near that buoy that it calls (<see cref="BuoyCalls"/>).
/// </para>
/// <para>
/// Keys 19 to 22 are what eyes at the receiver's place see this other do, and 0 to a client that does not see it, as when
/// it is only heard: <paramref name="WorkStep"/> is the step of the silo it is at, 1 to 4, and 0 for none, also for one who
/// stands by; <paramref name="WorkGoes"/> whether that step's work goes on now (a lone hand at the lift is at the step, and
/// it does not); <paramref name="WorkJob"/> the job the step is of (a <c>Gametest.Logic.Work.JobKind</c> as a byte: 0 the
/// breaching, 1 the lock's repair); and <paramref name="Hands"/> what it has in the hands (a
/// <c>Gametest.Logic.Things.HandsHold</c> as a byte: 0 not told, 1 nothing, 2 the carbine, 3 the cutting torch, 4 the
/// breaching tool, 5 a load, 6 the distress signal, of one who lies there and has called for help). Between the servers all four are always told.
/// </para>
/// <para>
/// <paramref name="Strolls"/> (Key 23) is whether this other goes at the calm, upright walk when it goes as slowly as a creep:
/// its steps tell it to whoever hears it, so it is told of every other. It is told also while the other stands, so that it
/// does not come late when it goes. False from a sender from before the stroll.
/// </para>
/// <para>
/// <paramref name="Leaves"/> (Key 24) is whether this other's body stands only until its time is over: it has asked to log out,
/// or its window is gone; which of the two is not told. As what it does, it is false to a client that does not see it, and
/// always told between the servers. False from a sender from before one could log out.
/// </para>
/// <para>
/// <paramref name="AimGoesAt"/> (Key 25) is the server turn in which the shot goes that this other takes aim for, and 0 while it takes
/// none; so whoever comes to see it in the middle of its aim is told as much as whoever saw it begin. It says when the shot is to go
/// and not that it went, which the shot itself tells (<see cref="ShotsTold"/>). <paramref name="AimsAtYou"/> (Key 26) is whether it is the
/// receiver that this other has marked and aims at. As what it does, both are nothing to a client that does not see it, unless it is
/// the one aimed at and neither anything solid nor land is between: that one is told both from however far away. Between the
/// servers the turn is always told, and AimsAtYou is false: each receiver's own cell works it out from LockTarget. 0 and false from a
/// sender from before the heavy shot.
/// </para>
/// </summary>
[MessagePackObject]
public sealed record Other(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] State State,
    [property: Key(2)] byte NoticesYou = 0,
    [property: Key(3)] byte Place = 0,
    [property: Key(4)] byte YourLock = 0,
    [property: Key(5)] bool Marked = false,
    [property: Key(6)] byte WarnPercent = 0,
    [property: Key(7)] byte Helmet = 0,
    [property: Key(8)] int LockTarget = 0,
    [property: Key(9)] int LockQuality = 0,
    [property: Key(10)] byte Suit = 100,
    [property: Key(11)] byte Body = 0,
    [property: Key(12)] uint ShotTurn = 0,
    [property: Key(13)] int ShotTarget = 0,
    [property: Key(14)] int ShotDamage = 0,
    [property: Key(15)] byte Pace = 0,
    [property: Key(16)] byte Ground = 0,
    [property: Key(17)] byte LoadKg = 0,
    [property: Key(18)] byte HeardBy = 0,
    [property: Key(19)] byte WorkStep = 0,
    [property: Key(20)] bool WorkGoes = false,
    [property: Key(21)] byte WorkJob = 0,
    [property: Key(22)] byte Hands = 0,
    [property: Key(23)] bool Strolls = false,
    [property: Key(24)] bool Leaves = false,
    [property: Key(25)] uint AimGoesAt = 0,
    [property: Key(26)] bool AimsAtYou = false);

/// <summary>
/// Server to client, unreliable: where the other players are, and <paramref name="You"/>, the receiver's own
/// condition; null from a server from before the suit. <paramref name="DayMs"/> is the time of day of the turn, in
/// milliseconds into the four-hour day, and <paramref name="Weather"/> the world's weather
/// (a <c>Gametest.Logic.Weather</c> as a byte: 0 clear, 1 fog, 2 rain).
/// </summary>
[MessagePackObject]
public sealed record WorldState(
    [property: Key(0)] uint Turn,
    [property: Key(1)] Other[] Others,
    [property: Key(2)] You? You = null,
    [property: Key(3)] uint DayMs = 0,
    [property: Key(4)] byte Weather = 0) : IMessage;

/// <summary>
/// The receiver's own condition in a <see cref="WorldState"/>: the suit, 100 to 0, the body (a
/// <c>Gametest.Logic.BodyState</c> as a byte: 0 healthy, 1 damaged, 2 downed), and the damage of the hits that
/// landed on the receiver in this turn, 0 for none. The sensor notices say what each buoy noticed of the receiver, and
/// the signature is the receiver's own pace, ground and channel strengths behind them. A lost world state only loses
/// the flash: the next one has the suit. <paramref name="Zone"/> is the zone the receiver stands in, a
/// <c>Gametest.Logic.Outposts.Zone</c> as a byte, every turn; null in a world without zones.
/// <paramref name="OnlyWalksTurns"/> is for how many turns more the receiver can only walk, since a shot slowed it, every turn; 0
/// for one who goes as it likes.
/// </summary>
[MessagePackObject]
public sealed record You(
    [property: Key(0)] byte Suit,
    [property: Key(1)] byte Body,
    [property: Key(2)] byte HitDamage,
    [property: Key(3)] SensorNotice[]? Sensors = null,
    [property: Key(4)] OwnSignature? Signature = null,
    [property: Key(5)] byte? Zone = null,
    [property: Key(6)] ushort OnlyWalksTurns = 0);

/// <summary>
/// What one sensor of the world noticed of the receiver at its last verdict: the sensor's id, and the channels it
/// noticed as a bit set (1 heat, 2 sound, 4 vibration, 8 light; 0 not noticed).
/// </summary>
[MessagePackObject]
public readonly record struct SensorNotice(
    [property: Key(0)] byte SensorId,
    [property: Key(1)] byte Channels);

/// <summary>
/// The receiver's own signature at the last decision: the pace (a <c>Gametest.Logic.Pace</c> as a byte), the ground
/// under the receiver (a <c>Gametest.Logic.GroundKind</c> as a byte), and the strength of each of the four channels.
/// </summary>
[MessagePackObject]
public readonly record struct OwnSignature(
    [property: Key(0)] byte Pace,
    [property: Key(1)] byte Ground,
    [property: Key(2)] int Heat,
    [property: Key(3)] int Sound,
    [property: Key(4)] int Vibration,
    [property: Key(5)] int Light);

/// <summary>One other player's place in a <see cref="Positions"/>.</summary>
[MessagePackObject]
public readonly record struct Moved(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] State State);

/// <summary>
/// Server to client, unreliable: where some of the other players are in <paramref name="Turn"/>. A turn's others can
/// be split over several of these, each at most <c>Gametest.Rules.Sending.Outbox.MaxPacketBytes</c> encoded and each
/// readable on its own; only the first of a turn carries <paramref name="You"/>. Every one of a turn carries
/// <paramref name="DayMs"/>, the turn's time of day, and <paramref name="Weather"/>, the turn's weather, so the client
/// has them from whichever arrives.
/// </summary>
[MessagePackObject]
public sealed record Positions(
    [property: Key(0)] uint Turn,
    [property: Key(1)] Moved[] Others,
    [property: Key(2)] You? You = null,
    [property: Key(3)] uint DayMs = 0,
    [property: Key(4)] byte Weather = 0) : IMessage;

/// <summary>
/// Server to client, reliable, when one of them changes: the parts of an <see cref="Other"/> that change rarely, with
/// the same meaning as there; what the other does and holds is 0 from a server from before it. <paramref name="Leaves"/> is true
/// for one who is leaving, and else null, as from a server from before it. An aim changes them twice, as it begins and
/// as it ends, besides when he who aims marks another.
/// </summary>
[MessagePackObject]
public sealed record Rarely(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] byte Place,
    [property: Key(2)] byte NoticesYou,
    [property: Key(3)] byte Suit,
    [property: Key(4)] byte Body,
    [property: Key(5)] byte WorkStep = 0,
    [property: Key(6)] bool WorkGoes = false,
    [property: Key(7)] byte WorkJob = 0,
    [property: Key(8)] byte Hands = 0,
    [property: Key(9)] bool Strolls = false,
    [property: Key(10)] bool? Leaves = null,
    [property: Key(11)] uint AimGoesAt = 0,
    [property: Key(12)] bool AimsAtYou = false) : IMessage;

/// <summary>
/// Server to client, reliable, when one of them changes: the receiver's lock and mark on an other, and that other's
/// lock on the receiver, with the same meaning as in <see cref="Other"/>.
/// </summary>
[MessagePackObject]
public sealed record Effect(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] byte YourLock,
    [property: Key(2)] bool Marked,
    [property: Key(3)] byte WarnPercent) : IMessage;

/// <summary>
/// Server to client, reliable: an other is no longer sent to the receiver, but is still in the game. Sent after the
/// cell server's <paramref name="Turn"/>, so a position of that turn or older that arrives later is stale.
/// </summary>
[MessagePackObject]
public sealed record OutOfRange(
    [property: Key(0)] int PlayerId,
    [property: Key(1)] uint Turn = 0) : IMessage;

/// <summary>
/// Server to client, reliable: the ground did not allow the client's last step, so it is not applied. The client goes
/// back to <paramref name="State"/>, its last good state, and sends its next steps from there. <paramref name="Turn"/>
/// is the client turn of that state.
/// </summary>
[MessagePackObject]
public sealed record PutBack(
    [property: Key(0)] uint Turn,
    [property: Key(1)] State State) : IMessage;

/// <summary>
/// Gateway to client, reliable, before the <see cref="Welcome"/>: the player was here a moment ago, and is let in again in
/// <paramref name="Ms"/> milliseconds, when every server has heard that it left.
/// </summary>
[MessagePackObject]
public sealed record LetInSoon(
    [property: Key(0)] int Ms) : IMessage;

/// <summary>Server to client, reliable: a player is gone.</summary>
[MessagePackObject]
public sealed record PlayerLeft(
    [property: Key(0)] int PlayerId) : IMessage;

/// <summary>
/// Server to client, reliable, only when the preset shows the border: the cell server the player is on, and
/// where the borders are.
/// </summary>
[MessagePackObject]
public sealed record TestInfo(
    [property: Key(0)] int CellServer,
    [property: Key(1)] BorderSegment[] Borders) : IMessage;

/// <summary>
/// Server to client, reliable, right after the <see cref="Welcome"/> and only when the preset has "clothes": the suit of each player by number, as
/// <see cref="Gametest.Rules.Bodies.Wardrobe.Words"/> names them. It is a trial of how suits look and changes nothing in the rules; it goes away when a suit is a thing that is put on.
/// </summary>
[MessagePackObject]
public sealed record Clothes(
    [property: Key(0)] string[] Worn) : IMessage;

/// <summary>
/// Client to server, reliable: mark another player within range and start a lock on it. With <see cref="PlayerId"/> 0, as
/// Tab asks and as an older window sends, it is the nearest, and a client that already has a lock, or has no one within
/// range, changes nothing. With an id it is that player, who takes the place of the one that was marked; the one already
/// marked, or one that may not be marked, changes nothing.
/// </summary>
[MessagePackObject]
public sealed record Mark([property: Key(0)] int PlayerId = 0) : IMessage;

/// <summary>Client to server, reliable: let go of the mark; the lock falls to 0 at once. Without a mark it changes nothing.</summary>
[MessagePackObject]
public sealed record ClearMark : IMessage;

/// <summary>
/// Client to server, reliable: an aimed shot at the marked target. A shot that cannot be fired (no mark, out of range,
/// cooling down or downed) changes nothing.
/// </summary>
[MessagePackObject]
public sealed record Fire : IMessage;

/// <summary>
/// Server to client, reliable, every 50 turns: a cell server's load figures for the window just ended. It has no
/// effect on the game and a client ignores it. Times are in microseconds; the bytes are means per client-second,
/// counted as encoded payload lengths without transport headers. <paramref name="Clients"/> is the mean number of
/// players present, rounded. The first nine fields are of the window just ended (the last 50 turns); the bytes are always
/// of the window. <paramref name="Sequence"/> numbers the windows a server has sent, from 1, so the newest of two is the
/// higher. The <c>Run</c> fields are of the whole run so far, counted only over turns with at least one player present:
/// the turns counted, the median and 99th percentile of the time per turn (nearest rank, to 100 microseconds), the longest
/// turn and the longest garbage collection pause.
/// </summary>
[MessagePackObject]
public sealed record ServerFigures(
    [property: Key(0)] int Server,
    [property: Key(1)] int Turns,
    [property: Key(2)] int Clients,
    [property: Key(3)] int MedianTurnMicros,
    [property: Key(4)] int P99TurnMicros,
    [property: Key(5)] int LongestTurnMicros,
    [property: Key(6)] int LongestGcPauseMicros,
    [property: Key(7)] int DownBytesPerClientPerSecond,
    [property: Key(8)] int UpBytesPerClientPerSecond,
    [property: Key(9)] int Sequence,
    [property: Key(10)] int RunTurns,
    [property: Key(11)] int RunMedianTurnMicros,
    [property: Key(12)] int RunP99TurnMicros,
    [property: Key(13)] int RunLongestTurnMicros,
    [property: Key(14)] int RunLongestGcPauseMicros) : IMessage;

/// <summary>The gateway's answer to LAN discovery.</summary>
[MessagePackObject]
public sealed record DiscoveryReply(
    [property: Key(0)] int ProtocolVersion,
    [property: Key(1)] string Commit,
    [property: Key(2)] int? PullRequest);

/// <summary>One footstep in a <see cref="TracesNear"/>: its place, its heading and how fresh it still is.</summary>
[MessagePackObject]
public readonly record struct TraceMark(
    [property: Key(0)] int XCm,
    [property: Key(1)] int ZCm,
    [property: Key(2)] short HeadingCentiDegrees,
    [property: Key(3)] byte FreshPercent);

/// <summary>
/// Server to client, unreliable: the traces near the receiver in <paramref name="Turn"/>, at most
/// <c>Gametest.Logic.TraceField.MaxSent</c>, freshest first. Each one replaces the last, and an empty one clears what
/// the client shows. Its encoded size stays within <c>Gametest.Rules.Sending.Outbox.MaxPacketBytes</c>.
/// </summary>
[MessagePackObject]
public sealed record TracesNear(
    [property: Key(0)] uint Turn,
    [property: Key(1)] TraceMark[] Marks) : IMessage;

/// <summary>
/// One coarse marker in a <see cref="CoarseMarks"/>: the bearing to a strong source beyond the sending range, rounded
/// to 10 degrees, how far it is, rounded to 250 m, and the channels noticed (a <c>Gametest.Logic.Channels</c> as a byte).
/// </summary>
[MessagePackObject]
public readonly record struct CoarseMark(
    [property: Key(0)] short BearingCentiDegrees,
    [property: Key(1)] ushort DistanceMetres,
    [property: Key(2)] byte Channels);

/// <summary>
/// Server to client, unreliable: the coarse markers the receiver's senses reach in <paramref name="Turn"/>, one for each
/// strong source beyond <c>Gametest.Rules.Sending.Outbox.RangeCm</c>. Each one replaces the last, and an empty one
/// clears what the client shows. Its encoded size stays within <c>Gametest.Rules.Sending.Outbox.MaxPacketBytes</c>.
/// </summary>
[MessagePackObject]
public sealed record CoarseMarks(
    [property: Key(0)] uint Turn,
    [property: Key(1)] CoarseMark[] Marks) : IMessage;

/// <summary>
/// One sound in a <see cref="Heard"/>: what makes it (a <c>Gametest.Logic.LoudKind</c> as a byte), the bearing to it rounded to
/// 10 degrees, and how far it is, rounded to 250 m and never less.
/// </summary>
[MessagePackObject]
public readonly record struct HeardSound(
    [property: Key(0)] byte Kind,
    [property: Key(1)] short BearingCentiDegrees,
    [property: Key(2)] ushort DistanceMetres);

/// <summary>
/// Server to client, reliable: what the receiver hears of others in <paramref name="Turn"/>. A shot is told once; an alarm
/// every two seconds while it sounds. Only what reaches the receiver's ears is told, and no more than they give: not where it is, nor who.
/// </summary>
[MessagePackObject]
public sealed record Heard(
    [property: Key(0)] uint Turn,
    [property: Key(1)] HeardSound[] Sounds) : IMessage;

/// <summary>
/// A crate's recipe on the wire: the six recipe numbers, millimetres and density as <see cref="short"/>. The receiver
/// works out the measures with the same generator (<c>Gametest.Logic.Things.CrateMeasures.Of</c>).
/// </summary>
[MessagePackObject]
public readonly record struct CrateRecipeWire(
    [property: Key(0)] short WidthMm,
    [property: Key(1)] short DepthMm,
    [property: Key(2)] short HeightMm,
    [property: Key(3)] short WallMm,
    [property: Key(4)] short DensityKgM3,
    [property: Key(5)] int Seed)
{
    /// <summary>The wire form of a recipe.</summary>
    /// <param name="recipe">The recipe.</param>
    /// <returns>Its six numbers.</returns>
    public static CrateRecipeWire Of(Gametest.Logic.Things.CrateRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return new((short)recipe.WidthMm, (short)recipe.DepthMm, (short)recipe.HeightMm, (short)recipe.WallMm, (short)recipe.DensityKgM3, recipe.Seed);
    }

    /// <summary>The recipe these numbers are; it throws when one is out of range, as the recipe does.</summary>
    /// <returns>The recipe.</returns>
    public Gametest.Logic.Things.CrateRecipe ToRecipe() => new(WidthMm, DepthMm, HeightMm, WallMm, DensityKgM3, Seed);
}

/// <summary>One crate lying on the ground in a <see cref="ThingsNear"/>: its id, its place and its recipe.</summary>
[MessagePackObject]
public readonly record struct ThingSeen(
    [property: Key(0)] int Id,
    [property: Key(1)] int XCm,
    [property: Key(2)] int ZCm,
    [property: Key(3)] CrateRecipeWire Recipe);

/// <summary>
/// Server to client, unreliable: the crates on the ground within <c>Gametest.Rules.Sending.Outbox.RangeCm</c> of the
/// receiver in <paramref name="Turn"/>, the nearest at most <c>Gametest.Rules.Cell.MaxThingsSent</c>. Each one replaces
/// the last, and an empty one clears what the client shows. Its encoded size stays within
/// <c>Gametest.Rules.Sending.Outbox.MaxPacketBytes</c>.
/// </summary>
[MessagePackObject]
public sealed record ThingsNear(
    [property: Key(0)] uint Turn,
    [property: Key(1)] ThingSeen[] Things) : IMessage;

/// <summary>
/// Client to server, reliable: pick up the crate <paramref name="ThingId"/>, which must lie within
/// <c>Gametest.Rules.Cell.PickUpReachCm</c> of the player's feet; 0 for the nearest crate in reach. The answer is a
/// <see cref="BackpackNow"/>, once the ledger has booked it or when it is refused.
/// </summary>
[MessagePackObject]
public sealed record PickUp([property: Key(0)] int ThingId) : IMessage;

/// <summary>
/// Client to server, reliable: put the carried crate <paramref name="ThingId"/> down at the player's feet; 0 for the
/// first crate carried. The answer is a <see cref="BackpackNow"/>. Only a bots' world does it (<see cref="Preset.HandToHand"/>);
/// in any other the answer is that it is not free.
/// </summary>
[MessagePackObject]
public sealed record PutDown([property: Key(0)] int ThingId) : IMessage;

/// <summary>
/// Client to server, reliable: hand the carried crate <paramref name="ThingId"/> (0 for the first carried) to the
/// player <paramref name="ToPlayer"/>, who must be on the same cell server within <c>Gametest.Rules.Cell.GiveReachCm</c>.
/// The answer is a <see cref="BackpackNow"/> to both.
/// </summary>
[MessagePackObject]
public sealed record GiveThing(
    [property: Key(0)] int ThingId,
    [property: Key(1)] int ToPlayer) : IMessage;

/// <summary>
/// Client to server, reliable: put the carried thing <paramref name="ThingId"/> in the place <paramref name="Place"/>
/// (a <c>GearPlace</c> as a byte; 0 means into the backpack); thing 0 with a place means the first thing in the
/// backpack that goes there. The move ends after its seconds; the answer is a <see cref="BackpackNow"/>.
/// </summary>
[MessagePackObject]
public sealed record PlaceThing(
    [property: Key(0)] int ThingId,
    [property: Key(1)] byte Place) : IMessage;

/// <summary>
/// Server to client, reliable: how the player's job at the silo stands, sent when the step, the working or the reason
/// for pausing changes. <paramref name="StepsDone"/> is 0 to 4; <paramref name="TurnsIntoStep"/> the turns of the
/// current step done, 0 when all four are done; <paramref name="Working"/> whether work counted on the last turn;
/// <paramref name="Pause"/> a <see cref="JobPause"/> as a byte; <paramref name="Way"/> the way the server counts the
/// work in, a <c>Gametest.Logic.Work.WorkWay</c> as a byte (0 safe, 1 quiet, 2 fast), 0 from an older sender;
/// <paramref name="Ore"/> the silo's ore as the cell server counts it, after the lift what is left in it, -1 from an older sender (the client then shows
/// the full silo); <paramref name="Disturbance"/> the disturbance of the current step that is counting, answered or
/// went off, a <c>Gametest.Logic.Work.DisturbanceKind</c> as a byte (0 none); <paramref name="DisturbancePhase"/> where
/// the player stands to it, a <c>Gametest.Logic.Work.DisturbancePhase</c> as a byte (0 ahead, 1 counting, 2 answered,
/// 3 went off); <paramref name="Alarm"/> whether the player's alarm sounds. The last three are 0, 0 and false from an
/// older sender. Also sent when the disturbance, its phase or the alarm changes. <paramref name="OtherHand"/> whether
/// the step in progress has turns worked by another player, so that working it starts it over; false from an older
/// sender. <paramref name="Safely"/> whether the player is doing it all safely; <paramref name="SafelyWhy"/> a
/// <c>Gametest.Logic.Work.SafelyReason</c> as a byte, why a run was refused or stopped, 0 for none; false and 0 from
/// an older sender. With steps side by side, <paramref name="Step"/> is the step the player is on, 0 to 4 (null from an
/// older sender: the steps done); <paramref name="DoneSteps"/> the steps done as a bit per step, bit 0 the first (null
/// from an older sender: the first <paramref name="StepsDone"/> steps); <paramref name="OthersOn"/> the steps another
/// hand keeps, a bit per step, 0 from an older sender; <paramref name="DisturbanceElsewhere"/> whether a disturbance
/// counts on a step other than the player's, false from an older sender.
/// <paramref name="Carried"/> the ore the player holds: 0 until the ore tank is aboard (or when the hands took nothing),
/// the player's share once taken, null from an older sender or a cell that does not take ore;
/// <paramref name="OneAnchor"/> whether the lift lies on one anchor point, false from an older sender.
/// <paramref name="Job"/> a <c>Gametest.Logic.Work.JobKind</c> as a byte, 0 (breaching) from an older sender; with 1
/// (the lock's repair) <paramref name="StepsDone"/> and the steps are the repair's three, <paramref name="LockNow"/>
/// and <paramref name="LockMax"/> the silo lock's durability (null and 0 from an older sender or from a cell without the
/// repair), <paramref name="LockLowered"/> what the repair's fast steps have lowered its maximum so far, 0 from an
/// older sender. <paramref name="Inside"/> how many things lie in the silo (255 for more), 0 from an older sender.
/// </summary>
[MessagePackObject]
public sealed record JobNow(
    [property: Key(0)] byte StepsDone,
    [property: Key(1)] int TurnsIntoStep,
    [property: Key(2)] bool Working,
    [property: Key(3)] byte Pause,
    [property: Key(4)] byte Way = 0,
    [property: Key(5)] int Ore = -1,
    [property: Key(6)] byte Disturbance = 0,
    [property: Key(7)] byte DisturbancePhase = 0,
    [property: Key(8)] bool Alarm = false,
    [property: Key(9)] bool OtherHand = false,
    [property: Key(10)] bool Safely = false,
    [property: Key(11)] byte SafelyWhy = 0,
    [property: Key(12)] byte? Step = null,
    [property: Key(13)] byte? DoneSteps = null,
    [property: Key(14)] byte OthersOn = 0,
    [property: Key(15)] bool DisturbanceElsewhere = false,
    [property: Key(16)] int? Carried = null,
    [property: Key(17)] bool OneAnchor = false,
    [property: Key(18)] byte Job = 0,
    [property: Key(19)] int? LockNow = null,
    [property: Key(20)] int LockMax = 0,
    [property: Key(21)] int LockLowered = 0,
    [property: Key(22)] byte Inside = 0) : IMessage;

/// <summary>
/// Client to server, reliable: the player wants to do the silo all safely (<paramref name="On"/>) or to stop. The
/// answer is the next <see cref="JobNow"/>.
/// </summary>
[MessagePackObject]
public sealed record DoSafely([property: Key(0)] bool On) : IMessage;

/// <summary>
/// Client to server, reliable: press the ability <paramref name="Slot"/> (1 or 2) of the tool <paramref name="ThingId"/>,
/// which must be in the player's tool hand. The answer is an <see cref="AbilityUsed"/>, or a <see cref="BackpackNow"/>
/// with a refusal.
/// </summary>
[MessagePackObject]
public sealed record UseAbility(
    [property: Key(0)] int ThingId,
    [property: Key(1)] byte Slot) : IMessage;

/// <summary>
/// Server to client, reliable, to the presser only: the press of the ability <paramref name="Slot"/> of the tool
/// <paramref name="ThingId"/> was heard. It changes nothing else.
/// </summary>
[MessagePackObject]
public sealed record AbilityUsed(
    [property: Key(0)] int ThingId,
    [property: Key(1)] byte Slot) : IMessage;

/// <summary>Why held work counts nothing, as a byte in <see cref="JobNow"/>.</summary>
public enum JobPause : byte
{
    /// <summary>Nothing pauses the work.</summary>
    None = 0,

    /// <summary>The player is beyond the silo's reach.</summary>
    OutOfReach = 1,

    /// <summary>The player is walking.</summary>
    NotStill = 2,

    /// <summary>The player is swapping tools.</summary>
    HandsBusy = 3,

    /// <summary>Another player holds the silo.</summary>
    OtherHand = 4,

    /// <summary>The player keeps a step that needs two hands, and no second hand works it with the player.</summary>
    SecondHand = 5,

    /// <summary>What is left is a step another player has begun, and the key has been held since before the player's own last step ended: it takes that step over only when let go and pressed again.</summary>
    PressAgain = 6,

    /// <summary>The player has just come back after its body had gone, and works from <see cref="LeavingNow.ReadyAt"/>.</summary>
    JustBack = 7,
}

/// <summary>Why the server refused a <see cref="PickUp"/>, <see cref="PutDown"/>, <see cref="GiveThing"/>, <see cref="PlaceThing"/>, <see cref="UseAbility"/>, <see cref="MoveLocker"/> or <see cref="AtBank"/>, as a byte in <see cref="BackpackNow"/>.</summary>
public enum ThingRefusal : byte
{
    /// <summary>Nothing was refused.</summary>
    None = 0,

    /// <summary>No crate, or not that one, lies within reach.</summary>
    OutOfReach = 1,

    /// <summary>The crate would take the backpack past its weight.</summary>
    TooHeavy = 2,

    /// <summary>Every slot of the backpack is taken.</summary>
    NoSlot = 3,

    /// <summary>The player does not carry that crate.</summary>
    NotYours = 4,

    /// <summary>Someone else has it, or a change of its owner is on its way.</summary>
    NotFree = 5,

    /// <summary>The receiver is not on this cell server, or not within reach.</summary>
    NoOneToGive = 6,

    /// <summary>The thing does not go in that place.</summary>
    DoesNotGoThere = 7,

    /// <summary>Another thing is already in that place.</summary>
    PlaceTaken = 8,

    /// <summary>A move of this player's is still under way.</summary>
    Busy = 9,

    /// <summary>Thing 0 was asked for, and nothing in the backpack goes there.</summary>
    NothingGoesThere = 10,

    /// <summary>The thing is not in the tool hand.</summary>
    NotInHand = 11,

    /// <summary>The tool has no ability in that slot (not 1 or 2).</summary>
    NoSuchAbility = 12,

    /// <summary>The player carries as many things as go along from the locker already.</summary>
    EnoughAlong = 13,

    /// <summary>No full pack or cassette is carried: the bank takes no other.</summary>
    NothingSealed = 14,

    /// <summary>The account has fewer cells than were asked for.</summary>
    TooFewCells = 15,

    /// <summary>The vault has no such casing left.</summary>
    NoCasing = 16,

    /// <summary>Every slot of what stands open beside the backpack, and that the thing was to go into, is taken.</summary>
    NoSlotBeside = 17,
}

/// <summary>
/// Server to client, reliable: the crates the receiver carries now (each with its recipe; its place is 0, 0), and
/// <paramref name="Refusal"/>, a <see cref="ThingRefusal"/> as a byte, 0 when nothing was refused. Sent after a
/// welcome and a hand-over, whenever the carried crates change, and whenever an action is refused.
/// <paramref name="ChargesWh"/> is the charge in Wh of each entry of <paramref name="Carried"/>, in the same order
/// (0 for a crate); null from an older sender. <paramref name="LampThingId"/> is the id of the carried cell the lamp
/// draws from now, 0 when the lamp is off or out. <paramref name="Places"/> is the place of each entry of
/// <paramref name="Carried"/>, in the same order (0 is the backpack; null or short reads 0). A move under way is
/// <paramref name="MovingThingId"/> going to <paramref name="MovingTo"/> with <paramref name="MovingTurnsLeft"/> server
/// turns to go; all 0 when none. <paramref name="Ore"/> is the ore the receiver carries, which weighs
/// (<c>Gametest.Logic.Outposts.Ore</c>), and <paramref name="CellsWh"/> its cells in Wh, which do not: both as the ledger
/// has them, 0 from an older sender. Sent when either changes.
/// </summary>
[MessagePackObject]
public sealed record BackpackNow(
    [property: Key(0)] ThingSeen[] Carried,
    [property: Key(1)] byte Refusal,
    [property: Key(2)] int[]? ChargesWh = null,
    [property: Key(3)] int LampThingId = 0,
    [property: Key(4)] byte[]? Places = null,
    [property: Key(5)] int MovingThingId = 0,
    [property: Key(6)] byte MovingTo = 0,
    [property: Key(7)] int MovingTurnsLeft = 0,
    [property: Key(8)] int Ore = 0,
    [property: Key(9)] long CellsWh = 0) : IMessage;
