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
            Hands = (byte)InHandsOf(member, step is not null, goes && step!.Needs == 2),
        };
    }

    // The load of a lift that goes on; the carbine while a shot shows; the tool in the tool hand; and else the carbine, but
    // nothing for one who works a step without its tool, or has the silo open.
    private HandsHold InHandsOf(Member member, bool works, bool lifts)
    {
        if (lifts)
        {
            return HandsHold.Load;
        }

        var tool = member.Gear.In(GearPlace.Tool);
        return TurnsSince(member.ShotTurn, Turn) < AimedShot.ShowsForTurns ? HandsHold.Carbine
            : tool >= 1 && KindOf(tool) == ThingKind.Torch ? HandsHold.Torch
            : tool >= 1 ? HandsHold.Tool
            : works || member.Beside != BesideKind.None ? HandsHold.Nothing
            : HandsHold.Carbine;
    }

    // Whether the receiver sees the other now, by its heat or its light in a clear line.
    private bool IsInSight(Member receiver, Other other, int distanceCm) =>
        (Perceives(receiver, other, distanceCm) & (Channels.Heat | Channels.Light)) != Channels.None;

    // The other as it is told to one who does not see it, but only hears it, has it marked or is warned of it: without what it does.
    private static Other NotSeen(Other shown) =>
        shown with { WorkStep = 0, WorkGoes = false, WorkJob = 0, Hands = (byte)HandsHold.NotTold, Leaves = false };
}
