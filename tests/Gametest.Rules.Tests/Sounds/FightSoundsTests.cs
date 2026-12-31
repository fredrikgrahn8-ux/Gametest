using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Hearing;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

// What is heard of a fight, from what is told to what the loudspeaker is given. Times are in milliseconds, places in metres from the own feet.
public class FightSoundsTests
{
    private const int Me = 1;
    private const int Him = 2;
    private const int Third = 3;
    private const double OwnHitLufs = -19;

    private const double Frame = 1000 / 60.0;

    private static readonly SoundPlace East = new(20, 0);
    private static readonly ShotSeen Weapon = ShotSounds.Weapon;

    // Another one, near 6 dB quieter: what holds for the shots is not to hang on how loud the game's happens to be.
    private static readonly ShotSeen Slim = new(0, ShotWeapon.Carbine, 400, ShotMuzzle.Slim);

    private static readonly Dictionary<string, double> Lengths = ClientProject.RepoFile("client", "sounds", "levels.tsv")
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(l => l.Split('\t'))
        .ToDictionary(c => c[0], c => double.Parse(c[1], CultureInfo.InvariantCulture), StringComparer.Ordinal);

    [Fact]
    public void ASeenShotComesFromWhereHeStands()
    {
        var fight = new Fight();
        fight.Shots.Take(Told(50, Shot(Him, Third, FightHeft.None)), Me, 1_000);
        var heard = fight.Hear(1_000);

        var bang = heard.First(l => l.Sound == Sound.CarbineNear);
        Assert.Equal(East, bang.Place);
        Assert.InRange(bang.DelayMs, 55, 61);
        Assert.All(heard.Where(l => l.Sound is Sound.CarbineNear or Sound.CarbineFar), l => Assert.Equal(East, l.Place));

        // Three rounds are one sound: the first and two quieter, as far apart as the flashes.
        var rounds = heard.Where(l => l.Sound == Sound.CarbineNear).ToList();
        Assert.Equal([0, ShotsShown.RoundMs, 2 * ShotsShown.RoundMs], rounds.Select(r => Math.Round(r.DelayMs - bang.DelayMs)));
        Assert.True(rounds[1].Lufs < rounds[0].Lufs - 1 && rounds[2].Lufs < rounds[1].Lufs - 1);
        Assert.Single(heard, l => l.Sound is Sound.TailOpen or Sound.TailValley);

        // Once, for as long as it is shown.
        Assert.Empty(fight.HearUntil(1_010, 3_000));

        // From a way off it is the far recording that comes three times.
        fight.Bodies[1] = new BodySeen(Him, BodyState.Healthy, new SoundPlace(0, -80));
        fight.Shots.Take(Told(80, Shot(Him, Third, FightHeft.None)), Me, 4_000);
        var far = fight.Hear(4_000);
        Assert.Equal(3, far.Count(l => l.Sound == Sound.CarbineFar));
        Assert.DoesNotContain(far, l => l.Sound == Sound.CarbineNear);
    }

    // The rough one, which nobody hears nearer than 250 m, is of one that is not seen (Heard). Where he is is not known, so of the shot nothing is heard here.
    [Fact]
    public void AnUnseenShotHasNoPlaceOfItsOwn()
    {
        var fight = new Fight();
        fight.Shots.Take(Told(50, Shot(0, Me)), Me, 1_000);
        var hit = Assert.Single(fight.Hear(1_000));
        Assert.Equal(new SoundLayer(Sound.SuitHit, OwnHitLufs), hit);

        // Nor of one whose body is not at hand for as long as anything of the shot is seen; but what lands on the own suit is felt.
        fight.Shots.Take(Told(60, Shot(77, Third)), Me, 2_000);
        fight.Shots.Take(Told(61, Shot(77, Me)), Me, 2_000);
        Assert.Equal([(Sound.SuitHit, (SoundPlace?)null)], fight.Hear(2_000).Select(l => (l.Sound, l.Place)));
        const int over = 2_000 + ShotsShown.LandsMs + ShotsShown.HitMs;
        Assert.Empty(fight.HearUntil(2_016, over));
        fight.Bodies.Add(new BodySeen(77, BodyState.Healthy, East));
        Assert.Empty(fight.HearUntil(over, 2_990));
    }

    // Whom it was fired at is not known: the bang from where the one who fires stands, and no hit. When the other server names him in the
    // middle of it, the hit is heard as well, and no bang again.
    [Fact]
    public void AShotAtOneWhoIsNotSeenIsHeardFiredAndNoMore()
    {
        var fight = new Fight();
        fight.Shots.Take(Told(50, Shot(Him, 0, FightHeft.None)), Me, 1_000);
        var heard = fight.Hear(1_000);
        Assert.Equal([East, East, East], heard.Where(l => l.Sound == Sound.CarbineNear).Select(l => l.Place));
        Assert.DoesNotContain(heard, l => l.Sound == Sound.SuitHit);
        Assert.Empty(fight.HearUntil(1_016, 3_000));

        fight.Shots.Take(Told(80, Shot(Him, 0, FightHeft.None)), Me, 4_000);
        Assert.Equal(3, fight.Hear(4_000).Count(l => l.Sound == Sound.CarbineNear));
        fight.Shots.Take(Told(81, Shot(Him, Third) with { Ago = 1 }), Me, 4_100);
        var (hit, atMs) = Assert.Single(fight.HearUntil(4_100, 6_000));
        Assert.Equal(Sound.SuitHit, hit.Sound);
        Assert.InRange(atMs + hit.DelayMs, 4_000 + ShotsShown.LandsMs, 4_000 + ShotsShown.LandsMs + 60);
    }

    // Who fired is told before where he is, or that is lost on the way: the eye shows the shot as soon as he is there, and so it is heard, but only
    // what is left of it. Each round is heard when it would have been, or at once when that was a moment ago.
    [Theory]
    [InlineData(16, 3)]
    [InlineData(100, 3)]
    [InlineData(150, 2)]
    [InlineData(200, 1)]
    [InlineData(ShotsShown.LandsMs - 1, 1)]
    [InlineData(ShotsShown.LandsMs, 0)]
    [InlineData(600, 0)]
    public void AShotWhoseShooterComesLateIsHeardFromWhereItIsByThen(int lateMs, int rounds)
    {
        var fight = new Fight();
        fight.Shots.Take(Told(50, Shot(77, Third, FightHeft.None)), Me, 1_000);
        for (var ms = 1_000.0; ms < 1_000 + lateMs; ms += Frame)
        {
            Assert.Empty(fight.Hear(ms));
        }

        fight.Bodies.Add(new BodySeen(77, BodyState.Healthy, East));
        var bangs = fight.Hear(1_000 + lateMs).Where(l => l.Sound == Sound.CarbineNear).ToList();
        Assert.Equal(rounds, bangs.Count);
        for (var i = 0; i < rounds; i++)
        {
            var due = ((ShotsShown.Rounds - rounds + i) * ShotsShown.RoundMs) + Air.DelayMs(20);
            Assert.Equal(East, bangs[i].Place);
            Assert.InRange(lateMs + bangs[i].DelayMs, due - 0.01, due + ShotsShown.FlashMs);
        }

        Assert.Empty(fight.HearUntil(1_000 + lateMs + Frame, 3_000));
    }

    // One who was there all along is heard whole also when a picture takes long: from the first round, at once.
    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    public void AShotIsHeardWholeAfterALongPicture(int pictureMs)
    {
        var fight = new Fight();
        fight.Bodies.Add(new BodySeen(10, BodyState.Healthy, new SoundPlace(2, 0)));
        fight.Shots.Take(Told(50, Shot(10, Third, FightHeft.None)), Me, 1_000);
        var bangs = fight.Hear(1_000 + pictureMs).Where(l => l.Sound == Sound.CarbineNear).ToList();
        Assert.Equal(3, bangs.Count);
        Assert.Equal(0, bangs[0].DelayMs);
        Assert.InRange(bangs[2].DelayMs, (2 * ShotsShown.RoundMs) - ShotsShown.FlashMs, 2 * ShotsShown.RoundMs);
    }

    // The same of a hit: for as long as its spark would be seen on the one it lands on.
    [Theory]
    [InlineData(FightHeft.Graze, ShotsShown.GrazeMs)]
    [InlineData(FightHeft.Hit, ShotsShown.HitMs)]
    [InlineData(FightHeft.Bite, ShotsShown.BiteMs)]
    public void AHitOnOneWhoComesLateIsHeardWhileItIsSeen(FightHeft heft, int seenMs)
    {
        foreach (var (who, shooter, target) in new[] { (77, Him, 77), (77, 77, Third), (77, 0, 77) })
        {
            foreach (var isInTime in new[] { true, false })
            {
                var fight = new Fight();
                fight.Shots.Take(Told(50, Shot(shooter, target, heft)), Me, 1_000);
                Assert.DoesNotContain(fight.Hear(1_000), l => l.Sound == Sound.SuitHit);
                var over = 1_000 + (shooter == 0 ? 0 : ShotsShown.LandsMs) + seenMs;
                Assert.DoesNotContain(fight.HearUntil(1_016, over - 1), h => h.Layer.Sound == Sound.SuitHit);
                fight.Bodies.Add(new BodySeen(who, BodyState.Healthy, East));
                List<SoundLayer> heard = [.. fight.Hear(isInTime ? over - 1 : over), .. fight.HearUntil(over + 1, 2_900).Select(h => h.Layer)];
                Assert.Equal(isInTime ? 1 : 0, heard.Count(l => l.Sound == Sound.SuitHit));
                Assert.All(heard, l => Assert.InRange(l.DelayMs, 0, 0));
                Assert.DoesNotContain(heard, l => l.Sound == Sound.CarbineNear);
            }
        }
    }

    [Fact]
    public void TheOwnShotIsHeardAtThePress()
    {
        var fight = new Fight();
        fight.Shots.Own(new PressShown(1, FightAbility.ControlledBurst, true, FightRefusal.None), Me, Him, 1_000);
        fight.OwnShots++;
        var pressed = fight.Hear(1_000);
        var rounds = pressed.Where(l => l.Sound == Sound.CarbineNear).ToList();
        Assert.Equal([0, ShotsShown.RoundMs, 2 * ShotsShown.RoundMs], rounds.Select(l => l.DelayMs));
        Assert.All(rounds, l => Assert.Null(l.Place));

        // The first is today's shot, layer by layer.
        var today = ShotSounds.Of(Weapon with { Id = 1 }, new SoundSeen()).ToList();
        Assert.Equal(today, pressed.Where(l => !rounds.Skip(1).Contains(l)));

        // What is told of it is what came of it, at the one it was fired at, and no second shot.
        fight.Shots.Take(Told(50, Shot(Me, Him)), Me, 1_100);
        var after = fight.HearUntil(1_016, 3_000);
        var hit = Assert.Single(after);
        Assert.Equal((Sound.SuitHit, East), (hit.Layer.Sound, hit.Layer.Place));
        Assert.InRange(hit.AtMs, 1_000 + ShotsShown.LandsMs, 1_000 + ShotsShown.LandsMs + Frame);
        Assert.InRange(hit.AtMs + hit.Layer.DelayMs, 1_000 + ShotsShown.LandsMs + 55, 1_000 + ShotsShown.LandsMs + 62);
    }

