using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Bodies;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Fights;

// The one an aim is at is warned of it in three ways, and in time: he sees the stance, he hears the tone and he reads who it is. From the
// server's tick to what his window shows of it, 10 ms at a time, on a line that takes nothing or a little.
public class AimIsWarnedOfTests
{
    private const int One = 1;
    private const int Two = 2;
    private const byte Heavy = (byte)FightAbility.CoveringFire;
    private const int TurnMs = TurnClock.TurnMilliseconds;

    // The game's own figures, for it is of them that a second is asked.
    private static readonly FightFigures Game = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));

    // He has about a second to do something in: words and tone are there from the turn he presses in until the burst is told.
    [Fact]
    public void WordsAndToneAreThereASecondBeforeTheBurst()
    {
        IsWarnedInTime(OverTheLine());
    }

    // From farther off than he sees one who stands still, by day and in rain, and also before the helmet warns of the lock: it is as from near by.
    [Theory]
    [InlineData(90, Weather.Clear, 40)]
    [InlineData(90, Weather.Clear, 1)]
    [InlineData(99, Weather.Clear, 1)]
    [InlineData(50, Weather.Rain, 40)]
    [InlineData(50, Weather.Rain, 1)]
    public void SoAreTheyFromBeyondWhereHeSees(int metres, Weather weather, int turnsAfterTheMark) =>
        IsWarnedInTime(OverTheLine(metres * 100, weather, turnsAfterTheMark));

    private static void IsWarnedInTime(TwoServers world)
    {
        var pressed = Aims(world);
        var window = new Window(Game, world);
        window.Take(world, Two, 0);
        Assert.Equal((true, true, true), window.Shows(0));

        var burst = 0L;
        for (var ms = 10L; burst == 0; ms += 10)
        {
            if (ms % TurnMs == 0)
            {
                world.Run(1);
                window.Take(world, Two, ms);
                burst = world.Told.Count > 0 ? ms : 0;
            }

            Assert.Equal(burst == 0, window.Shows(ms) == (true, true, true));
        }

        Assert.True(burst >= 1_000, $"the burst comes {burst} ms after the words");
        Assert.Equal(pressed + (uint)Game.Of(FightAbility.CoveringFire)!.AimTurns, Assert.Single(world.Told).Shot.Turn);
    }

    // He goes over the line meanwhile and his shot comes three turns late, which is as late as any server lets it be, and is told 0.15 s after
    // that. He who sees him from the side he left has not been told of anything since: it is on until then, in all three, and the tone stands at its highest.
    // It is a third one who looks here, as if it were at him, and it does not cover the one it is at: he stands on the other side, and is told
    // nothing of the shooter for as long as the hand-over is held.
    [Fact]
    public void ALateShotIsWarnedOfUntilItComes()
    {
        const int three = 3;
        var world = OverTheLine();
        world[TwoServers.West].Join(three, new State(-1_000, 1_000, 0), "abc");
        world.Run(12);
        var aim = (uint)Game.Of(FightAbility.CoveringFire)!.AimTurns;
        var pressed = Aims(world);
        world.HeldFor = aim - 1 + AimTold.LetGoAfterTurns;
        world.HandsOver(One);
        var told = world.StateOf(three).Others.Single(o => o.PlayerId == One);
        Assert.Equal(pressed + aim, told.AimGoesAt);
        while (world.Told.Count == 0)
        {
            world.Run(1);
        }

        Assert.Equal(pressed + aim + AimTold.LetGoAfterTurns, Assert.Single(world.Told).Shot.Turn);
        var window = new Window(Game, world);
        window.Take(told with { AimsAtYou = true }, pressed, 0);
        var comes = ((world.Turn - pressed) * TurnMs) + 150;
        var last = 0.0;
        for (var ms = 0L; ms <= comes; ms += 10)
        {
            Assert.Equal((true, true, true), window.Shows(ms));
            Assert.InRange(window.Pitch(ms), last, 1.6);
            last = window.Pitch(ms);
        }

        Assert.Equal(1.6, last, 9);

        // And if nothing had come of it, it would not stand for ever.
        Assert.Equal((false, false, false), window.Shows(((aim + AimTold.EndsTurnsAfter) * TurnMs)));
    }

    // They stand on each side of the line, so far apart. He is marked while he runs, for else he could be too far off to be seen.
    private static TwoServers OverTheLine(int apartCm = 2_000, Weather weather = Weather.Clear, int turnsAfterTheMark = 10)
    {
        const long origin = 1_766_000_000_000;
        var world = new TwoServers(Game) { AllAreNear = true };
        var (one, two) = (new State(-apartCm / 2, 0, 0), new State(apartCm / 2, 0, 0));
        foreach (var server in new[] { TwoServers.West, TwoServers.East })
        {
            world[server].SetDay(new WorldClock(origin, DayClock.Parse("14:00"), true, weather, false), origin);
        }

        world[TwoServers.West].Join(One, one, "abc");
        world[TwoServers.East].Join(Two, two, "abc");
        world.Run(12);
        for (var i = 1u; i <= 10; i++)
        {
            world[TwoServers.East].Update(Two, new PlayerState(i, i % 2 == 0 ? two : two with { ZCm = 50 }));
            world.Run(1);
        }

        Assert.Equal(Two, world[TwoServers.West].Mark(One, world.Turn));
        world[TwoServers.East].Update(Two, new PlayerState(11, two));
        world.Run(turnsAfterTheMark);
        return world;
    }

    // The turn he begins in.
    private static uint Aims(TwoServers world)
    {
        var at = world[TwoServers.West].SaveOf(One)!.State;
        world[TwoServers.West].Update(One, new PlayerState(1, at));
        world[TwoServers.West].Update(One, new PlayerState(2, at));
        world[TwoServers.West].Press(One, Heavy, 1, world.Turn + 1);
        world.Run(1);
        Assert.Equal((byte)FightRefusal.None, Assert.Single(world.Answers).Answer.Why);
        return world.Turn;
    }

    // The window of the one it is at: what it has been told, and when, and what it makes of it (Match.Fight.cs, MatchGui.cs and Match.Sound.cs).
    private sealed class Window(FightFigures figures, TwoServers world)
    {
        private readonly State own = world[TwoServers.East].SaveOf(Two)!.State;
        private readonly Weather weather = world[TwoServers.East].Weather;
        private readonly FightKeys keys = new(figures);
        private Other told = new(One, default);
        private (uint GoesAt, uint ToldIn, long AtMs) aim;

        public void Take(TwoServers world, int player, long nowMs) => Take(world.StateOf(player).Others.Single(o => o.PlayerId == One), world.Turn, nowMs);

        public void Take(Other news, uint turn, long nowMs)
        {
            told = news;
            if (news.AimGoesAt != aim.GoesAt)
            {
                aim = (news.AimGoesAt, turn, nowMs);
            }
        }

        public (bool Stands, bool Heard, bool Said) Shows(long nowMs)
        {
            var isOn = AimTold.IsOn(aim.GoesAt, aim.ToldIn, nowMs - aim.AtMs);
            var left = AimTold.SecondsLeft(aim.GoesAt, aim.ToldIn, nowMs - aim.AtMs);
            var screen = GuiNow.Of(
                GuiMatch.StateOf(new ClientSees
                {
                    NowMs = nowMs,
                    WorldAtMs = nowMs,
                    E = EHeld.No,
                    Fight = keys,
                    XCm = own.XCm,
                    ZCm = own.ZCm,
                    Suit = new(100, BodyState.Healthy),
                    Others = [new(One, 1, told.State.XCm, told.State.ZCm, AimPercent: told.WarnPercent) { TakesAimSeconds = told.AimsAtYou && left > 0 ? left : null }],
                }),
                Learned.Nothing,
                more: false);
            return (OtherKnown.Of(told, 0, isOn).TakesAimAtYou, Tones(nowMs).Any(), screen.Any(i => i.Title == "Player 1 takes aim"));
        }

        public double Pitch(long nowMs) => Tones(nowMs).Single().Pitch;

        private IEnumerable<SoundLayer> Tones(long nowMs) => AimTold.IsOn(aim.GoesAt, aim.ToldIn, nowMs - aim.AtMs)
            ? FightSounds.Loops(new SoundSeen
            {
                Weather = weather,
                Aims =
                [
                    new AimSeen(
                        One,
                        new SoundPlace((told.State.XCm - own.XCm) / 100.0, (told.State.ZCm - own.ZCm) / 100.0),
                        AimTold.Share(aim.GoesAt, aim.ToldIn, nowMs - aim.AtMs, figures.Of(FightAbility.CoveringFire)!.AimTurns),
                        told.AimsAtYou),
                ],
            })
            : [];
    }
}
