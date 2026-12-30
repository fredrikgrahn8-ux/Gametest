using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.BotCheck.Trades;

/// <summary>
/// A player without keys: it does what its trade says, at a person's pace. It walks the shortest way past what is solid
/// (<see cref="FootWay"/>), as slowly as its load makes it, in the client turns that have passed since its last step, and it
/// starts from wherever the server says it is. Not thread-safe; it reads no clock.
/// </summary>
/// <param name="window">What the server has told it.</param>
/// <param name="trade">What it lives by.</param>
public sealed class TradeBot(BotWindow window, ITrade trade)
{
    /// <summary>The longest time it walks in one step, in milliseconds: after a late tick it goes on and does not make up for it.</summary>
    public const int LongestStepMs = 300;

    /// <summary>How long it waits to be let in, in seconds, from its first step.</summary>
    public const int LetInWithinSeconds = 30;

    // Less than this nearer is no headway, as for a comrade who comes along.
    private const double HeadwayCm = 50;

    private DateTimeOffset? began;
    private Welcome? welcome;
    private uint turn;
    private double x;
    private double z;
    private short heading;

    // The put-backs it has followed, the goal it has a way to, and the corners left of the way.
    private int followed;
    private State? goal;
    private Queue<State> way = [];

    // The least it has had left to the goal, and when that was.
    private double nearestCm;
    private DateTimeOffset headwayAt;

    // The work key: whether it is down, how many times it has gone down, and the newest job it has answered.
    private bool works;
    private int presses;
    private JobNow? answered;

    private State Place => new((int)Math.Round(x), (int)Math.Round(z), heading);

    private bool There => goal is { } g && (x, z) == (g.XCm, g.ZCm);

    /// <summary>Whether it was refused, was never let in, or has lost its connection: it sends nothing more, whatever comes.</summary>
    public bool IsGone { get; private set; }

    /// <summary>One step at <paramref name="now"/>, some ten a second: the messages to send, the state last; none before the welcome, nor once refused or lost.</summary>
    /// <param name="now">The time, never less than before.</param>
    public IReadOnlyList<IMessage> Step(DateTimeOffset now)
    {
        began ??= now;
        if (IsGone)
        {
            return [];
        }

        if (window.Welcome is not { } let)
        {
            if (now - began >= TimeSpan.FromSeconds(LetInWithinSeconds))
            {
                Refuse($"no welcome in {LetInWithinSeconds} s");
            }

            return [];
        }

        FollowTheServer(let, now);
        LookForHeadway(now);
        var stuck = now - headwayAt >= TimeSpan.FromMilliseconds(ComradeWalk.GivesUpMs);
        var deed = trade.Decide(window, new Feet(Place, There, stuck), now);
        if (deed.Goal != goal)
        {
            goal = deed.Goal;
            LayTheWay();
            (nearestCm, headwayAt) = (LeftCm(), now);
        }

        var next = Math.Max(turn, TurnAt(let, now));
        var seconds = Math.Min((next - turn) / (double)Protocol.Protocol.ClientTurnsPerSecond, LongestStepMs / 1000.0);
        turn = next;
        Walk(CarriedLoad.SpeedCmPerSecond(FootSpeeds.Of(deed.Pace), CarriedG()) * seconds);
        Press(deed.Works);
        return [.. deed.Presses, PlayerState.Of(turn, Place, deed.Lamp, works, (byte)deed.Way, presses, deed.Pace == Pace.Stroll)];
    }

    /// <summary>The connection is lost: the trade ends where it is, for good. A new welcome does not begin it again.</summary>
    /// <param name="why">What there is to say of it.</param>
    public void Lose(string why = "the connection was lost") => Leave(EndReason.Lost, why);

    /// <summary>The connection was refused, or no welcome came: the trade ends before it began, for good.</summary>
    /// <param name="why">What there is to say of it.</param>
    public void Refuse(string why) => Leave(EndReason.NotLetIn, why);

    private void Leave(EndReason reason, string why)
    {
        IsGone = true;
        trade.Finish(reason, why);
    }

    private uint TurnAt(Welcome let, DateTimeOffset now) =>
        let.Turn + (uint)(Math.Max(0, (long)(now - window.WelcomedAt).TotalMilliseconds) * Protocol.Protocol.ClientTurnsPerSecond / 1000);

    // A welcome begins it all anew; a put-back is a new place to go on from, to the same goal.
    private void FollowTheServer(Welcome let, DateTimeOffset now)
    {
        var isLetIn = !ReferenceEquals(let, welcome);
        if (!isLetIn && window.PutBacks == followed)
        {
            return;
        }

        var at = window.At!.Value;
        (x, z, heading) = (at.XCm, at.ZCm, at.HeadingCentiDegrees);
        followed = window.PutBacks;
        if (isLetIn)
        {
            (welcome, turn, goal, headwayAt) = (let, let.Turn, null, now);
        }

        LayTheWay();
    }

    // Without a goal, or at it, there is nothing to get nearer to.
    private void LookForHeadway(DateTimeOffset now)
    {
        var left = LeftCm();
        if (goal is null || There || left < nearestCm - HeadwayCm)
        {
            (nearestCm, headwayAt) = (left, now);
        }
    }

    // Where no way leads it stands, and is stuck in time.
    private void LayTheWay() => way = new(goal is { } to ? FootWay.Between(Place, to) ?? [] : []);

    private double LeftCm()
    {
        var (left, from) = (goal is not null && !There && way.Count == 0 ? double.PositiveInfinity : 0, (X: x, Z: z));
        foreach (var corner in way)
        {
            left += Far(from.X, from.Z, corner);
            from = (corner.XCm, corner.ZCm);
        }

        return left;
    }

    // No farther than to the next corner: the server judges the straight line between two states, which must not cut it.
    private void Walk(double cm)
    {
        if (!way.TryPeek(out var to))
        {
            return;
        }

        var far = Far(x, z, to);
        if (far > cm)
        {
            // Heading h faces (sin h, -cos h) on the ground.
            heading = Heading.Normalise((int)Math.Round(Math.Atan2(to.XCm - x, z - to.ZCm) * 18_000 / Math.PI));
            (x, z) = (x + ((to.XCm - x) * cm / far), z + ((to.ZCm - z) * cm / far));
            return;
        }

        (x, z) = (to.XCm, to.ZCm);
        way.Dequeue();
        heading = way.Count == 0 ? to.HeadingCentiDegrees : heading;
    }

    // The work key goes down when the work begins, and again each time the server asks for a new press.
    private void Press(bool wants)
    {
        var asked = window.Job is { Pause: (byte)JobPause.PressAgain } && !ReferenceEquals(window.Job, answered);
        presses += wants && (!works || asked) ? 1 : 0;
        (works, answered) = (wants, window.Job);
    }

    // As the server counts it (Cell.CarriedG).
    private int CarriedG() => window.Bag is { } bag
        ? Backpack.WeightG([.. bag.Carried.Select(t => CrateMeasures.Of(t.Recipe.ToRecipe()))]) + Ore.WeightG(bag.Ore)
        : 0;

    private static double Far(double fromX, double fromZ, State to) => Math.Sqrt(((to.XCm - fromX) * (to.XCm - fromX)) + ((to.ZCm - fromZ) * (to.ZCm - fromZ)));
}
