using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// In a world with a fight the others are told that whoever runs faces the way he runs, and his own state stays as he sent it. Player 1
// runs, with fifteen states a second; player 2 stands by and is told of him.
public class CellRunsAheadTests
{
    private const int One = 1;
    private const int Two = 2;
    private const int Three = 3;
    private const int Four = 4;
    private const int Run = FootSpeeds.RunCmPerSecond;
    private const int Jog = FootSpeeds.WalkCmPerSecond;
    private const double Backward = BackwardWay.From + BackwardWay.Hold;
    private const short East = 9_000;
    private const short West = -9_000;

    private static readonly FightFigures Ours = FightFile.Parse(OurFight.Json);

    [Fact]
    public void WhoRunsAheadFacesAsHeSays()
    {
        for (var way = 0; way < 360; way += 45)
        {
            var runner = new Runner(InAFight(), default);
            for (var states = 1; states <= 60; states++)
            {
                // He looks about him as he runs, to straight aside at the most.
                runner.Steps(way, Run, way + (90 * Math.Sin(states * 0.4)));
                if (states % 3 != 1)
                {
                    Assert.Equal(runner.Sent, runner.ToldTo(Two));
                }
            }
        }
    }

    // His view goes round in a fifth of a second, and his feet turn three tenths of a second after it. Our own window never sends this: there
    // the way follows the view at once (WhoRunsAsideAndLooksRoundFacesAsHeSays). It stands for whoever does send a run backward. In the one
    // state in which his view comes round he is told as he says: his way is not backward of where he faced before it.
    [Fact]
    public void WhoTurnsRoundAtARunRunsOn()
    {
        const int comesRound = 23;
        var from = PlaceToRun();
        var runner = new Runner(InAFight(Ground.SmallWorld, from), from);
        var against = 0;
        for (var states = 1; states <= 55; states++)
        {
            var heading = 90 + (60 * Math.Clamp(states - 20, 0, 3));
            var way = states < 28 ? 90 : 270;
            runner.Steps(way, Run, heading);
            if (states % 3 == 1)
            {
                continue;
            }

            var told = runner.ToldTo(Two);
            Assert.True(states == comesRound || Beside(told, way) < Backward, $"in state {states} he runs {way} and is told to face {told.HeadingCentiDegrees}");
            Assert.Equal(runner.Sent, told with { HeadingCentiDegrees = runner.Sent.HeadingCentiDegrees });
            if (states == comesRound || Beside(runner.Sent, way) < Backward)
            {
                Assert.Equal(runner.Sent, told);
            }
            else
            {
                against++;
            }

            // What he sent is what the server has of him: what he is put back to, and what is saved.
            Assert.Equal(runner.Sent, runner.Cell.Members.Single(m => m.PlayerId == One).State);
        }

        Assert.Equal(3, against);
    }

    // He runs aside, and his way follows his view at once, as in our window: sixty ticks a second, each with the view of the tick before, and
    // a state each fourth. He never runs backward, however quickly he looks round, so he faces as he says; also with a state lost on the way.
    // Twelve phases are all there are between his view, his states and the server's turns.
    [Theory]
    [InlineData("A", 12, false)]
    [InlineData("A", 18, false)]
    [InlineData("D", 12, false)]
    [InlineData("D", 18, false)]
    [InlineData("A", 12, true)]
    [InlineData("A", 18, true)]
    [InlineData("D", 12, true)]
    [InlineData("D", 18, true)]
    public void WhoRunsAsideAndLooksRoundFacesAsHeSays(string key, int ticks, bool losesAState)
    {
        const int before = 24;
        var aside = key == "A" ? -90 : 90;
        foreach (var round in new[] { -180, 180 })
        {
            for (var phase = 0; phase < 12; phase++)
            {
                var begins = before + phase;
                for (var lost = losesAState ? (begins / 4) + 1 : 0; lost <= (losesAState ? (begins + ticks) / 4 : 0); lost++)
                {
                    var runner = new Runner(InAFight(), default);
                    for (var tick = 1; tick <= begins + ticks + 16; tick++)
                    {
                        runner.Goes(View(tick - 1) + aside, Run / 60.0);
                        if (tick % 4 != 0)
                        {
                            continue;
                        }

                        runner.Sends(View(tick), isLost: tick / 4 == lost);
                        if (tick / 4 % 3 != 1)
                        {
                            Assert.True(runner.Sent == runner.ToldTo(Two), $"round {round}, phase {phase}, lost {lost}, tick {tick}: he says {runner.Sent} and is told as {runner.ToldTo(Two)}");
                        }
                    }

                    // His view goes softly from one side to the other.
                    double View(int tick)
                    {
                        var gone = Math.Clamp((tick - begins) / (double)ticks, 0, 1);
                        return round * gone * gone * (3 - (2 * gone));
                    }
                }
            }
        }
    }

