using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// What each player is seen to do: the step it is at, whether that step's work goes on, and what it has in the hands. The
/// cell knows it (<see cref="Work"/>), so no client has to guess it from who stands near. It is told only of an other that
/// a client is told of anyway, and only while eyes at the client's place would see it.
/// </summary>
public sealed partial class Cell
{
    // A member's own copy with what it does as the last counted turn left it. One who is downed does nothing, but may have called for help.
    private Other WithDoing(Other copy, Member member)
    {
        if (member.Condition.Body == BodyState.Downed)
        {
            return copy with { Hands = (byte)(HasDistress && member.CalledAt is not null ? HandsHold.Signal : HandsHold.Nothing) };
        }

        var step = Silo && workedAt is not null ? CurrentJob.Steps.FirstOrDefault(s => s.Keepers.Contains(copy.PlayerId)) : null;
        var goes = step is not null && member.WorkingStep is not null;
        return copy with
        {
            WorkStep = (byte)((step?.Index ?? -1) + 1),
            WorkGoes = goes,
            WorkJob = step is null ? (byte)0 : (byte)JobKindOf(CurrentJob),
            Hands = (byte)InHandsOf(copy.PlayerId, member, step is not null, goes && step!.Needs == 2),
        };
    }

    // The load of a lift that goes on. Whoever works or has the hands in something has let go of the carbine, also just after a shot:
    // at a step of his own he has the tool in the tool hand or nothing, and else nothing. Whoever has the hands free has the carbine
    // while a shot shows, the tool in the tool hand, and else the carbine.
    private HandsHold InHandsOf(int playerId, Member member, bool works, bool lifts)
    {
        if (lifts)
        {
            return HandsHold.Load;
        }

        var inHand = member.Gear.In(GearPlace.Tool) is not (>= 1 and var id) ? (HandsHold?)null
            : KindOf(id) == ThingKind.Torch ? HandsHold.Torch
            : HandsHold.Tool;
        if (works || HandsAreBusy(playerId, member))
        {
            return works ? inHand ?? HandsHold.Nothing : HandsHold.Nothing;
        }

        return TurnsSince(member.ShotTurn, Turn) < AimedShot.ShowsForTurns ? HandsHold.Carbine : inHand ?? HandsHold.Carbine;
    }

    // Whether the receiver sees the other now, by its heat or its light in a clear line.
    private bool IsInSight(Member receiver, Other other, int distanceCm) =>
        (Perceives(receiver, other, distanceCm) & (Channels.Heat | Channels.Light)) != Channels.None;

    // The other as it is told to one who does not see it, but only hears it, has it marked or is warned of it: without what it does.
    private static Other NotSeen(Other shown) =>
        shown with { WorkStep = 0, WorkGoes = false, WorkJob = 0, Hands = (byte)HandsHold.NotTold, Leaves = false, AimGoesAt = 0, AimsAtYou = false };

    // Whether the other takes aim for a heavy shot at the receiver, and the shot gets there: it asks what the shot asks (FightGround), and
    // that is of what is solid and not of the land. The receiver is told of it, and from where, also when it does not see the other. Such a
    // shot reaches farther than one who stands still is seen, and goes over a rise. Behind what is solid the receiver is told of nothing, and
    // whoever steps out just before the shot is hit with hardly any warning.
    private bool IsAimedAt(Member receiver, Other shown) =>
        shown.AimsAtYou && !Behind(shown.State, receiver.State.XCm, receiver.State.ZCm);
}
