using Gametest.Client.Audio;
using Gametest.Generators;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;
using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What the match tells the ear, and nothing else of the match's: it only reads. All that it gives is what the server has told this
/// client or what the player does itself. An event is found by comparing with the last frame, so the match need not know of it.
/// </summary>
public partial class Match
{
    private const double SiloHeardMetres = 4600;
    internal const double OutpostHeardMetres = 200;
    private const double LandLookedAtEverySeconds = 1;
    private const double LinesLookedAtEverySeconds = 0.5;

    // The rules have a shot and no weapon that it comes from: it is heard as the carbine's first example, of which it is known how long the barrel is and what sits on it.
    internal static readonly ShotSeen SoundOwnWeapon = SoundOf(CarbineMix.Of(CarbineLibrary.Examples[0]));

    private readonly SoundTally soundTally = new();
    private readonly Dictionary<int, (bool Clear, double AtSeconds)> soundLines = [];
    private double soundLandAt = double.NegativeInfinity;
    private Terrain soundTerrain;

    /// <summary>The match's one line for the sound: adds it, where a run is to be heard.</summary>
    private void AddSound()
    {
        if (!smoke && MatchSound.Wanted(OS.GetCmdlineUserArgs()))
        {
            AddChild(new MatchSound(SoundSees, () => headingDegrees + CameraYawDegrees) { Name = "Sound" });
        }
    }

    private SoundSeen? SoundSees(double seconds)
    {
        if (welcome is null || own is null || finished || !standing)
        {
            return null;
        }

        var (xCm, zCm) = SoundInside(x * 100, z * 100);
        SoundLand(seconds, xCm, zCm);
        soundTally.Take(this, seconds);
        var kind = Ground.SmallWorld.KindAt(xCm, zCm);
        return new SoundSeen
        {
            Seconds = seconds,
            Weather = Enum.IsDefined((Weather)weather) ? (Weather)weather : Weather.Clear,
            DayMs = dayClock.HasTime ? dayClock.Now((long)Time.GetTicksMsec()) : DayClock.NoonMs,
            HeightMetres = Ground.SmallWorld.HeightCm(xCm, zCm) / 100.0,
            Terrain = soundTerrain,
            Ground = kind,
            Surface = LandSteps.On(land, ground.Drawn(x, 0, z), kind, (Weather)weather),
            SpeedMetresPerSecond = ownShownSpeed,
            Strolls = pace.Strolls,
            ArePlain = land is not { IsShown: true },
            LoadKg = CarriedLoad.Kilograms(Math.Max(0, carriedG)),
            Things = soundTally.Things,
            Lamp = lampWanted,
            Outpost = SoundOutpost(xCm, zCm),
            Work = SoundWork(xCm, zCm),
            Walkers = [.. others.Select(o => SoundWalker(o.Key, o.Value.Node, seconds, xCm, zCm))],
            Buoys = [.. SoundBuoys(xCm, zCm)],
            Sites = [.. SoundSites(xCm, zCm)],
            Shot = SoundOwnWeapon with { Id = soundTally.Shots, Place = soundTally.ShotFrom is { } from ? SoundRoughly(from.BearingCentiDegrees, from.DistanceMetres) : null },
            Hits = soundTally.Hits,
            Refusals = soundTally.Refusals,
            Uses = soundTally.Uses,
            Changes = soundTally.Changes,
            Warned = warningLine.Visible,
            Shares = slot is not null,
            Controls = hasControls,
        };
    }

    private static ShotSeen SoundOf(CarbineMix weapon)
    {
        var voice = WeaponVoice.Of(weapon, CarbineBench.Middle());
        return new ShotSeen(0, voice.IsRifle ? ShotWeapon.Rifle : ShotWeapon.Carbine, voice.BarrelMm, voice.Muzzle == MuzzleVoice.Brake ? ShotMuzzle.Brake : ShotMuzzle.Slim);
    }

    // Only where the world has an outpost, as the server has said, and only within what any of its sounds carries.
    private SoundPlace? SoundOutpost(int xCm, int zCm)
    {
        var place = SoundPlaceOf(Outpost.XCm, Outpost.ZCm, xCm, zCm);
        return welcome!.Outpost && place.Metres <= OutpostHeardMetres ? place : null;
    }

    private static (int XCm, int ZCm) SoundInside(double xCm, double zCm) =>
        (GroundView.KeptInside((int)Math.Round(xCm)), GroundView.KeptInside((int)Math.Round(zCm)));

    private static SoundPlace SoundPlaceOf(int xCm, int zCm, int ownXCm, int ownZCm) => new((xCm - ownXCm) / 100.0, (zCm - ownZCm) / 100.0);

