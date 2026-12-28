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
/// press that came a little too early and is kept, when it goes.
/// </summary>
/// <param name="Number">The number of the press.</param>
/// <param name="Why">Why it did not go, a <see cref="FightRefusal"/> as a byte; 0 when it went.</param>
/// <param name="TurnsLeft">Server turns until this ability can go again, as far as waiting goes; 0 when it can now, or never.</param>
[MessagePackObject]
public sealed record PressAnswer(
    [property: Key(0)] byte Number,
    [property: Key(1)] byte Why,
    [property: Key(2)] ushort TurnsLeft) : IMessage;