    [Fact]
    public void TheThreeHitsAreThreeSounds()
    {
        var (graze, hit, bite) = (OnOwn(FightHeft.Graze), OnOwn(FightHeft.Hit), OnOwn(FightHeft.Bite));

        Assert.Equal([new SoundLayer(Sound.SuitHit, OwnHitLufs)], hit);
        Assert.Equal([new SoundLayer(Sound.SuitHit, OwnHitLufs - 6, Pitch: 1.45)], graze);
        Assert.Equal(new SoundLayer(Sound.SuitHit, OwnHitLufs + 2, Pitch: 0.8), bite[0]);
        Assert.Equal((Sound.GearHeavy, 0.8), (bite[1].Sound, bite[1].Pitch));
        Assert.True(bite[1].Lufs < bite[0].Lufs - 3);
        Assert.Equal(2, bite.Count);

        // On another they lie as far from each other, from where he stands, and none is louder than on the own suit.
        var others = new[] { FightHeft.Graze, FightHeft.Hit, FightHeft.Bite }.Select(h => Heard(new HitSeen(1, h, false, false, East))[0]).ToList();
        Assert.All(others, l => Assert.Equal(East, l.Place));
        Assert.All(others, l => Assert.InRange(l.DelayMs, 55, 61));
        Assert.Equal([-6, 0, 2], others.Select(l => Math.Round(l.Lufs - others[1].Lufs, 6)));
        Assert.InRange(others[1].Lufs, OwnHitLufs - 12, OwnHitLufs - 4);
        Assert.Equal(OwnHitLufs, Heard(new HitSeen(1, FightHeft.Hit, false, false, new SoundPlace(0.5, 0)))[0].Lufs);

        // Where not even the shot is heard, neither is what it does.
        Assert.Empty(Heard(new HitSeen(1, FightHeft.Hit, false, false, new SoundPlace(1_501, 0))));

        // It lands with the last round, however far the rounds are heard before.
        var fight = new Fight();
        fight.Shots.Take(Told(50, Shot(Him, Me, FightHeft.Bite)), Me, 1_000);
        Assert.All(fight.Hear(1_000).Where(l => l.Sound is Sound.SuitHit or Sound.GearHeavy), l => Assert.Equal(ShotsShown.LandsMs, l.DelayMs));
    }

    [Fact]
    public void ASuitThatIsSpentAndABodyThatIsHitSoundUnlikeAHit()
    {
        foreach (var target in new[] { Me, Third })
        {
            foreach (var bodyFirst in new[] { false, true })
            {
                var fight = new Fight();
                var place = target == Me ? (SoundPlace?)null : new SoundPlace(0, -10);
                var air = place is null ? 0 : Air.DelayMs(10);
                Assert.Empty(fight.Hear(900));

                // The hit that spends the suit is one on the suit still, and the suit gives way with it: whichever is told first.
                fight.Be(target, bodyFirst ? BodyState.Damaged : BodyState.Healthy);
                fight.Shots.Take(Told(50, Shot(Him, target)), Me, 1_000);
                List<SoundLayer> heard = [.. fight.Hear(1_000)];
                fight.Be(target, BodyState.Damaged);
                heard.AddRange(fight.HearUntil(1_016, 2_200).Select(h => h.Layer));
                var hit = Assert.Single(heard, l => l.Sound == Sound.SuitHit);
                var spent = Assert.Single(heard, l => l.Sound == Sound.ToolDown);
                Assert.Equal(place, spent.Place);
                Assert.InRange(hit.DelayMs, ShotsShown.LandsMs + air - 1, ShotsShown.LandsMs + air + 1);
                Assert.InRange(spent.DelayMs, hit.DelayMs - 20, hit.DelayMs + 80);
                Assert.DoesNotContain(heard, l => l.Sound == Sound.SetDown);

                // After it the body is hit, and nothing of it is the suit's.
                fight.Shots.Take(Told(62, Shot(Him, target)), Me, 2_216);
                heard = [.. fight.Hear(2_216)];
                var body = Assert.Single(heard, l => l.Sound == Sound.SetDown);
                Assert.Equal(place, body.Place);
                Assert.True(body.CutoffHz < 1_500 && body.Pitch < 1);
                Assert.DoesNotContain(heard, l => l.Sound is Sound.SuitHit or Sound.GearHeavy or Sound.ToolDown);
                Assert.DoesNotContain(fight.HearUntil(2_232, 3_300), h => h.Layer.Sound is Sound.ToolDown or Sound.SetDown);

                // And the fall, once.
                fight.Shots.Take(Told(74, Shot(Him, target)), Me, 3_416);
                fight.Be(target, BodyState.Downed);
                heard = [.. fight.Hear(3_416), .. fight.HearUntil(3_432, 9_000).Select(h => h.Layer)];
                var fall = Assert.Single(heard, l => l.Sound == Sound.CrateDown);
                Assert.Equal(place, fall.Place);
                Assert.InRange(fall.DelayMs, ShotsShown.LandsMs + air - 1, ShotsShown.LandsMs + air + 1);
                Assert.DoesNotContain(heard, l => l.Sound == Sound.ToolDown);

                // Up and whole again it begins anew, and says nothing of it.
                fight.Be(target, BodyState.Healthy);
                Assert.Empty(fight.HearUntil(9_016, 9_500));
                fight.Shots.Take(Told(140, Shot(Him, target)), Me, 9_516);
                Assert.Contains(fight.Hear(9_516), l => l.Sound == Sound.SuitHit);
            }
        }
    }

    // Two fire at the same one. One hit spends the suit, and it is on the suit; the other's, however soon after, is on the body.
    [Fact]
    public void OnlyOneHitSpendsASuit()
    {
        foreach (var target in new[] { Me, 10 })
        {
            foreach (var (stateMs, secondMs) in new[] { (1_000, 1_000), (1_000, 1_100), (1_016, 1_032), (1_016, 1_100), (1_100, 1_200), (980, 1_100), (900, 1_400) })
            {
                var fight = new Fight();
                fight.Bodies.Add(new BodySeen(10, BodyState.Healthy, East));
                List<Sound> heard = [];
                for (var ms = 800; ms < 2_500; ms += 4)
                {
                    if (ms == stateMs)
                    {
                        fight.Be(target, BodyState.Damaged);
                    }

                    if (ms == 1_000 || ms == secondMs)
                    {
                        fight.Shots.Take(Told((uint)ms, [.. ms == 1_000 ? [Shot(Him, target)] : Array.Empty<ToldShot>(), .. ms == secondMs ? [Shot(Third, target)] : Array.Empty<ToldShot>()]), Me, ms);
                    }

                    heard.AddRange(fight.Hear(ms).Select(l => l.Sound).Where(s => s is Sound.SuitHit or Sound.SetDown or Sound.ToolDown));
                }

                Assert.True(heard.Count(s => s == Sound.SuitHit) == 1 && heard.Count(s => s == Sound.SetDown) == 1 && heard.Count(s => s == Sound.ToolDown) == 1, $"at {target}, {stateMs}, {secondMs}: {string.Join(", ", heard)}");
                Assert.True(heard.IndexOf(Sound.SuitHit) < heard.IndexOf(Sound.SetDown), "the suit first");
            }
        }

        // Another's hit that did not spend it is told of just before the own shot that does, whose hit is heard only when its last round has landed.
        var own = new Fight();
        List<(SoundLayer Layer, double AtMs)> both = [];
        for (var ms = 1_000; ms < 2_500; ms += 4)
        {
            if (ms == 1_000)
            {
                own.Shots.Take(Told(50, Shot(Third, Him, FightHeft.Graze)), Me, ms);
                own.Shots.Own(new PressShown(1, FightAbility.ControlledBurst, true, FightRefusal.None), Me, Him, ms);
            }

            if (ms == 1_060)
            {
                own.Shots.Take(Told(51, Shot(Me, Him)), Me, ms);
                own.Be(Him, BodyState.Damaged);
            }

            both.AddRange(own.Hear(ms).Where(l => l.Sound is Sound.SuitHit or Sound.SetDown).Select(l => (l, (double)ms)));
        }

        Assert.Equal([Sound.SuitHit, Sound.SuitHit], both.Select(b => b.Layer.Sound));
        own.Shots.Take(Told(80, Shot(Third, Him)), Me, 2_500);
        Assert.Contains(own.Hear(2_500), l => l.Sound == Sound.SetDown);

        // One that landed long before the suit was spent is not the one that spent it.
        var late = new Fight();
        late.Shots.Take(Told(50, Shot(Third, Me)), Me, 1_000);
        late.Hear(1_000);
        late.HearUntil(1_016, 1_600);
        late.Be(Me, BodyState.Damaged);
        late.Hear(1_616);
        late.Shots.Take(Told(57, Shot(Him, Me)), Me, 1_632);
        Assert.Contains(late.Hear(1_632), l => l.Sound == Sound.SuitHit);
    }

    // Whoever comes into sight, or is there as one begins, has not just been hurt; and a hit on a suit that was spent before one came is one on the body.
    [Fact]
    public void WhoeverWasHurtBeforeIsNotHeardToBe()
    {
        var fight = new Fight();
        fight.Bodies.RemoveAt(0);
        fight.Hear(900);
        fight.Bodies.Add(new BodySeen(Me, BodyState.Damaged));
        Assert.Empty(fight.Hear(1_000));
        fight.Bodies.Add(new BodySeen(9, BodyState.Downed, East));
        fight.Bodies.Add(new BodySeen(10, BodyState.Damaged, East));
        Assert.Empty(fight.Hear(1_016));

        fight.Shots.Take(Told(50, Shot(0, 10)), Me, 1_032);
        Assert.Equal([Sound.SetDown], fight.Hear(1_032).Select(l => l.Sound));

        // A town mends without a sound.
        fight.Be(Me, BodyState.Healthy);
        fight.Be(10, BodyState.Healthy);
        Assert.Empty(fight.Hear(1_048));
    }

    // Of the two windows of a test match on one machine only the one with the controls plays the others.
    [Fact]
    public void AWindowWithoutTheControlsHearsOnlyWhatLandsOnItself()
    {
        var before = new SoundSeen { Shares = true, Controls = false, Bodies = [new(Me, BodyState.Healthy), new(Him, BodyState.Healthy, East)] };
        var now = before with
        {
            Fires = [Weapon with { Id = 1, Place = East }],
            Hits = [new(1, FightHeft.Hit, false, true), new(2, FightHeft.Hit, false, false, East)],
            Bodies = [new(Me, BodyState.Damaged), new(Him, BodyState.Downed, East)],
        };

        Assert.Equal([Sound.SuitHit, Sound.ToolDown], FightSounds.Of(before, now).Select(l => l.Sound));
        Assert.Superset(new HashSet<Sound> { Sound.CarbineNear, Sound.CrateDown }, FightSounds.Of(before, now with { Controls = true }).Select(l => l.Sound).ToHashSet());
    }

