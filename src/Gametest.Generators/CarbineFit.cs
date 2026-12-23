namespace Gametest.Generators;

/// <summary>
/// Which parts can be on one weapon together, on a frame in one size, and why not when they cannot. It is asked of the forms themselves: of what a feed or a grip meets in the room that it
/// shares with another slot, in the room of the arms and hands that hold the weapon, on the way that a hand takes the feed out by, and in what the frame must have free. The parts of the other slots
/// keep each to its own room, and go with each other always: see <see cref="CarbineJoint"/>.
/// </summary>
/// <remarks>What has been built for one question is kept for the next, so that a whole list of parts can be asked about while it is opened.</remarks>
public sealed class CarbineFit
{
    private readonly WeaponFrame frame;
    private readonly CarbineLayout layout;
    private readonly Dictionary<CarbinePart, Piece[]> built = [];
    private readonly Dictionary<(CarbinePart Part, bool Turned), string?> alone = [];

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
        var (feed, grip) = (parts[CarbineSlot.Feed], parts[CarbineSlot.Grip]);
        return parts.All.Select(p => p.Refuses(layout, parts)).FirstOrDefault(why => why is not null)
            ?? Alone(feed, parts) ?? Alone(grip, parts)
            ?? Among(feed, parts);
    }

    /// <summary>What is wrong with a feed or a grip on this frame, whatever it is put together with but for how the hand holds.</summary>
    private string? Alone(CarbinePart part, CarbineParts parts)
    {
        var turned = parts.TurnsHand;
        if (!alone.TryGetValue((part, turned), out var why))
        {
            alone[(part, turned)] = why = InTheWay(part, parts, turned ? frame.Handling.Turned() : frame.Handling);
        }

        return why;
    }

    private string? InTheWay(CarbinePart part, CarbineParts parts, WeaponHandling handling)
    {
        var own = Built(part);
        var spaces = frame.KeptFree(layout, parts).Where(s => s.For != part.Slot).ToArray();
        foreach (var space in spaces)
        {
            var room = SolidForm.Of(space.Box);
            if (own.Any(b => !space.Holds.Contains(b.Name) && b.Form.Meets(room)))
            {
                return $"the {part.Name} is in the way of {space.Name}";
            }
        }

        // What the hand closes on is where the hand is.
        var beside = own.Where(b => part.Slot != CarbineSlot.Grip || b.Name != GripBody).ToArray();
        var arms = handling.ArmRooms(layout).Select(a => (Arm: a, Form: SolidForm.Rod(a.From, a.To, a.Radius))).ToArray();
        foreach (var (arm, form) in arms.Where(a => beside.Any(b => b.Form.Meets(a.Form))))
        {
            return $"{arm.Name} is in the way of the {part.Name}";
        }

        if (part.Feeding is not { } feeding)
        {
            return null;
        }

        // On its way out it passes what the weapon always has: the frame, the hand at the grip and its arm, and the line of sight. How far the spine goes is up to the other parts.
        var fixedBodies = frame.Build(layout, CarbineLibrary.Standard.With(part), CarbineLibrary.AllFinishes[0])
            .Where(b => b.Name != SpineBody && !frame.FeedSitsIn.Contains(b.Name)).Select(b => (Name: $"the {b.Name}", Form: SolidForm.Of(b.Mesh), IsSeenThrough: false))
            .Concat(spaces.Where(s => s.For is not null || s.IsLookedThrough).Select(s => (s.Name, Form: SolidForm.Of(s.Box), s.IsLookedThrough)))
            .Concat(arms.Where(a => a.Arm.StaysAtTheGrip).Select(a => (a.Arm.Name, a.Form, false))).ToArray();
        return OnItsWay(feeding, own, fixedBodies) is { } met ? $"{met} is in the way of taking out the {part.Name}" : null;
    }

    /// <summary>What a feed meets of the grip, and of the parts whose room it shares.</summary>
    private string? Among(CarbinePart feed, CarbineParts parts)
    {
        var own = Built(feed);
        foreach (var (other, name, theirs) in Neighbours(feed, parts))
        {
            // It is fastened to a handguard or a stock, and runs into it; what it only stands beside it must be clear of.
            var asked = other is CarbineSlot.Sight or CarbineSlot.Grip ? own : [.. own.Where(b => feed.Feeding!.Moves.Contains(b.Name))];
            bool Met(Piece body) => asked.Any(b => b.Form.Meets(body.Form));
            // Behind the grip it goes up into the stock itself: what it is inside when it sits, it comes out of.
            var sitsIn = feed.Feeding!.Way == FeedWay.BehindGrip && other == CarbineSlot.Stock;
            if (!sitsIn && theirs.Any(Met))
            {
                return $"the {name} is in the way of the {feed.Name}";
            }

            if (OnItsWay(feed.Feeding!, own, [.. theirs.Where(t => !sitsIn || !Met(t)).Select(t => (name, t.Form, false))]) is not null)
            {
                return $"the {name} is in the way of taking out the {feed.Name}";
            }
        }

        return null;
    }

    private IEnumerable<(CarbineSlot Slot, string Name, Piece[] Bodies)> Neighbours(CarbinePart feed, CarbineParts parts)
    {
        foreach (var other in parts.All.Where(p => p.Slot == CarbineSlot.Grip || feed.Shares.Contains(p.Slot)))
        {
            yield return (other.Slot, other.Name, Built(other));
            if (other.Spine(layout).Any())
            {
                // The spine is the part's own as far as it has lengthened it.
                var spine = frame.Build(layout, parts, CarbineLibrary.AllFinishes[0]).Single(b => b.Name == SpineBody);
                yield return (other.Slot, other.Name, [new(SpineBody, SolidForm.Of(spine.Mesh))]);
            }
        }
    }

    /// <summary>The name of the first that a feed meets on its way out from where it sits, or that the hand that takes it has no room for; or null.</summary>
    private string? OnItsWay(CarbineFeed feeding, Piece[] own, (string Name, SolidForm Form, bool IsSeenThrough)[] others)
    {
        var removal = feeding.Removal(layout);
        SolidForm[] moving = [.. own.Where(b => feeding.Moves.Contains(b.Name)).Select(b => b.Form)];
        // The hand may be before the sight for as long as it takes.
        var hand = HandOn(removal);
        return (from place in removal.Places()
                let taken = moving.Select(f => f.Moved(place)).ToArray()
                let holding = hand.Moved(place)
                from other in others
                where taken.Any(other.Form.Meets) || (!other.IsSeenThrough && other.Form.Meets(holding))
                select other.Name).FirstOrDefault();
    }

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
}
