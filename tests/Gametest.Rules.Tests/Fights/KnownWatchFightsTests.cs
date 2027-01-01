using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Xunit.Abstractions;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// Four fights whose winner is known, between the one who keeps watch and one player who does the same thing all the time, in a real cell by the
/// game's own figures (<c>cluster/fight.json</c>, <c>cluster/presets/fight-alone.json</c>). They are no measure of how good he is, but a figure that
/// is turned until nobody can beat him, or he harms nobody, is seen the same day. Each is fought forty times: with him at forty places spread over
/// his round, and forty seeds. What each came to is written in the test's output, also when it holds.
/// </summary>
public class KnownWatchFightsTests(ITestOutputHelper output)
{
    private const int Fights = 40;
    private const int Player = 1;

    private static readonly FightFigures Figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));
    private static readonly Preset Alone = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "fight-alone.json"));

    // 1 whenever it is lit, and 2 when it is: of the two the one that is seldom lit.
    [Fact]
    public void WhoPressesAllHeCanWins()
    {
        var fights = InTheOpen((fight, _) =>
        {
            fight.Presses(FightAbility.CoveringFire);
            fight.Presses(FightAbility.ControlledBurst);
        });
        var (won, middle) = (fights.Count(f => f.IsWon), Middle(fights));
        Assert.True(won >= 38 && middle is >= 12 and <= 30, Says(fights));
    }

    [Fact]
    public void ABeginnerMostlyWins()
    {
        var fights = InTheOpen((fight, turns) =>
        {
            if (turns % 18 == 0)
            {
                fight.Presses(FightAbility.ControlledBurst);
            }
        });
        Assert.True(fights.Count(f => f.IsWon) >= 30, Says(fights));
    }

    [Fact]
    public void WhoDoesNothingLoses()
    {
        var fights = InTheOpen(act: null);
        var (lost, middle) = (fights.Count(f => f.YouFall), Middle(fights));
        Assert.True(lost == Fights && middle is >= 25 and <= 60, Says(fights));
    }

    // From the start towards the car at a jog till the helmet says that someone aims, one second more, and then round and out the same way. Who has come
    // to the near side of the car and is not warned yet waits there, at the crate, for him to come round. It is not asked of one who stands in among the
    // halves: he may have gone between that one and the way out by then, and who comes nearer to him does not go from him.
    [Fact]
    public void WhoTurnsRoundAtTheWarningIsNotShotAt()
    {
        var start = Alone.PlaceFor(0);
        var crate = new State(TheCar.Place.A.XCm, TheCar.Place.A.ZCm, 0);
        var (warned, shot) = (0, new List<string>());
        for (var i = 0; i < Fights; i++)
        {
            var fight = new Fight(i, start);
            uint? turnsAt = null;

            // Till long after the player is back at the start, where nobody is left to fire at.
            while (fight.Turns < 2_500 && !(fight.Turn > turnsAt + 300))
            {
                turnsAt ??= fight.IsWarned ? fight.Turn + 10 : null;
                fight.JogsTowards(fight.Turn >= turnsAt ? start : crate);
                fight.Run();
            }

            warned += turnsAt is null ? 0 : 1;
            if (fight.HisShots > 0)
            {
                shot.Add($"fight {i}, {fight.FirstShot - (long)(turnsAt ?? 0)} turns after the player turned");
            }
        }

        var says = $"warned in {warned} of {Fights}, shot at in {shot.Count}{string.Concat(shot.Select(s => $"; {s}"))}";
        output.WriteLine(says);
        Assert.True(warned == Fights && shot.Count == 0, says);
    }

    // The player goes in to 18 m from him in the open, has him marked from then, and stands there till one of them falls.
    private List<Ended> InTheOpen(Action<Fight, int>? act)
    {
        List<Ended> fights = [];
        for (var i = 0; i < Fights; i++)
        {
            var fight = new Fight(i, start: null);
            var stands = -1;
            while (!fight.HeFell && !fight.YouFell && fight.Turns < 3_000)
            {
                stands += stands >= 0 || fight.GoesIn() ? 1 : 0;
                if (stands >= 0 && act is not null)
                {
                    fight.Marks();
                    act(fight, stands);
                }

                fight.Run();
            }

            fights.Add(new(fight.HeFell, fight.YouFell, (fight.Turn - fight.FirstShot) / 10.0));
        }

        output.WriteLine(Says(fights));
        return fights;
    }

    // Of an even number the later of the two in the middle.
    private static double Middle(List<Ended> fights) => fights.Select(f => f.Seconds).Order().ElementAt(fights.Count / 2);

    private static string Says(List<Ended> fights) => string.Create(
        CultureInfo.InvariantCulture,
        $"he falls in {fights.Count(f => f.HeFalls)} of {fights.Count}, the player in {fights.Count(f => f.YouFall)}; from the first shot {fights.Min(f => f.Seconds):0.0} to {fights.Max(f => f.Seconds):0.0} s, the middle one {Middle(fights):0.0} s");

    private sealed record Ended(bool HeFalls, bool YouFall, double Seconds)
    {
        // Where both fall nobody has won.
        public bool IsWon => this is { HeFalls: true, YouFall: false };
    }

    // One player and he in a cell of their own, a turn at a time as the cell server runs it.
    internal sealed class Fight
    {
        private const uint Start = 1_000;
        private const int JogCm = FootSpeeds.WalkCmPerSecond / 10;
        private const int CreepCm = FootSpeeds.CreepCmPerSecond / 10;
        private const int AwayCm = 1_800;

        // So far from the middle at most that it is inside what he keeps, with room for a step of his.
        private const int InsideCm = 3_400;

        private static readonly SolidWorld Solids = SolidWorld.Of(silo: false, outpost: false, car: true);

        private readonly Cell cell;
        private readonly uint began;
        private byte presses;
        private uint? firstShot;
        private int roundHim = 1;

        // He goes his round alone until he is where this one is to begin; the player comes then, to a place that may be chosen by where he is.
        public Fight(int number, State? start)
            : this(number, number / (double)Fights, him => start ?? Outside(him))
        {
        }

        // How much of his round he has gone when the player comes: 0 is at his first post. Without spots he knows of nothing to get behind.
        public Fight(int number, double share, Func<State, State> start, bool hasSpots = true)
        {
            cell = new(Ground.SmallWorld)
            {
                Car = Alone.Car,
                Fight = new(Figures, (ulong)(number + 1) * 0x9E37_79B9_7F4A_7C15, "{}"),
                Trial = new(Alone.Trial!, Alone.StartOf),
                Watch = hasSpots ? Alone.Watch : Alone.Watch! with { Spots = null },
            };
            cell.Tick(Turn);
            RunsCell();
            var corners = TheCar.Watch.Corners;
            var round = corners.Select((c, i) => Cell.DistanceCm(At(c), At(corners[(i + 1) % corners.Count]))).Sum();
            for (var gone = 0; gone < (int)(round * share);)
            {
                var was = Him;
                RunsCell();
                gone += Cell.DistanceCm(was, Him);
            }

            began = Turn;
            You = start(Him);
            cell.Join(Player, You, "abc", 1);

            static State At((int XCm, int ZCm) at) => new(at.XCm, at.ZCm, 0);
        }

        public uint Turn { get; private set; } = Start;

        public uint Turns => Turn - began;

        public State You { get; private set; }

        public State Him => cell.Members.Single(m => m.PlayerId == Watch.Id).State;

        public bool IsWarned { get; private set; }

        public bool HeFell { get; private set; }

        public bool YouFell { get; private set; }

        public int HisShots { get; private set; }

        // What the log says that he has done, from when the player has come.
        public List<(uint Turn, WatchSaid Said)> Said { get; } = [];

        // Whether anything covers him from the player.
        public bool HeIsCovered => Solids.Between(Ground.SmallWorld, You.XCm, You.ZCm, Him.XCm, Him.ZCm, Figures.Reach).By != Covered.Open;

        // What suit and body of the player have left, in points.
        public double Left => cell.FighterOf(Player) is { } you ? (you.SuitTenths + you.BodyTenths) / 10.0 : 0;

        // The turn of the first shot of anybody, or of this one while there has been none.
        public uint FirstShot => firstShot ?? Turn;

        // At a jog, and no farther than there; whoever his long burst has slowed creeps.
        public void JogsTowards(State to)
        {
            var (dx, dz) = ((double)to.XCm - You.XCm, (double)to.ZCm - You.ZCm);
            var away = Math.Sqrt((dx * dx) + (dz * dz));
            var step = cell.FighterOf(Player)!.OnlyWalks(Turn + 1) ? CreepCm : JogCm;
            You = away <= step ? You with { XCm = to.XCm, ZCm = to.ZCm } : You with { XCm = You.XCm + (int)(dx * step / away), ZCm = You.ZCm + (int)(dz * step / away) };
        }

        // Towards the nearest place in the open that is 18 m from him. True when the player is there.
        public bool GoesIn()
        {
            var to = Open(Him).MinBy(p => Cell.DistanceCm(You, p));
            JogsTowards(to);
            return Cell.DistanceCm(You, to) == 0;
        }

        // Round him at a jog, and a little nearer while he is more than nine metres off. The other way when something is in this one.
        public void GoesRoundHim()
        {
            var (him, step) = (Him, cell.FighterOf(Player)!.OnlyWalks(Turn + 1) ? CreepCm : JogCm);
            var (dx, dz) = ((double)You.XCm - him.XCm, (double)You.ZCm - him.ZCm);
            var away = Math.Sqrt((dx * dx) + (dz * dz));
            var nearer = away > 900 ? 0.3 : 0;
            for (var tries = 0; tries < 2; tries++)
            {
                var (x, z) = ((-roundHim * dz) - (dx * nearer), (roundHim * dx) - (dz * nearer));
                var part = step / Math.Sqrt((x * x) + (z * z));
                var to = You with { XCm = You.XCm + (int)(x * part), ZCm = You.ZCm + (int)(z * part) };
                if (IsOpen(You, to))
                {
                    You = to;
                    return;
                }

                roundHim = -roundHim;
            }
        }

        public void Marks() => cell.Mark(Player, Turn + 1, Watch.Id);

        // The key, when it is lit.
        public void Presses(FightAbility ability)
        {
            if (cell.FighterOf(Player)!.MayPress(ability, Turn + 1, Figures) == FightRefusal.None)
            {
                cell.Press(Player, (byte)ability, ++presses, Turn + 1);
            }
        }

        public void Run()
        {
            var came = cell.Update(Player, PlayerState.Of(((Turn + 1 - began) * 3 / 2) + 1, You, lamp: false, working: false, way: 0, strolls: false));
            if (came == UpdateResult.Refused)
            {
                // Whoever has just been slowed is put back where the server has him, as a client is. Nothing else is in the way.
                Assert.True(cell.FighterOf(Player)!.OnlyWalks(Turn + 1), $"{You}");
                You = cell.Members.Single(m => m.PlayerId == Player).State;
            }

            RunsCell();
        }

        private void RunsCell()
        {
            Turn++;
            cell.KeepWatch(Turn, isMine: true);
            cell.Steer(Turn);
            if (began != 0)
            {
                Said.AddRange(cell.WatchToLog().Select(s => (Turn, s)));
            }

            foreach (var told in cell.RunFight(Turn))
            {
                HeFell |= told is { Who: Watch.Id, Kind: FightEventKind.Fell };
                YouFell |= told is { Who: Player, Kind: FightEventKind.Fell };
                if (told.Kind == FightEventKind.Went)
                {
                    firstShot ??= Turn;
                    HisShots += told.Who == Watch.Id ? 1 : 0;
                }
            }

            var picture = cell.Tick(Turn).SingleOrDefault(s => s.PlayerId == Player).Message;
            IsWarned = picture?.Others.Any(o => o.WarnPercent > 0) == true;
        }

        // 18 m from him, inside what he keeps, and nothing solid between.
        public static IEnumerable<State> Open(State him)
        {
            return Enumerable.Range(0, 72)
                .Select(i => OnTheWay(him, i, AwayCm))
                .Where(p => FromTheMiddleCm(p) <= InsideCm && IsOpen(him, p));
        }

        // Sixty metres from him behind such a place, the one that is straightest out from the car. The way in is free.
        public static State Outside(State him)
        {
            return Enumerable.Range(0, 72)
                .Where(i => OnTheWay(him, i, AwayCm) is var at && FromTheMiddleCm(at) <= InsideCm && IsOpen(him, OnTheWay(him, i, 6_000)))
                .Select(i => OnTheWay(him, i, 6_000))
                .MaxBy(FromTheMiddleCm);
        }

        private static State OnTheWay(State him, int direction, int cm) => new(
            him.XCm + (int)Math.Round(Math.Cos(direction * Math.PI / 36) * cm),
            him.ZCm + (int)Math.Round(Math.Sin(direction * Math.PI / 36) * cm),
            0);

        private static int FromTheMiddleCm(State at) => Cell.DistanceCm(at, new(TheCar.Watch.MiddleXCm, TheCar.Watch.MiddleZCm, 0));

        private static bool IsOpen(State from, State to) =>
            !Solids.Obstacles.Any(o => o.Crossed(from.XCm, from.ZCm, to.XCm, to.ZCm, SolidGuard.BodyRadiusCm + 5) is not null);
    }
}