    private void SoundLand(double seconds, int xCm, int zCm)
    {
        if (seconds - soundLandAt < LandLookedAtEverySeconds)
        {
            return;
        }

        soundLandAt = seconds;
        soundTerrain = Soundscape.TerrainOf((dx, dz) =>
        {
            var (atX, atZ) = SoundInside(xCm + (dx * 100), zCm + (dz * 100));
            return Ground.SmallWorld.HeightCm(atX, atZ) / 100.0;
        });
    }

    private WalkerSeen SoundWalker(int id, Player node, double seconds, int xCm, int zCm)
    {
        var (atX, atZ) = (ground.WorldCm(node.Position.X), ground.WorldCm(node.Position.Z));
        if (!soundLines.TryGetValue(id, out var line) || seconds - line.AtSeconds > LinesLookedAtEverySeconds)
        {
            soundLines[id] = line = (Sightline.Clear(Ground.SmallWorld, xCm, zCm, atX, atZ), seconds);
        }

        var kind = Ground.SmallWorld.KindAt(atX, atZ);
        return new WalkerSeen(id, SoundPlaceOf(atX, atZ, xCm, zCm), node.ShownSpeed, kind, LandSteps.On(land, node.Position, kind, (Weather)weather), line.Clear, othersTold.GetValueOrDefault(id)?.Strolls ?? false);
    }

    private IEnumerable<BuoySeen> SoundBuoys(int xCm, int zCm)
    {
        const Channels hearing = Channels.Sound | Channels.Vibration;
        foreach (var sensor in buoys.Sensors)
        {
            var place = SoundPlaceOf(sensor.XCm, sensor.ZCm, xCm, zCm);
            if (place.Metres * 100 <= SensorText.ShownWithinCm)
            {
                yield return new BuoySeen(sensor.Id, place, lastYou?.Sensors?.Any(n => n.SensorId == sensor.Id && ((Channels)n.Channels & hearing) != 0) ?? false);
            }
        }
    }

    // Close by the sites that are drawn; farther away only what the server says that the player hears, and only as roughly.
    private IEnumerable<SiteSeen> SoundSites(int xCm, int zCm)
    {
        foreach (var site in workSites.Visible ? WorkSite.InWorld : [])
        {
            var place = SoundPlaceOf(site.XCm, site.ZCm, xCm, zCm);
            if (place.Metres * 100 <= Outbox.RangeCm)
            {
                yield return new SiteSeen(site.Id, place, site.Strengths.Sound);
            }
        }

        foreach (var (mark, i) in coarse.Marks.Select((m, i) => (m, i)))
        {
            if (((Channels)mark.Channels & Channels.Sound) != 0)
            {
                yield return new SiteSeen(1000 + i, SoundRoughly(mark.BearingCentiDegrees, mark.DistanceMetres), 0);
            }
        }
    }

    // Where the server says that it is heard from, and no better than that.
    private static SoundPlace SoundRoughly(double centiDegrees, double metres)
    {
        var bearing = centiDegrees / 100.0 * Math.PI / 180;
        return new SoundPlace(Math.Sin(bearing) * metres, -Math.Cos(bearing) * metres);
    }

    private SiloHeard? SoundWork(int xCm, int zCm)
    {
        // Who has a part in the job is told of its alarm with it; everybody else hears it.
        if (job is null && heardSounds.AlarmNow((long)Time.GetTicksMsec()) is { } alarm)
        {
            return new SiloHeard { Place = SoundRoughly(alarm.BearingCentiDegrees, alarm.DistanceMetres), Alarm = true };
        }

        var place = SoundPlaceOf(Silo.XCm, Silo.ZCm, xCm, zCm);
        if (!welcome!.Silo || place.Metres > SiloHeardMetres)
        {
            return null;
        }

        if (job is not { } now)
        {
            return new SiloHeard { Place = place };
        }

        var phase = (DisturbancePhase)now.DisturbancePhase;
        var counts = phase == DisturbancePhase.Counting && !now.DisturbanceElsewhere;
        var kind = (DisturbanceKind)now.Disturbance;
        return new SiloHeard
        {
            Place = place,
            Job = now.Job == 1 ? JobKind.Repair : JobKind.Breaching,
            Step = JobText.StepOf(now),
            Way = WorkWays.IsWay(now.Way) ? (WorkWay)now.Way : WorkWay.Safe,
            Working = now.Working,
            Done = JobText.DoneOf(now),
            Others = now.OthersOn,
            LockSeconds = counts && kind == DisturbanceKind.LockCountdown ? SoundSecondsLeft(now) : null,
            Binds = counts && kind == DisturbanceKind.CasingBinds,
            Answered = phase == DisturbancePhase.Answered,
            Alarm = now.Alarm,
        };
    }

