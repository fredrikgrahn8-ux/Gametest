namespace Gametest.Generators;

/// <summary>
/// Which parts can be on one weapon together, on a frame in one size, and why not when they cannot. It is asked of the forms themselves: of what a feed or a grip meets of the other
/// parts, in the room of the arms and hands that hold the weapon, on the whole way that a hand takes the feed out by, until it is free, and in what the frame must have free. The parts of the
/// other slots keep each to its own room, and go with each other always: see <see cref="CarbineJoint"/>. First of all it is asked whether the frame has their slots and takes them.
/// </summary>
/// <remarks>What has been built for one question is kept for the next, so that a whole list of parts can be asked about while it is opened.</remarks>
public sealed class CarbineFit
{
    private readonly WeaponFrame frame;
    private readonly CarbineLayout layout;
    private readonly Dictionary<CarbinePart, Piece[]> built = [];
    private readonly Dictionary<(CarbinePart Part, bool Turned, double Line), string?> alone = [];
    private readonly Dictionary<(CarbinePart Part, bool Turned), string?> inTheArms = [];

    /// <summary>For the frame's weapons of this size.</summary>
    public CarbineFit(WeaponFrame frame, WeaponSize size)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(size);
        this.frame = frame;
        layout = frame.Layout(size);
    }

    /// <summary>Why these parts cannot be on one weapon, in words such as a player reads, or null when they can.</summary>
    public string? WhyNot(CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (frame.WhyNotFor(parts) is { } other)
        {
            return other;
        }

        var (feed, grip) = (parts[CarbineSlot.Feed], parts[CarbineSlot.Grip]);
        return parts.All.Select(p => p.Refuses(layout, parts)).FirstOrDefault(why => why is not null)
            ?? parts.All.Select(p => NotTaken(p, parts)).FirstOrDefault(why => why is not null)
            ?? (parts.Has(CarbineSlot.Stock) ? InTheArms(parts[CarbineSlot.Stock], Held(parts)) : null) ?? Alone(feed, parts) ?? Alone(grip, parts)
            ?? Among(feed, parts);
    }

    /// <summary>Why the frame does not take a part whatever its form is: it goes into a slot that is not there, or has not been tried; or null.</summary>
    private string? NotTaken(CarbinePart part, CarbineParts parts) =>
        part.Shares.Where(slot => !parts.Has(slot)).Select(slot => $"the {part.Name} goes into the {WeaponFrame.Word(slot)}, and {parts.HasNo(slot)}").FirstOrDefault()
        ?? (!CarbineLibrary.Takes(frame, part) ? $"the {part.Name} does not go on the {frame.Name}" : null);

    /// <summary>
    /// How a body holds a weapon of these parts: with the hand turned where a part asks for it, and also where an arm is in the way of the feed or the grip as the weapon is held usually, and in the way of
    /// neither when it is turned. A hand that holds alone is not turned.
    /// </summary>
    public WeaponHandling Held(CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (frame.Handling.IsOneHanded)
        {
            return frame.Handling;
        }

        var turned = frame.Handling.Turned();
        bool Free(WeaponHandling held) => InTheArms(parts, held) is null;
        return parts.TurnsHand || (!Free(frame.Handling) && Free(turned)) ? turned : frame.Handling;
    }

    /// <summary>Which arm is where some part of these is that the arms come near, or null: the stock, the feed or the grip.</summary>
    private string? InTheArms(CarbineParts parts, WeaponHandling held) =>
        (parts.Has(CarbineSlot.Stock) ? InTheArms(parts[CarbineSlot.Stock], held) : null) ?? InTheArms(parts[CarbineSlot.Feed], held) ?? InTheArms(parts[CarbineSlot.Grip], held);

    private string? InTheArms(CarbinePart part, WeaponHandling held)
    {
        if (!inTheArms.TryGetValue((part, held.IsTurned), out var why))
        {
            // What the hand closes on is where the hand is.
            var beside = Built(part).Where(b => part.Slot != CarbineSlot.Grip || b.Name != GripBody).ToArray();
            var arm = Arms(part.Slot == CarbineSlot.Stock ? held.RoomsBesideTheStock(layout) : held.ArmRooms(layout)).FirstOrDefault(a => beside.Any(b => b.Form.Meets(a.Form))).Arm;
            inTheArms[(part, held.IsTurned)] = why = arm is null ? null : $"{arm.Name} is in the way of the {part.Name}";
        }

        return why;
    }

    private static (ArmRoom Arm, SolidForm Form)[] Arms(IEnumerable<ArmRoom> rooms) => [.. rooms.Select(a => (a, SolidForm.Rod(a.From, a.To, a.Radius)))];

    /// <summary>What is wrong with a feed or a grip on this frame, whatever it is put together with but for how the hand holds and how high the sight's line goes: that is asked to be free, and a sight may have one of its own.</summary>
    private string? Alone(CarbinePart part, CarbineParts parts)
    {
        var held = Held(parts);
        var asked = (part, held.IsTurned, parts[CarbineSlot.Sight].SightAxis(layout));
        if (!alone.TryGetValue(asked, out var why))
        {
            alone[asked] = why = InTheWay(part, parts, held);
        }

        return why;
    }

    private string? InTheWay(CarbinePart part, CarbineParts parts, WeaponHandling handling)
    {
        var own = Built(part);
        // What is kept free for a slot's part is that part's, and also what goes up inside it: the hand is round both.
        var inside = CarbineJoint.InsideOf(part.Feeding?.Way);
        var spaces = frame.KeptFree(layout, parts).Where(s => s.For is not { } slot || (slot != part.Slot && slot != inside)).ToArray();
        foreach (var space in spaces)
        {
            var room = SolidForm.Of(space.Box);
            if (own.Any(b => !space.Holds.Contains(b.Name) && b.Form.Meets(room)))
            {
                return $"the {part.Name} is in the way of {space.Name}";
            }
        }

        if (InTheArms(part, handling) is { } met)
        {
            return met;
        }

        if (part.Feeding is not { } feeding)
        {
            return null;
        }

        if (feeding.Moves.FirstOrDefault(name => own.All(b => b.Name != name)) is { } missing)
        {
            return $"the {part.Name} has no {missing} to take out";
        }

        // On its way out it passes what the weapon always has: the frame, the hand at the grip and its arm, and the line of sight. How far the spine goes is up to the other parts.
        var bodies = frame.Build(layout, CarbineParts.FirstOf(frame).With(part), CarbineLibrary.AllFinishes[0]).Where(b => b.Name != SpineBody).Select(b => new Piece(b.Name, SolidForm.Of(b.Mesh))).ToArray();
        var fixedBodies = bodies.Where(b => !frame.FeedSitsIn.Contains(b.Name)).Select(b => new Obstacle($"the {b.Name}", b.Form))
            .Concat(spaces.Where(s => s.For is not null || s.IsLookedThrough).Select(s => new Obstacle(s.Name, SolidForm.Of(s.Box), s.IsLookedThrough)))
            .Concat(Arms(handling.ArmRooms(layout)).Where(a => a.Arm.StaysAtTheGrip).Select(a => new Obstacle(a.Arm.Name, a.Form)));
        // What it sits in it has to come out of: the frame's well, or what stays of itself.
        var seats = bodies.Where(b => frame.FeedSitsIn.Contains(b.Name)).Concat(own.Where(b => !feeding.Moves.Contains(b.Name)));
        return OnItsWay(part, own, [.. fixedBodies]) ?? StillIn(part, own, seats);
    }

    /// <summary>What a feed meets of the other parts, whether it is made to share their room or not.</summary>
    private string? Among(CarbinePart feed, CarbineParts parts)
    {
        var own = Built(feed);
        // The spine is one piece that the stock and the handguard lengthen.
        var spine = frame.Build(layout, parts, CarbineLibrary.AllFinishes[0]).Single(b => b.Name == SpineBody);
        var inside = CarbineJoint.InsideOf(feed.Feeding!.Way);
        var others = parts.All.Where(p => p != feed).Select(p => (p.Slot, p.Name, Bodies: Built(p))).Append((CarbineSlot.Stock, SpineBody, [new(SpineBody, SolidForm.Of(spine.Mesh))]));
        foreach (var (slot, name, theirs) in others)
        {
            // It is fastened to a handguard, a stock, the spine or the grip that it goes up in, and runs into it; what it only stands beside it must be clear of.
            var stays = slot is CarbineSlot.Sight or CarbineSlot.Grip && slot != inside ? own.Where(b => !feed.Feeding.Moves.Contains(b.Name)).ToArray() : [];
            if (stays.Any(b => theirs.Any(t => t.Form.Meets(b.Form))))
            {
                return $"the {name} is in the way of the {feed.Name}";
            }

            // Behind the grip it goes up into the stock itself, and in the grip into that: what it is inside when it sits, it comes out of.
            var seats = slot == inside ? theirs.Where(t => own.Any(b => feed.Feeding.Moves.Contains(b.Name) && b.Form.Meets(t.Form))).ToArray() : [];
            if ((OnItsWay(feed, own, [.. theirs.Except(seats).Select(t => new Obstacle($"the {name}", t.Form))]) ?? ThroughTheSide(feed, own, seats) ?? StillIn(feed, own, seats)) is { } why)
            {
                return why;
            }
        }

        return null;
    }

    /// <summary>What a feed meets where it sits, or on its way out, or that the hand that takes it has no room for; or null.</summary>
    private string? OnItsWay(CarbinePart feed, Piece[] own, Obstacle[] others)
    {
        var removal = feed.Feeding!.Removal(layout);
        var moving = Moving(feed, own);
        // The hand may be before the sight for as long as it takes.
        var hand = HandOn(removal);
        foreach (var (step, place) in removal.Places().Index())
        {
            var (taken, holding) = (moving.Select(f => f.Moved(place)).ToArray(), hand.Moved(place));
            if (others.FirstOrDefault(o => taken.Any(o.Form.Meets)) is { } met)
            {
                return step == 0 ? $"{met.Name} is in the way of the {feed.Name}" : $"{met.Name} is in the way of taking out the {feed.Name}";
            }

            if (others.FirstOrDefault(o => !o.IsSeenThrough && o.Form.Meets(holding)) is { } narrow)
            {
                return $"{narrow.Name} is in the way of the hand that takes out the {feed.Name}";
            }
        }

        return null;
    }

    /// <summary>What a feed is still in at the end of its way, or null.</summary>
    private string? StillIn(CarbinePart feed, Piece[] own, IEnumerable<Piece> seats)
    {
        var last = feed.Feeding!.Removal(layout).Places().Last();
        var free = Moving(feed, own).Select(f => f.Moved(last)).ToArray();
        return seats.FirstOrDefault(s => free.Any(s.Form.Meets)) is { } holds ? NotFree(feed, holds) : null;
    }

    /// <summary>What of a feed in the grip stands out of its side, so that it could never be drawn out by the foot, or null. The foot itself may be rounded off, and what is there is not asked about.</summary>
    private string? ThroughTheSide(CarbinePart feed, Piece[] own, Piece[] seats)
    {
        const float rounded = 0.012f;
        if (feed.Feeding!.Way != FeedWay.InGrip || seats.FirstOrDefault(s => s.Name == GripBody) is not { } grip)
        {
            return null;
        }

        var (sin, cos) = layout.Lean;
        var (from, down) = (CarbineShapes.At(layout.OnGrip(0).X, layout.OnGrip(0).Y), new System.Numerics.Vector3((float)-sin, (float)-cos, 0));
        var length = grip.Form.Reach(from, down) - rounded;
        return Moving(feed, own).Where(f => f.Meets(grip.Form)).All(f => grip.Form.Sheathes(f, from, down, length)) ? null : NotFree(feed, grip);
    }

    private static string NotFree(CarbinePart feed, Piece of) => $"the {feed.Name} does not come free of the {of.Name}";

    private static SolidForm[] Moving(CarbinePart feed, Piece[] own) => [.. own.Where(b => feed.Feeding!.Moves.Contains(b.Name)).Select(b => b.Form)];

    /// <summary>The fingers that take hold.</summary>
    private static SolidForm HandOn(FeedRemoval removal)
    {
        const float half = 25;
        const double thick = 28;
        return SolidForm.Rod(removal.Hand - half * System.Numerics.Vector3.UnitX, removal.Hand + half * System.Numerics.Vector3.UnitX, thick);
    }

    private const string GripBody = "grip";
    private const string SpineBody = "spine";

    private Piece[] Built(CarbinePart part)
    {
        if (!built.TryGetValue(part, out var own))
        {
            built[part] = own = [.. part.Build(layout).Select(b => new Piece(b.Name, SolidForm.Of(b.Mesh)))];
        }

        return own;
    }

    private sealed record Piece(string Name, SolidForm Form);

    private sealed record Obstacle(string Name, SolidForm Form, bool IsSeenThrough = false);
}