    // Four people fight: three others, near and far, each as often as the pause lets him, evenly or all at once, and the own player too. The
    // eye sees three flashes of each, and each is heard just as if he were alone: as loud, with all three rounds, its tail and its mechanics.
    // When all four fire within a sixth of a second there are not voices for everything: then the quietest gives way, as for all other sounds, and that is a casing or a tail and never a round.
    [Theory]
    [InlineData(15, 25, 40, 400)]
    [InlineData(15, 25, 40, 50)]
    [InlineData(20, 20, 20, 400)]
    [InlineData(20, 20, 20, 0)]
    [InlineData(5, 5, 5, 0)]
    [InlineData(5, 50, 5, 400)]
    [InlineData(30, 35, 8, 400)]
    [InlineData(12, 55, 90, 400)]
    [InlineData(12, 55, 90, 50)]
    [InlineData(90, 55, 12, 400)]
    [InlineData(80, 85, 90, 300)]
    public void ThreeOthersAreEachHeardAsABurst(int first, int second, int third, int apartMs)
    {
        foreach (var weather in new[] { Weather.Clear, Weather.Rain })
        {
            ThreeOthers(weather, [new(first, 0), new(-second, 1), new(third, 2)], apartMs);
        }
    }

    private static void ThreeOthers(Weather weather, IReadOnlyList<SoundPlace> places, int apartMs)
    {
        const int pauseMs = 1_200;
        const int times = 5;
        var fight = new Fight { Weather = weather };
        fight.Bodies.AddRange(places.Select((p, i) => new BodySeen(10 + i, BodyState.Healthy, p)));
        var (asked, played) = Play(fight.Look, 1_000 + (times * pauseMs) + 2_000, (from, to) =>
        {
            for (var i = 0; i < 3 * times; i++)
            {
                if (1_000 + (i % 3 * apartMs) + (i / 3 * pauseMs) is var at && at >= from && at < to)
                {
                    fight.Shots.Take(Told((uint)(at / 100), Shot(10 + (i % 3), 10 + ((i + 1) % 3), FightHeft.Hit)), Me, (long)from);
                }
            }

            fight.OwnShots = (int)Math.Clamp((from - 1_150 + pauseMs) / pauseMs, 0, times);
        });

        Assert.Equal(3 * times, played.Count(a => a.Layer is { Place: null, Sound: Sound.CarbineNear }));
        ShotSeen Burst(SoundPlace? place) => Weapon with { Id = 1, Place = place, Rounds = ShotsShown.Rounds };
        var each = new SoundPlace?[] { null, places[0], places[1], places[2] }.SelectMany(p => ShotSounds.Of(Burst(p), new SoundSeen { Weather = weather })).Select(Said).Order();
        Assert.Equal(each.SelectMany(s => Enumerable.Repeat(s, times)), asked.Where(a => IsOfAShot(a.Layer)).Select(a => Said(a.Layer)).Order());
        foreach (var place in places)
        {
            var alone = ShotSounds.Of(Burst(place), new SoundSeen { Weather = weather }).First();
            List<double> Rounds(List<(SoundLayer Layer, double At)> of) => [.. of.Where(a => a.Layer.Place == place && a.Layer.Sound == alone.Sound).Select(a => Math.Round(alone.Lufs - a.Layer.Lufs, 3))];
            Assert.Equal(Enumerable.Repeat(new[] { 0.0, 3, 6 }, times).SelectMany(r => r), Rounds(asked));
            Assert.Equal(3 * times, Rounds(played).Count);
        }
    }

    // Up to six in a second, wherever they stand and whatever they fire: nothing of the newest is weaker or gone, nor of what it does.
    [Theory]
    [InlineData(5, 5, 5, 5, 5, 5)]
    [InlineData(5, 7, 9, 11, 13, 50)]
    [InlineData(80, 60, 40, 30, 35, 8)]
    [InlineData(300, 3, 300, 3, 3, 90)]
    public void SixInASecondAreEachHeardAsIfAlone(params int[] metres)
    {
        foreach (var weapon in new[] { Weapon, Slim })
        {
            foreach (var weather in new[] { Weather.Clear, Weather.Rain })
            {
                var seen = new SoundSeen { Weather = weather };
                for (var i = 0; i < metres.Length; i++)
                {
                    var before = seen;
                    var shot = Burst(weapon, i + 1, metres[i]);
                    var hit = new HitSeen(i + 1, FightHeft.Bite, false, false, new SoundPlace(0, metres[^(i + 1)]));
                    seen = seen with { Fires = [.. seen.Fires, shot], Hits = [.. seen.Hits, hit] };
                    Assert.Equal([.. ShotSounds.Of(shot, seen), .. FightSounds.Of(new SoundSeen { Weather = weather }, new SoundSeen { Weather = weather, Hits = [hit] })], FightSounds.Of(before, seen));
                }
            }
        }
    }

    // With more each gives way a little for each one more, and those far off sooner than those close by: first what comes after the bang, until nothing is left of it.
    [Fact]
    public void AboveSixEachGivesWayALittleAtATime()
    {
        double[] Weaker(ShotSeen weapon, Weather weather, int shots, int nearer)
        {
            var seen = new SoundSeen { Weather = weather, Fires = [.. Enumerable.Range(1, shots - 1).Select(i => Burst(weapon, i, i <= nearer ? 10 : 30))] };
            var shot = Burst(weapon, 50, 20);
            var heard = FightSounds.Of(seen, seen with { Fires = [.. seen.Fires, shot] });
            return [.. ShotSounds.Of(shot, seen).Select(l => heard.Where(h => (h.Sound, h.DelayMs) == (l.Sound, l.DelayMs)).Select(h => l.Lufs - h.Lufs).DefaultIfEmpty(double.PositiveInfinity).Single())];
        }

        foreach (var weapon in new[] { Weapon, Slim })
        {
            foreach (var weather in new[] { Weather.Clear, Weather.Rain })
            {
                foreach (var nearer in new[] { 0, 3, 5 })
                {
                    var before = Weaker(weapon, weather, 6, nearer);
                    Assert.All(before, w => Assert.Equal(0, w, 6));
                    for (var shots = 7; shots <= 20; shots++)
                    {
                        var now = Weaker(weapon, weather, shots, nearer);
                        Assert.InRange(now[0] - before[0], 0.05, 0.5);
                        for (var i = 1; i < now.Length; i++)
                        {
                            Assert.True(now[i] - before[i] is > 0.05 and <= 2.5 || (double.IsPositiveInfinity(now[i]) && before[i] >= 9), $"{shots}, {nearer} nearer, layer {i}: {before[i]} and then {now[i]}");
                        }

                        before = now;
                    }

                    Assert.True(before[0] < 6 && before.Skip(1).All(double.IsPositiveInfinity));
                }

                Assert.True(Weaker(weapon, weather, 10, 0)[0] < Weaker(weapon, weather, 10, 9)[0]);
                Assert.True(Weaker(weapon, weather, 10, 0)[1] < Weaker(weapon, weather, 10, 9)[1]);
            }
        }
    }

    // It is the nearest who are heard whole, and nobody far away makes one close by weaker.
    [Fact]
    public void AShotGivesWayByHowFarItIs()
    {
        ShotSeen At(int id, double metres) => Burst(Weapon, id, metres);
        List<SoundLayer> New(ShotSeen shot, params ShotSeen[] others) => [.. FightSounds.Of(new SoundSeen { Fires = others }, new SoundSeen { Fires = [.. others, shot] })];
        ShotSeen[] far = [.. Enumerable.Range(1, 15).Select(i => At(i, 300 + i))];
        ShotSeen[] near = [.. Enumerable.Range(1, 15).Select(i => At(i, 10 + i))];

        Assert.Equal(New(At(20, 10)), New(At(20, 10), far));
        Assert.Single(New(At(20, 60), near));
        Assert.True(New(At(20, 60), near)[0].Lufs < New(At(20, 60))[0].Lufs - 3);
        Assert.Equal(New(At(20, 60)), New(At(20, 60), near[..5]));
    }

    // Twenty at from 10 to 67 m, one fired each 50 ms for four seconds; the nearest first, last and in between. In a crowd that goes on, from one
    // second in, it is no louder than if each were today's shot, of one round and all that belongs to it, with the same weapon from the same place. At
    // its beginning it may be, by 2 dB: at the sixth shot nobody can know that a seventh comes, so the first six are whole, three rounds for today's one, and
    // the master's limiter stands behind. That is by the sounds' own reckoning, over 400 ms; whether it is comfortable is for the ear.
    // With every fifth at the own player, who fires too: when there are more sounds than voices the quietest give way, and that is never the own shot nor what lands on oneself; and what gave way comes back.
    [Theory]
    [InlineData(Weather.Clear, 1)]
    [InlineData(Weather.Clear, 7)]
    [InlineData(Weather.Clear, 19)]
    [InlineData(Weather.Rain, 1)]
    [InlineData(Weather.Rain, 7)]
    [InlineData(Weather.Rain, 19)]
    public void ACrowdIsNoLouderThanAsManyOfTodaysShots(Weather weather, int order)
    {
        foreach (var weapon in new[] { Weapon, Slim })
        {
            foreach (var isInIt in new[] { false, true })
            {
                var fight = Crowd(weapon, weather, order, isInIt);
                var today = CrowdOfToday(weapon, weather, order, isInIt);
                var (first, goesOn) = (Loudest(fight, 0, CrowdMs) - Loudest(today, 0, CrowdMs), Loudest(fight, CrowdMs, 4 * CrowdMs) - Loudest(today, CrowdMs, 4 * CrowdMs));
                var said = $"{weapon.Muzzle}, {(isInIt ? "in it" : "the others only")}: {first:F2} dB over today's in the first second, and then {goesOn:F2}";
                Assert.True(first <= CrowdBeginsDb, said);
                Assert.True(goesOn <= 0, said);

                Assert.Equal(isInIt ? 16 : 0, fight.Count(a => a.Layer is { Sound: Sound.SuitHit, Place: null }));
                Assert.Equal(isInIt ? 9 : 0, fight.Count(a => a.Layer is { Sound: Sound.CarbineNear, Place: null }));
                for (var from = 1_000; from < 5_000; from += CrowdMs)
                {
                    var heard = fight.Where(a => a.At >= from && a.At < from + CrowdMs && a.Layer is { Place: not null, Sound: Sound.CarbineNear or Sound.CarbineFar }).Select(a => a.Layer.Place).Distinct().Count();
                    Assert.True(heard >= 15, $"{heard} of the others' twenty were heard in the second from {from}");
                }
            }
        }
    }

