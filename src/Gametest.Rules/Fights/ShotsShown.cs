using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>One thing that a client shows of a shot: that it is fired, what came of it, or both.</summary>
/// <param name="Shooter">The player who fired it, or 0 when this client does not see who.</param>
/// <param name="Target">The player it was fired at.</param>
/// <param name="AtMs">From when it is shown, in milliseconds.</param>
/// <param name="Fires">Whether it is seen fired: the flash and the tracer. The heft is seen when the last round has landed then, and else at once.</param>
/// <param name="Heft">Whether it was a graze, a hit or a bite; null when it did nothing, or when nobody has told of it.</param>
/// <param name="Number">Which one it is, from 1. By it one who looks again knows what is new: two that nobody saw fired can be alike in all else.</param>
public readonly record struct ShotSeenNow(int Shooter, int Target, long AtMs, bool Fires, FightHeft? Heft, long Number);

/// <summary>
/// The shots of a fight as a client shows them, each once: its own at the press, before the server has said anything, and
/// everybody's as the server tells of them (<see cref="ShotsTold"/>). It says what and when; how it looks and sounds is for those
/// who read it, and they may be many. It reads no clock. Not thread-safe.
/// </summary>
public sealed class ShotsShown
{
    /// <summary>How many rounds a <see cref="FightAbility.ControlledBurst"/> is: so many flashes and tracers. What it does is of all of them together.</summary>
    public const int Rounds = 3;

    /// <summary>From one round to the next, in milliseconds.</summary>
    public const int RoundMs = 70;

    /// <summary>How long a tracer takes, however far it is, in milliseconds.</summary>
    public const int FlightMs = 80;

    /// <summary>How long a flash is, in milliseconds.</summary>
    public const int FlashMs = 50;

    /// <summary>From when a shot is fired to when its last round is there, in milliseconds.</summary>
    public const int LandsMs = ((Rounds - 1) * RoundMs) + FlightMs;

    /// <summary>For how long a shot is one of those that are shown, in milliseconds: nothing of it is seen longer.</summary>
    public const int ShownMs = 1_000;

    /// <summary>At most so many are drawn at a time.</summary>
    public const int MostAtATime = 24;

    // For so long a shot that has been told of is known again. A player who goes to another server is told of the same shot by both within a few turns.
    private const int KnownMs = 5_000;

    private readonly List<Shown> shots = [];
    private readonly Dictionary<(int Shooter, int Target, uint Turn), long> known = [];
    private long numbers;

    /// <summary>What became of a press of the player's own: one that goes is fired, and one that is taken back before anybody has looked never was.</summary>
    /// <param name="shown">What is shown of the press.</param>
    /// <param name="ownId">The player's own number.</param>
    /// <param name="target">The player it was fired at.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Own(PressShown shown, int ownId, int target, long nowMs)
    {
        if (shown.Went)
        {
            Add(ownId, target, nowMs, fires: true, null, shown.Number);
        }
        else
        {
            shots.RemoveAll(s => s.Press == shown.Number && !s.IsSeen);
        }
    }

    /// <summary>What the server tells of. A shot that has been told of already is left out, but for those of whom nobody is said to have fired them: they cannot be told apart.</summary>
    /// <param name="told">What it tells.</param>
    /// <param name="ownId">The player's own number: of an own shot only the heft is new.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Take(ShotsTold told, int ownId, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(told);
        foreach (var old in known.Where(k => nowMs - k.Value >= KnownMs).Select(k => k.Key).ToArray())
        {
            known.Remove(old);
        }

        foreach (var shot in told.Shots)
        {
            if (shot.Shooter != 0 && !known.TryAdd((shot.Shooter, shot.Target, unchecked(told.Turn - shot.Ago)), nowMs))
            {
                continue;
            }

            FightHeft? heft = (FightHeft)shot.Heft is var it and (FightHeft.Graze or FightHeft.Hit or FightHeft.Bite) ? it : null;
            var fires = shot.Shooter != 0 && shot.Shooter != ownId;
            if (fires || heft is not null)
            {
                Add(shot.Shooter, shot.Target, shot.Shooter == ownId ? Landed(ownId, shot.Target, nowMs) : nowMs, fires, heft);
            }
        }
    }

    /// <summary>What is shown now. It can be asked by many, and as often as they like.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>Each that has begun and is not over, in the order that they came.</returns>
    public IReadOnlyList<ShotSeenNow> Now(long nowMs)
    {
        shots.RemoveAll(s => nowMs - s.Shot.AtMs >= ShownMs);
        if (shots.Count == 0)
        {
            return [];
        }

        var now = new List<ShotSeenNow>(shots.Count);
        foreach (var shot in shots.Where(s => s.Shot.AtMs <= nowMs))
        {
            shot.IsSeen = true;
            now.Add(shot.Shot);
        }

        return now;
    }

    /// <summary>Those that are drawn when there are more than can be: the nearest <see cref="MostAtATime"/>.</summary>
    /// <param name="shots">The shots.</param>
    /// <param name="metres">How far off each is.</param>
    /// <returns>At most so many, the nearest first.</returns>
    public static IReadOnlyList<ShotSeenNow> Nearest(IReadOnlyList<ShotSeenNow> shots, Func<ShotSeenNow, double> metres) =>
        [.. shots.OrderBy(metres).Take(MostAtATime)];

    // The own rounds may still be on their way when the server has said what came of them.
    private long Landed(int ownId, int target, long nowMs) =>
        shots.FindLast(s => s.Shot.Fires && s.Shot.Shooter == ownId) is { } last && last.Shot.Target == target ? Math.Max(nowMs, last.Shot.AtMs + LandsMs) : nowMs;

    private void Add(int shooter, int target, long atMs, bool fires, FightHeft? heft, byte? press = null) =>
        shots.Add(new(new(shooter, target, atMs, fires, heft, ++numbers), press));

    // The press is null for all that the player has not pressed.
    private sealed class Shown(ShotSeenNow shot, byte? press)
    {
        public ShotSeenNow Shot => shot;

        public byte? Press => press;

        public bool IsSeen { get; set; }
    }
}
