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

    /// <summary>Whether the player strolls when it goes slowly.</summary>
    public bool Strolls { get; init; }

    /// <summary>What is carried, in grams, and what of it is in the hands.</summary>
    public int CarriedG { get; init; }

    public InHand Hand { get; init; }

    /// <summary>Whether the server has said that the player's lamp draws from a cell, and what is left in the cells that are carried, from 0 to 1 (<see cref="PersonDeeds.ChargeLeft"/>).</summary>
    public bool IsLampLit { get; init; }

    public double Charge { get; init; }

    /// <summary>Whether the hands are at work or in something, so that they fire nothing (<see cref="BusyHands"/>). Then the weapon is down, whoever is marked.</summary>
    public bool HandsBusy { get; init; }

    /// <summary>Whether another is marked, and whether there is a lock on that one.</summary>
    public bool Marks { get; init; }

    public bool Locks { get; init; }

    /// <summary>Whether the player takes aim for a heavy shot, or fires it.</summary>
    public bool TakesAim { get; init; }
}

/// <summary>What a window knows of another player: how fast it is shown to go, and what the server says of it (<see cref="Of"/>).</summary>
public readonly record struct OtherKnown
{
    /// <summary>The speed as shown, in metres a second.</summary>
    public double Speed { get; init; }

    /// <summary>Whether the server says that the player strolls when it goes slowly.</summary>
    public bool Strolls { get; init; }

    /// <summary>Whether the server says that the player is downed.</summary>
    public bool IsDowned { get; init; }

    /// <summary>Whether the server warns that the player locks on this one.</summary>
    public bool LocksOnYou { get; init; }

    /// <summary>Whether the player takes aim for a heavy shot, or fires it, and whether at this one.</summary>
    public bool TakesAim { get; init; }

    public bool TakesAimAtYou { get; init; }

    /// <summary>The step that the player is at, counted from 0; null for one who is at none, and for one who is not seen.</summary>
    public int? Step { get; init; }

    /// <summary>Whether the work of that step goes on, and whether it is of the lock's repair.</summary>
    public bool StepGoes { get; init; }

    public bool IsRepair { get; init; }

    /// <summary>What the player has in the hands.</summary>
    public InHand Hand { get; init; }

    /// <summary>Whether the server says that the player holds no weapon: the load of a lift, or nothing, as whoever works without a tool or has the silo open.</summary>
    public bool HoldsNoWeapon { get; init; }

    /// <summary>What the server's newest word on another comes to.</summary>
    /// <param name="told">It, or null before the first.</param>
    /// <param name="speed">The speed as shown, in metres a second.</param>
    /// <param name="takesAim">Whether the aim that it tells of is still on by the window's own clock (<see cref="Fights.AimTold.IsOn"/>).</param>
    public static OtherKnown Of(Other? told, double speed, bool takesAim = false) => told is null ? new() { Speed = speed } : new()
    {
        Speed = speed,
        Strolls = told.Strolls,
        IsDowned = told.Body == (byte)Gametest.Logic.BodyState.Downed,
        LocksOnYou = told.WarnPercent > 0,
        TakesAim = takesAim,
        TakesAimAtYou = takesAim && told.AimsAtYou,
        Step = told.WorkStep > 0 && told.WorkStep <= PersonDeeds.StepsOf(told.WorkJob).Count ? told.WorkStep - 1 : null,
        StepGoes = told.WorkGoes,
        IsRepair = told.WorkJob == (byte)JobKind.Repair,
        HoldsNoWeapon = (HandsHold)told.Hands is HandsHold.Nothing or HandsHold.Load,
        Hand = (HandsHold)told.Hands switch { HandsHold.Torch => InHand.Torch, HandsHold.Tool => InHand.Tool, _ => InHand.Weapon },
    };
}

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
        var takesAim = own is { TakesAim: true, IsConnected: true, IsDowned: false, HandsBusy: false };
        return new PersonSeen
        {
            Speed = own.Speed,
            Deed = own.IsDowned ? Deed.Lies : step is { } at ? PersonBearing.OfStep(IsRepair(own), at) : Deed.None,
            GoesOn = !own.IsDowned && step is not null && own.Job!.Working,
            Share = step is { } on ? ShareDone(own, on) : 0,
            Creeps = PersonBearing.SeemsToCreep(own.Speed, own.Strolls) || own.Creeps,
            Strolls = own.Strolls,
            Ready = (own.Marks && !own.HandsBusy) || takesAim,
            Aims = ((own.Marks && !own.HandsBusy && own.Locks) || takesAim) && PersonBearing.CanAim(own.Speed),
            TakesAim = takesAim,
            Load = PersonBearing.Load(own.CarriedG),
            HandsBusy = own.HandsBusy,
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
        var known = own;
        return [.. others.Select(o => OfOther(known, o))];
    }

    // Without the connection nothing that was told goes on: whoever lay down lies there, and nobody works.
    private static PersonSeen OfOther(in OwnKnown own, in OtherKnown other)
    {
        var step = own.IsConnected ? other.Step : null;

        // Nobody fires from hands at work, so whoever locks on one or takes aim with them has the weapon down. By what was told last, also when nothing more is told: nobody raises it because the server went.
        var handsAreFree = other is { Step: null, HoldsNoWeapon: false };
        var takesAim = own.IsConnected && handsAreFree && other is { TakesAim: true, IsDowned: false };
        var weaponIsUp = takesAim || (handsAreFree && other.LocksOnYou);
        return new()
        {
            Speed = other.Speed,
            Deed = other.IsDowned ? Deed.Lies : step is { } at ? PersonBearing.OfStep(other.IsRepair, at) : Deed.None,
            GoesOn = !other.IsDowned && step is not null && other.StepGoes,
            Share = step is not { } part ? 0 : own.Job is { } job && IsRepair(own) == other.IsRepair && JobText.StepOf(job) == part ? ShareDone(own, part) : SomewhereInIt,
            Creeps = PersonBearing.SeemsToCreep(other.Speed, other.Strolls),
            Strolls = other.Strolls,
            Ready = weaponIsUp,
            Aims = weaponIsUp && PersonBearing.CanAim(other.Speed),
            TakesAim = takesAim,
            MarksYou = other.LocksOnYou || (takesAim && other.TakesAimAtYou),
            HandsBusy = other.HoldsNoWeapon,
            Hand = other.Hand,
        };
    }

    /// <summary>The step that the own player is at work on; null when at none. A safe run goes on by itself, without work held.</summary>
    private static int? StepWorked(in OwnKnown own)
    {
        if (own is not { IsConnected: true, HasSilo: true, Job: { } job } || !(own.HoldsWork || job.Safely) || !Silo.InReach(own.XCm, own.ZCm))
        {
            return null;
        }

        var step = JobText.StepOf(job);
        return step < StepsOf(job.Job).Count ? step : null;
    }

    private static double ShareDone(in OwnKnown own, int step)
    {
        var job = own.Job!;
        var way = WorkWays.IsWay(job.Way) ? (WorkWay)job.Way : own.Way;
        var ms = ((double)job.TurnsIntoStep * TurnClock.TurnMilliseconds) + (job.Working ? Math.Max(own.SinceToldMs, 0) : 0);
        return Math.Clamp(ms / 1000 / Math.Max(StepsOf(job.Job)[step].In(way).Seconds, 1), 0, 1);
    }

    private static bool IsRepair(in OwnKnown own) => own.Job is { Job: 1 };

    /// <summary>The steps of a job, by its byte on the wire.</summary>
    internal static IReadOnlyList<JobStep> StepsOf(byte job) => job == (byte)JobKind.Repair ? LockRepair.Steps : Silo.Steps;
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