    private const int CrowdMs = 1_000;
    private const double CrowdBeginsDb = 2;

    private static SoundPlace CrowdPlace(int shot, int order) => new(10 + (shot * order % 20 * 3), 0);

    private static List<int> CrowdFires(double from, double to) => [.. Enumerable.Range(0, 80).Where(i => (i * 50) + 1_000 is var at && at >= from && at < to)];

    private static int CrowdOwnShots(double at) => (int)Math.Clamp((at - 1_500 + 1_200) / 1_200, 0, 3);

    private static List<(SoundLayer Layer, double At)> Crowd(ShotSeen weapon, Weather weather, int order, bool isInIt)
    {
        var fight = new Fight { Weather = weather, Fires = weapon };
        fight.Bodies.AddRange(Enumerable.Range(0, 20).Select(i => new BodySeen(10 + i, BodyState.Healthy, CrowdPlace(i, 1))));
        return Play(fight.Look, 7_000, (from, to) =>
        {
            foreach (var i in CrowdFires(from, to))
            {
                fight.Shots.Take(Told((uint)(100 + i), Shot(10 + (i * order % 20), isInIt && i % 5 == 0 ? Me : 10 + (((i % 20) + 7) * order % 20), (FightHeft)(1 + (i % 3)))), Me, (long)from);
            }

            fight.OwnShots = isInIt ? CrowdOwnShots(from) : 0;
        }).Played;
    }

    // The same as today's client has it: each shot one round from its place, and of what they do only what lands on the own suit, as a hit.
    private static List<(SoundLayer Layer, double At)> CrowdOfToday(ShotSeen weapon, Weather weather, int order, bool isInIt)
    {
        var ear = new Soundscape();
        var (blows, own) = (new List<SoundLayer>(), 0);
        return Play(Look, 7_000, (from, to) =>
        {
            var seen = new SoundSeen { Weather = weather };
            foreach (var i in CrowdFires(from, to))
            {
                blows.AddRange(ShotSounds.Of(weapon with { Place = CrowdPlace(i, order) }, seen));
                blows.AddRange(isInIt && i % 5 == 0 ? [new SoundLayer(Sound.SuitHit, OwnHitLufs, DelayMs: ShotsShown.LandsMs)] : []);
            }

            if (isInIt && CrowdOwnShots(from) > own)
            {
                own++;
                blows.AddRange(ShotSounds.Of(weapon, seen));
            }
        }).Played;

        SoundFrame Look(double ms)
        {
            var frame = ear.Hear(new SoundSeen { Seconds = ms / 1000, Weather = weather });
            List<SoundLayer> all = [.. frame.Blows, .. blows];
            blows.Clear();
            return frame with { Blows = all };
        }
    }

    // The loudest 400 ms that begin in this part of the crowd.
    private static double Loudest(List<(SoundLayer Layer, double At)> played, int fromMs, int toMs) =>
        played.Where(a => a.At >= 1_000 + fromMs && a.At < 1_000 + toMs).Max(a => Sum(played.Where(o => o.At >= a.At && o.At < a.At + 400).Select(o => o.Layer.Lufs)));

    // A graze is quieter than each shot in a crowd, and is heard for all that: it takes the voice of the quietest of them, and none takes it back.
    [Fact]
    public void WhatLandsOnOneselfAlwaysHasAVoice()
    {
        var table = new VoiceTable();
        for (var i = 0; i < VoiceTable.Most; i++)
        {
            table.Take(new SoundLayer(Sound.CarbineNear, -10 - i, East), 0, 1);
        }

        Assert.Equal(-1, table.Take(new SoundLayer(Sound.SuitHit, -40, East), 0, 1));
        Assert.Equal(VoiceTable.Most - 1, table.Take(new SoundLayer(Sound.SuitHit, -40), 0, 1));
        Assert.Equal(VoiceTable.Most - 2, table.Take(new SoundLayer(Sound.SetDown, -40), 0, 1));
        Assert.Equal(VoiceTable.Most - 3, table.Take(new SoundLayer(Sound.CarbineNear, -5, East), 0, 1));
        Assert.Equal(0, table.Take(new SoundLayer(Sound.CarbineNear, -5, East), 1, 1));
    }

    // In a fight of four two may hit oneself in the same second as one hits a third: each is what it is alone, the bite with its chips, whichever is the
    // last. On the body and on the suit, and whatever goes on between the others. With many more they give way, a graze still under a bite.
    [Fact]
    public void ThreeOwnHitsInASecondAreEachWhatTheyAreAlone()
    {
        FightHeft[] hefts = [FightHeft.Graze, FightHeft.Hit, FightHeft.Bite];
        HitSeen[] between = [new(50, FightHeft.Hit, false, false, new SoundPlace(8, 0)), new(51, FightHeft.Bite, false, false, new SoundPlace(9, 0))];
        foreach (var places in new SoundPlace?[][] { [null, null, null], [null, null, East], [East, null, null], [new(2, 0), new(3, 0), null] })
        {
            for (var last = 0; last < 3; last++)
            {
                foreach (var onBody in new[] { false, true })
                {
                    HitSeen[] all = [.. hefts.Select((h, i) => new HitSeen(i + 1, h, onBody, places[i] is null, places[i], ByOwn: places[i] is not null))];
                    var before = new SoundSeen { Hits = [.. between, .. all.Where((_, i) => i != last)] };
                    Assert.Equal(Heard(all[last]), FightSounds.Of(before, before with { Hits = [.. before.Hits, all[last]] }));
                }
            }
        }

        HitSeen[] many = [.. Enumerable.Range(1, 11).Select(i => new HitSeen(i, FightHeft.Hit, false, true))];
        var weaker = hefts.Select(h => FightSounds.Of(new SoundSeen { Hits = many }, new SoundSeen { Hits = [.. many, new(20, h, false, true)] })).ToList();
        Assert.All(weaker, l => Assert.Single(l));
        Assert.Equal([-6, 0, 2], weaker.Select(l => Math.Round(l[0].Lufs - weaker[1][0].Lufs, 6)));
        Assert.InRange(weaker[1][0].Lufs, OwnHitLufs - 9, OwnHitLufs - 4);
    }

    // Of what is between others less and less is heard in a crowd; what the own weapon does always is, but for being weaker.
    [Fact]
    public void WhatTheOwnShotDoesIsHeardInACrowd()
    {
        HitSeen[] between = [.. Enumerable.Range(1, 9).Select(i => new HitSeen(i, FightHeft.Bite, false, false, new SoundPlace(i, 0)))];
        var own = new HitSeen(20, FightHeft.Bite, false, false, new SoundPlace(60, 0), ByOwn: true);

        var alone = Heard(between[8])[0].Lufs;
        Assert.InRange(alone - FightSounds.Of(new SoundSeen { Hits = between[..8] }, new SoundSeen { Hits = between })[0].Lufs, 1, 9);
        Assert.Equal([(Sound.SuitHit, 0.8), (Sound.GearHeavy, 0.8)], FightSounds.Of(new SoundSeen { Hits = between }, new SoundSeen { Hits = [.. between, own] }).Select(l => (l.Sound, l.Pitch)));

        // When twenty fire nothing is heard of a hit between them, a little less for each above six, and all of an own one.
        var levels = new List<double>();
        for (var guns = 6; guns <= 20; guns++)
        {
            var crowd = new SoundSeen { Fires = [.. Enumerable.Range(1, guns).Select(i => Weapon with { Id = i, Place = East })] };
            levels.AddRange(FightSounds.Of(crowd, crowd with { Hits = [new HitSeen(30, FightHeft.Hit, false, false, East)] }).Select(l => l.Lufs));
            Assert.Equal(Heard(own), FightSounds.Of(crowd, crowd with { Hits = [own] }));
        }

        Assert.Equal(Heard(new HitSeen(30, FightHeft.Hit, false, false, East))[0].Lufs, levels[0]);
        Assert.InRange(levels.Count, 5, 14);
        Assert.All(levels.Zip(levels.Skip(1)), l => Assert.InRange(l.First - l.Second, 0.05, 2.5));

        var fight = new Fight();
        fight.Shots.Own(new PressShown(1, FightAbility.ControlledBurst, true, FightRefusal.None), Me, Him, 1_000);
        fight.Shots.Take(Told(50, Shot(Me, Him), Shot(Third, Him)), Me, 1_300);
        Assert.Equal([true, false], fight.Heard(1_300).Hits.Select(h => h.ByOwn));
    }

    [Theory]
    [InlineData(Covered.Solid, Sound.ToolDown, 0.7, 0, 1)]
    [InlineData(Covered.Hidden, Sound.ToolDown, 0.7, 0, 0)]
    [InlineData(Covered.Thin, Sound.CrateDown, 1.4, 1, 1)]
    public void ItSoundsOnceFromTheThing(Covered by, Sound sound, double pitch, int ofThree, int ofNine)
    {
        foreach (var (ability, round) in new[] { (FightAbility.ControlledBurst, ofThree), (FightAbility.CoveringFire, ofNine) })
        {
            var fight = new Fight { Things = Behind(Shoe) };
            fight.Shots.Take(Told(50, Shot(Him, Third, by == Covered.Hidden ? FightHeft.None : FightHeft.Graze) with { By = (byte)by, Ability = (byte)ability }), Me, 1_000);
            var heard = fight.HearUntil(1_000, 3_000);
            var (struck, atMs) = Assert.Single(heard, l => l.Layer.Sound is Sound.ToolDown or Sound.CrateDown);

            // As a hit there, and 6 dB below it; as the first round that is taken gets there. A client's clock counts whole milliseconds.
            var hit = Heard(new HitSeen(9, FightHeft.Hit, false, false, Shoe))[0];
            Assert.Equal(hit with { Sound = sound, Pitch = pitch, Lufs = hit.Lufs - 6, DelayMs = struck.DelayMs }, struck);
            Assert.InRange(atMs + struck.DelayMs - (1_000 + (round * ShotsShown.RoundMs) + ShotsShown.FlightMs + Air.DelayMs(15)), -0.001, 1);

            // What it did to him is heard as it was.
            Assert.Equal(by == Covered.Hidden ? 0 : 1, heard.Count(l => l.Layer.Sound == Sound.SuitHit));
        }

        // Nothing takes of it, or nobody knows what does: then there is no such sound.
        foreach (var things in new[] { null, Taking(_ => null, Shoe), Taking(_ => Covered.Open, Shoe) })
        {
            var open = new Fight { Things = things };
            open.Shots.Take(Told(50, Shot(Him, Third) with { By = (byte)by }), Me, 1_000);
            Assert.DoesNotContain(open.HearUntil(1_000, 3_000), l => l.Layer.Sound is Sound.ToolDown or Sound.CrateDown);
        }
    }

