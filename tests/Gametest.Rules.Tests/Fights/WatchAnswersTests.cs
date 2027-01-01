using System.Buffers.Binary;
using System.Security.Cryptography;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// All that the one who keeps watch sees and answers in long scripts, as one number for each: it holds still when his eyes and his mind are made to
/// cost less. His figures, those of the fight and every die are the tests' own, so that no turned figure in <c>cluster/fight.json</c> moves it. What is
/// the game's own does: the place and the round (<see cref="TheCar"/>), and in a cell also the ground, who is perceived, how fast one goes and every rule
/// of the fight. So a number that has changed need not be a fault in him, and it tells neither which turn nor which answer: that is looked for turn by
/// turn, by what is laid in the sum before and after, and only then are new numbers written down here, where he is meant to do otherwise than before,
/// and the change says why.
/// </summary>
public class WatchAnswersTests
{
    private const uint Start = 1_000;

    private static readonly WatchRound Round = TheCar.Watch;

    private static readonly OpponentFigures Figures = new()
    {
        StandsTurns = 60,
        SeesDegrees = 200,
        LooksTurns = 40,
        LooksAgainTurns = 120,
        RaisesWithinCm = 4_000,
        LowersBeyondCm = 4_200,
        KeepsWithinCm = 3_600,
        SeesLateTurns = 12,
        WarnsTurns = 50,
        WarnsAtLeastTurns = 30,
        WarnsUntilCm = 1_000,
        WaitsTurns = 24,
        StandsBeforeAimTurns = 8,
        HeavyEveryTurns = 160,
        LooksForTurns = 30,
        GivesUpTurns = 140,
        QuietTurns = 140,
    };

    // His eyes and his mind alone, told of others who come and go, are heard behind something, lock him, take aim, fire, fall and stand up. An hour
    // of it is 36 000 turns. What he does has come about in each: else the number says less than it seems to.
    [Theory]
    [InlineData(1, 36_000, "D05C707B9A7743EA")]
    [InlineData(2, 36_000, "FCA9929E7BE0C8C6")]
    [InlineData(20, 36_000, "24DE4E32B02C0FA2")]
    [InlineData(100, 6_000, "4988D017EC99A238")]
    public void HeAnswersAsBefore(int others, int turns, string answers)
    {
        var (hash, did) = new Script(others).Run(turns);
        Assert.True(did.Values.All(times => times >= 3), string.Join(", ", did.Select(d => $"{d.Key} {d.Value}")));
        Assert.Equal(answers, hash);
    }

    // And in a cell, where he comes round to a post only while few are there: where he goes, what he marks, presses and is told, what he is answered, and what the others are told of shots.
    [Theory]
    [InlineData(1, 9_000, "FCE82770487498C4")]
    [InlineData(2, 9_000, "ACDA6A841A3C6AEB")]
    [InlineData(20, 3_000, "A2DB3378B6D3E170")]
    public void InACellHeDoesAsBefore(int players, int turns, string deeds)
    {
        var (hash, did) = InACell(players, turns);
        Assert.True(
            new[] { WatchDid.Looks, WatchDid.Raises, WatchDid.Lowers, WatchDid.Fights, WatchDid.Presses, WatchDid.Quiet }.All(d => did.GetValueOrDefault(d) >= 3),
            string.Join(", ", did.Select(d => $"{d.Key} {d.Value}")));
        Assert.Equal(deeds, hash);
    }

