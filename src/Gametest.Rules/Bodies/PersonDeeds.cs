using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Bodies;

/// <summary>What a window knows of its own player, for <see cref="PersonDeeds"/>.</summary>
public readonly record struct OwnKnown
{
    /// <summary>The newest job that the server has told of; null before the first.</summary>
    public JobNow? Job { get; init; }

    /// <summary>Whether the connection is up. Without it nothing that was told goes on.</summary>
    public bool IsConnected { get; init; }

    /// <summary>Whether the world has a silo.</summary>
    public bool HasSilo { get; init; }

    /// <summary>Whether work is held (<see cref="WorkHold"/>).</summary>
    public bool HoldsWork { get; init; }

    /// <summary>Whether the player is downed.</summary>
    public bool IsDowned { get; init; }

    /// <summary>Where the player is, in centimetres.</summary>
    public int XCm { get; init; }

    public int ZCm { get; init; }

    /// <summary>How the player wants the work done, where the server has not said how it is.</summary>
    public WorkWay Way { get; init; }

    /// <summary>How long ago the job was told, in milliseconds.</summary>
    public long SinceToldMs { get; init; }

    /// <summary>The speed as shown, in metres a second, and whether the player creeps.</summary>
    public double Speed { get; init; }

    public bool Creeps { get; init; }

    /// <summary>What is carried, in grams, and what of it is in the hands.</summary>
    public int CarriedG { get; init; }

    public InHand Hand { get; init; }

    /// <summary>Whether the server has said that the player's lamp draws from a cell, and what is left in the cells that are carried, from 0 to 1 (<see cref="PersonDeeds.ChargeLeft"/>).</summary>
    public bool IsLampLit { get; init; }

    public double Charge { get; init; }

    /// <summary>Whether another is marked, and whether there is a lock on that one.</summary>
    public bool Marks { get; init; }

    public bool Locks { get; init; }
}

/// <summary>What a window knows of another player.</summary>
/// <param name="Id">The player's number.</param>
/// <param name="XCm">East position in centimetres.</param>
/// <param name="ZCm">North position in centimetres.</param>
/// <param name="Speed">The speed as shown, in metres a second.</param>
/// <param name="IsDowned">Whether the server says that the player is downed.</param>
/// <param name="LocksOnYou">Whether the server warns that the player locks on this one.</param>
public readonly record struct OtherKnown(int Id, int XCm, int ZCm, double Speed, bool IsDowned, bool LocksOnYou);

/// <summary>
/// What each player is drawn doing, by what the server has told and by nothing else. In a game where one judges what others are about, a person drawn at work who only stands there is a false statement; so where the server has
/// not said who does a thing, nobody is drawn doing it. Nothing is kept between two calls.
/// </summary>
public static class PersonDeeds
{
    // How far another is with a step that is not one's own is not told.
    private const double SomewhereInIt = 0.3;

    /// <summary>What the window's own player does.</summary>
    public static PersonSeen OfOwn(in OwnKnown own)
    {
        var step = StepWorked(own);
        return new PersonSeen
        {
            Speed = own.Speed,
            Deed = own.IsDowned ? Deed.Lies : step is { } at ? PersonBearing.OfStep(IsRepair(own), at) : Deed.None,
            GoesOn = !own.IsDowned && step is not null && own.Job!.Working,
            Share = step is { } on ? ShareDone(own, on) : 0,
            Creeps = PersonBearing.SeemsToCreep(own.Speed) || own.Creeps,
            Ready = own.Marks,
            Aims = own.Marks && own.Locks && own.Speed < PersonBearing.CreepsBelow,
            Load = PersonBearing.Load(own.CarriedG),
            Hand = own.Hand,
            IsLampLit = own.IsLampLit,
            Charge = own.Charge,
        };
    }