    // The own one goes by what the window finds until it is told, and each round by what is known when it is fired: what is told before that counts for it, and what is told after it does not. Once, however often.
    [Theory]
    [InlineData(Covered.Thin, Covered.Thin, 60, Sound.CrateDown)]
    [InlineData(Covered.Thin, Covered.Solid, 60, Sound.ToolDown)] // the first round had gone; the second is taken by what is solid
    [InlineData(Covered.Thin, Covered.Solid, 100, Sound.CrateDown)]
    [InlineData(Covered.Thin, Covered.Open, 60, null)]
    [InlineData(Covered.Thin, Covered.Open, 100, Sound.CrateDown)]
    [InlineData(Covered.Solid, Covered.Open, 60, Sound.ToolDown)]
    [InlineData(Covered.Open, Covered.Solid, 50, Sound.ToolDown)]
    [InlineData(Covered.Open, Covered.Solid, 100, null)]
    public void TheOwnShotIsHeardToBeTakenAsEachRoundIsFired(Covered found, Covered told, int toldMs, Sound? sound)
    {
        var fight = new Fight { Things = Taking(s => s.By ?? found, Shoe) };
        fight.Shots.Own(new PressShown(1, FightAbility.ControlledBurst, true, FightRefusal.None), Me, Him, 1_000);
        var heard = fight.HearUntil(1_000, 1_000 + toldMs - 1);
        fight.Shots.Take(Told(50, Shot(Me, Him, FightHeft.Graze) with { By = (byte)told }), Me, 1_000 + toldMs);
        heard.AddRange(fight.HearUntil(1_000 + toldMs, 3_000));
        Assert.Equal(sound is { } one ? [one] : [], heard.Select(l => l.Layer.Sound).Where(l => l is Sound.ToolDown or Sound.CrateDown));
    }

    // Marked and fired at once it is fired at nobody until the answer; and of another's shot a neighbour's server may name the target later. All the rounds that have gone then get somewhere to go.
    [Theory]
    [InlineData(Me, Covered.Solid, 90, Sound.ToolDown)]
    [InlineData(Me, Covered.Thin, 90, Sound.CrateDown)]
    [InlineData(Me, Covered.Open, 90, null)]
    [InlineData(Him, Covered.Solid, 100, Sound.ToolDown)]
    [InlineData(Him, Covered.Thin, 200, Sound.CrateDown)]
    [InlineData(Him, Covered.Thin, 290, null)] // its spark is out by then
    public void WhoIsNamedLateIsHeardToHaveBeenBehindIt(int shooter, Covered told, int toldMs, Sound? sound)
    {
        var fight = new Fight { Things = Taking(s => s.Target == 0 ? null : s.By ?? Covered.Open, Shoe) };
        if (shooter == Me)
        {
            fight.Shots.Own(new PressShown(1, FightAbility.ControlledBurst, true, FightRefusal.None), Me, 0, 1_000);
        }
        else
        {
            fight.Shots.Take(Told(50, Shot(shooter, 0, FightHeft.None)), Me, 1_000);
        }

        var heard = fight.HearUntil(1_000, 1_000 + toldMs - 1);
        fight.Shots.Take(Told(shooter == Me ? 50u : 51u, Shot(shooter, Third, FightHeft.Graze) with { By = (byte)told, Ago = (byte)(shooter == Me ? 0 : 1) }), Me, 1_000 + toldMs);
        heard.AddRange(fight.HearUntil(1_000 + toldMs, 3_000));
        Assert.Equal(sound is { } one ? [one] : [], heard.Select(l => l.Layer.Sound).Where(l => l is Sound.ToolDown or Sound.CrateDown));
    }

    // The picture and the ear side by side, whenever the answer comes and whatever it is: what is seen to strike the thing is heard to, once, of that matter and as it is seen, and nothing else is.
    [Theory]
    [InlineData(Me, Him)]
    [InlineData(Me, 0)]
    [InlineData(Him, 0)]
    public void WhatIsSeenToStrikeIsHeardToAndNothingElse(int shooter, int namedAtFirst)
    {
        var (struck, silent) = (0, 0);
        foreach (var found in Enum.GetValues<Covered>())
        {
            foreach (var (told, heft) in new[] { (Covered.Open, FightHeft.Hit), (Covered.Open, FightHeft.None), (Covered.Thin, FightHeft.Hit), (Covered.Solid, FightHeft.Graze), (Covered.Hidden, FightHeft.None) })
            {
                for (var toldMs = shooter == Me ? -40 : 4; toldMs < 400; toldMs += 3)
                {
                    Covered? By(ShotSeenNow s) => s.Target == 0 ? null : s.By ?? (shooter == Me ? found : Covered.Open);
                    var fight = new Fight { Things = Taking(By, Shoe) };
                    var eye = new Eye(By);
                    var heard = new List<(SoundLayer Layer, double AtMs)>();
                    var (isFired, isTold) = (false, false);
                    for (var ms = 950.0; ms < 2_000; ms += Frame)
                    {
                        if (!isTold && ms >= 1_000 + toldMs)
                        {
                            isTold = true;
                            fight.Shots.Take(Told(shooter == Me ? 50u : 51u, Shot(shooter, Third, heft) with { By = (byte)told, Ago = (byte)(shooter == Me ? 0 : 1) }), Me, (long)ms);
                        }

                        if (!isFired && ms >= 1_000)
                        {
                            isFired = true;
                            if (shooter == Me)
                            {
                                fight.Shots.Own(new PressShown(1, FightAbility.ControlledBurst, true, FightRefusal.None), Me, namedAtFirst, (long)ms);
                            }
                            else
                            {
                                fight.Shots.Take(Told(50, Shot(shooter, 0, FightHeft.None)), Me, (long)ms);
                            }
                        }

                        eye.Look(fight.Shots.Now((long)ms), (long)ms);
                        heard.AddRange(fight.Hear(ms).Where(l => l.Sound is Sound.ToolDown or Sound.CrateDown).Select(l => (l, ms)));
                    }

                    var what = $"{shooter} at {namedAtFirst}, found {found}, told {told} at {toldMs}";
                    Assert.True(heard.Count == (eye.First is null ? 0 : 1), $"{what}: seen {eye.First}, heard {string.Join(", ", heard)}");
                    if (eye.First is { } first)
                    {
                        Assert.True(heard[0].Layer.Sound == (first.By == Covered.Thin ? Sound.CrateDown : Sound.ToolDown), $"{what}: seen {first}, heard {heard[0]}");

                        // As the round gets there and the sound has come through the air; at once when he was named after that.
                        Assert.InRange(heard[0].AtMs + heard[0].Layer.DelayMs - first.AtMs, -1, Air.DelayMs(15) + 1);
                    }

                    (struck, silent) = eye.First is null ? (struck, silent + 1) : (struck + 1, silent);
                }
            }
        }

        Assert.True(struck > 100 && silent > 100, $"{struck} struck and {silent} did not");
    }

    // The picture's own way with the rounds (ShotView): each is settled when it is first drawn with somewhere to go, and sparks for so long from when it gets there, as long as the shot is drawn.
    private sealed class Eye(Func<ShotSeenNow, Covered?> by)
    {
        private readonly Dictionary<int, Covered?> settled = [];

        public (Covered By, long AtMs)? First { get; private set; }

        public void Look(IReadOnlyList<ShotSeenNow> shots, long nowMs)
        {
            foreach (var shot in ShotsShown.Drawn(shots, nowMs, Me, _ => 5, _ => 5, _ => false).Where(s => s.Fires))
            {
                var rounds = ShotsShown.RoundsOf(shot.Ability);
                for (var round = 0; round < rounds && nowMs - shot.AtMs >= round * ShotsShown.RoundMs; round++)
                {
                    if (!settled.ContainsKey(round) && by(shot) is { } degree)
                    {
                        settled[round] = Struck.Takes(round, rounds, degree, File) ? degree : null;
                    }

                    var since = nowMs - shot.AtMs - (round * ShotsShown.RoundMs) - ShotsShown.FlightMs;
                    if (settled.GetValueOrDefault(round) is { } struck && since is >= 0 and < ShotsShown.StruckMs)
                    {
                        First ??= (struck, nowMs);
                    }
                }
            }
        }
    }

    [Fact]
    public void AWindowThatPlaysOnlyItsOwnLeavesItOut()
    {
        foreach (var (shooter, target, isHeard) in new[] { (Him, Third, false), (Him, Me, true), (Me, Him, true) })
        {
            var fight = new Fight { OwnOnly = true, Things = Behind(Shoe) };
            fight.Shots.Take(Told(50, Long(shooter, target) with { By = (byte)Covered.Solid }), Me, 1_000);
            Assert.Equal(isHeard ? 1 : 0, fight.HearUntil(1_000, 3_000).Count(l => l.Layer.Sound == Sound.ToolDown));
        }
    }

    // Between others: whole up to six, and then as much weaker as a hit from there, until nothing is left. By the guns too. The own ones stay.
    [Fact]
    public void InACrowdItGivesWayAsTheHitsDo()
    {
        static double? Of(IEnumerable<SoundLayer> layers) => layers.Select(l => (double?)l.Lufs).SingleOrDefault();
        var whole = Of(FightSounds.Of(new SoundSeen(), new SoundSeen { Struck = [new(99, Covered.Solid, new SoundPlace(12, 0), 0)] }));
        var wholeHit = Of(FightSounds.Of(new SoundSeen(), new SoundSeen { Hits = [new(99, FightHeft.Hit, false, false, new SoundPlace(12, 0))] }));
        Assert.Equal(wholeHit!.Value - 6, whole!.Value, 6);
        for (var others = 0; others < 30; others++)
        {
            SoundPlace[] places = [.. Enumerable.Range(1, others).Select(i => new SoundPlace(5 + i, 0))];
            var crowd = new SoundSeen { Struck = [.. places.Select((p, i) => new StruckSeen(i + 1, Covered.Thin, p, 0))], Hits = [.. places.Select((p, i) => new HitSeen(i + 1, FightHeft.Hit, false, false, p))] };
            var struck = Of(FightSounds.Of(crowd, crowd with { Struck = [.. crowd.Struck, new(99, Covered.Solid, new SoundPlace(12, 0), 0)] }));
            var hit = Of(FightSounds.Of(crowd, crowd with { Hits = [.. crowd.Hits, new(99, FightHeft.Hit, false, false, new SoundPlace(12, 0))] }));
            Assert.Equal(wholeHit - hit ?? -1, whole - struck ?? -1, 6);
            Assert.Equal(others < FightSounds.MostWhole, struck == whole);

            var guns = new SoundSeen { Fires = [.. places.Select((p, i) => Weapon with { Id = i + 1, Place = p })] };
            struck = Of(FightSounds.Of(guns, guns with { Struck = [new(99, Covered.Solid, new SoundPlace(12, 0), 0)] }));
            hit = Of(FightSounds.Of(guns, guns with { Hits = [new(99, FightHeft.Hit, false, false, new SoundPlace(12, 0))] }));
            Assert.Equal(wholeHit - hit ?? -1, whole - struck ?? -1, 6);

            Assert.Equal(whole, Of(FightSounds.Of(crowd, crowd with { Struck = [.. crowd.Struck, new(99, Covered.Solid, new SoundPlace(12, 0), 0, IsOwn: true)] })));
        }

        // Many own ones at once are made weaker by what the rest add, as own hits are.
        var own = new SoundSeen { Struck = [.. Enumerable.Range(1, 24).Select(i => new StruckSeen(i, Covered.Solid, new SoundPlace(2, 0), 0, IsOwn: true))] };
        Assert.InRange(FightSounds.Of(own, own with { Struck = [.. own.Struck, new(99, Covered.Solid, new SoundPlace(2, 0), 0, IsOwn: true)] })[0].Lufs, OwnHitLufs - 6 - 9, OwnHitLufs - 6 - 0.5);
    }

