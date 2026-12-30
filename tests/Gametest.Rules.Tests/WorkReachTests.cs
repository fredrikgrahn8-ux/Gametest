using Gametest.Logic.Work;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>What is drawn at work reaches what it works on, from all the ground that the rules let one work from.</summary>
public class WorkReachTests
{
    private const double Half = 1.27;

    // Where PersonTools has the torch's nozzle.
    private static readonly (double Ahead, double Above) Nozzle = (0.246, 0.022);

    /// <summary>Everywhere one can stand and work, from the silo's middle and in metres.</summary>
    private static IEnumerable<(double X, double Z)> Reachable()
    {
        const int reach = Silo.ReachCm;
        var steps = Enumerable.Range(-reach / 10, (reach / 5) + 1).Select(i => i / 10.0).ToArray();
        return steps.SelectMany(x => steps.Select(z => (x, z))).Where(p => (p.x * p.x) + (p.z * p.z) <= reach * reach / 10_000.0 && Math.Max(Math.Abs(p.x), Math.Abs(p.z)) > Half + 0.3);
    }

    [Fact]
    public void TheFlameIsAtTheWallFromEverywhere()
    {
        const double gap = 0.012;
        foreach (var from in Reachable())
        {
            var place = WorkReach.Place(from.X, from.Z, Half);
            var off = (X: place.X - from.X, Z: place.Z - from.Z);
            var length = Math.Sqrt((off.X * off.X) + (off.Z * off.Z));
            var wall = Assert.NotNull(WorkReach.Ahead(from, (off.X / length, off.Z / length), Half));
            var (back, down, up, tube) = WorkReach.Torch(wall, Nozzle, gap);

            var (sin, cos) = Math.SinCos(up);
            var ahead = Nozzle.Ahead + tube;
            Assert.Equal(back - gap, (ahead * cos) - (Nozzle.Above * sin), 1e-6);
            Assert.Equal(down, (ahead * sin) + (Nozzle.Above * cos), 1e-6);
            Assert.InRange(tube, 0, 2.2);
            // The hands never go farther out than an arm: what is more is the tube's.
            Assert.InRange(wall - back, -0.2, WorkReach.ArmMetres);
        }
    }

    [Fact]
    public void TheTubeGrowsFromNothingAtTheArmsReach()
    {
        var near = WorkReach.Torch(WorkReach.ArmMetres, Nozzle, 0.012);
        var far = WorkReach.Torch(WorkReach.ArmMetres + 1e-6, Nozzle, 0.012);

        Assert.InRange(near.Tube, 0, 0);
        Assert.InRange(far.Tube, 0, 1e-5);
        Assert.Equal(near.Up, far.Up, 1e-4);
        Assert.Equal(1, WorkReach.Torch(2, Nozzle, 0.012).Tube, 0.06);
    }

    [Theory]
    [InlineData(0.3, 2, 0.3, Half)]
    [InlineData(-3, 0.1, -Half, 0.1)]
    [InlineData(2, 1.9, Half, Half - 0.42)]
    [InlineData(-1.2, -2, -(Half - 0.42), -Half)]
    public void OneWorksOnTheNearestWallAndNotOnItsCorner(double x, double z, double wantedX, double wantedZ)
    {
        var (atX, atZ) = WorkReach.Place(x, z, Half);

        Assert.Equal(wantedX, atX, 1e-9);
        Assert.Equal(wantedZ, atZ, 1e-9);
    }

    [Fact]
    public void AWayThatPassesByMeetsNoWall()
    {
        Assert.Null(WorkReach.Ahead((2, 3), (0, -1), Half));
        Assert.Null(WorkReach.Ahead((0, 3), (0, 1), Half));
        Assert.Equal(3 - Half, Assert.NotNull(WorkReach.Ahead((0, 3), (0, -1), Half)), 1e-9);
    }

    [Theory]
    [InlineData(Deed.Kneels)]
    [InlineData(Deed.Lifts)]
    public void NobodyLaysBareHandsOnTheAir(Deed deed)
    {
        var seen = new PersonSeen { Deed = deed, GoesOn = true };

        Assert.Equal(new HandsFor(InHand.Weapon, true, true, false), WorkReach.Hands(seen, 0.9));
        Assert.Equal(new HandsFor(InHand.Tool, false, true, true), WorkReach.Hands(seen, 1.1));
    }

    [Fact]
    public void WhatIsCarriedIsInTheHandsUnlessTheWeaponIsUp()
    {
        var torch = new PersonSeen { Hand = InHand.Torch };

        Assert.Equal(new HandsFor(InHand.Torch, false, true, false), WorkReach.Hands(torch, 5));
        Assert.Equal(InHand.Weapon, WorkReach.Hands(torch with { Ready = true }, 5).Takes);
        Assert.False(WorkReach.Hands(torch with { Aims = true }, 5).PutsWeaponAway);
        Assert.False(WorkReach.Hands(default, 5).PutsWeaponAway);
    }

    // At a step they have what it takes; else nothing, whatever is carried in them otherwise. The weapon is on the back, and not held low.
    [Theory]
    [InlineData(InHand.Weapon)]
    [InlineData(InHand.Torch)]
    [InlineData(InHand.Tool)]
    public void HandsThatAreInSomethingHaveLetGoOfTheWeapon(InHand hand)
    {
        var seen = new PersonSeen { HandsBusy = true, Hand = hand };

        Assert.Equal(new HandsFor(InHand.Weapon, false, true, false), WorkReach.Hands(seen, 0.5));
        Assert.Equal(new HandsFor(InHand.Torch, false, true, true), WorkReach.Hands(seen with { Deed = Deed.Cuts }, 0.5));
    }
}
