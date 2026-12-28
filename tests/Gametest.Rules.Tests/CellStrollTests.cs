using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The calm walk on the server: it is as slow as a creep and gives off more, because the client says that it is one.
public class CellStrollTests
{
    // 11 cm in a client turn is 165 cm/s.
    private const int StrollCm = 11;

    private static readonly State Origin = new(0, 0, 0);

    private static Cell Going(int cmATurn, bool strolls, uint turns = 4)
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(0, 900, 0), "abc");
        Go(cell, cmATurn, strolls, 1, turns);
        return cell;
    }

    private static void Go(Cell cell, int cmATurn, bool strolls, uint from, uint to)
    {
        for (var turn = from; turn <= to; turn++)
        {
            cell.Update(1, PlayerState.Of(turn, new State((int)turn * cmATurn, 0, 0), false, false, 0, strolls: strolls));
        }
    }

    // What the player is told of itself after a turn in which it decides.
    private static OwnSignature Own(Cell cell)
    {
        OwnSignature? own = null;
        for (var turn = 1u; turn <= Buoy.DecideEveryTurns; turn++)
        {
            own = cell.Tick(turn).Single(t => t.PlayerId == 1).Message.You!.Signature;
        }

        return own!.Value;
    }

    [Theory]
    [InlineData(StrollCm, true, Pace.Stroll)]
    [InlineData(StrollCm, false, Pace.Creep)]
    [InlineData(33, true, Pace.Walk)]
    [InlineData(53, true, Pace.Run)]
    [InlineData(0, true, Pace.Still)]
    public void ThePaceIsTheSpeedsAndOnlyACreepIsMadeAStroll(int cmATurn, bool strolls, Pace pace)
    {
        var own = Own(Going(cmATurn, strolls));

        Assert.Equal(pace, (Pace)own.Pace);
        Assert.Equal(FootSignature.Of(pace, GroundKind.Firm, 0), new ChannelStrengths(own.Heat, own.Sound, own.Vibration, own.Light));
    }

    // A changed client that keeps silent about it: 240 cm/s was a creep's sound.
    [Fact]
    public void WhoGoesFasterThanACreepAndSaysNothingIsAStroller() =>
        Assert.Equal(Pace.Stroll, (Pace)Own(Going(16, false)).Pace);

    // The places are whole centimetres, so one turn's speed is up to 21 cm/s wrong; and a state that is lost makes the next step
    // longer and the speed truer. In every direction, from every place within a centimetre, however many states are lost.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(15)]
    public void AnHonestCreepIsNeverTakenForMore(int turns)
    {
        var fastest = 0;
        for (var degrees = 0; degrees < 360; degrees++)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var cm = FootSpeeds.CreepCmPerSecond * turns / 15.0;
            for (var from = 0; from < 400; from++)
            {
                var (x, z) = ((from % 20) / 20.0, from / 20 / 20.0);
                fastest = Math.Max(fastest, Cell.SpeedCmPerSecond(At(x, z), At(x + (cm * sin), z + (cm * cos)), (uint)turns));
            }
        }

        Assert.InRange(fastest, FootSpeeds.CreepCmPerSecond, Paces.CreepAtMostCmPerSecond - 1);

        static State At(double x, double z) => new((int)Math.Round(x), (int)Math.Round(z), 0);
    }

    // By how it moves another server works out the same: the pace goes with its copy.
    [Fact]
    public void ANeighbourHearsAStrollFartherThanACreep()
    {
        var cell = Going(StrollCm, true);
        _ = Own(cell);
        var copy = cell.Copies.Single(o => o.PlayerId == 1);
        Assert.Equal((Pace.Stroll, true), ((Pace)copy.Pace, copy.Strolls));

        // On firm ground a person hears a creep at 24 m and a stroll at 75 m; of its heat both are noticed at some 90 m, but not behind a wall.
        var creep = FootSignature.Of(Pace.Creep, GroundKind.Firm, 0);
        var stroll = FootSignature.Of((Pace)copy.Pace, GroundKind.Firm, 0);
        Assert.Equal(Channels.None, Perceiving.Heard(creep, 3_000, ChannelPercents.Neutral));
        Assert.Equal(Channels.Sound, Perceiving.Heard(stroll, 3_000, ChannelPercents.Neutral));
    }

    [Fact]
    public void AnotherIsToldAlsoWhileItStandsAndNotWhenItIsNoLongerSaid()
    {
        var cell = Going(StrollCm, true);
        Assert.True(SeenByTwo(cell, 1).Strolls);
        Assert.Equal(0, SeenByTwo(cell, 2).Pace);

        cell.Update(1, PlayerState.Of(5, new State(4 * StrollCm, 0, 0), false, false, 0, strolls: true));
        cell.Update(1, PlayerState.Of(6, new State(4 * StrollCm, 0, 0), false, false, 0, strolls: true));
        Assert.True(SeenByTwo(cell, 3).Strolls);

        cell.Update(1, PlayerState.Of(7, new State(4 * StrollCm, 0, 0), false, false, 0));
        Assert.False(SeenByTwo(cell, 4).Strolls);
    }

    // The release, the bridge that others see meanwhile, and the new server before the player's first state there.
    [Fact]
    public void NobodySinksIntoACreepAtABorder()
    {
        var from = Going(StrollCm, true);
        var handOver = from.Release(1)!;
        Assert.True(handOver.Strolls);
        Assert.True(SeenByTwo(from, 1).Strolls);
        Assert.True(from.Latest(handOver).Strolls);

        var to = new Cell();
        to.Join(2, new State(0, 900, 0), "abc");
        to.Adopt(handOver);
        Assert.True(SeenByTwo(to, 1).Strolls);
    }

    [Fact]
    public void AFallenServersPlayerStrollsOnAsItsShadowDid()
    {
        var cell = new Cell();
        cell.Join(2, new State(0, 900, 0), "abc");
        cell.SetShadows(2, [new Other(1, Origin, Strolls: true)], 1);
        cell.DropShadowsOf(2);
        Assert.True(SeenByTwo(cell, 2).Strolls);

        cell.Expect(1);
        cell.Update(1, PlayerState.Of(3, Origin, false, false, 0, strolls: true));
        Assert.True(SeenByTwo(cell, 3).Strolls);
    }

    [Fact]
    public void ASaveKeepsItAndASavedPlayerStrollsAsItsFirstStateSays()
    {
        var cell = Going(StrollCm, true);
        Assert.True(cell.SaveOf(1)!.Strolls);
        Assert.False(cell.SaveOf(2)!.Strolls);
    }

    // As the jog has it: work needs one to stand still, and only a run leaves prints.
    [Fact]
    public void AStrollIsNotStillAndLeavesNoPrints()
    {
        var cell = Going(StrollCm, true);
        _ = Own(cell);

        Assert.Equal(Movement.Walking, cell.MovementOf(1));
        Assert.False(Cell.LaysATrace(Pace.Stroll, GroundKind.Soft));
        Assert.Equal(0, cell.Traces.Count);
    }

    // The lock on somebody grows by how that one moves: on a stroll as fast as on a jog.
    [Fact]
    public void ALockGrowsOnAStrollAsOnAJog()
    {
        Assert.Equal(LockAfter(33, false), LockAfter(StrollCm, true));
        Assert.InRange(LockAfter(StrollCm, true), 1, 99);

        static int LockAfter(int cmATurn, bool strolls)
        {
            var cell = Going(cmATurn, strolls);
            Assert.Equal(1, cell.Mark(2, cell.Turn));
            cell.Tick(1);
            return SeenByTwo(cell, 2).YourLock;
        }
    }

    private static Other SeenByTwo(Cell cell, uint turn) => cell.Tick(turn).Single(t => t.PlayerId == 2).Message.Others.Single(o => o.PlayerId == 1);
}