    // The tone of an aim is the one that is: of all else that a fight sounds of, every file was there before it.
    [Fact]
    public void NoFileIsNew()
    {
        Assert.Equal([Sound.AimTone], SoundBank.All.Skip(60).Select(i => i.Sound));
        Assert.Equal(Lengths.Keys.Order(StringComparer.Ordinal), SoundBank.All.SelectMany(i => i.Files).Order(StringComparer.Ordinal));
        Sound[] mayBe = [Sound.CarbineNear, Sound.CarbineFar, Sound.TailOpen, Sound.Action, Sound.Casing, Sound.SuitHit, Sound.GearHeavy, Sound.ToolDown, Sound.SetDown, Sound.CrateDown];
        var before = new SoundSeen { Bodies = [new(Me, BodyState.Healthy), new(Him, BodyState.Damaged, East)] };
        var all = FightSounds.Of(before, before with
        {
            Fires = [Weapon with { Id = 1, Place = new SoundPlace(5, 0), Rounds = ShotsShown.Rounds }],
            Hits = [.. Enum.GetValues<FightHeft>().SelectMany((h, i) => new[] { new HitSeen(i, h, false, true), new HitSeen(100 + i, h, true, false, East) })],
            Struck = [new(1, Covered.Thin, East, 0), new(2, Covered.Solid, East, 0)],
            Bodies = [new(Me, BodyState.Damaged), new(Him, BodyState.Downed, East)],
        });
        Assert.Subset(mayBe.ToHashSet(), all.Select(l => l.Sound).ToHashSet());
    }

    // "You are down" hides a shot of the second after a fall where nobody fires again within three. Here the next one's comes at once, and is told of.
    [Fact]
    public void AShotRightAfterAFallIsHeard()
    {
        foreach (var isFight in new[] { true, false })
        {
            var sounds = new HeardSounds { IsFight = isFight };
            sounds.Lies(false, 900);
            sounds.Lies(true, 1_000);

            // The one that felled the player comes in the turn of the fall.
            sounds.Take(new Heard(10, [new HeardSound((byte)LoudKind.Shot, 0, 250)]), 1_050);
            Assert.Null(sounds.ShotNow(1_060));
            sounds.Take(new Heard(12, [new HeardSound((byte)LoudKind.Shot, 0, 500)]), 1_200);
            Assert.Equal(isFight, sounds.ShotNow(1_210) is { DistanceMetres: 500 });
            Assert.Equal(2, sounds.LastShot?.Id);
        }

        // And one that is seen is heard by whoever lies there.
        var fight = new Fight();
        fight.Be(Me, BodyState.Downed);
        fight.Hear(1_000);
        fight.Shots.Take(Told(50, Shot(Him, Third, FightHeft.None)), Me, 1_016);
        Assert.Contains(fight.Hear(1_016), l => l.Sound == Sound.CarbineNear);
    }

    // What today's client knows of a shot and a hit, and what is made of it, down to the last figure.
    [Fact]
    public void InOtherWorldsItSoundsAsToday()
    {
        var ear = new Soundscape();
        var before = new SoundSeen { Seconds = 1 };
        ear.Hear(before);
        var own = ear.Hear(before with { Seconds = 1.01, Shot = Slim with { Id = 1 }, Hits = [HitSeen.Own(1)] }).Blows;
        Assert.Equal(
            [(Sound.CarbineNear, -20.73, 0), (Sound.CarbineFar, -29.73, 15), (Sound.TailOpen, -31.73, 90), (Sound.Action, -33.73, 45), (Sound.Casing, -41.73, 430), (Sound.SuitHit, -19, 0)],
            own.Select(l => (l.Sound, Math.Round(l.Lufs, 2), Math.Round(l.DelayMs))).OrderBy(l => l.Sound == Sound.SuitHit));
        Assert.All(own, l => Assert.Equal((null, 1.0), (l.Place, l.Pitch)));

        // The next hit is another, and the same one is not heard again.
        Assert.Empty(ear.Hear(before with { Seconds = 1.02, Shot = Slim with { Id = 1 }, Hits = [HitSeen.Own(1)] }).Blows);
        Assert.Equal([new SoundLayer(Sound.SuitHit, OwnHitLufs)], ear.Hear(before with { Seconds = 1.03, Shot = Slim with { Id = 1 }, Hits = [HitSeen.Own(2)] }).Blows);

        var rough = ear.Hear(before with { Seconds = 1.04, Shot = Slim with { Id = 2, Place = new SoundPlace(250, 0) }, Hits = [HitSeen.Own(2)] }).Blows;
        Assert.Equal([(Sound.CarbineFar, 758), (Sound.TailOpen, 848)], rough.Select(l => (l.Sound, Math.Round(l.DelayMs))));
    }

    // Whoever takes aim is heard to: one tone that goes on, and rises evenly from the beginning of it to the burst.
    [Fact]
    public void TheToneRisesUntilTheBurst()
    {
        var ear = new Soundscape();
        List<SoundLayer> tones = [];
        foreach (var (share, i) in new[] { 0, 0.5, 1, 1 }.Select((s, i) => (s, i)))
        {
            var seen = new SoundSeen { Seconds = 1 + i, Aims = [new AimSeen(Him, East, share)] };
            tones.Add(Assert.Single(FightSounds.Loops(seen)));

            // What goes on for a while is heard less and less; this never is.
            Assert.Equal(tones[^1], Assert.Single(ear.Hear(seen).Loops, l => l.Sound == Sound.AimTone));
        }

        Assert.Equal([0.8, 1.2, 1.6, 1.6], tones.Select(t => Math.Round(t.Pitch, 9)));
        Assert.Single(tones.Select(t => (t.Key, t.Lufs, t.Place)).Distinct());
        Assert.NotEmpty(tones[0].Key);
        Assert.Empty(FightSounds.Loops(new SoundSeen()));

        // It is out with the aim.
        Assert.DoesNotContain(ear.Hear(new SoundSeen { Seconds = 6 }).Loops, l => l.Sound == Sound.AimTone);
    }

    [Fact]
    public void TheToneIsHeardByBoth()
    {
        var seen = new SoundSeen { Aims = [new AimSeen(Me, null, 0.5), new AimSeen(Him, East, 0.5)] };
        var both = FightSounds.Loops(seen).ToList();
        var (own, his) = (both[0], both[1]);
        Assert.Equal((null, -26.0, 0.0), (own.Place, own.Lufs, own.DelayMs));
        Assert.Equal((East, Air.CutoffHz(20)), (his.Place, his.CutoffHz));
        Assert.True(his.Lufs > -45, $"{his.Lufs} at 20 m");
        Assert.NotEqual(own.Key, his.Key);

        // Never louder than what lands there, in no weather and from no place, and not heard where not even a shot is.
        foreach (var weather in Enum.GetValues<Weather>())
        {
            foreach (var metres in new[] { 1, 5, 20, 60, 150, 300, 800, 3_000 })
            {
                var from = new SoundPlace(0, metres);
                var tone = FightSounds.Loops(new SoundSeen { Weather = weather, Aims = [new AimSeen(Him, from, 0)] }).ToList();
                var hit = FightSounds.Of(new SoundSeen { Weather = weather }, new SoundSeen { Weather = weather, Hits = [new HitSeen(1, FightHeft.Hit, false, false, from)] });
                Assert.Equal(hit.Count, tone.Count);
                Assert.All(tone, t => Assert.True(t.Lufs <= hit[0].Lufs && t.Lufs <= -26, $"{t.Lufs} and {hit[0].Lufs} from {metres} m, {weather}"));
            }
        }

        // The window without the controls plays only its own, and whoever has fallen aims no more.
        Assert.Equal([own], FightSounds.Loops(seen with { Shares = true, Controls = false }));
        Assert.Equal([own], FightSounds.Loops(seen with { Bodies = [new(Me, BodyState.Damaged), new(Him, BodyState.Downed, East)] }));
        Assert.Equal([his], FightSounds.Loops(seen with { Bodies = [new(Me, BodyState.Downed), new(Him, BodyState.Healthy, East)] }));
    }

    // The ear is turned in the middle of an aim: the tone goes on from where it is in the window that is heard then, before all else when it is for that player, and it is over in the other.
    [Fact]
    public void AnAimGoesOnWhereTheEarIsTurnedTo()
    {
        SoundSeen Seen(double ms, bool controls) => new()
        {
            Seconds = ms / 1000,
            Aims = [controls ? new AimSeen(Him, null, ms / 1_200) : new AimSeen(Him, East, ms / 1_200, AtYou: true)],
            Shares = true,
            Controls = controls,
            OtherHears = ms is >= 600 and < 900,
        };

        var (his, mine) = (new Soundscape(), new Soundscape());
        for (var ms = 0.0; ms < 1_200; ms += Frame)
        {
            var (shooter, target) = (his.Hear(Seen(ms, true)).Loops.Where(l => l.Sound == Sound.AimTone).ToList(), mine.Hear(Seen(ms, false)).Loops.Where(l => l.Sound == Sound.AimTone).ToList());
            var isTurned = ms is >= 600 and < 900;
            Assert.Equal((isTurned ? 0 : 1, isTurned ? 1 : 0), (shooter.Count, target.Count));
            var tone = (isTurned ? target : shooter)[0];
            Assert.Equal(0.8 + (0.8 * ms / 1_200), tone.Pitch, 6);
            Assert.Equal((isTurned, isTurned ? East : null), (tone.ComesFirst, tone.Place));
        }
    }

