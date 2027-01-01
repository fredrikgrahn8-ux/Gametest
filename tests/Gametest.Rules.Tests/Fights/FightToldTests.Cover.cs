using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// What took of a shot is told with it: how the one it was fired at was covered against the one who fired, in the turn it was fired, as the
// server it was fired on found it. It is told to whoever is told both of them, and of harm that somebody has yet to take it is not told
// before it is taken. Behind the car's plates one is thinly covered, behind its brake shoe well, and behind its halves one is hidden.
public partial class FightToldTests
{
    private const byte Thin = (byte)Covered.Thin;
    private const byte Solid = (byte)Covered.Solid;
    private const byte Hidden = (byte)Covered.Hidden;

    [Theory]
    [InlineData("in the open", 0, 0)]
    [InlineData("W1", -120, Thin)]
    [InlineData("M", -120, Solid)]
    public void WhatTookItIsToldToBothAndToWhoSeesThem(string where, int east, byte by)
    {
        // In the open that is 2.5 m from the plate.
        var two = where == "in the open" ? By(Middle("W1"), -250, 0) : By(Middle(where), east, 0);
        var cell = AtTheCar(By(Middle("M"), 1_800, 0), two, By(two, 100, -900));
        var turn = Locks(cell, 0);
        Shoots(cell, ++turn);
        var shot = new ToldShot(One, Two, Burst, Hit, 0, by);
        Assert.Equal([(One, turn, shot), (Two, turn, shot), (Three, turn, shot)], Told(cell));
    }

    // Two walk behind half of the car, each on his side of it, and the third stands where he sees both.
    [Fact]
    public void AtOneWhoIsHiddenTheTargetIsToldNothing()
    {
        var half = Middle("K1");
        var cell = AtTheCar(By(half, -1_000, 1_000), By(half, 1_000, 1_000), By(half, 0, -1_000));
        var turn = Locks(cell, 0);
        cell.Update(One, new PlayerState(1, By(half, -1_000, 0)));
        cell.Update(Two, new PlayerState(1, By(half, 1_000, 0)));
        turn = Run(cell, turn + 1, Seen);

        Shoots(cell, ++turn);
        var shot = new ToldShot(One, Two, Burst, None, 0, Hidden);
        Assert.Equal([(One, turn, shot), (Three, turn, shot)], Told(cell));
        Assert.Equal([Two], Heard(cell, turn).Select(h => h.PlayerId));
    }

    [Fact]
    public void AShotFromAnotherServerSaysOnlyWhatThereIs()
    {
        var shot = new FightShot(9, 1, 10, Two, 310, Burst, Hit);
        Assert.All(new[] { 0, Thin, Solid, Hidden }, by => Assert.True((shot with { By = (byte)by }).IsValid()));
        Assert.All(new byte[] { 4, byte.MaxValue }, by => Assert.False((shot with { By = by }).IsValid()));
    }

    // Half of the car hides the one who is hit from him.
    [Fact]
    public void WhoIsNotToldTheTargetIsNotToldItsCover()
    {
        var shoe = Middle("M");
        var cell = AtTheCar(By(shoe, 1_800, 0), By(shoe, -120, 0), By(shoe, -500, 2_600));
        var turn = Locks(cell, 0);
        Shoots(cell, ++turn);
        var shot = new ToldShot(One, Two, Burst, Hit, 0, Solid);
        Assert.Equal([(One, turn, shot), (Two, turn, shot), (Three, turn, new ToldShot(One, 0, Burst, None, 0))], Told(cell));
    }

    // Half of the car hides the one who fires from him.
    [Fact]
    public void WhoIsNotToldTheShooterIsNotToldItEither()
    {
        var shoe = Middle("M");
        var cell = AtTheCar(By(shoe, 1_800, 0), By(shoe, -120, 0), By(shoe, -1_800, 2_400));
        var turn = Locks(cell, 0);
        Shoots(cell, ++turn);
        var shot = new ToldShot(One, Two, Burst, Hit, 0, Solid);
        Assert.Equal([(One, turn, shot), (Two, turn, shot), (Three, turn, new ToldShot(0, Two, Burst, Hit, 0))], Told(cell));
    }

    // Those in the west see one fire over the line at one who stands behind the plate or the shoe, and so do those in the east.
    [Theory]
    [InlineData("E1", Thin, West)]
    [InlineData("E1", Thin, East)]
    [InlineData("M", Solid, West)]
    [InlineData("M", Solid, East)]
    public void AcrossTheLineItIsToldAlike(string thing, byte by, int first)
    {
        var world = AcrossTheCar(thing);
        world.Order = [first, 3 - first];
        world[West].Press(One, Burst, 1, world.Turn + 1);
        world.Run(10);
        var fired = Assert.Single(world.Told).Shot;
        Assert.Equal((Two, by == Thin ? 217 : 78), (fired.At, fired.HarmTenths));
        Assert.Equal(
            [(One, One, Two, Hit, by), (Two, One, Two, Hit, by), (Three, One, Two, Hit, by), (Four, One, Two, Hit, by)],
            world.SeenBy.OrderBy(s => s.Player).Select(s => (s.Player, s.Shot.Shooter, s.Shot.Target, s.Shot.Heft, s.Shot.By)));
        Assert.Empty(world.HeardBy);
    }