    // Two states with one lost between them are two turns apart, and he goes no faster for it.
    [Fact]
    public void WhoJogsBackwardAndLosesAStateFacesAsHeSays()
    {
        var runner = new Runner(InAFight(), default);
        for (var states = 1; states <= 30; states++)
        {
            runner.Steps(270, Jog, 90, isLost: states % 3 == 1);
            if (states % 3 != 1)
            {
                Assert.Equal(runner.Sent, runner.ToldTo(Two));
            }
        }
    }

    [Fact]
    public void WhoJogsBackwardAndFiresFacesHisMark()
    {
        var cell = InAFight();
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        var runner = new Runner(cell, default);
        for (var states = 1; states <= 75; states++)
        {
            runner.Steps(270, 0, 90);
        }

        var went = 0;
        for (var states = 1; states <= 30; states++)
        {
            if (states == 16)
            {
                cell.Press(One, (byte)FightAbility.ControlledBurst, 1, cell.Turn + 1);
            }

            var events = runner.Steps(270, Jog, 90);
            went += events.Count(e => e is { Kind: FightEventKind.Went, Who: One, At: Two });
            if (states % 3 != 1)
            {
                Assert.Equal(runner.Sent, runner.ToldTo(Two));
                Assert.Equal(East, runner.ToldTo(Two).HeadingCentiDegrees);
            }
        }

        Assert.Equal(1, went);
    }

    [Fact]
    public void TheNeighbourIsToldTheSame()
    {
        const int here = 1;
        const int there = 2;
        var runner = new Runner(InAFight(), default);
        var neighbour = new Cell { Fight = World() };
        neighbour.Join(Three, new(500, 0, 0), "abc");
        for (var states = 1; states <= 30; states++)
        {
            runner.Steps(270, Run, 90);
            if (states % 3 == 1)
            {
                continue;
            }

            var told = runner.ToldTo(Two);
            Assert.Equal(runner.Sent with { HeadingCentiDegrees = West }, told);
            Assert.Equal(told, runner.Cell.CopiesFor(there).Single(c => c.PlayerId == One).State);

            // What comes from the other server is told on as it came: it has asked already.
            var asItCame = runner.Sent with { ZCm = 300 };
            neighbour.SetShadows(here, [.. runner.Cell.CopiesFor(there), new Other(Four, asItCame)], runner.Cell.Turn);
            var others = neighbour.Tick(runner.Cell.Turn).Single(s => s.PlayerId == Three).Message.Others;
            Assert.Equal((told, asItCame), (others.Single(o => o.PlayerId == One).State, others.Single(o => o.PlayerId == Four).State));
        }
    }

    [Fact]
    public void WithoutAFightHeIsToldAsHeSays()
    {
        var cell = new Cell();
        Joins(cell, default);
        var runner = new Runner(cell, default);
        for (var states = 1; states <= 30; states++)
        {
            runner.Steps(270, Run, 90);
            if (states % 3 != 1)
            {
                Assert.Equal(runner.Sent, runner.ToldTo(Two));
                Assert.Equal(runner.Sent, cell.CopiesFor(2).Single(c => c.PlayerId == One).State);
            }
        }
    }

