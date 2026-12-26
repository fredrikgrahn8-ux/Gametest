namespace Gametest.Generators;

/// <summary>
/// Where the bodies that a feed and a grip meet are on a frame, for one size, in millimetres. It is all that such a part may know of the frame that it is put on: the
/// parts of the other slots need none of it.
/// </summary>
public sealed record WeaponPlaces
{
    /// <summary>Where the grip's axis meets the receiver's underside.</summary>
    public required double GripX { get; init; }

    /// <summary>Where the trigger is.</summary>
    public required double TriggerX { get; init; }

    /// <summary>How far under the receiver the guard round the trigger goes, where it ends behind, which is inside the grip, and where it goes up again in front.</summary>
    public required (double Under, double Rear, double Front) Guard { get; init; }

    /// <summary>Under the chamber: the middle of what feeds it from below, from a side or from above, fore and aft.</summary>
    public required double FeedX { get; init; }

    /// <summary>How long what goes into the frame's own well is, fore and aft, as its cartridges are; and how far under the receiver that well goes.</summary>
    public required (double Long, double Deep) Well { get; init; }

    /// <summary>How long a magazine is asked for, as a share of the frame's usual: one that is not made as the frame's own is made longer or holds more by it.</summary>
    public required double Length { get; init; }

    /// <summary>Half the width at the receiver's underside.</summary>
    public required double UnderHalf { get; init; }

    /// <summary>
    /// Half the width at the height of the bore: from here on a feed stands out to a side. The side is upright on the carbine and round on the rifle, so what comes in aslant ends upright, or a little
    /// further out.
    /// </summary>
    public required double SideHalf { get; init; }

    /// <summary>How far back a bolt goes that is pulled by hand; null where it works by itself.</summary>
    public double? BoltPull { get; init; }

    /// <summary>The magazine that the frame has when nothing else is chosen, as <c>feed-box</c> is on it: a body called <c>magazine</c> and one called <c>base plate</c>.</summary>
    public required OwnPart Box { get; init; }

    /// <summary>How that one comes out.</summary>
    public required Func<CarbineLayout, FeedRemoval> BoxRemoval { get; init; }

    /// <summary>The grip that the frame has when nothing else is chosen, as <c>grip-plain</c> is on it: a body called <c>grip</c>.</summary>
    public required OwnPart Grip { get; init; }
}

/// <summary>What a frame makes of a part whose form is the frame's own: its bodies, and where they wear.</summary>
public sealed record OwnPart(Func<CarbineLayout, IEnumerable<TargetPart>> Build, Func<CarbineLayout, IEnumerable<WearPlace>> Wears);
