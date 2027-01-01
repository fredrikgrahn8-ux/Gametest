using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Fights;

/// <summary>One thing that a client shows of a shot: that it is fired, what came of it, or both.</summary>
/// <param name="Shooter">The player who fired it, or 0 when this client does not see who.</param>
/// <param name="Target">The player it was fired at, or 0 while this client does not know whom: then there is no line and no heft.</param>
/// <param name="AtMs">From when it is shown, in milliseconds.</param>
/// <param name="Fires">Whether it is seen fired: the flash and the tracer. The heft is seen when the last round has landed then, and else at once.</param>
/// <param name="Heft">Whether it was a graze, a hit or a bite; null when it did nothing, or when nobody has told of it.</param>
/// <param name="Number">Which one it is, from 1. By it one who looks again knows what is new: two that nobody saw fired can be alike in all else.</param>
/// <param name="Ability">What was fired: a heavy shot is a longer burst (<see cref="ShotsShown.RoundsOf"/>).</param>
/// <param name="By">
/// Of one that is seen fired, how its target was covered, as the server has told: what is seen to be taken of it goes by that (<see cref="Struck"/>). Null when nothing is told of it: for an own light one that has
/// only been pressed, where the window's own rule answers until then; and for one whose harm nobody has said to be taken, of which nothing is said of the cover either.
/// </param>
public readonly record struct ShotSeenNow(int Shooter, int Target, long AtMs, bool Fires, FightHeft? Heft, long Number, FightAbility Ability = FightAbility.ControlledBurst, Covered? By = null);

/// <summary>
/// The shots of a fight as a client shows them, each once: its own light ones at the press, before the server has said anything, and
/// all others as the server tells of them (<see cref="ShotsTold"/>). An own heavy one too: whether it goes is not known before that. It says what and when; how it looks and sounds is for those
/// who read it, and they may be many. It reads no clock. Not thread-safe.
/// </summary>
public sealed class ShotsShown
{
    /// <summary>How many rounds a <see cref="FightAbility.ControlledBurst"/> is: so many flashes and tracers. What it does is of all of them together.</summary>
    public const int Rounds = 3;

    /// <summary>How many rounds the longest burst is, <see cref="FightAbility.CoveringFire"/>.</summary>
    public const int MostRounds = 9;

    /// <summary>From one round to the next, in milliseconds.</summary>
    public const int RoundMs = 70;

    /// <summary>How long a tracer takes, however far it is, in milliseconds.</summary>
    public const int FlightMs = 80;

    /// <summary>How long a flash is, in milliseconds.</summary>
    public const int FlashMs = 50;

    /// <summary>From when a shot is fired to when what it did is seen, in milliseconds: when the last round of a <see cref="FightAbility.ControlledBurst"/> is there, and as many of a longer burst.</summary>
    public const int LandsMs = ((Rounds - 1) * RoundMs) + FlightMs;

    /// <summary>For how long a shot is one of those that are shown, in milliseconds: nothing of it is seen longer.</summary>
    public const int ShownMs = 1_000;

    /// <summary>A shot that is told of more turns than this after it was fired is not shown: had it been told in time, nothing of it would be seen any more.</summary>
    public const int NewsForTurns = ShownMs / TurnClock.TurnMilliseconds;

    /// <summary>For how long what came of an own shot waits for the shot itself to be shown, in milliseconds. They come in the same turn, and in either order.</summary>
    public const int WaitMs = 100;

    /// <summary>How long the sparks of a graze are seen, in milliseconds.</summary>
    public const int GrazeMs = 200;

    /// <summary>How long those of a hit are, in milliseconds.</summary>
    public const int HitMs = 130;

    /// <summary>How long the chips of a bite are, in milliseconds.</summary>
    public const int BiteMs = 600;

    /// <summary>How long the puff on a spent suit is, in milliseconds.</summary>
    public const int PuffMs = 420;

    /// <summary>How long the sparks of a round that strikes a thing are, in milliseconds.</summary>
    public const int StruckMs = 130;

    /// <summary>At most so many are drawn at a time.</summary>
    public const int MostAtATime = 24;