    // The two walk behind half of the car, each on his side of it and on his server, and one on each server stands where he sees both. From either side, whichever server goes first.
    [Theory]
    [InlineData(West, West)]
    [InlineData(West, East)]
    [InlineData(East, West)]
    [InlineData(East, East)]
    public void WhatIsHiddenIsToldAlikeOnBothSides(int shootersSide, int first)
    {
        var half = Middle("K1");
        var world = new TwoServers(Ours, () => new Cell { Fight = World(Ours), Car = true }) { AllAreNear = true, Order = [first, 3 - first] };
        world[shootersSide].Join(One, By(half, -1_000, 1_000), "abc");
        world[3 - shootersSide].Join(Two, By(half, 1_000, 1_000), "abc");
        world[West].Join(Three, By(half, 0, -1_000), "abc");
        world[East].Join(Four, By(half, 80, -1_000), "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[shootersSide].Mark(One, world.Turn, Two));
        world.Run(10);
        world[shootersSide].Update(One, new PlayerState(1, By(half, -1_000, 0)));
        world[3 - shootersSide].Update(Two, new PlayerState(1, By(half, 1_000, 0)));
        world.Run(5);

        world[shootersSide].Press(One, Burst, 1, world.Turn + 1);
        world.Run(8);
        Assert.Equal(0, Assert.Single(world.Told).Shot.HarmTenths);
        Assert.Equal(
            [(One, One, Two, None, Hidden), (Three, One, Two, None, Hidden), (Four, One, Two, None, Hidden)],
            world.SeenBy.OrderBy(s => s.Player).Select(s => (s.Player, s.Shot.Shooter, s.Shot.Target, s.Shot.Heft, s.Shot.By)));
        Assert.Equal([Two], world.HeardBy.Select(h => h.Player));
    }

    // The word of the target's server comes a turn after the shot, or never. Until then no other neighbour is told what took of it either.
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public void WhatTheOtherServerHasNotSaidIsNotToldEarly(bool comes, byte ago)
    {
        var shoe = Middle("M");
        var cell = AtTheCar(By(shoe, -1_800, 0));
        cell.NeighboursNear = _ => new HashSet<int> { 2, 3 };
        var turn = 0u;
        while (turn < Seen + FullOnStill)
        {
            Shows(++turn);
            cell.Mark(One, turn - 1);
            Run(cell, turn);
        }

        var fired = turn + 1;
        Shows(fired);
        Shoots(cell, fired);
        var shot = new FightShot(One, 1, fired, Two, 78, Burst, Hit, Solid);
        Assert.Equal([shot], cell.ShotsFor(2));
        Assert.Equal([shot with { HarmTenths = 0, Heft = None, By = 0 }], cell.ShotsFor(3));

        List<(int PlayerId, uint Turn, ToldShot Shot)> told = [.. Told(cell)];
        Assert.Empty(told);
        for (turn = fired + 1; turn <= fired + 6; turn++)
        {
            Shows(turn);
            if (comes)
            {
                cell.TakeShots([shot with { HarmTenths = 0 }], turn);
            }

            Run(cell, turn);
            told.AddRange(Told(cell));
        }

        Assert.Equal([(One, fired + ago, new ToldShot(One, Two, Burst, comes ? Hit : None, ago, comes ? Solid : (byte)0))], told);

        void Shows(uint now) => cell.SetShadows(2, [new Other(Two, By(shoe, 120, 0), Suit: 100)], now);
    }

    // The copy of the one who fired is a turn old or more. Where it stands says nothing: from there the target may stand in the open, or be hidden.
    [Theory]
    [InlineData(900, 0)]
    [InlineData(-500, 2_600)]
    [InlineData(-1_800, 0)]
    public void TheHarmIsReckonedOnce(int east, int north)
    {
        var shoe = Middle("M");
        var cell = AtTheCar(By(shoe, 0, -900), By(shoe, 120, 0));
        cell.NeighboursNear = _ => new HashSet<int> { 2 };
        Run(cell, 1, Seen);
        var turn = (uint)Seen + 1;
        cell.SetShadows(2, [new Other(9, By(shoe, east, north))], turn);
        var shot = new FightShot(9, 1, turn - 1, Two, 78, Burst, Hit, Solid);
        cell.TakeShots([shot], turn);
        Run(cell, turn);

        Assert.Equal([shot], cell.ShotsFelt());
        Assert.Equal(1_000 - 78, cell.FighterOf(Two)!.SuitTenths);
        Assert.Equal([shot with { HarmTenths = 0 }], cell.ShotsFor(2));
        Assert.All(Told(cell), t => Assert.Equal((Two, t.Shot.Shooter == 0 ? (byte)0 : Solid), (t.Shot.Target, t.Shot.By)));
        Assert.Contains(Told(cell), t => t.PlayerId == Two);
    }

    // It came to one who lay there already, or was gone. What took of a shot is told with what the shot did.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OfHarmThatNobodyTookNothingIsToldOfTheCoverEither(bool isHere)
    {
        var shoe = Middle("M");
        var cell = AtTheCar(By(shoe, 0, -900), By(shoe, 120, 0));
        cell.NeighboursNear = _ => new HashSet<int> { 2 };
        Run(cell, 1, Seen);
        var turn = (uint)Seen;
        var at = isHere ? Two : 77;
        var (nine, other) = (new Other(9, By(shoe, -900, -900)), new Other(77, By(shoe, 900, -900)));
        cell.SetShadows(2, [nine, other], ++turn);
        cell.TakeShots([new FightShot(9, 1, turn - 1, Two, 1_300, Burst, Hit)], turn);
        Run(cell, turn);
        cell.SetShadows(2, [nine, other], ++turn);
        var shot = new FightShot(9, 2, turn - 1, at, 78, Burst, Hit, Solid);
        cell.TakeShots([shot], turn);
        Run(cell, turn);

        Assert.Contains((One, turn, new ToldShot(9, at, Burst, None, 1)), Told(cell));
        Assert.All(Told(cell), t => Assert.Equal((None, 0), (t.Shot.Heft, t.Shot.By)));
        Assert.All(cell.ShotsFor(2).Where(s => s.Number == 2), s => Assert.Equal((None, 0), (s.Heft, s.By)));
    }

    // He who fired it, or he who stands beside one of the two, goes over the line while it is told: he is told it once, and all of it: both of
    // them, what it did and what took of it. That holds too when the messages between the servers are late.
    [Theory]
    [InlineData(One, 1)]
    [InlineData(One, 2)]
    [InlineData(Three, 0)]
    [InlineData(Three, 1)]
    [InlineData(Three, 2)]
    [InlineData(Four, 0)]
    [InlineData(Four, 1)]
    public void WhoIsHandedOverIsToldWhatTookItToo(int who, int turnsAfter)
    {
        foreach (var isLate in (bool[])[false, true])
        {
            var world = AcrossTheCar("M");
            world.IsLate = _ => isLate;
            var fired = world.Turn + 1;
            world[West].Press(One, Burst, 1, fired);
            world.Goes = id => id == who && world.Turn == fired + turnsAfter && world.HandOvers.Count == 0;
            world.Run(12);
            Assert.Single(world.HandOvers);
            var told = Assert.Single(world.SeenBy, s => s.Player == who);
            Assert.Equal((isLate, One, Two, Hit, Solid), (isLate, told.Shot.Shooter, told.Shot.Target, told.Shot.Heft, told.Shot.By));
        }
    }

    // With what took of it a shot is one byte longer than it was.
    [Fact]
    public void AShotIsSixNumbersOnTheWire()
    {
        ToldShot[] shots = [new(65_535, 65_534, Burst, (byte)FightHeft.Bite, 2, Solid), new(One, Two, Heavy, None, 0, Hidden)];
        var bytes = Codec.Encode(new ShotsTold(900, shots));
        Assert.Equal(shots, Assert.IsType<ShotsTold>(Codec.Decode(bytes)).Shots);
        Assert.Equal((3 + 3 + 3 + 1) + 1, Codec.Encode(new ShotsTold(900, [shots[0]])).Length - Codec.Encode(new ShotsTold(900, [])).Length);
    }

    private static Cell AtTheCar(params State[] places) => Place(new Cell { Fight = World(Ours), Car = true }, places);

    // Player 1 has a full lock on player 2, across the border: he stands 18 m west of a thing, and the other close behind it. Player 3 stands by the one and player 4 by the other,
    // and each of them sees both.
    private static TwoServers AcrossTheCar(string thing)
    {
        var world = new TwoServers(Ours, () => new Cell { Fight = World(Ours), Car = true }) { AllAreNear = true };
        var (one, two) = (By(Middle(thing), -1_800, 0), By(Middle(thing), 120, 0));
        world[West].Join(One, one, "abc");
        world[West].Join(Three, By(one, 0, -800), "abc");
        world[East].Join(Two, two, "abc");
        world[East].Join(Four, By(two, 0, -900), "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn, Two));
        world.Run(FullOnStill);
        return world;
    }
}