    private static (string Hash, Dictionary<WatchDid, int> Did) InACell(int players, int turns)
    {
        var figures = FightFile.Parse(OurFight.Json) with { SuitTenths = 2_500, LockGrows = 750, LockGrowsSlow = 300, Opponent = Figures };
        var start = new State(Round.MiddleXCm - 4_800, Round.MiddleZCm + 1_400, 0);
        var world = new WatchWorld(Round);
        var cell = new Cell(Ground.SmallWorld)
        {
            Car = true,
            Fight = new(figures, 0x9E37_79B9_7F4A_7C15, "{}"),
            Trial = new(new TrialRules(60, 100), place => place == Watch.Place - 1 ? world.FirstPost : start),
            Watch = world,
        };
        cell.Tick(Start);
        var dice = new Dice(77);
        var goals = new (int XCm, int ZCm, int Cm, uint Until)[players + 1];
        for (var id = 1; id <= players; id++)
        {
            cell.Join(id, start, "abc", (byte)id);
        }

        using var sum = new Sum();
        var did = new Dictionary<WatchDid, int>();
        uint client = 1;
        var turn = Start;
        for (var i = 0; i < turns; i++)
        {
            turn += dice.Once(400) ? (uint)dice.Next(2, 60) : 1;
            client = ((turn - Start) * 3 / 2) + 1;
            for (var id = 1; id <= players; id++)
            {
                ref var goal = ref goals[id];
                if (turn >= goal.Until)
                {
                    var (away, angle) = (dice.Next(1_700, 5_500), dice.Next(0, 360) * Math.PI / 180);
                    goal = (Round.MiddleXCm + (int)(Math.Cos(angle) * away), Round.MiddleZCm + (int)(Math.Sin(angle) * away), dice.Of(6, 16, 45), turn + (uint)dice.Next(60, 300));
                }

                var at = cell.Members.First(m => m.PlayerId == id).State;
                var cm = cell.FighterOf(id)?.OnlyWalks(turn) == true ? 10 : goal.Cm;
                cell.Update(id, PlayerState.Of(client, Towards(at, goal.XCm, goal.ZCm, cm), lamp: false, working: false, way: 0, strolls: goal.Cm == 16));
                if (dice.Once(50))
                {
                    cell.Mark(id, turn, dice.Once(2) ? Watch.Id : 0);
                }
                else if (dice.Once(300))
                {
                    cell.ClearMark(id);
                }

                if (dice.Once(25))
                {
                    cell.Press(id, (byte)(dice.Once(6) ? FightAbility.CoveringFire : FightAbility.ControlledBurst), (byte)((i % 255) + 1), turn);
                }
            }

            cell.KeepWatch(turn, isMine: true);
            cell.Steer(turn);
            foreach (var said in cell.WatchToLog())
            {
                did[said.Did] = did.GetValueOrDefault(said.Did) + 1;
                sum.Add((int)said.Did, said.Whom, (int)(said.Ability ?? 0), said.Number);
            }

            cell.RunFight(turn);
            foreach (var answer in cell.WatchAnswers())
            {
                sum.Add(answer.Number, answer.Why, answer.TurnsLeft);
            }

            cell.Tick(turn);
            var he = cell.Members.First(m => m.PlayerId == Watch.Id).State;
            sum.Add((int)turn, he.XCm, he.ZCm, he.HeadingCentiDegrees, cell.FighterOf(Watch.Id)?.Marked ?? 0, cell.FighterOf(Watch.Id)?.Lock ?? 0);
            foreach (var (playerId, shots) in cell.ShotsToTell().Append((Watch.Id, cell.WatchIsTold ?? new ShotsTold(0, []))))
            {
                sum.Add(playerId, (int)shots.Turn, shots.Shots.Length);
                foreach (var shot in shots.Shots)
                {
                    sum.Add(shot.Shooter, shot.Target, shot.Ability, shot.Heft, shot.Ago);
                }
            }
        }

        return (sum.Hash, did);
    }

    private static State Towards(State at, int xCm, int zCm, int cm)
    {
        var (dx, dz) = (xCm - at.XCm, zCm - at.ZCm);
        var away = Math.Sqrt(((double)dx * dx) + ((double)dz * dz));
        return away <= cm ? at : at with { XCm = at.XCm + (int)(dx * cm / away), ZCm = at.ZCm + (int)(dz * cm / away) };
    }

