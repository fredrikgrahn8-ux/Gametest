using Gametest.Client.Audio;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Gametest.Rules.Fights;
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
    internal const double OutpostHeardMetres = 200;
    private const double LandLookedAtEverySeconds = 1;
    private const double LinesLookedAtEverySeconds = 0.5;
    private const string OwnIsHeard = "the window with the keys is heard again";

    private readonly SoundTally soundTally = new();
    private readonly FightHeard fightHeard = new();
    private readonly HeardWindow heardWindow = new();
    private readonly Dictionary<int, (bool Clear, double AtSeconds)> soundLines = [];
    private string heardLogged = OwnIsHeard;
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

    /// <summary>What the other window has said of which of the two is heard; the log says it in both when it changes.</summary>
    private void LookAtHeard()
    {
        if (handoff?.TakeHears() is { } other && heardWindow.Hear(other))
        {
            handoff.SayHears(other);
        }

        var now = heardWindow.IsHeard ? "this window is heard, without the keys" : heardWindow.IsSilent ? "this window is silent, and the one without the keys is heard" : OwnIsHeard;
        if (now != heardLogged)
        {
            heardLogged = now;
            GD.Print($"sound: {now}");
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
        var seen = new SoundSeen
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
            Shot = ShotSounds.Weapon with { Id = soundTally.Shots, Place = soundTally.ShotFrom is { } from ? SoundRoughly(from.BearingCentiDegrees, from.DistanceMetres) : null, Rounds = fight is not null && soundTally.ShotFrom is null ? ShotsShown.Rounds : 1 },
            Hits = soundTally.Hits > 0 ? [HitSeen.Own(soundTally.Hits)] : [],
            Refusals = soundTally.Refusals,
            Uses = soundTally.Uses,
            Changes = soundTally.Changes,
            Warned = warningLine.Visible,
            Shares = slot is not null,
            Controls = heardWindow.HasKeys,
            OtherHears = heardWindow.OtherHears,
        };
        return fight is null ? seen : SoundFight(seen, xCm, zCm);
    }

    // In a fight each shot is told of by itself, with where it was fired and what came of it: the own hits too.
    private SoundSeen SoundFight(SoundSeen seen, int xCm, int zCm)
    {
        var now = (long)Time.GetTicksMsec();
        seen = seen with { Aims = [.. SoundAims(xCm, zCm, now)] };
        return fightHeard.Look(seen, shots.Now(now), [.. SoundBodies(xCm, zCm)], OwnId, ShotSounds.Weapon, now);
    }

    // Where the thing is struck that takes of a shot, from the own place. What ends in the ground, or in what the window has not been told of, is not heard.
    private (Covered By, SoundPlace Place)? StruckNow(ShotSeenNow shot)
    {
        if (own is null || TakesOf(shot) is not { Stood.Thing: >= 0 } taken || NodeOf(shot.Shooter)?.MuzzleNow is not { } muzzle || NodeOf(shot.Target)?.ChestNow is not { } chest)
        {
            return null;
        }

        var ((xCm, zCm), at) = (WorldCmOf(own.Position), WorldCmOf(EndsNow(taken, muzzle, chest).At));
        return (taken.Stood.By, SoundPlaceOf(at.XCm, at.ZCm, xCm, zCm));
    }

    // For as long as the window is told anything: the own aim as the keys have it, and another's as it is seen.
    private IEnumerable<AimSeen> SoundAims(int xCm, int zCm, long now)
    {
        if (connection?.IsUp != true)
        {
            yield break;
        }

        if (fight?.Aim is { } own)
        {
            yield return new AimSeen(OwnId, null, own.Share(now));
        }

        foreach (var (id, aim) in othersAim)
        {
            if (others.TryGetValue(id, out var other) && AimTold.IsOn(aim.GoesAt, aim.ToldIn, now - aim.AtMs))
            {
                var place = SoundPlaceOf(ground.WorldCm(other.Node.Position.X), ground.WorldCm(other.Node.Position.Z), xCm, zCm);
                yield return new AimSeen(id, place, AimTold.Share(aim.GoesAt, aim.ToldIn, now - aim.AtMs, HeavyAimTurns), othersTold.GetValueOrDefault(id)?.AimsAtYou ?? false);
            }
        }
    }

    // What another aims for is not told, and there is one heavy shot.
    private int HeavyAimTurns => fight?.Figures.Of(FightAbility.CoveringFire)?.AimTurns ?? 0;

    private IEnumerable<BodySeen> SoundBodies(int xCm, int zCm)
    {
        if (lastYou is { } you)
        {
            yield return new BodySeen(OwnId, downed ? BodyState.Downed : (BodyState)you.Body);
        }

        foreach (var (id, other) in others)
        {
            if (othersTold.TryGetValue(id, out var told))
            {
                yield return new BodySeen(id, (BodyState)told.Body, SoundPlaceOf(ground.WorldCm(other.Node.Position.X), ground.WorldCm(other.Node.Position.Z), xCm, zCm));
            }
        }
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
        var now = Time.GetTicksMsec();
        return SiloSounds.Of(new SiloTold
        {
            IsUp = connection?.IsUp ?? false,
            SilentMs = (long)(now - Math.Min(now, lastWorldAtMs)),
            Place = welcome!.Silo ? SoundPlaceOf(Silo.XCm, Silo.ZCm, xCm, zCm) : null,
            Job = job,
            JobAgeMs = (long)(now - Math.Min(now, jobAtMs)),
            AlarmFrom = heardSounds.AlarmNow((long)now) is { } alarm ? SoundRoughly(alarm.BearingCentiDegrees, alarm.DistanceMetres) : null,
        });
    }

    // Whether the server will let the shot be fired, by the rule itself and what the client knows: a shot that changes nothing is
    // not to be heard as one.
    private bool SoundCanFire(double secondsSince)
    {
        var nowMs = (long)Time.GetTicksMsec();
        if (markHeld.ShotTarget(nowMs) is not { } target || outpost.RowsOpen || TownShots.Barred(lastYou?.Zone, target.State))
        {
            return false;
        }

        return ShotIsFired(target, secondsSince * 1000);
    }

    /// <summary>Counts what has happened, by looking at what the match shows from one frame to the next.</summary>
    private sealed class SoundTally
    {
        private bool looked;
        private int asked;
        private int shown;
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
            var before = Shots;
            TakeShot(match, seconds);

            // There is one place for the newest. In a fight many fire, so another's waits a picture where the own takes it.
            if ((match.fight is null || Shots == before) && match.heardSounds.LastShot is { } last && Moved(ref heardShot, last.Id) > 0)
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
            // In a fight the shot is heard as it is shown, and what is not shown is not heard: its own pause is not today's.
            if (Moved(ref shown, match.shotsShown) > 0)
            {
                Shots++;
                ShotFrom = null;
            }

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