    /// <summary>What is left in the cells that one carries, as a share of what they hold when full; 0 with none, or where nothing is told of their charge.</summary>
    /// <param name="carried">What is carried.</param>
    /// <param name="chargesWh">The charge of each in watt-hours, in the same order; may be null or short.</param>
    public static double ChargeLeft(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<int>? chargesWh)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var rooms = carried.Select(c => CellThings.CapacityWh(CellThings.KindOf(c))).ToList();
        var left = rooms.Select((room, i) => chargesWh is not null && i < chargesWh.Count ? Math.Clamp(chargesWh[i], 0, room) : 0).Sum();
        return left == 0 ? 0 : (double)left / rooms.Sum();
    }

    /// <summary>What the others do, in the same order.</summary>
    /// <param name="own">What the window knows of its own player.</param>
    /// <param name="others">All the others who are drawn.</param>
    public static IReadOnlyList<PersonSeen> OfOthers(in OwnKnown own, IReadOnlyList<OtherKnown> others)
    {
        ArgumentNullException.ThrowIfNull(others);
        var works = WhoWorks(own, others);
        var known = own;
        return [.. others.Select(o => OfOther(known, o, works is { } one && one.Id == o.Id ? one.Step : null))];
    }

    private static PersonSeen OfOther(in OwnKnown own, in OtherKnown other, int? step) => new()
    {
        Speed = other.Speed,
        Deed = other.IsDowned ? Deed.Lies : step is { } at ? PersonBearing.OfStep(IsRepair(own), at) : Deed.None,
        GoesOn = step is { } on && GoesOn(own, on),
        Share = step is not { } part ? 0 : JobText.StepOf(own.Job!) == part ? ShareDone(own, part) : SomewhereInIt,
        Creeps = PersonBearing.SeemsToCreep(other.Speed),
        Ready = other.LocksOnYou,
        Aims = other.LocksOnYou && other.Speed < PersonBearing.CreepsBelow,
    };

    /// <summary>
    /// Who of the others works, and on which step. This is the one place where that is guessed: the server says which steps another hand keeps (<see cref="JobNow.OthersOn"/>) and not whose hand it is. Only when one step is kept and
    /// one alone stands still within reach is that one drawn at work; else nobody is. It can still be wrong, when the one who works is not perceived and another stands there. When the server says who is on which step, and what a
    /// seen player has in the hands, that answer goes in here and <see cref="OtherKnown"/>, and the guess goes out.
    /// </summary>
    private static (int Id, int Step)? WhoWorks(in OwnKnown own, IReadOnlyList<OtherKnown> others)
    {
        if (own is not { IsConnected: true, HasSilo: true, Job: { } job })
        {
            return null;
        }

        var kept = Enumerable.Range(0, StepsOf(job).Count).Where(i => (job.OthersOn >> i & 1) == 1).ToList();
        var could = others.Where(o => !o.IsDowned && o.Speed < Gait.IdleBelow && Silo.InReach(o.XCm, o.ZCm)).ToList();
        return kept.Count == 1 && could.Count == 1 ? (could[0].Id, kept[0]) : null;
    }

    /// <summary>The step that the own player is at work on; null when at none. A safe run goes on by itself, without work held.</summary>
    private static int? StepWorked(in OwnKnown own)
    {
        if (own is not { IsConnected: true, HasSilo: true, Job: { } job } || !(own.HoldsWork || job.Safely) || !Silo.InReach(own.XCm, own.ZCm))
        {
            return null;
        }

        var step = JobText.StepOf(job);
        return step < StepsOf(job).Count ? step : null;
    }

    // One alone at what needs two holds it, and nothing moves: the server then says that the work stands still.
    private static bool GoesOn(in OwnKnown own, int step) =>
        StepsOf(own.Job!)[step].Hands < 2 || (own.Job!.Working && JobText.StepOf(own.Job) == step);

    private static double ShareDone(in OwnKnown own, int step)
    {
        var job = own.Job!;
        var way = WorkWays.IsWay(job.Way) ? (WorkWay)job.Way : own.Way;
        var ms = ((double)job.TurnsIntoStep * TurnClock.TurnMilliseconds) + (job.Working ? Math.Max(own.SinceToldMs, 0) : 0);
        return Math.Clamp(ms / 1000 / Math.Max(StepsOf(job)[step].In(way).Seconds, 1), 0, 1);
    }

    private static bool IsRepair(in OwnKnown own) => own.Job is { Job: 1 };

    private static IReadOnlyList<JobStep> StepsOf(JobNow job) => job.Job == 1 ? LockRepair.Steps : Silo.Steps;
}

/// <summary>
/// Whether what one carries was changed by one's own hand on the ground, so that the body goes down for it: only when one has just asked to take something up or to put it down. A backpack that the server fills by itself, as when
/// one comes into the match, is no such thing.
/// </summary>
public sealed class StoopsForThings
{
    /// <summary>The answer comes within this many milliseconds, or it was no.</summary>
    public const long AnsweredWithinMs = 1_500;

    private long? askedAtMs;
    private IReadOnlySet<int> had = new HashSet<int>();

    /// <summary>The player asks to take something up, or to put something down.</summary>
    public void Asked(long nowMs) => askedAtMs = nowMs;

    /// <summary>The backpack holds these things now.</summary>
    /// <param name="ids">The things' numbers.</param>
    /// <param name="nowMs">The time, as for <see cref="Asked"/>.</param>
    /// <returns>Whether the body stoops.</returns>
    public bool Carries(IEnumerable<int> ids, long nowMs)
    {
        var now = ids.ToHashSet();
        var isAnswer = !now.SetEquals(had) && askedAtMs is { } asked && nowMs - asked <= AnsweredWithinMs;
        had = now;
        askedAtMs = isAnswer ? null : askedAtMs;
        return isAnswer;
    }
}