    // Who has been shot down runs no more, whatever his last two states say.
    [Fact]
    public void WhoFallsAtARunLiesAsHeSaid()
    {
        var runner = new Runner(InAFight(), default);
        for (var states = 1; states <= 15; states++)
        {
            runner.Steps(270, Run, 90);
        }

        Assert.Equal(West, runner.ToldTo(Two).HeadingCentiDegrees);
        var cell = runner.Cell;
        new FightTurn(Ours, 1).Take(cell.Turn + 1, cell.FighterOf(One)!, 99, 90_000, FightAbility.ControlledBurst, []);
        cell.RunFight(cell.Turn + 1);
        var he = cell.Tick(cell.Turn + 1).Single(s => s.PlayerId == Two).Message.Others.Single(o => o.PlayerId == One);
        Assert.Equal(((byte)BodyState.Downed, runner.Sent), (he.Body, he.State));
    }

    private static FightWorld World() => new(Ours, 0x9E37_79B9_7F4A_7C15, OurFight.Json);

    private static Cell InAFight(Ground? ground = null, State from = default)
    {
        var cell = new Cell(ground) { Fight = World() };
        Joins(cell, from);
        return cell;
    }

    private static void Joins(Cell cell, State at)
    {
        cell.Join(One, at, "abc");
        cell.Join(Two, at with { XCm = at.XCm + 600 }, "abc");
    }

    // How many degrees somebody faces from a way.
    private static double Beside(State state, double way) => Math.Abs(Math.IEEERemainder((state.HeadingCentiDegrees / 100.0) - way, 360));

    // Eighteen metres to the east that nothing in the ground stops.
    private static State PlaceToRun()
    {
        for (var x = -190_000; x < 190_000; x += 997)
        {
            for (var z = -110_000; z < 190_000; z += 991)
            {
                if (Enumerable.Range(0, 181).All(i => Ground.SmallWorld.Passable(x + (i * 10), z)))
                {
                    return new(x, z, East);
                }
            }
        }

        throw new InvalidOperationException("nowhere to run in the small world");
    }

    // Player 1, whose window sends a state each fifteenth of a second. The server has ten turns in it, so two of three states end a turn
    // of the server's, and after the first of each three there is nothing new to be told.
    private sealed class Runner
    {
        private readonly List<FightEvent> events = [];
        private IReadOnlyList<(int PlayerId, WorldState Message)> told = [];
        private uint states;
        private double x;
        private double z;

        public Runner(Cell cell, State from)
        {
            (Cell, x, z) = (cell, from.XCm, from.ZCm);
            Turns();
        }

        public Cell Cell { get; }

        public State Sent { get; private set; }

        // A step a way, in degrees, at so many centimetres a second, facing so.
        public List<FightEvent> Steps(double way, int cmPerSecond, double heading, bool isLost = false)
        {
            Goes(way, cmPerSecond / (double)Rules.Protocol.Protocol.ClientTurnsPerSecond);
            return Sends(heading, isLost);
        }

        public void Goes(double way, double cm)
        {
            var (sin, cos) = Math.SinCos(way * Math.PI / 180);
            x += sin * cm;
            z -= cos * cm;
        }

        // The state he is in now, facing so. One that is lost never comes to the server, whose turns go on.
        public List<FightEvent> Sends(double heading, bool isLost = false)
        {
            events.Clear();
            states++;
            if (!isLost)
            {
                Arrives(heading);
            }

            if (states % 3 != 1)
            {
                Turns();
            }

            return events;
        }

        private void Arrives(double heading)
        {
            Sent = new((int)Math.Round(x), (int)Math.Round(z), Rules.Heading.Normalise((int)Math.Round(heading * 100)));
            Assert.Equal(UpdateResult.Updated, Cell.Update(One, new PlayerState(states, Sent), out var refusal));
            Assert.Null(refusal);
        }

        public State ToldTo(int player) => told.Single(s => s.PlayerId == player).Message.Others.Single(o => o.PlayerId == One).State;

        private void Turns()
        {
            var turn = Cell.Turn + 1;
            events.AddRange(Cell.RunFight(turn));
            told = Cell.Tick(turn);
        }
    }
}