    // What becomes of numbers that are laid one after the other.
    private sealed class Sum : IDisposable
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        public string Hash => Convert.ToHexString(hash.GetCurrentHash())[..16];

        public void Add(params ReadOnlySpan<int> numbers)
        {
            Span<byte> bytes = stackalloc byte[4];
            foreach (var number in numbers)
            {
                BinaryPrimitives.WriteInt32LittleEndian(bytes, number);
                hash.AppendData(bytes);
            }
        }

        public void Dispose() => hash.Dispose();
    }

    // The same throws on every machine.
    private sealed class Dice(ulong seed)
    {
        private ulong state = (seed * 0x9E37_79B9_7F4A_7C15) | 1;

        public int Next(int from, int to)
        {
            state ^= state << 13;
            state ^= state >> 7;
            state ^= state << 17;
            return from + (int)((state >> 11) % (ulong)(to - from));
        }

        public bool Once(int inSo) => Next(0, inSo) == 0;

        public int Of(params ReadOnlySpan<int> these) => these[Next(0, these.Length)];
    }

    // He and those he is told of, with no cell: what he wants is done as the rules would, near enough.
    private sealed class Script
    {
        private static readonly string[] Deeds = ["walks", "stands", "jogs", "looks", "marks", "quick", "heavy", "warned fights", "hit fights", "holds fire", "lets go", "quiet", "falls", "hears", "stalls"];

        private readonly Dice dice;
        private readonly Person[] people;
        private readonly Dictionary<string, int> did = Deeds.ToDictionary(d => d, _ => 0);

        public Script(int others)
        {
            dice = new((ulong)others);
            people = [.. Enumerable.Range(1, others).Select(id => new Person { Id = id, XCm = Round.MiddleXCm - 4_800, ZCm = Round.MiddleZCm + (id * 40) })];
        }

        public (string Hash, Dictionary<string, int> Did) Run(int turns)
        {
            using var sum = new Sum();
            var (eyes, memory, turn) = (new WatchEyes(Figures.SeesLateTurns), OpponentMemory.Begins(Start), Start);
            var (xCm, zCm) = Round.Corners[0];
            var self = new OpponentSelf(xCm, zCm, 9_395, IsDown: false, OnlyWalks: false, LockPercent: 0, Marked: 0);
            (WorldState State, ShotsTold? Shots)? told = null;
            var (downUntil, slowUntil, refusesUntil) = (0u, 0u, 0u);
            for (var i = 0; i < turns; i++)
            {
                var passed = dice.Once(300) ? dice.Next(2, 80) : 1;
                did["stalls"] += passed > 1 ? 1 : 0;
                turn += (uint)passed;
                if (!self.IsDown && dice.Once(1_500))
                {
                    downUntil = turn + 60;
                    self = self with { IsDown = true, AimsUntil = 0, Marked = 0 };
                    did["falls"]++;
                }
                else if (self.IsDown && turn >= downUntil)
                {
                    self = self with { IsDown = false, XCm = xCm, ZCm = zCm, HeadingCentiDegrees = 9_395, ActsFrom = 0, HeavyFrom = 0 };
                }

                refusesUntil = dice.Once(900) ? turn + 40 : refusesUntil;
                slowUntil = dice.Once(700) ? turn + 30 : slowUntil;
                self = self with { OnlyWalks = turn < slowUntil };
                if (self.IsDown)
                {
                    eyes = new(Figures.SeesLateTurns);
                }
                else if (told is var (state, shots) && !dice.Once(200))
                {
                    eyes.Take(state, shots);
                }

                var before = memory;
                var sees = eyes.Now(turn, self);
                (var does, memory) = OpponentMind.Next(sees, before, Round, Figures);
                Add(sum, sees, does);
                Counts(sees, does, before, memory, turn);

                // What comes of it.
                var marked = turn < refusesUntil || self.IsDown ? 0 : does.Marks;
                var turned = Heading.Normalise(does.HeadingCentiDegrees - self.HeadingCentiDegrees);
                self = self with
                {
                    LockPercent = marked == 0 || marked != self.Marked ? 0 : Math.Min(100, self.LockPercent + (8 * passed)),
                    Marked = marked,
                    HeadingCentiDegrees = Heading.Normalise(self.HeadingCentiDegrees + Math.Clamp((int)turned, -3_000, 3_000)),
                    AimsUntil = self.AimsUntil != 0 && turn >= self.AimsUntil ? 0 : self.AimsUntil,
                };
                if (does.Goes != OpponentGoes.Stands)
                {
                    var (x, z) = RoundWalk.At(Round, RoundWalk.Step(Round, memory.Spot, does.Goes == OpponentGoes.Jogs ? 50 : 17, does.Back, stopsAtPosts: true));
                    self = self with { XCm = x, ZCm = z };
                }

                if (does.Presses is { } pressed)
                {
                    self = pressed == FightAbility.CoveringFire
                        ? self with { AimsUntil = turn + 12, ActsFrom = turn + 24, HeavyFrom = turn + 70 }
                        : self with { ActsFrom = turn + 12 };
                    if (people.First(p => p.Id == does.Marks) is var hit && dice.Once(12))
                    {
                        hit.DownUntil = turn + 60;
                    }
                }

                told = Told(turn, passed, self, i);
            }

            return (sum.Hash, did);
        }

        private static void Add(Sum sum, OpponentSees sees, OpponentDoes does)
        {
            sum.Add((int)sees.Turn, sees.IsHit ? 1 : 0, sees.HitBy, sees.Others.Count);
            foreach (var o in sees.Others)
            {
                sum.Add(o.Id, o.XCm, o.ZCm, (int)o.Pace);
                sum.Add((o.IsSeen ? 1 : 0) | (o.GoesFromHim ? 2 : 0) | (o.IsDown ? 4 : 0) | (o.LocksHim ? 8 : 0) | (o.TakesAimAtHim ? 16 : 0) | (o.HasFired ? 32 : 0));
            }

            sum.Add((int)does.Goes, does.Back ? 1 : 0, does.HeadingCentiDegrees, does.Marks, does.Presses is { } key ? (int)key + 1 : 0);
        }

        private void Counts(OpponentSees sees, OpponentDoes does, OpponentMemory before, OpponentMemory now, uint turn)
        {
            did["walks"] += does.Goes == OpponentGoes.Strolls ? 1 : 0;
            did["stands"] += does.Goes == OpponentGoes.Stands ? 1 : 0;
            did["jogs"] += does.Goes == OpponentGoes.Jogs ? 1 : 0;
            did["looks"] += now.LooksSince == turn ? 1 : 0;
            did["marks"] += does.Marks != 0 && before.Marks == 0 ? 1 : 0;
            did["quick"] += does.Presses == FightAbility.ControlledBurst ? 1 : 0;
            did["heavy"] += does.Presses == FightAbility.CoveringFire ? 1 : 0;
            var begins = now.Fight is { } fight && fight.Since == turn && before.Fight is null;
            did["warned fights"] += begins && sees.HitBy != now.Fight!.Id ? 1 : 0;
            did["hit fights"] += begins && sees.HitBy == now.Fight!.Id ? 1 : 0;
            did["holds fire"] += now.Fight?.HoldsFireAt is not null && before.Fight?.HoldsFireAt is null ? 1 : 0;
            did["lets go"] += now.Fight is null && before.Fight is not null ? 1 : 0;
            did["quiet"] += now.Quiet.Count > before.Quiet.Count ? 1 : 0;
            did["hears"] += sees.Others.Any(o => !o.IsSeen) ? 1 : 0;
        }

        // What a cell would tell him of them after the turn. They do not come in the same order each time.
        private (WorldState State, ShotsTold? Shots) Told(uint turn, int passed, OpponentSelf self, int i)
        {
            List<ToldShot> shots = [];
            var damage = 0;
            foreach (var p in people)
            {
                Goes(p, turn, passed);
                if (turn >= p.DownUntil && dice.Once(people.Length > 20 ? 400 : 40) && turn < p.LocksUntil + 200)
                {
                    var (atHim, heft) = (dice.Once(people.Length > 2 ? 4 : 2), dice.Next(0, 4));
                    shots.Add(new(dice.Once(8) ? 0 : p.Id, atHim ? Watch.Id : dice.Once(3) ? 0 : 1, 1, (byte)heft, (byte)dice.Next(0, 3)));
                    damage += atHim ? heft : 0;
                }
            }

            var others = people
                .Skip(i % people.Length).Concat(people.Take(i % people.Length))
                .Where(p => turn >= p.GoneUntil)
                .Select(p => new Other(
                    p.Id,
                    new(p.XCm, p.ZCm, 0),
                    WarnPercent: (byte)(turn < p.LocksUntil ? 60 : 0),
                    Body: (byte)(turn < p.DownUntil ? BodyState.Downed : BodyState.Healthy),
                    Hands: (byte)(turn < p.HiddenUntil ? HandsHold.NotTold : HandsHold.Carbine),
                    Strolls: p.Strolls,
                    AimGoesAt: turn < p.AimsUntil ? p.AimsUntil : 0,
                    AimsAtYou: turn < p.AimsUntil))
                .ToArray();
            return (new(turn, others, self.IsDown ? null : new You(100, 0, (byte)damage)), shots.Count == 0 ? null : new(turn, [.. shots]));
        }

        private void Goes(Person p, uint turn, int passed)
        {
            if (turn < p.DownUntil)
            {
                p.IsDown = true;
                return;
            }

            if (p.IsDown)
            {
                (p.IsDown, p.XCm, p.ZCm, p.Until) = (false, Round.MiddleXCm - 4_800, Round.MiddleZCm + 1_400, turn + 30);
                p.ToXCm = p.XCm;
                p.ToZCm = p.ZCm;
            }

            if (turn >= p.Until)
            {
                var (away, angle) = (dice.Next(300, 6_000), dice.Next(0, 360) * Math.PI / 180);
                (p.ToXCm, p.ToZCm) = (Round.MiddleXCm + (int)(Math.Cos(angle) * away), Round.MiddleZCm + (int)(Math.Sin(angle) * away));
                p.Cm = dice.Of(0, 6, 12, 17, 50, 50, 80);
                p.Strolls = p.Cm is 12 or 17;
                p.Until = turn + (uint)dice.Next(40, 500);
            }

            var at = Towards(new(p.XCm, p.ZCm, 0), p.ToXCm, p.ToZCm, p.Cm * passed);
            (p.XCm, p.ZCm) = (at.XCm, at.ZCm);
            p.HiddenUntil = dice.Once(250) ? turn + (uint)dice.Next(1, 220) : p.HiddenUntil;
            p.GoneUntil = dice.Once(900) ? turn + (uint)dice.Next(1, 300) : p.GoneUntil;
            p.LocksUntil = dice.Once(people.Length > 2 ? 2_500 : 700) ? turn + (uint)dice.Next(20, 200) : p.LocksUntil;
            p.AimsUntil = turn < p.LocksUntil && dice.Once(60) ? turn + 12 : p.AimsUntil;
            p.DownUntil = dice.Once(6_000) ? turn + 60 : p.DownUntil;
        }

        private sealed class Person
        {
            public required int Id { get; init; }

            public int XCm { get; set; }

            public int ZCm { get; set; }

            public int ToXCm { get; set; }

            public int ToZCm { get; set; }

            public int Cm { get; set; }

            public bool Strolls { get; set; }

            public bool IsDown { get; set; }

            public uint Until { get; set; }

            public uint HiddenUntil { get; set; }

            public uint GoneUntil { get; set; }

            public uint LocksUntil { get; set; }

            public uint AimsUntil { get; set; }

            public uint DownUntil { get; set; }
        }
    }
}