    private double SoundSecondsLeft(JobNow now)
    {
        const double turnsPerSecond = 1000.0 / TurnClock.TurnMilliseconds;
        var step = JobText.StepOf(now);
        var way = WorkWays.IsWay(now.Way) ? (WorkWay)now.Way : WorkWay.Safe;
        var steps = now.Job == 1 ? LockRepair.Steps : Silo.Steps;
        var disturbance = now.Job == 1 ? Disturbances.ForLockRepair(step, way) : Disturbances.ForSilo(step, way);
        if (disturbance is null || step >= steps.Count)
        {
            return Disturbances.CountdownSeconds;
        }

        var end = disturbance.EndTurn(steps[step].In(way).Seconds, (int)turnsPerSecond) / turnsPerSecond;
        var since = now.Working ? (Time.GetTicksMsec() - Math.Min(Time.GetTicksMsec(), jobAtMs)) / 1000.0 : 0;
        return Math.Max(0, end - (now.TurnsIntoStep / turnsPerSecond) - since);
    }

    // Whether the server will let the shot be fired, by the rule itself and what the client knows: a shot that changes nothing is
    // not to be heard as one.
    private bool SoundCanFire(double secondsSince)
    {
        var nowMs = (long)Time.GetTicksMsec();
        if (!markHeld.Holds(nowMs) || markHeld.Target is not { } target || outpost.RowsOpen || TownShots.Barred(lastYou?.Zone, target.State))
        {
            return false;
        }

        var turns = (int)Math.Min(secondsSince * 1000 / TurnClock.TurnMilliseconds, int.MaxValue);
        var metres = new Vector2((target.State.XCm / 100f) - x, (target.State.ZCm / 100f) - z).Length();
        return AimedShot.CanFire(true, (int)(metres * 100), turns, downed ? BodyState.Downed : BodyState.Healthy);
    }

    /// <summary>Counts what has happened, by looking at what the match shows from one frame to the next.</summary>
    private sealed class SoundTally
    {
        private bool looked;
        private int asked;
        private int heardShot;
        private double shotAt = double.NegativeInfinity;
        private ulong hitAt;
        private ulong refusedAt;
        private ulong usedAt;
        private WorkWay way;
        private ThingSeen[]? carried;

        public int Shots { get; private set; }

        /// <summary>Where the newest shot was heard from; null for the own.</summary>
        public HeardSound? ShotFrom { get; private set; }

        public int Hits { get; private set; }

        public int Refusals { get; private set; }

        public int Uses { get; private set; }

        public int Changes { get; private set; }

        public IReadOnlyList<ThingHeld> Things { get; private set; } = [];

        public void Take(Match match, double seconds)
        {
            Hits += Moved(ref hitAt, match.hitLineAtMs);
            Refusals += Moved(ref refusedAt, match.refusalAtMs);
            Uses += Moved(ref usedAt, match.usedAtMs);
            Changes += Moved(ref way, match.wayWanted);
            TakeShot(match, seconds);
            if (match.heardSounds.LastShot is { } last && Moved(ref heardShot, last.Id) > 0)
            {
                Shots++;
                ShotFrom = last.Sound;
            }

            if (!ReferenceEquals(carried, match.carried))
            {
                carried = match.carried;
                Things = [.. carried.Select(KindOf).OfType<ThingHeld>()];
            }

            looked = true;
        }

        private void TakeShot(Match match, double seconds)
        {
            // Only a press that asked for a shot: the same key is an ability with a tool in hand, and a row in the open locker.
            if (Moved(ref asked, match.shotsAsked) == 0)
            {
                return;
            }

            if (match.SoundCanFire(seconds - shotAt))
            {
                shotAt = seconds;
                Shots++;
                ShotFrom = null;
            }
            else
            {
                Changes++;
            }
        }

        private int Moved<T>(ref T last, T now)
            where T : struct
        {
            var changed = looked && !EqualityComparer<T>.Default.Equals(last, now);
            last = now;
            return changed ? 1 : 0;
        }

        private static ThingHeld? KindOf(ThingSeen thing)
        {
            try
            {
                return new ThingHeld(thing.Id, CellThings.KindOf(thing.Recipe.ToRecipe()));
            }
            catch (ArgumentOutOfRangeException)
            {
                // A recipe out of range is not drawn, and not heard.
                return null;
            }
        }
    }
}