    /// <summary>At most so many flashes light what is round them at a time: a light costs more than all else of a shot.</summary>
    public const int MostLit = 8;

    /// <summary>How many rounds a shot is.</summary>
    /// <param name="ability">What was fired.</param>
    public static int RoundsOf(FightAbility ability) => ability == FightAbility.CoveringFire ? MostRounds : Rounds;

    /// <summary>From when a shot is fired to when its last round is there, in milliseconds.</summary>
    /// <param name="ability">What was fired.</param>
    public static int FiresMs(FightAbility ability) => ((RoundsOf(ability) - 1) * RoundMs) + FlightMs;

    /// <summary>Whether it is an own shot that is shown from the press: a light one. An own heavy one is shown as it is told.</summary>
    /// <param name="shot">The shot.</param>
    /// <param name="ownId">The player's own number.</param>
    public static bool IsOwnPress(ShotSeenNow shot, int ownId) => shot.Fires && shot.Shooter == ownId && RoundsOf(shot.Ability) == Rounds;

    /// <summary>On which side it comes out where nothing else tells: on either about as often, by the shot's number.</summary>
    /// <param name="number">The shot's number, which each client counts for itself: two who see the same shot may see it on either side.</param>
    /// <returns>1 or -1.</returns>
    public static int SideOf(long number) => number * 0.6180339887 % 1 < 0.5 ? 1 : -1;

    // For so long a shot that has been told of is known again. A player who goes to another server is told of the same shot by both within a few turns.
    private const int KnownMs = 5_000;

    private readonly List<Shown> shots = [];

    // Nobody fires twice in a turn. With each is what is shown of it as long as nobody has said whom it was fired at.
    private readonly Dictionary<(int Shooter, uint Turn), (long AtMs, Shown? Unnamed)> known = [];
    private long numbers;

    // What is told of an own shot that has not been shown to go yet.
    private (int Shooter, int Target, FightHeft? Heft, Covered? By, long AtMs)? early;

    /// <summary>What became of a press of the player's own: one that goes is fired, and one that is taken back before anybody has looked never was.</summary>
    /// <param name="shown">What is shown of the press.</param>
    /// <param name="ownId">The player's own number.</param>
    /// <param name="target">The player it was fired at.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Own(PressShown shown, int ownId, int target, long nowMs)
    {
        if (shown.Went)
        {
            var its = early;
            early = null;
            Add(ownId, target == 0 && its is { } told ? told.Target : target, nowMs, fires: true, null, shown.Number, by: its?.By);
            shots[^1].IsTold = its is not null;
            if (its is { Heft: { } heft })
            {
                Add(ownId, its.Value.Target, nowMs + LandsMs, fires: false, heft);
            }
        }
        else
        {
            shots.RemoveAll(s => s.Press == shown.Number && !s.IsSeen);

            // It was not fired, so nothing will be told of it.
            foreach (var shot in shots.Where(s => s.Press == shown.Number))
            {
                shot.IsTold = true;
            }
        }
    }

    /// <summary>
    /// What the server tells of. A shot that has been told of already is left out, but for those of whom nobody is said to have fired them: they cannot be told apart.
    /// Of one that was told of without its target only that is taken, what took of it and what it did: what is seen of it goes on, and does not begin again.
    /// One that is too old (<see cref="NewsForTurns"/>) is left out altogether.
    /// </summary>
    /// <param name="told">What it tells.</param>
    /// <param name="ownId">The player's own number: of an own light shot only what took of it and the heft are new.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Take(ShotsTold told, int ownId, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(told);
        foreach (var old in known.Where(k => nowMs - k.Value.AtMs >= KnownMs).Select(k => k.Key).ToArray())
        {
            known.Remove(old);
        }

