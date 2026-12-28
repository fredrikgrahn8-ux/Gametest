using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Fights;

// The shots that a client shows: its own at the press, and all that it is told of, each once. Times are in milliseconds.
public class ShotsShownTests
{
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const int Me = 1;
    private const int Him = 2;

    private static PressShown Went(byte number) => new(number, Burst, true, FightRefusal.None);

    private static PressShown No(byte number, FightRefusal why = FightRefusal.Runs) => new(number, Burst, false, why);

    private static ToldShot Shot(int shooter, int target, FightHeft heft = FightHeft.Hit, byte ago = 0) => new(shooter, target, (byte)Burst, (byte)heft, ago);

    private static ShotsTold Told(uint turn, params ToldShot[] shots) => new(turn, shots);

    // Without the number, which says only which is which.
    private static (int Shooter, int Target, long AtMs, bool Fires, FightHeft? Heft)[] Seen(ShotsShown shots, long nowMs) =>
        [.. shots.Now(nowMs).Select(s => (s.Shooter, s.Target, s.AtMs, s.Fires, s.Heft))];

    [Fact]
    public void TheOwnShotFiresAtThePressAndNotAgainWhenTold()
    {
        var shots = new ShotsShown();
        shots.Own(Went(7), Me, Him, 1_000);
        Assert.Equal([(Me, Him, 1_000, true, null)], Seen(shots, 1_000));

        shots.Take(Told(50, Shot(Me, Him, FightHeft.Bite)), Me, 1_300);
        var seen = Seen(shots, 1_300);
        Assert.Equal([(Me, Him, 1_000, true, null), (Me, Him, 1_300, false, FightHeft.Bite)], seen);
        Assert.Single(seen, s => s.Fires);
    }