    // Wiring: the ear is told which window is heard, and the one that is heard is as loud as one in front.
    [Fact]
    public void TheMatchTellsTheEarWhichWindowIsHeard()
    {
        var sound = ClientProject.RepoFile("client", "Match.Sound.cs");
        Assert.Contains("Controls = heardWindow.HasKeys,", sound, StringComparison.Ordinal);
        Assert.Contains("OtherHears = heardWindow.OtherHears,", sound, StringComparison.Ordinal);
        Assert.Contains("player.Focused = DisplayServer.WindowIsFocused() || seen?.IsHeard == true;", ClientProject.RepoFile("client", "Audio", "MatchSound.cs"), StringComparison.Ordinal);

        // N is pressed in the window with the keys, and does nothing where the windows cannot talk to each other.
        var match = ClientProject.RepoFile("client", "Match.cs");
        Assert.Contains("case InputEventKey { PhysicalKeycode: Key.N, Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false } when handoff is not null:", match, StringComparison.Ordinal);
        Assert.DoesNotContain("\"physical_keycode\":78,", ClientProject.RepoFile("client", "project.godot"), StringComparison.Ordinal);
    }

    // From the beginning, or as long as is left where it is told of late, and it stands at its end until the shot or the word that none comes.
    [Theory]
    [InlineData(100, 88, 0, 0)]
    [InlineData(100, 88, 300, 0.25)]
    [InlineData(100, 94, 0, 0.5)]
    [InlineData(100, 94, 599, 0.999)]
    [InlineData(100, 94, 600, 1)]
    [InlineData(100, 94, 1_090, 1)]
    [InlineData(100, 80, 0, 0)]
    [InlineData(100, 103, 50, 1)]
    [InlineData(2, uint.MaxValue - 3, 0, 0.5)]
    public void HowMuchOfAnAimHasGoneIsReckonedFromItsEnd(uint goesAt, uint toldIn, long sinceMs, double share) =>
        Assert.Equal(share, AimTold.Share(goesAt, toldIn, sinceMs, 12), 3);

    // The long burst: a round each 70 ms, each a little under the one before, but none so far under the first that it is lost.
    [Fact]
    public void NineRoundsAreHeard()
    {
        var fight = new Fight();
        fight.Shots.Take(Told(50, Long(Him, Third)), Me, 1_000);
        var heard = fight.Hear(1_000);
        var rounds = heard.Where(l => l.Sound == Sound.CarbineNear).ToList();
        Assert.Equal(Enumerable.Range(0, 9).Select(r => r * 70.0), rounds.Select(r => Math.Round(r.DelayMs - rounds[0].DelayMs, 6)));
        Assert.Equal([0, 3, 6, 6, 6, 6, 6, 6, 6], rounds.Select(r => Math.Round(rounds[0].Lufs - r.Lufs, 6)));
        Assert.All(rounds, r => Assert.Equal(East, r.Place));
        Assert.Single(heard, l => l.Sound is Sound.TailOpen or Sound.TailValley);
        Assert.Empty(fight.HearUntil(1_016, 3_000));

        // The light one is as it was.
        fight.Shots.Take(Told(80, Shot(Him, Third)), Me, 4_000);
        var light = fight.Hear(4_000).Where(l => l.Sound == Sound.CarbineNear).ToList();
        Assert.Equal([0, 3, 6], light.Select(r => Math.Round(light[0].Lufs - r.Lufs, 6)));
    }

    // Of the long one whose shooter comes late, what is left is heard too.
    [Theory]
    [InlineData(150, 8)]
    [InlineData(300, 6)]
    [InlineData(620, 1)]
    [InlineData(640, 0)]
    public void ALongBurstWhoseShooterComesLateIsHeardFromWhereItIsByThen(int lateMs, int rounds)
    {
        var fight = new Fight();
        fight.Shots.Take(Told(50, Long(77, Third)), Me, 1_000);
        Assert.DoesNotContain(fight.Hear(1_000), IsOfAShot);
        fight.Bodies.Add(new BodySeen(77, BodyState.Healthy, East));
        Assert.Equal(rounds, fight.Hear(1_000 + lateMs).Count(l => l.Sound == Sound.CarbineNear));
    }

    // Whether an own heavy shot goes is not known at the press, so it is heard when it is told, as it is seen: once, in both windows of a test match.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheOwnLongBurstIsHeardAsItIsShown(bool ownOnly)
    {
        var fight = new Fight { OwnOnly = ownOnly };
        Assert.Empty(fight.HearUntil(1_000, 2_200));
        fight.Shots.Take(Told(50, Long(Me, Him)), Me, 2_216);
        var heard = fight.Hear(2_216);
        var rounds = heard.Where(l => l.Sound == Sound.CarbineNear).ToList();
        Assert.Equal(Enumerable.Range(0, 9).Select(r => r * 70.0), rounds.Select(r => r.DelayMs));
        Assert.All(rounds, r => Assert.Null(r.Place));

        // At the ear it is as loud as the light one is at the press.
        Assert.Equal(ShotSounds.Of(Weapon with { Id = 1 }, new SoundSeen()).First().Lufs, rounds[0].Lufs);
        Assert.Equal(ownOnly ? 0 : 1, heard.Count(l => l.Sound == Sound.SuitHit));
        Assert.DoesNotContain(fight.HearUntil(2_232, 4_000), h => IsOfAShot(h.Layer));
    }

    // The own weapon gives way to no crowd, and no crowd to it.
    [Fact]
    public void TheOwnLongBurstIsWholeInACrowd()
    {
        var crowd = new SoundSeen { Fires = [.. Enumerable.Range(1, 12).Select(i => Burst(Weapon, i, 10 + i))] };
        var own = Weapon with { Id = 50, Rounds = ShotsShown.MostRounds };
        Assert.Equal(ShotSounds.Of(own, crowd), FightSounds.Of(crowd, crowd with { Fires = [.. crowd.Fires, own] }));

        var another = Burst(Weapon, 51, 15);
        Assert.Equal(
            FightSounds.Of(crowd, crowd with { Fires = [.. crowd.Fires, another] }),
            FightSounds.Of(crowd with { Fires = [.. crowd.Fires, own] }, crowd with { Fires = [.. crowd.Fires, own, another] }));
    }

    // Two fire long bursts at this player in the same moment, and he takes aim himself: with all their rounds the voices are nearly out. What lands on him is heard all the same, and that they fired.
    [Theory]
    [InlineData(Weather.Clear, 0)]
    [InlineData(Weather.Clear, 35)]
    [InlineData(Weather.Rain, 0)]
    [InlineData(Weather.Rain, 200)]
    public void TwoLongBurstsAtOnceLeaveTheHitAVoice(Weather weather, int apartMs)
    {
        var fight = new Fight { Weather = weather };
        fight.Aims.Add(new AimSeen(Me, null, 0.5));
        var (asked, played) = Play(fight.Look, 4_000, (from, until) =>
        {
            foreach (var (at, who) in new[] { (1_500, Him), (1_500 + apartMs, Third) }.Where(s => s.Item1 >= from && s.Item1 < until))
            {
                fight.Shots.Take(Told(50, Long(who, Me)), Me, (long)from);
            }
        });

        Assert.Equal(2, played.Count(p => p.Layer is { Sound: Sound.SuitHit, Place: null }));
        var bangs = asked.Where(a => a.Layer.Sound == Sound.CarbineNear).GroupBy(a => a.Layer.Place).ToList();
        Assert.Equal([9, 9], bangs.Select(b => b.Count()));
        Assert.All(bangs, b => Assert.Contains(b.MaxBy(l => l.Layer.Lufs), played));
        Assert.All(bangs, b => Assert.True(b.Count(played.Contains) >= 8, $"{b.Count(played.Contains)} of nine from {b.Key}"));
    }

    // Many fire as often as they may, their long bursts too, and one of them aims at this player: his tone is there for all of every aim, and it costs no hit on
    // oneself its voice. The tone of an aim at somebody else comes and goes in such a crowd, as it did.
    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    public void TheToneOfAnAimAtOneselfKeepsItsVoiceInACrowd(int people)
    {
        var (asked, silent, hits, lost, otherSilent) = (0, 0, 0, 0, 0);
        for (var seed = 1; seed <= 6; seed++)
        {
            var chance = new Random(seed);
            var fight = new Fight();
            fight.Bodies.Clear();
            fight.Bodies.Add(new BodySeen(Me, BodyState.Healthy));
            for (var i = 1; i < people; i++)
            {
                var (angle, metres) = (chance.NextDouble() * Math.Tau, i == 1 ? 20 : 8 + (chance.NextDouble() * 40));
                fight.Bodies.Add(new BodySeen(100 + i, BodyState.Healthy, new SoundPlace(metres * Math.Cos(angle), metres * Math.Sin(angle))));
            }

            var each = fight.Bodies.Select(b => new Fires { Id = b.Id, At = b.Id == Me ? 101 : b.Id % 4 == 1 ? Me : 101, FreeAt = 1_000 + (chance.NextDouble() * 2_000), HeavyAt = 1_000 + (chance.NextDouble() * 9_000) }).ToList();
            var (table, waiting, number) = (new VoiceTable(), new List<(SoundLayer Layer, double At)>(), 100u);
            for (var ms = 0.0; ms < 30_000; ms += Frame)
            {
                foreach (var one in each)
                {
                    if (one.AimEnds > 0 && ms >= one.AimEnds)
                    {
                        fight.Shots.Take(Told(number++, Long(one.Id, one.At)), Me, (long)ms);
                        (one.FreeAt, one.HeavyAt, one.AimEnds) = (ms + 1_200 + (chance.NextDouble() * 300), ms + 7_000, 0);
                    }
                    else if (one.AimEnds == 0 && ms >= one.FreeAt && ms >= one.HeavyAt)
                    {
                        one.AimEnds = ms + 1_200;
                    }
                    else if (one.AimEnds == 0 && ms >= one.FreeAt)
                    {
                        fight.OwnShots += one.Id == Me ? 1 : 0;
                        fight.Shots.Take(Told(number++, Shot(one.Id, one.At)), Me, (long)ms);
                        one.FreeAt = ms + 1_200 + (chance.NextDouble() * 300);
                    }
                }

                fight.Aims.Clear();
                fight.Aims.AddRange(each.Where(o => o.AimEnds > 0).Select(o => new AimSeen(o.Id, fight.Bodies.Single(b => b.Id == o.Id).Place, 1 - ((o.AimEnds - ms) / 1_200), o.At == Me)));
                var frame = fight.Look(ms);
                foreach (var over in table.Over(frame.Loops.Select(l => l.Key).ToHashSet(), ms / 1_000))
                {
                    table.Free(over);
                }

                // As the client's player does it (SoundPlayer.cs): each loop is asked for again in every look, and said how loud it is.
                foreach (var loop in frame.Loops)
                {
                    if (table.Of(loop.Key, ms / 1_000) is >= 0 and var voice)
                    {
                        table.Louder(voice, loop);
                    }
                    else
                    {
                        table.Take(loop, ms / 1_000, 0);
                    }
                }

                waiting.AddRange(frame.Blows.Select(b => (b, ms + b.DelayMs)));
                foreach (var due in waiting.Where(w => w.At <= ms).ToList())
                {
                    waiting.Remove(due);
                    var isHit = due.Layer is { Place: null, Sound: Sound.SuitHit };
                    var voice = table.Take(due.Layer, ms / 1_000, Lengths[SoundBank.Of(due.Layer.Sound).Files[0]] / due.Layer.Pitch);
                    (hits, lost) = (hits + (isHit ? 1 : 0), lost + (isHit && voice < 0 ? 1 : 0));
                }

                foreach (var aim in fight.Aims.Where(a => a.Place is not null))
                {
                    var isSilent = table.Of($"aim-{aim.Id}", ms / 1_000) < 0;
                    (asked, silent, otherSilent) = (asked + (aim.AtYou ? 1 : 0), silent + (aim.AtYou && isSilent ? 1 : 0), otherSilent + (!aim.AtYou && isSilent ? 1 : 0));
                }
            }
        }

        Assert.True(asked > 1_000 && hits > 100, $"{asked} looks at an aim, {hits} hits");
        Assert.Equal((0, 0), (silent, lost));
        Assert.True(otherSilent > 0, "the crowd was not large enough to say anything");
    }