        foreach (var shot in told.Shots)
        {
            if (shot.Ago > NewsForTurns)
            {
                continue;
            }

            FightHeft? heft = shot.Target != 0 && (FightHeft)shot.Heft is var it and (FightHeft.Graze or FightHeft.Hit or FightHeft.Bite) ? it : null;
            Covered? by = shot is { Shooter: not 0, Target: not 0 } && (heft is not null || shot.By != 0) && Enum.IsDefined((Covered)shot.By) ? (Covered)shot.By : null;
            var key = (shot.Shooter, unchecked(told.Turn - shot.Ago));
            if (shot.Shooter != 0 && known.TryGetValue(key, out var before))
            {
                if (shot.Target != 0 && before.Unnamed is { } unnamed)
                {
                    known[key] = (before.AtMs, null);
                    Names(unnamed, shot.Target, heft, by, nowMs);
                }

                continue;
            }

            Shown? shown = null;
            var ability = (FightAbility)shot.Ability;
            if (shot.Shooter == ownId && RoundsOf(ability) == Rounds)
            {
                TakeOwn(ownId, shot.Target, heft, by, nowMs);
            }
            else if (shot.Shooter != 0 || heft is not null)
            {
                shown = Add(shot.Shooter, shot.Target, nowMs, fires: shot.Shooter != 0, heft, ability: ability, by: by);
            }

            if (shot.Shooter != 0)
            {
                known.Add(key, (nowMs, shot.Target == 0 ? shown : null));
            }
        }
    }

    /// <summary>What is shown now. It can be asked by many, and as often as they like.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>Each that has begun and is not over, in the order that they came.</returns>
    public IReadOnlyList<ShotSeenNow> Now(long nowMs)
    {
        if (early is { } told && nowMs - told.AtMs >= WaitMs)
        {
            early = null;
            AddHeft(told.Shooter, told.Target, told.AtMs + WaitMs, told.Heft);
        }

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

    /// <summary>Whom this player fires a long burst at, while it still comes out of the muzzle: until then one stands as one aimed, though the aim was over when it went.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The other's number, or 0 when it is not known whom; null for one who fires none.</returns>
    public int? FiresLongAt(int playerId, long nowMs)
    {
        foreach (var one in shots)
        {
            var (shot, sinceMs) = (one.Shot, nowMs - one.Shot.AtMs);
            if (shot.Fires && shot.Shooter == playerId && RoundsOf(shot.Ability) > Rounds && sinceMs >= 0 && sinceMs < FiresMs(shot.Ability) - FlightMs + FlashMs)
            {
                return shot.Target;
            }
        }

        return null;
    }

    /// <summary>Whether this player is seen to fire, whatever and at whomever, until the last round is there: so long all of him faces where he is told to, for the shot comes out of the muzzle as it is drawn (<see cref="Bodies.HeadLeads"/>).</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public bool IsFiring(int playerId, long nowMs) =>
        shots.Exists(s => s.Shot.Fires && s.Shot.Shooter == playerId && nowMs >= s.Shot.AtMs && nowMs - s.Shot.AtMs < FiresMs(s.Shot.Ability));

    /// <summary>Those that are drawn when there are more than can be: the nearest <see cref="MostAtATime"/>.</summary>
    /// <param name="shots">The shots.</param>
    /// <param name="metres">How far off each is.</param>
    /// <returns>At most so many, the nearest first.</returns>
    public static IReadOnlyList<ShotSeenNow> Nearest(IReadOnlyList<ShotSeenNow> shots, Func<ShotSeenNow, double> metres) =>
        [.. shots.OrderBy(metres).Take(MostAtATime)];

    /// <summary>Those of the shots that are drawn: none that has nothing left to be seen, the player's own first, and then the nearest, by the end of its way that is the nearer.</summary>
    /// <param name="shots">The shots.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <param name="ownId">The player's own number.</param>
    /// <param name="muzzle">How far off a player's muzzle is; null for one who is not there or has none.</param>
    /// <param name="chest">How far off a player's chest is; null for one who is not there.</param>
    /// <param name="isSpent">Whether what is seen of a shot is the puff on a spent suit.</param>
    /// <returns>At most <see cref="MostAtATime"/>.</returns>
    public static IReadOnlyList<ShotSeenNow> Drawn(IReadOnlyList<ShotSeenNow> shots, long nowMs, int ownId, Func<int, double?> muzzle, Func<int, double?> chest, Func<ShotSeenNow, bool> isSpent) =>
        Nearest(
            [.. shots.Where(s => nowMs - s.AtMs < Lasts(s, isSpent, ownId))],
            s => s.Shooter == ownId ? -1 : Math.Min(muzzle(s.Shooter) ?? double.MaxValue, chest(s.Target) ?? double.MaxValue));

    /// <summary>From when a shot is shown to when nothing is left of it to be seen.</summary>
    /// <param name="shot">The shot.</param>
    /// <param name="isSpent">Whether what is seen of it is the puff on a spent suit.</param>
    /// <param name="ownId">The player's own number: of an own shot that is only pressed the window may see a part taken.</param>
    /// <returns>How long that is, in milliseconds.</returns>
    public static int Lasts(ShotSeenNow shot, Func<ShotSeenNow, bool> isSpent, int ownId = 0) => Math.Max(
        shot.Fires ? FiresMs(shot.Ability) + (MayBeTaken(shot, ownId) ? StruckMs : 0) : 0,
        shot.Heft is null ? 0 : (shot.Fires ? LandsMs : 0) + shot.Heft switch
        {
            _ when isSpent(shot) => PuffMs,
            FightHeft.Graze => GrazeMs,
            FightHeft.Bite => BiteMs,
            _ => HitMs,
        });

    // Whether a thing may be struck by it, as far as is known here.
    private static bool MayBeTaken(ShotSeenNow shot, int ownId) => shot.By is { } by ? by != Covered.Open : IsOwnPress(shot, ownId);

    // Of an own shot only what came of it is new, with what took of it, and at whom it was, if that was not known when it was fired. Of the rounds that are gone nothing is
    // changed; those that are left go by what is told. When it says nothing of the cover the window's own answer stands.
    private void TakeOwn(int ownId, int target, FightHeft? heft, Covered? by, long nowMs)
    {
        var last = shots.FindLast(s => s.Press is not null && s.Shot.Fires);
        if (last is { IsTold: false })
        {
            last.IsTold = true;
            last.Shot = last.Shot with { Target = last.Shot.Target == 0 ? target : last.Shot.Target, By = by };

            // The rounds may still be on their way when the server has said what came of them.
            AddHeft(ownId, target, Math.Max(nowMs, last.Shot.AtMs + LandsMs), heft);
        }
        else if (last is not null && nowMs < last.Shot.AtMs + LandsMs)
        {
            // While one is on its way no other can be about to go.
            AddHeft(ownId, target, nowMs, heft);
        }
        else
        {
            if (early is { } before)
            {
                AddHeft(ownId, before.Target, nowMs, before.Heft);
            }

            early = (ownId, target, heft, by, nowMs);
        }
    }

    // Whom it was fired at is told after it began. The rounds that are left go to him, and what they did is seen as the third lands, or at
    // once when that is over: by itself, for whoever has looked at the shot has seen that nothing was said of it.
    private void Names(Shown shown, int target, FightHeft? heft, Covered? by, long nowMs)
    {
        shown.Shot = shown.Shot with { Target = target, By = by };
        AddHeft(shown.Shot.Shooter, target, Math.Max(nowMs, shown.Shot.AtMs + LandsMs), heft);
    }

    private void AddHeft(int shooter, int target, long atMs, FightHeft? heft)
    {
        if (heft is not null)
        {
            Add(shooter, target, atMs, fires: false, heft);
        }
    }

    private Shown Add(int shooter, int target, long atMs, bool fires, FightHeft? heft, byte? press = null, FightAbility ability = FightAbility.ControlledBurst, Covered? by = null)
    {
        var shown = new Shown(new(shooter, target, atMs, fires, heft, ++numbers, ability, by), press);
        shots.Add(shown);
        return shown;
    }

    // The press is null for all that the player has not pressed.
    private sealed class Shown(ShotSeenNow shot, byte? press)
    {
        public ShotSeenNow Shot { get; set; } = shot;

        public byte? Press => press;

        public bool IsSeen { get; set; }

        // Whether what came of an own one has been told, or never will be.
        public bool IsTold { get; set; }
    }
}