    [Fact]
    public void TheHeftComesOnlyWhenItIsTold()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 0);
        for (var ms = 0; ms < 2_000; ms += 10)
        {
            Assert.DoesNotContain(shots.Now(ms), s => s.Heft is not null);
        }

        // One that did nothing says no more than the press did.
        shots.Own(Went(2), Me, Him, 2_000);
        shots.Take(Told(9, Shot(Me, Him, FightHeft.None)), Me, 2_100);
        Assert.Equal([(Me, Him, 2_000, true, null)], Seen(shots, 2_400));

        // Another's is seen fired all the same, and has none to show.
        shots.Take(Told(12, Shot(Him, Me, FightHeft.None)), Me, 4_000);
        Assert.Equal([(Him, Me, 4_000, true, null)], Seen(shots, 4_000));
    }

    // The server can answer before the own three rounds have got there.
    [Fact]
    public void TheOwnHeftWaitsForTheLastRound()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 1_000);
        shots.Take(Told(5, Shot(Me, Him, FightHeft.Graze)), Me, 1_050);
        Assert.Equal([(Me, Him, 1_000, true, null)], Seen(shots, 1_000 + ShotsShown.LandsMs - 1));
        Assert.Contains((Me, Him, 1_000 + ShotsShown.LandsMs, false, FightHeft.Graze), Seen(shots, 1_000 + ShotsShown.LandsMs));

        // Not for one at somebody else.
        shots.Take(Told(6, Shot(Me, 3, FightHeft.Graze)), Me, 1_060);
        Assert.Contains((Me, 3, 1_060, false, FightHeft.Graze), Seen(shots, 1_060));
    }

    [Fact]
    public void AShotToldByTwoServersIsShownOnce()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(Him, 3)), Me, 0);
        shots.Take(Told(102, Shot(Him, 3, ago: 2)), Me, 210);
        Assert.Single(shots.Now(210));

        // The same turn told twice in one message, and a turn that comes twice.
        shots.Take(Told(102, Shot(Him, 3, ago: 2), Shot(Him, 3, ago: 2)), Me, 220);
        Assert.Single(shots.Now(220));

        // Another turn, another target and another shooter are other shots.
        shots.Take(Told(102, Shot(Him, 3, ago: 1), Shot(Him, 4, ago: 2), Shot(5, 3, ago: 2)), Me, 230);
        Assert.Equal(4, shots.Now(230).Count);

        // The own is told twice as well, and its heft is shown once.
        shots.Take(Told(110, Shot(Me, Him)), Me, 1_500);
        shots.Take(Told(111, Shot(Me, Him, ago: 1)), Me, 1_600);
        Assert.Single(shots.Now(1_600));
    }

    // They cannot be told apart, so each is one of its own.
    [Fact]
    public void TwoUnseenAtTheSameTargetAreTwo()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(0, 3), Shot(0, 3)), Me, 0);
        shots.Take(Told(101, Shot(0, 3, ago: 1)), Me, 100);
        var seen = shots.Now(100);
        Assert.Equal(3, seen.Count);
        Assert.Equal(3, seen.Select(s => s.Number).Distinct().Count());
    }

    [Fact]
    public void ATakenBackShotIsNotFired()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 0);
        shots.Own(No(1), Me, Him, 0);
        shots.Own(No(0, FightRefusal.NobodyMarked), Me, 0, 0);
        Assert.Empty(shots.Now(0));

        // One that has been seen is not unseen by it, and another's number takes nothing.
        shots.Own(Went(2), Me, Him, 2_000);
        shots.Own(No(1), Me, Him, 2_000);
        Assert.Single(shots.Now(2_000));
        shots.Own(No(2), Me, Him, 2_050);
        Assert.Single(shots.Now(2_050));

        // A press that was never sent has the number 0, and takes nothing that is told of with it.
        shots.Take(Told(9, Shot(Him, Me)), Me, 2_060);
        shots.Own(No(0, FightRefusal.NobodyMarked), Me, 0, 2_060);
        Assert.Contains((Him, Me, 2_060, true, FightHeft.Hit), Seen(shots, 2_060));

        // The numbers go round: an old one with the same number is another.
        shots.Own(Went(2), Me, Him, 2_100);
        shots.Own(No(2), Me, Him, 2_100);
        Assert.Single(Seen(shots, 2_100), s => s.Shooter == Me);
    }

    [Fact]
    public void AnUnseenShooterGivesASparkAndNoFlash()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(0, 3, FightHeft.Graze), Shot(0, Me, FightHeft.Bite)), Me, 500);
        Assert.Equal([(0, 3, 500, false, FightHeft.Graze), (0, Me, 500, false, FightHeft.Bite)], Seen(shots, 500));

        // And without a heft there is nothing of it to be seen.
        shots.Take(Told(101, Shot(0, 3, FightHeft.None), Shot(0, 3, (FightHeft)9)), Me, 600);
        Assert.Equal(2, shots.Now(600).Count);
    }

    [Fact]
    public void AShotIsReadByAllWhoAskAndIsGoneAfterASecond()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(Him, 3)), Me, 500);
        Assert.Equal(shots.Now(516), shots.Now(516));
        Assert.Single(shots.Now(500 + ShotsShown.ShownMs - 1));
        Assert.Empty(shots.Now(500 + ShotsShown.ShownMs));

        // It is known all the same, when the other server tells of it late.
        shots.Take(Told(115, Shot(Him, 3, ago: 15)), Me, 2_000);
        Assert.Empty(shots.Now(2_000));
        Assert.Throws<ArgumentNullException>(() => shots.Take(null!, Me, 0));
    }

    [Fact]
    public void ManyShotsAreHeldToTheNearest24()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, [.. Enumerable.Range(10, 40).Select(i => Shot(i, 3))]), Me, 0);
        Assert.Equal(40, shots.Now(0).Count);

        // The farther ones are told first.
        var nearest = ShotsShown.Nearest(shots.Now(0), s => 100 - s.Shooter);
        Assert.Equal(24, ShotsShown.MostAtATime);
        Assert.Equal(Enumerable.Range(26, 24).Reverse(), nearest.Select(s => s.Shooter));

        // Few are all of them, the nearest first.
        Assert.Equal([3, 2, 1], ShotsShown.Nearest([new(1, 9, 0, true, null, 1), new(2, 9, 0, true, null, 2), new(3, 9, 0, true, null, 3)], s => 10 - s.Shooter).Select(s => s.Shooter));
    }

    [Fact]
    public void ABurstIsThreeRounds()
    {
        Assert.Equal((3, 70, 80, 50), (ShotsShown.Rounds, ShotsShown.RoundMs, ShotsShown.FlightMs, ShotsShown.FlashMs));
        Assert.Equal(220, ShotsShown.LandsMs);
    }

    // The first of what stands between is where it ends, as a share of the straight line.
    [Fact]
    public void ALineEndsWhereTheFirstSolidBegins()
    {
        var world = SolidWorld.Of(false, false, true);
        var half = TheCar.Place.Things.Single(t => t.Name == "K1").Solid.On;
        var (z, west, east) = ((half.MinZCm + half.MaxZCm) / 2, half.MinXCm - 1_000, half.MaxXCm + 1_000);
        double length = east - west;
        Assert.Equal(1_000 / length, world.StopsAt(null, west, z, east, z)!.Value, 6);
        Assert.Equal(1_000 / length, world.StopsAt(null, east, z, west, z)!.Value, 6);

        // Over the brake shoe one shoots, and beside all of it.
        var shoe = TheCar.Place.Things.Single(t => t.Name == "M").Solid.On;
        var middle = (shoe.MinZCm + shoe.MaxZCm) / 2;
        Assert.Null(world.StopsAt(null, shoe.MinXCm - 300, middle, shoe.MaxXCm + 300, middle));
        Assert.Null(world.StopsAt(null, west, z, half.MinXCm - 10, z));
        Assert.Null(SolidWorld.Of(false, false).StopsAt(null, west, z, east, z));

        // Through both halves: the nearer one.
        var other = TheCar.Place.Things.Single(t => t.Name == "K2").Solid.On;
        var (from, to) = (Middle(half), Middle(other));
        var (dx, dz) = (to.X - from.X, to.Z - from.Z);
        var (a, b) = ((from.X - dx, from.Z - dz), (to.X + dx, to.Z + dz));
        Assert.Equal(half.Crossed(a.Item1, a.Item2, b.Item1, b.Item2)!.Value.Enter, world.StopsAt(null, a.Item1, a.Item2, b.Item1, b.Item2)!.Value, 6);
        Assert.Equal(other.Crossed(b.Item1, b.Item2, a.Item1, a.Item2)!.Value.Enter, world.StopsAt(null, b.Item1, b.Item2, a.Item1, a.Item2)!.Value, 6);

        // Over the brake shoe and into a half: the shoe is nearer and lets it by, so the half is where it ends.
        var low = Middle(shoe);
        var (sx, sz) = (from.X - low.X, from.Z - low.Z);
        var (start, end) = ((X: low.X - (sx / 2), Z: low.Z - (sz / 2)), (X: from.X + sx, Z: from.Z + sz));
        var enters = half.Crossed(start.X, start.Z, end.X, end.Z)!.Value.Enter;
        Assert.True(shoe.Crossed(start.X, start.Z, end.X, end.Z)!.Value.Enter < enters);
        Assert.Equal(enters, world.StopsAt(null, start.X, start.Z, end.X, end.Z)!.Value, 6);

        static (int X, int Z) Middle(Obstacle on) => ((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2);
    }

    // The tracer goes from the muzzle, which is before the shooter: a solid ten metres from him of twenty is nine from it of nineteen.
    [Theory]
    [InlineData(null, 0, 100, 1)]
    [InlineData(0.5, 0, 0, 0.5)]
    [InlineData(0.5, 0, 100, 900.0 / 1_900)]
    [InlineData(0.5, 40, 100, 900.0 / 1_900)]
    [InlineData(0.04, 0, 100, 0)]
    public void ATracerEndsAtTheSolid(double? stopsAt, int aside, int ahead, double share) =>
        Assert.Equal(share, ShotWay.Share(stopsAt, (0, 0), (2_000, 0), (ahead, aside), (2_000, 0)), 6);

    [Fact]
    public void AShotAtOneWhoStandsInTheShooterHasNoWay() =>
        Assert.Equal(1, ShotWay.Share(0.5, (10, 10), (10, 10), (10, 10), (10, 10)));
}
