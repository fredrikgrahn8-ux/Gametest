using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Client to server, reliable: the player asks to log out where it stands, or to stay after all. Asking again while the time
/// counts changes nothing, nor does staying when nothing counts. What comes of it is told by <see cref="LeavingNow"/>.
/// </summary>
/// <param name="On">True to log out, false to stay.</param>
[MessagePackObject]
public sealed record LogOutAsk([property: Key(0)] bool On) : IMessage;

/// <summary>
/// Server to client, reliable, to the player itself and never to another: how long a logout takes where it stands, and whether
/// one counts. It comes when a player enters a world where one can log out, and then when any of the three changes.
/// </summary>
/// <param name="SecondsHere">The seconds a logout takes here: 0 in a town; -1 when there is none to be had, as for one who is down.</param>
/// <param name="LeavesAt">The server turn the body goes in; 0 while nothing counts.</param>
/// <param name="ReadyAt">The server turn from which one who came back works and shoots again, which may have passed; 0 for one who did not come back.</param>
[MessagePackObject]
public sealed record LeavingNow(
    [property: Key(0)] int SecondsHere,
    [property: Key(1)] uint LeavesAt,
    [property: Key(2)] uint ReadyAt) : IMessage;
