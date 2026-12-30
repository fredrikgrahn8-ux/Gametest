using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class SoundscapeTests
{
    private const double Frame = 1 / 60.0;
    private static readonly SoundPlace AtSilo = new(2, 0);

    [Fact]
    public void StandingStillInFogIsNearlySilent()
    {
        var heard = Play(5, t => new SoundSeen { Seconds = t, Weather = Weather.Fog });

        Assert.DoesNotContain(heard.Blows, b => b.Sound == Sound.StepGravel);
        Assert.All(heard.LastLoops, l => Assert.True(l.Lufs < -44, $"{l.Sound} {l.Lufs}"));
        Assert.Contains(heard.Blows, b => b.Sound == Sound.FogDrip);
    }

    [Fact]
    public void RainIsHeardOnTheHoodAndOnWhatItFallsOn()
    {
        var onRock = Play(0.1, t => new SoundSeen { Seconds = t, Weather = Weather.Rain, Surface = Underfoot.Rock, Work = new SiloHeard { Place = AtSilo } }).LastLoops;
        var onGrass = Play(0.1, t => new SoundSeen { Seconds = t, Weather = Weather.Rain, Surface = Underfoot.Grass }).LastLoops;

        Assert.Superset(new HashSet<Sound> { Sound.RainHood, Sound.RainGround, Sound.RainStone, Sound.RainMetal }, onRock.Select(l => l.Sound).ToHashSet());
        Assert.DoesNotContain(onGrass, l => l.Sound is Sound.RainStone or Sound.RainMetal);
    }

    [Fact]
    public void TheWindIsHarderInRainAndHigherUpAndNearlyGoneInFog()
    {
        double Mean(Weather weather, double height) => Enumerable.Range(0, 300).Average(s => WeatherSounds.Wind(weather, height, DayClock.NoonMs, s));

        Assert.True(Mean(Weather.Rain, 60) > Mean(Weather.Clear, 60) + 0.15);
        Assert.True(Mean(Weather.Clear, 200) > Mean(Weather.Clear, 60) + 0.2);
        Assert.True(Mean(Weather.Fog, 60) < 0.15);
    }

    [Theory]
    [InlineData(1.5, 2, 3)]
    [InlineData(5, 2.7, 3.1)]
    [InlineData(8, 3.1, 3.5)]
    public void TheFeetComeDownAsOftenAsTheFiguresDo(double speed, double least, double most)
    {
        var heard = Play(20, t => new SoundSeen { Seconds = t, SpeedMetresPerSecond = speed, Surface = Underfoot.Rock });

        Assert.InRange(heard.Blows.Count(b => b.Sound == Sound.StepRock) / 20.0, least, most);
    }

    [Fact]
    public void ARunIsLouderThanAWalkAndAWalkThanACreepAndALoadMakesAllLouder()
    {
        double Step(double speed, int load) => Play(3, t => new SoundSeen { Seconds = t, SpeedMetresPerSecond = speed, LoadKg = load, Surface = Underfoot.Gravel })
            .Blows.First(b => b.Sound == Sound.StepGravel).Lufs;

        Assert.True(Step(8, 0) > Step(5, 0) + 2);
        Assert.True(Step(5, 0) > Step(1.5, 0) + 2);
        Assert.True(Step(5, 40) > Step(5, 0) + 1);
    }

    [Theory]
    [InlineData(5, 85, true)]
    [InlineData(5, 95, false)]
    [InlineData(8, 260, true)]
    [InlineData(8, 280, false)]
    [InlineData(1.5, 23, true)]
    [InlineData(1.5, 26, false)]
    public void AnotherIsHeardExactlyAsFarAsTheRulesSay(double speed, double metres, bool heard)
    {
        var steps = Play(3, t => new SoundSeen { Seconds = t, Walkers = [new WalkerSeen(7, new SoundPlace(metres, 0), speed, GroundKind.Firm, Underfoot.Gravel)] })
            .Blows.Where(b => b.Sound == Sound.StepGravel).ToList();

        Assert.Equal(heard, steps.Count > 0);
        Assert.All(steps, s => Assert.InRange(s.DelayMs, (metres / 0.33) - 1, (metres / 0.33) + 1));
    }

    [Fact]
    public void BreathComesAfterARunAndGoesWithRest()
    {
        var breath = new BreathSounds();
        var running = Enumerable.Range(0, 60 * 14).SelectMany(i => breath.Take(new SoundSeen { Seconds = i * Frame, SpeedMetresPerSecond = 8 }, Frame)).ToList();
        var spent = breath.Spent;
        _ = Enumerable.Range(0, 60 * 14).SelectMany(i => breath.Take(new SoundSeen { Seconds = 14 + (i * Frame) }, Frame)).ToList();

        Assert.Equal(Sound.BreathEasy, running[0].Sound);
        Assert.Equal(Sound.BreathHard, running[^1].Sound);
        Assert.True(spent > 0.8);
        Assert.InRange(breath.Spent, 0, 0.01);
    }

    [Fact]
    public void AWalkWithNothingCarriedCostsNoBreath() =>
        Assert.DoesNotContain(Play(60, t => new SoundSeen { Seconds = t, SpeedMetresPerSecond = 5 }).Blows, b => b.Sound is Sound.BreathEasy or Sound.BreathHard);

    [Fact]
    public void TheTorchIsLitBurnsAndGoesOut()
    {
        var heard = Play(3, t => Working(t, step: 0, t is > 1 and < 2));

        Assert.Equal(1, heard.Blows.Count(b => b.Sound == Sound.TorchLight));
        Assert.Equal(1, heard.Blows.Count(b => b.Sound == Sound.TorchOut));
        Assert.DoesNotContain(heard.LastLoops, l => l.Sound == Sound.TorchBurn);
        Assert.Contains(Play(1.5, t => Working(t, step: 0, t > 1)).LastLoops, l => l is { Sound: Sound.TorchBurn, Key: "work-TorchBurn" });
    }

    // A voice plays the recording that it was begun with for as long as the loop's key runs on: the torch burned on through the lock.
    [Fact]
    public void TheTorchGoesQuietWhenTheLockIsWorkedAndTheToolIsHeard()
    {
        var loops = Enumerable.Range(0, Silo.Steps.Count).SelectMany(step => WorkSounds.Loops(Working(1, step, true))).ToList();

        Assert.Equal([Sound.TorchBurn, Sound.BreachTool, Sound.LiftStrain], loops.Select(l => l.Sound));
        Assert.Equal(loops.Count, loops.Select(l => l.Key).Distinct().Count());
    }

    // The repair is one recording in all its steps, and does not begin anew between them.
    [Fact]
    public void TheRepairIsHeardAsOneWorkThroughItsSteps()
    {
        var loops = Enumerable.Range(0, LockRepair.Steps.Count)
            .SelectMany(step => WorkSounds.Loops(new SoundSeen { Work = new SiloHeard { Place = AtSilo, Job = JobKind.Repair, Step = step, Working = true } })).ToList();

        Assert.Equal(LockRepair.Steps.Count, loops.Count);
        Assert.Single(loops.Select(l => (l.Sound, l.Key)).Distinct());
    }

    [Fact]
    public void TheFastWayIsLouderThanTheSafeAndTheSafeThanTheQuiet()
    {
        double Burn(WorkWay way) => WorkSounds.Loops(Working(1, 0, true, way)).Single().Lufs;

        Assert.True(Burn(WorkWay.Fast) > Burn(WorkWay.Safe) + 3);
        Assert.True(Burn(WorkWay.Safe) > Burn(WorkWay.Quiet) + 3);
    }

    [Fact]
    public void TheLocksTickQuickensAndTheAnswerEndsIt()
    {
        var times = new List<double>();
        var ear = new Soundscape();
        for (var t = 0.0; t < 10; t += Frame)
        {
            if (ear.Hear(Counting(t, 10 - t)).Blows.Any(b => b.Sound == Sound.LockTick))
            {
                times.Add(t);
            }
        }

        var gaps = times.Zip(times.Skip(1), (a, b) => b - a).ToList();
        Assert.InRange(gaps[0], 0.9, 1.1);
        Assert.InRange(gaps[^1], 0.1, 0.25);
        Assert.True(gaps.Zip(gaps.Skip(1)).All(p => p.Second <= p.First + (2 * Frame)));

        var after = ear.Hear(new SoundSeen { Seconds = 10, Work = new SiloHeard { Place = AtSilo, Step = 1, Working = true, Answered = true } });
        Assert.Contains(after.Blows, b => b.Sound == Sound.LockAnswer);
        Assert.DoesNotContain(after.Blows, b => b.Sound == Sound.LockTick);
    }

    [Theory]
    [InlineData(0, Sound.Hatch)]
    [InlineData(1, Sound.LockAnswer)]
    [InlineData(2, Sound.TankLoose)]
    [InlineData(3, Sound.SetDown)]
    public void EachFinishedStepIsHeardOnce(int step, Sound sound)
    {
        var heard = Play(3, t => new SoundSeen { Seconds = t, Work = new SiloHeard { Place = AtSilo, Step = t < 1 ? step : step + 1, Done = t < 1 ? 0 : 1 << step } });

        Assert.Equal(1, heard.Blows.Count(b => b.Sound == sound));
    }

    [Fact]
    public void StepsThatWereDoneWhenOneCameAreNotHeard() =>
        Assert.Empty(Play(1, t => new SoundSeen { Seconds = t, Work = new SiloHeard { Place = AtSilo, Step = 2, Done = 3 } }).Blows);

    [Fact]
    public void BoltsAreTurnedOneByOneWhileTheVesselIsWorked()
    {
        var heard = Play(12, t => Working(t, step: 2, t > 0.5));

        Assert.InRange(heard.Blows.Count(b => b.Sound == Sound.Bolt), 5, 8);
        Assert.Equal(1, heard.Blows.Count(b => b.Sound == Sound.Yoke));
        Assert.Contains(heard.Blows, b => b.Sound == Sound.BoltDrop);
    }

    [Fact]
    public void TheAlarmIsTheLoudestAndRollsBackLaterAndWeaker()
    {
        var loops = Play(0.1, t => Alarmed(t, 2)).LastLoops;
        var alarm = loops.Single(l => l.Key == "alarm");
        var echoes = loops.Where(l => l.Key.StartsWith("alarm-echo", StringComparison.Ordinal)).ToList();

        Assert.All(loops.Where(l => l.Key != "alarm"), l => Assert.True(l.Lufs < alarm.Lufs - 6, $"{l.Key} {l.Lufs}"));
        Assert.Equal(3, echoes.Count);
        Assert.All(echoes, e => Assert.True(e.DelayMs > alarm.DelayMs + 500 && e.CutoffHz < alarm.CutoffHz));
        Assert.Single(Play(0.1, t => Alarmed(t, 2) with { Terrain = Terrain.Open }).LastLoops, l => l.Key.StartsWith("alarm-echo", StringComparison.Ordinal));
    }

    [Fact]
    public void TheAlarmIsFarAwayWhenItIsFarAway()
    {
        var near = Play(0.1, t => Alarmed(t, 2)).LastLoops.Single(l => l.Key == "alarm");
        var far = Play(0.1, t => Alarmed(t, 1000)).LastLoops.Single(l => l.Key == "alarm");

        Assert.True(far.Lufs < near.Lufs - 20);
        Assert.InRange(far.DelayMs, 3000, 3100);
        Assert.True(far.CutoffHz < 1000);
        Assert.DoesNotContain(Play(0.1, t => Alarmed(t, 3001)).LastLoops, l => l.Sound == Sound.Alarm);
    }

    [Fact]
    public void TheRestStandsBackForTheAlarmButNotTheInterface()
    {
        var quiet = Play(0.1, t => Alarmed(t, 2) with { Work = new SiloHeard { Place = AtSilo } }).LastLoops.Single(l => l.Key == "wind-low").Lufs;
        var loud = Play(0.1, t => Alarmed(t, 2)).LastLoops.Single(l => l.Key == "wind-low").Lufs;
        var no = Play(0.1, t => Alarmed(t, 2) with { Refusals = t < 0.05 ? 0 : 1 }).Blows.Single(b => b.Sound == Sound.UiNo).Lufs;

        Assert.InRange(quiet - loud, Soundscape.DuckDb - 0.1, Soundscape.DuckDb + 0.1);
        Assert.InRange(no, -41, -39);
    }

    [Fact]
    public void AShotIsAsFarHeardAsTheRulesSayAndIsPutTogetherFromItsParts()
    {
        var own = Shot(new ShotSeen(1, ShotWeapon.Rifle, 600, ShotMuzzle.Plain));
        var far = Shot(new ShotSeen(1, ShotWeapon.Carbine, 400, ShotMuzzle.Plain, new SoundPlace(200, 0)));

        Assert.Superset(new HashSet<Sound> { Sound.RifleNear, Sound.RifleFar, Sound.TailValley, Sound.Action, Sound.ActionBolt, Sound.Casing }, own.Select(l => l.Sound).ToHashSet());
        Assert.Equal([Sound.CarbineFar, Sound.TailValley], far.Select(l => l.Sound));
        Assert.All(far, l => Assert.True(l.DelayMs > 600));
        var reach = Loudness.ReachMetres(Loud.ShotSound, new SoundSeen().Conditions);
        Assert.NotEmpty(Shot(new ShotSeen(1, ShotWeapon.Carbine, 400, ShotMuzzle.Plain, new SoundPlace(reach - 1, 0))));
        Assert.Empty(Shot(new ShotSeen(1, ShotWeapon.Carbine, 400, ShotMuzzle.Plain, new SoundPlace(reach + 1, 0))));
    }

    [Fact]
    public void AShortBarrelIsLouderAndHigherAndASlimMuzzleDuller()
    {
        var plain = Shot(new ShotSeen(1, ShotWeapon.Carbine, 400, ShotMuzzle.Plain))[0];
        var brief = Shot(new ShotSeen(1, ShotWeapon.Carbine, 300, ShotMuzzle.Plain))[0];
        var slim = Shot(new ShotSeen(1, ShotWeapon.Carbine, 400, ShotMuzzle.Slim))[0];

        Assert.True(brief.Lufs > plain.Lufs && brief.Pitch > plain.Pitch);
        Assert.True(slim.Lufs < plain.Lufs - 3 && slim.CutoffHz < 7000);
    }

    [Fact]
    public void AShotIsHeardOnceAndAnOldOneNotAtAll()
    {
        var shot = new ShotSeen(3, ShotWeapon.Carbine, 400, ShotMuzzle.Plain);

        Assert.Equal(1, Play(2, t => new SoundSeen { Seconds = t, Shot = t < 1 ? default : shot }).Blows.Count(b => b.Sound == Sound.CarbineNear));
        Assert.Equal(0, Play(2, t => new SoundSeen { Seconds = t, Shot = shot }).Blows.Count(b => b.Sound == Sound.CarbineNear));
    }

    [Fact]
    public void ThingsAreHeardWhenTheyAreTakenUpAndPutDown()
    {
        var crate = new ThingHeld(1, ThingKind.Crate);
        var torch = new ThingHeld(2, ThingKind.Torch);
        var heard = Play(4, t => new SoundSeen { Seconds = t, Things = t < 1 ? [] : t < 2 ? [crate] : t < 3 ? [crate, torch] : [] }).Blows;

        Assert.Equal([Sound.CrateUp, Sound.ToolUp, Sound.CrateDown], heard.Select(b => b.Sound));
    }

    [Fact]
    public void TheBuoyCallsWhenItBeginsToHearAndThenSeldom()
    {
        var heard = Play(12, t => new SoundSeen { Seconds = t, Buoys = [new BuoySeen(1, new SoundPlace(40, 0), t > 1)] });

        Assert.Equal(2, heard.Blows.Count(b => b.Sound == Sound.BuoyCall));
        Assert.Empty(Play(5, t => new SoundSeen { Seconds = t, Buoys = [new BuoySeen(1, new SoundPlace(40, 0), false)] }).Blows);
    }

    [Fact]
    public void AWindowWithoutTheControlsPlaysOnlyWhatIsItsOwn()
    {
        SoundSeen Seen(double t, bool controls) => new()
        {
            Seconds = t,
            Weather = Weather.Rain,
            Shares = true,
            Controls = controls,
            Outpost = new SoundPlace(5, 0),
            Walkers = [new WalkerSeen(2, new SoundPlace(5, 0), 5, GroundKind.Firm, Underfoot.Gravel)],
            Buoys = [new BuoySeen(1, new SoundPlace(40, 0), true)],
            Work = new SiloHeard { Place = AtSilo, Step = 1, Working = true, Done = 1, Others = 4, Alarm = true },
        };

        var without = Play(3, t => Seen(t, false));
        var with = Play(3, t => Seen(t, true));

        Assert.Equal(new HashSet<Sound> { Sound.BreachTool, Sound.Alarm }, without.LastLoops.Select(l => l.Sound).ToHashSet());
        Assert.Empty(without.Blows);
        Assert.Contains(with.LastLoops, l => l.Sound == Sound.RainHood);
        Assert.Contains(with.Blows, b => b.Sound == Sound.StepGravel);
    }

    // Two windows on one machine, with N: the one that nobody presses in is heard where its player stands, and the one with the keys is silent.
    [Fact]
    public void TheWindowWithoutTheKeysHearsTheOther()
    {
        var alone = PlayFrames(4, t => Eventful(t));
        var heard = PlayFrames(4, t => Eventful(t) with { Shares = true, Controls = false, OtherHears = true });

        // All that a window by itself has, frame by frame, and nothing beside it.
        Assert.Equal(alone.Select(Told), heard.Select(Told));
        Sound[] his = [Sound.CarbineNear, Sound.StepGravel, Sound.SuitHit, Sound.BuoyCall];
        Assert.Superset(his.ToHashSet(), heard.SelectMany(f => f.Blows).Where(b => b.Place is not null).Select(b => b.Sound).ToHashSet());
        Assert.Contains(heard[^1].Loops, l => l is { Sound: Sound.AimTone, Place: { X: 20 }, ComesFirst: true });
        Assert.Contains(heard[^1].Loops, l => l.Sound == Sound.RainHood);

        // What the other does at the silo too, since its own window plays nothing.
        Assert.Contains(heard[^1].Loops, l => l.Key == "work-other-3");
        Assert.True((Eventful(0) with { Shares = true, Controls = false, OtherHears = true }).IsHeard);
    }

    [Fact]
    public void TheOneWithTheKeysIsSilentThen()
    {
        var turned = new[] { 0.25, 3.0 };
        SoundSeen Seen(double t, bool mayTurn) => Eventful(t) with { Shares = true, Controls = true, OtherHears = mayTurn && t >= turned[0] && t < turned[1] };

        var (never, once) = (PlayFrames(5, t => Seen(t, false)), PlayFrames(5, t => Seen(t, true)));
        var (from, to) = (once.FindIndex(f => f.Loops.Count == 0), once.FindLastIndex(f => f.Loops.Count == 0));
        Assert.Equal(turned, new[] { from, to + 1 }.Select(i => Math.Round(i * Frame, 6)));
        Assert.All(once[from..(to + 1)], f => Assert.Empty(f.Blows));

        // It has listened all the time: from the picture that it is turned back in it plays what it would have played then, and nothing of what was between.
        Assert.Contains(never[from..(to + 1)].SelectMany(f => f.Blows), b => b.Sound == Sound.BuoyCall);
        Assert.Contains(never[from..(to + 1)].SelectMany(f => f.Blows), b => b.Sound == Sound.CarbineNear);
        Assert.Equal(never[(to + 1)..].Select(Told), once[(to + 1)..].Select(Told));
    }

    // Nor does the other window, which played only its own until then, begin with what is old: a buoy that called before is not heard to call at the turn.
    [Fact]
    public void WhatIsOldIsNotPlayedWhereTheEarIsTurnedTo()
    {
        var alone = PlayFrames(4, t => Eventful(t));
        var turned = PlayFrames(4, t => Eventful(t) with { Shares = true, Controls = false, OtherHears = t >= 2 });
        var from = (int)Math.Round(2 / Frame);

        Assert.DoesNotContain(turned.SelectMany(f => f.Blows), b => b.Sound == Sound.BuoyCall);

        // All else is as in a window by itself from the turn on; only the feet come down when they do, for nobody listened to them.
        Assert.Equal(alone[from..].Select(ButSteps), turned[from..].Select(ButSteps));
        var (steps, stepsAlone) = (Steps(turned), Steps(alone));
        Assert.True(steps > 0, "no step is heard after the turn");
        Assert.InRange(steps, stepsAlone - 1, stepsAlone + 1);

        int Steps(List<SoundFrame> frames) => frames[from..].SelectMany(f => f.Blows).Count(b => b.Sound == Sound.StepGravel);

        static string ButSteps(SoundFrame frame) => Told(frame with { Blows = [.. frame.Blows.Where(b => b.Sound != Sound.StepGravel)] });
    }

    // Without N it is another matter: the window that gets the keys has its buoy call at once, as one that hears for the first time; and one that called just before the keys went is quiet for as long as it would have been.
    [Fact]
    public void WithoutItABuoyCallsAtOnceInTheWindowThatGetsTheKeys()
    {
        static List<double> Calls(Func<double, bool> controls) => [.. PlayFrames(12, t => Eventful(t) with { Shares = true, Controls = controls(t) })
            .Select((f, i) => (Frame: f, At: Math.Round(i * Frame, 2))).Where(f => f.Frame.Blows.Any(b => b.Sound == Sound.BuoyCall)).Select(f => f.At)];

        Assert.Equal([2, 11], Calls(t => t >= 2));
        Assert.Equal([0.52, 9.52], Calls(t => t is < 2 or >= 5));
    }

    [Theory]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void WithoutItAllIsAsToday(bool shares, bool controls, bool ownOnly)
    {
        var seen = new SoundSeen { Shares = shares, Controls = controls };
        Assert.Equal((false, ownOnly, false, false), (seen.OtherHears, seen.OwnOnly, seen.IsSilent, seen.IsHeard));

        var frames = PlayFrames(4, t => Eventful(t) with { Shares = shares, Controls = controls });
        Assert.Equal(!ownOnly, frames[^1].Loops.Any(l => l.Sound == Sound.RainHood));
        Assert.Equal(!ownOnly, frames.SelectMany(f => f.Blows).Any(b => b.Sound == Sound.StepGravel));

        // With no other window here there is none that could be heard in its place.
        if (!shares)
        {
            var alone = seen with { OtherHears = true };
            Assert.Equal((false, false, false), (alone.OwnOnly, alone.IsSilent, alone.IsHeard));
            Assert.Equal(frames.Select(Told), PlayFrames(4, t => Eventful(t) with { Controls = controls, OtherHears = true }).Select(Told));
        }
    }

    [Fact]
    public void TheOtherHandsWorkIsHeardUnlessItsOwnWindowIsHere()
    {
        SoundSeen Seen(bool shares) => new() { Shares = shares, Work = new SiloHeard { Place = AtSilo, Step = 1, Done = 1, Others = 8 } };

        Assert.Contains(WorkSounds.Loops(Seen(false)), l => l is { Sound: Sound.LiftStrain, Key: "work-other-3" });
        Assert.Empty(WorkSounds.Loops(Seen(true)));
    }

    [Fact]
    public void AnotherHandsBoltsAreHeardToo()
    {
        var heard = Play(8, t => new SoundSeen { Seconds = t, Work = new SiloHeard { Place = new SoundPlace(30, 0), Done = 1, Others = 4 } });

        Assert.InRange(heard.Blows.Count(b => b.Sound == Sound.Bolt), 3, 5);
    }

    [Fact]
    public void TheEarGetsUsedToWorkThatGoesOnAndHearsItAfreshAfterARest()
    {
        double Burn(IReadOnlyList<SoundLayer> loops) => loops.Single(l => l.Sound == Sound.TorchBurn).Lufs;
        var first = Burn(Play(2, t => Working(t, 0, true)).LastLoops);
        var later = Burn(Play(40, t => Working(t, 0, true)).LastLoops);
        var rested = Burn(Play(42, t => Working(t, 0, t is < 40 or > 41)).LastLoops);

        Assert.InRange(first - later, Soundscape.UsedToDb - 0.1, Soundscape.UsedToDb);
        Assert.InRange(rested - first, -0.01, 0.01);
    }

    [Fact]
    public void TheLandRollsWhenItRisesAround()
    {
        Assert.Equal(Terrain.Open, Soundscape.TerrainOf((_, _) => 50));
        Assert.Equal(Terrain.Open, Soundscape.TerrainOf((x, z) => x == 0 && z == 0 ? 90 : 20));
        Assert.Equal(Terrain.Valley, Soundscape.TerrainOf((x, _) => Math.Abs(x) > 100 ? 90 : 20));
    }

    [Fact]
    public void AHitchMakesNoDrumRoll()
    {
        var ear = new Soundscape();
        ear.Hear(new SoundSeen { Seconds = 0, SpeedMetresPerSecond = 8 });

        Assert.InRange(ear.Hear(new SoundSeen { Seconds = 30, SpeedMetresPerSecond = 8 }).Blows.Count(b => b.Sound == Sound.StepGrass), 0, 1);
    }

    private static SoundSeen Working(double t, int step, bool working, WorkWay way = WorkWay.Safe) =>
        new() { Seconds = t, Work = new SiloHeard { Place = AtSilo, Step = step, Way = way, Working = working } };

    private static SoundSeen Counting(double t, double left) =>
        new() { Seconds = t, Work = new SiloHeard { Place = AtSilo, Step = 1, Working = true, LockSeconds = left } };

    private static SoundSeen Alarmed(double t, double metres) =>
        new() { Seconds = t, Terrain = Terrain.Valley, Work = new SiloHeard { Place = new SoundPlace(metres, 0), Step = 1, Alarm = true } };

    private static List<SoundLayer> Shot(ShotSeen shot) => [.. ShotSounds.Of(shot, new SoundSeen { Terrain = Terrain.Valley })];

    // Rain, an outpost, a buoy that hears from half a second on, one who jogs 20 m away and takes aim at this player all the time, his shot at 1.5 s and its hit, and his work.
    private static SoundSeen Eventful(double t)
    {
        var east = new SoundPlace(20, 0);
        return new SoundSeen
        {
            Seconds = t,
            Weather = Weather.Rain,
            Outpost = new SoundPlace(5, 0),
            Walkers = [new WalkerSeen(2, new SoundPlace(5, 0), 5, GroundKind.Firm, Underfoot.Gravel)],
            Buoys = [new BuoySeen(1, new SoundPlace(40, 0), t > 0.5)],
            Aims = [new AimSeen(2, east, Math.Min(1, t / 4), AtYou: true)],
            Fires = t is > 1.5 and < 2.5 ? [ShotSounds.Weapon with { Id = 1, Place = east }] : [],
            Hits = t is > 1.6 and < 2.5 ? [new HitSeen(1, FightHeft.Hit, false, false, east)] : [],
            Work = new SiloHeard { Place = AtSilo, Step = 1, Done = 1, Others = 8 },
        };
    }

    private static string Told(SoundFrame frame) => string.Join('\n', frame.Loops.Select(l => l.ToString()).Append("--").Concat(frame.Blows.Select(b => b.ToString())));

    private static List<SoundFrame> PlayFrames(double seconds, Func<double, SoundSeen> seen)
    {
        var ear = new Soundscape();
        return [.. Enumerable.Range(0, (int)Math.Round(seconds / Frame) + 1).Select(i => ear.Hear(seen(i * Frame)))];
    }

    private static (List<SoundLayer> Blows, IReadOnlyList<SoundLayer> LastLoops) Play(double seconds, Func<double, SoundSeen> seen)
    {
        var ear = new Soundscape();
        var blows = new List<SoundLayer>();
        IReadOnlyList<SoundLayer> loops = [];
        for (var i = 0; i * Frame <= seconds; i++)
        {
            var frame = ear.Hear(seen(i * Frame));
            blows.AddRange(frame.Blows);
            loops = frame.Loops;
        }

        return (blows, loops);
    }
}
