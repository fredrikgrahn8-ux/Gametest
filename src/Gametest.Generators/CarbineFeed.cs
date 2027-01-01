using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// Where a feed goes into a weapon. It says what room the part has, and which other slots' room it goes into: see <see cref="CarbineJoint"/>. <see cref="Through"/> and
/// <see cref="Socket"/> have the same as <see cref="Below"/>, whose place they take under the receiver; what is else about them is told by the rest of <see cref="CarbineFeed"/>.
/// </summary>
public enum FeedWay
{
    /// <summary>Up into the receiver from below.</summary>
    Below,

    /// <summary>In from the left side.</summary>
    Left,

    /// <summary>In on the right, across under the receiver, and out on the left.</summary>
    Through,

    /// <summary>Down on the top, ahead of the sight or under it.</summary>
    Top,

    /// <summary>Up into the stock, behind the grip.</summary>
    BehindGrip,

    /// <summary>Along the barrel, under the handguard: a tube.</summary>
    Forward,

    /// <summary>Into a socket under the receiver, as a cell.</summary>
    Socket,

    /// <summary>Up through the grip, in the hand that holds it: it goes in and comes out at the grip's foot.</summary>
    InGrip,
}

/// <summary>What there is on the receiver's underside, where the frame's own magazine goes in.</summary>
public enum FeedWell
{
    /// <summary>The frame's own well and catch.</summary>
    Frames,

    /// <summary>A flat cover that the frame puts over the hole: the feed is somewhere else.</summary>
    Covered,

    /// <summary>Nothing of the frame's: the feed brings a well of its own, whose body is called <c>magazine well</c>.</summary>
    Feeds,
}

/// <summary>Which way the empty case leaves.</summary>
public enum CaseWay
{
    /// <summary>Out of the port on the right.</summary>
    Right,

    /// <summary>None does: there is no case, or it stays in the feed.</summary>
    None,
}

/// <summary>A place on the way of a feed that is taken out: how far it has been moved in all from where it sits, in millimetres.</summary>
/// <param name="Ahead">Forward.</param>
/// <param name="Up">Upward.</param>
/// <param name="Right">To the right.</param>
/// <param name="Tip">How many degrees it has been tipped about its hinge first: more than nought with its front end up, less with it down.</param>
public readonly record struct FeedStep(double Ahead, double Up, double Right, double Tip = 0);

/// <summary>How a hand takes a feed out; put in, it goes the same way back.</summary>
/// <param name="Hand">The middle of the hand that takes hold of it, in millimetres.</param>
/// <param name="Steps">The places that it passes after the one where it sits. At the last it is free of the weapon.</param>
public sealed record FeedRemoval(Vector3 Hand, IReadOnlyList<FeedStep> Steps)
{
    /// <summary>What it is tipped about, such as a hook at its one end, in millimetres. Only of use where a step tips it.</summary>
    public Vector3 Hinge { get; init; }

    /// <summary>All its places as movements of points in metres, close enough for nothing to be passed unseen: first the one where it sits.</summary>
    internal IEnumerable<Func<Vector3, Vector3>> Places()
    {
        // Shorter than anything that may be in the way is thick.
        const double stride = 12;
        const double turn = 6;
        var before = default(FeedStep);
        yield return p => p;
        foreach (var step in Steps)
        {
            var (ahead, up, right, tip) = (step.Ahead - before.Ahead, step.Up - before.Up, step.Right - before.Right, step.Tip - before.Tip);
            var count = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Sqrt(ahead * ahead + up * up + right * right) / stride, Math.Abs(tip) / turn)));
            for (var i = 1; i <= count; i++)
            {
                var part = (double)i / count;
                var (from, hinge) = (before, Hinge / 1000);
                var by = CarbineShapes.At(from.Ahead + part * ahead, from.Up + part * up, from.Right + part * right);
                var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)((from.Tip + part * tip) * Math.PI / 180));
                yield return p => hinge + Vector3.Transform(p - hinge, turned) + by;
            }

            before = step;
        }
    }
}

/// <summary>What a feed tells beside its form and its wear: where it goes in, what the frame gives way with for it, and how it comes out.</summary>
/// <remarks>
/// <para><b>To make a feed or a grip</b> is to make a file of its own, one entry in <see cref="CarbineLibrary.All"/> and its key in the tests' list of the released.</para>
/// <list type="bullet">
/// <item>It is made of <c>m.Places</c> (<see cref="WeaponPlaces"/>) and never of a frame's own numbers, for it is to fit both weapons. What rooms it has is in <see cref="CarbineJoint"/>.</item>
/// <item>A feed's own well is a body called <c>magazine well</c>: any other name is in the hand's way on the shortest receiver. What comes in aslant begins outside the side, for inside it the bolt goes.</item>
/// <item><see cref="Removal"/> is tried in strides of 12 mm, hand and all; at the last step what <see cref="Moves"/> must be free of what it sat in.</item>
/// <item>A grip's body that the hand closes on is called <c>grip</c>, begins in the underside, and holds the end of the trigger's guard. One that leans otherwise than the measures say, or is held lower, tells so.</item>
/// <item>What the finish decides is told with <see cref="FinishedAs"/>. Brass is for cartridges and contacts, and nothing shines.</item>
/// <item>Where it cannot be, <see cref="CarbineFit"/> says so by itself, in words, and which hold the hand has. Only what the form does not show is refused by the part, as a bolt that is too short.</item>
/// <item>At most 1,500 triangles for a feed and 1,000 for a grip; as many in every size, but for cartridges that are counted.</item>
/// </list>
/// <para>One of each way in plain boxes is in the tests' <c>CarbinePlainFeeds</c>, to begin from.</para>
/// </remarks>
/// <param name="Way">Where it goes in.</param>
public sealed record CarbineFeed(FeedWay Way)
{
    /// <summary>What there is under the receiver.</summary>
    public FeedWell Well { get; init; } = FeedWell.Frames;

    /// <summary>Which way the empty case leaves.</summary>
    public CaseWay Cases { get; init; } = CaseWay.Right;

    /// <summary>Whether the weapon has a port, a bolt and a handle to it. Without them the receiver is smooth there.</summary>
    public bool HasPort { get; init; } = true;

    /// <summary>Whether it is as long whatever the measures say of the magazine: then the bench's slider for that has nothing to move.</summary>
    public bool KeepsItsLength { get; init; }

    /// <summary>The names of those of its bodies that come out; the others stay on the weapon.</summary>
    public required IReadOnlyList<string> Moves { get; init; }

    /// <summary>How they come out.</summary>
    public required Func<CarbineLayout, FeedRemoval> Removal { get; init; }
}