    // One in the crowd above: whom he fires at, from when he may again, and until when he aims.
    private sealed class Fires
    {
        public int Id { get; init; }

        public int At { get; init; }

        public double FreeAt { get; set; }

        public double HeavyAt { get; set; }

        public double AimEnds { get; set; }
    }

    // It weighs what a hit does as it begins and for as long as it goes on; one at another, and one's own, weigh as loud as they are.
    [Fact]
    public void OnlyTheToneOfAnAimAtOneselfComesFirst()
    {
        var tones = FightSounds.Loops(new SoundSeen { Aims = [new(Him, East, 0.5, AtYou: true), new(Third, East, 0.5), new(Me, null, 0.5)] }).ToList();
        Assert.Equal([true, false, false], tones.Select(t => t.ComesFirst));
        Assert.Equal(tones[0].Lufs, tones[1].Lufs);
        foreach (var tone in tones)
        {
            var table = new VoiceTable();
            var voice = table.Take(tone, 0, 0);
            table.Louder(voice, tone);
            for (var i = 0; i < 2 * VoiceTable.Most; i++)
            {
                table.Take(new SoundLayer(Sound.CarbineNear, -10, East), 0, 1);
            }

            Assert.Equal(tone.ComesFirst, table.Of(tone.Key, 0) == voice);
            Assert.Equal(tone.ComesFirst, table.Take(tone with { Key = "again" }, 0, 0) >= 0);
        }
    }

    // A loop of two seconds, made for this alone; what holds for every file holds for it too (SoundBankTests).
    [Fact]
    public void TheToneIsClear()
    {
        var info = SoundBank.Of(Sound.AimTone);
        Assert.Equal((Sound.AimTone, "aim-tone", 0, true, SoundBank.LoopLufs, SoundGroup.World), (info.Sound, info.File, info.Takes, info.Loops, info.Lufs, info.Group));
        Assert.Equal(Sound.AimTone, Enum.GetValues<Sound>()[^1]);
        Assert.Equal(2.0, Lengths["aim-tone.ogg"]);
        Assert.EndsWith("aim-tone.ogg", ClientProject.RepoFile("client", "sounds", "levels.tsv").TrimEnd().Split('\n')[^1].Split('\t')[0], StringComparison.Ordinal);
        Assert.Contains("`aim-tone` | A |", ClientProject.RepoFile("client", "sounds", "SOURCES.md"), StringComparison.Ordinal);
        Assert.Contains("loop=true", ClientProject.RepoFile("client", "sounds", "aim-tone.ogg.import"), StringComparison.Ordinal);
    }

    // Wiring: the ear asks what the eye asks (AimTold, and the keys of one's own), for as long as the window is told anything.
    [Fact]
    public void TheMatchTellsTheEarWhoTakesAim()
    {
        var sound = ClientProject.RepoFile("client", "Match.Sound.cs");
        Assert.Contains("Aims = [.. SoundAims(xCm, zCm, now)]", sound, StringComparison.Ordinal);
        var aims = sound[sound.IndexOf("private IEnumerable<AimSeen> SoundAims(", StringComparison.Ordinal)..];
        aims = aims[..aims.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Contains("connection?.IsUp", aims, StringComparison.Ordinal);
        Assert.Contains("fight?.Aim is { } own", aims, StringComparison.Ordinal);
        Assert.Contains("own.Share(now)", aims, StringComparison.Ordinal);
        Assert.Contains("AimTold.IsOn(aim.GoesAt, aim.ToldIn, now - aim.AtMs)", aims, StringComparison.Ordinal);
        Assert.Contains("AimTold.Share(aim.GoesAt, aim.ToldIn, now - aim.AtMs, ", aims, StringComparison.Ordinal);
        Assert.Contains("othersTold.GetValueOrDefault(id)?.AimsAtYou ?? false)", aims, StringComparison.Ordinal);
    }

    // What is asked for and what the voices play, look by look. A loop may lose its voice only while a crowd is heard; the own bangs and what lands on oneself never.
    private static (List<(SoundLayer Layer, double At)> Asked, List<(SoundLayer Layer, double At)> Played) Play(Func<double, SoundFrame> look, double untilMs, Action<double, double> tell)
    {
        var table = new VoiceTable();
        var plays = new (SoundLayer Layer, double At)[VoiceTable.Most];
        var (waiting, asked, played) = (new List<(SoundLayer Layer, double At)>(), new List<(SoundLayer Layer, double At)>(), new List<(SoundLayer Layer, double At)>());
        for (var ms = 0.0; ms < untilMs; ms += Frame)
        {
            tell(ms, ms + Frame);
            var frame = look(ms);
            foreach (var loop in frame.Loops.Where(l => table.Of(l.Key, ms / 1000) < 0))
            {
                var voice = table.Take(loop, ms / 1000, 0);
                Assert.True(voice >= 0 || (ms > 1_000 && ms < untilMs - 1_000), $"no voice for {loop.Sound} at {ms}");
            }

            waiting.AddRange(frame.Blows.Select(b => (b, ms + b.DelayMs)));
            foreach (var due in waiting.Where(w => w.At <= ms).ToList())
            {
                waiting.Remove(due);
                asked.Add(due);
                var voice = table.Take(due.Layer, ms / 1000, Lengths[SoundBank.Of(due.Layer.Sound).Files[0]] / due.Layer.Pitch);
                if (voice < 0)
                {
                    Assert.False(IsOwnBangOrBlow(due.Layer), $"no voice for {due.Layer} at {ms}");
                    continue;
                }

                Assert.True(!IsOwnBangOrBlow(plays[voice].Layer) || ms - plays[voice].At > 200, $"{plays[voice]} gave way at {ms}");
                plays[voice] = due;
                played.Add(due);
            }
        }

        return (asked, played);

        static bool IsOwnBangOrBlow(SoundLayer layer) => layer is { Place: null, Sound: Sound.CarbineNear or Sound.SuitHit };
    }

    private static ShotSeen Burst(ShotSeen weapon, int id, double metres) => weapon with { Id = id, Place = new SoundPlace(metres, 0), Rounds = ShotsShown.Rounds };

    private static bool IsOfAShot(SoundLayer layer) => layer.Sound is Sound.CarbineNear or Sound.CarbineFar or Sound.TailOpen or Sound.Action or Sound.Casing;

    // What it is and how loud, but not when: that is moved by up to a picture.
    private static string Said(SoundLayer layer) => FormattableString.Invariant($"{layer.Sound} {layer.Lufs:F3} {layer.Place?.Metres ?? -1:F1} {layer.Pitch:F3}");

    private static double Sum(IEnumerable<double> lufs) => 10 * Math.Log10(lufs.Sum(l => Math.Pow(10, l / 10)));

    private static IReadOnlyList<SoundLayer> OnOwn(FightHeft heft) => Heard(new HitSeen(1, heft, false, true));

    private static IReadOnlyList<SoundLayer> Heard(HitSeen hit) => FightSounds.Of(new SoundSeen(), new SoundSeen { Hits = [hit] });

    private static ToldShot Shot(int shooter, int target, FightHeft heft = FightHeft.Hit) => new(shooter, target, (byte)FightAbility.ControlledBurst, (byte)heft, 0);

    private static ToldShot Long(int shooter, int target, FightHeft heft = FightHeft.Hit) => Shot(shooter, target, heft) with { Ability = (byte)FightAbility.CoveringFire };

    private static readonly SoundPlace Shoe = new(15, 0);

    private static readonly FightFigures File = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));

    // What was told of it, at that place.
    private static StruckThings Behind(SoundPlace place) => Taking(s => s.By, place);

    // How the target of a shot is covered, or null while the two are not at hand, and where the thing is struck.
    private static StruckThings Taking(Func<ShotSeenNow, Covered?> by, SoundPlace place) => 
        new(new RoundsTaken(File, s => by(s) is { } degree ? new TakenBy(new Stood(degree, 0, 0.5), default, default) : null), (_, _) => place);

    private static ShotsTold Told(uint turn, params ToldShot[] shots) => new(turn, shots);

    // A client's ears: what is told goes in, a look at a time, and what begins to be heard comes out.
    private sealed class Fight
    {
        private readonly FightHeard heard = new();
        private readonly Soundscape ear = new();

        public ShotsShown Shots { get; } = new();

        public List<BodySeen> Bodies { get; } = [new(Me, BodyState.Healthy), new(Him, BodyState.Healthy, East), new(Third, BodyState.Healthy, new SoundPlace(0, -10))];

        public int OwnShots { get; set; }

        public Weather Weather { get; init; }

        public List<AimSeen> Aims { get; } = [];

        public bool OwnOnly { get; init; }

        public ShotSeen Fires { get; init; } = Weapon;

        public StruckThings? Things
        {
            init => heard.Things = value;
        }

        public Fight() => Look(0);

        public void Be(int playerId, BodyState body)
        {
            var at = Bodies.FindIndex(b => b.Id == playerId);
            Bodies[at] = Bodies[at] with { Body = body };
        }

        public SoundFrame Look(double ms) => ear.Hear(Heard(ms));

        public SoundSeen Heard(double ms)
        {
            var seen = new SoundSeen { Seconds = ms / 1000, Weather = Weather, Shot = Fires with { Id = OwnShots, Rounds = ShotsShown.Rounds }, Aims = Aims, Shares = OwnOnly, Controls = !OwnOnly };
            return heard.Look(seen, Shots.Now((long)ms), Bodies, Me, Fires, (long)ms);
        }

        public IReadOnlyList<SoundLayer> Hear(double ms) => Look(ms).Blows;

        public List<(SoundLayer Layer, double AtMs)> HearUntil(double fromMs, double toMs)
        {
            var all = new List<(SoundLayer, double)>();
            for (var ms = fromMs; ms <= toMs; ms += Frame)
            {
                all.AddRange(Hear(ms).Select(l => (l, ms)));
            }

            return all;
        }
    }
}
