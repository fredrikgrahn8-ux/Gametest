using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Fights;

// What cover takes of a shot, round by round, and where it strikes. The figures are the file's, and the things the fallen car's; places are in centimetres from its middle.
public class StruckTests
{
    private const int Me = 1;
    private const int Him = 2;

    private static readonly FightFigures Figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));
    private static readonly SolidWorld Car = SolidWorld.Of(silo: false, outpost: false, car: true);

    [Theory]
    [InlineData(ShotsShown.Rounds, 0, 1, 2, 3)]
    [InlineData(ShotsShown.MostRounds, 0, 4, 6, 9)]
    public void SoManyRoundsStrikeIt(int rounds, int open, int thin, int solid, int hidden) =>
        Assert.Equal([open, thin, solid, hidden], Enum.GetValues<Covered>().Select(by => Taken(rounds, by).Length));

    [Fact]
    public void TheLastOneGetsThereIfAnyDoes()
    {
        foreach (var rounds in new[] { ShotsShown.Rounds, ShotsShown.MostRounds })
        {
            Assert.Equal([false, false, false, true], Enum.GetValues<Covered>().Select(by => Taken(rounds, by).Contains(rounds - 1)));
        }

        // And with nine they are spread.
        Assert.Equal([1, 3, 5, 7], Taken(ShotsShown.MostRounds, Covered.Thin));
        var solid = Taken(ShotsShown.MostRounds, Covered.Solid);
        Assert.InRange(solid.Zip(solid.Skip(1)).Max(p => p.Second - p.First), 1, 2);

        // The first of them, of those that are not fired yet.
        Assert.Equal(1, Struck.First(ShotsShown.MostRounds, Covered.Thin, Figures));
        Assert.Equal(3, Struck.First(ShotsShown.MostRounds, Covered.Thin, Figures, (ShotsShown.RoundMs * 2) + 1));
        Assert.Null(Struck.First(ShotsShown.MostRounds, Covered.Thin, Figures, (ShotsShown.RoundMs * 7) + 1));
        Assert.Null(Struck.First(ShotsShown.MostRounds, Covered.Open, Figures));
    }

    [Fact]
    public void ItStrikesTheThingAndNotTheAir()
    {
        // The brake shoe, 1.25 m high, from 18 m. The line is higher than that where the shoe begins, and no round goes through the air over it.
        var (at, stood) = From((-1_700, 0), (100, 0), muzzle: 1.42, chest: 1.31);
        Assert.Equal((Covered.Solid, "M"), (stood.By, NameOf(stood)));
        Assert.Equal((-60, 1.20), (Math.Round(at.X), Math.Round(at.Height, 6)));

        // Half of the car: at its face too, and as high as the line is there.
        (at, stood) = From((-1_600, 1_400), (100, 1_400), muzzle: 1.42, chest: 1.31);
        Assert.Equal((Covered.Hidden, "K1"), (stood.By, NameOf(stood)));
        Assert.Equal(-900, Math.Round(at.X));
        Assert.Equal(1.42 - (0.11 * at.Share), at.Height, 6);
        Assert.InRange(at.Height, 1.32, 1.41);

        // One who aims down at it strikes it lower.
        (at, _) = From((-1_700, 0), (100, 0), muzzle: 1.0, chest: 0.6);
        Assert.InRange(at.Height, 0.6, 0.7);
    }

    // Round the corner of the hull each is told how the other was covered. The line between the two meets it; the one between muzzle and chest may pass beside it. It strikes the hull all the same, at the nearest place on it.
    [Fact]
    public void ItStrikesTheCornerAlsoWhereTheRoundWouldPassIt()
    {
        var hull = Thing("K1");
        Assert.Equal((hull.MinXCm, hull.MinZCm + 30.0), Struck.On(hull, hull.MinXCm - 12, hull.MinZCm + 30));
        Assert.Equal((hull.MaxXCm, (double)hull.MaxZCm), Struck.On(hull, hull.MaxXCm + 40, hull.MaxZCm + 1));
        Assert.Equal((hull.MinXCm + 5.0, hull.MinZCm + 6.0), Struck.On(hull, hull.MinXCm + 5, hull.MinZCm + 6));
    }

    [Fact]
    public void WhatTheGroundTakesEndsAtTheGround()
    {
        // Two who have a rise between them, and nothing that stands.
        var level = SolidWorld.Of(silo: false, outpost: false);
        var (from, to, stood) = Enumerable.Range(-60, 120)
            .Select(i => (From: (i * 2_500, 0), To: ((i * 2_500) + 9_000, 0)))
            .Select(p => (p.From, p.To, Stood: level.Stands(Ground.SmallWorld, p.From, p.To, Figures.Reach)))
            .First(p => p.Stood.By == Covered.Hidden);
        Assert.Equal(Stood.Ground, stood.Thing);
        Assert.Equal(stood, Struck.By(level, Ground.SmallWorld, from, to, Covered.Hidden, isOwnPress: false, Figures.Reach));

        // All of them end where it begins, and none of them on a thing: so nothing sparks and nothing is heard.
        Assert.Equal(ShotsShown.Rounds, Taken(ShotsShown.Rounds, stood.By).Length);
        var (share, height) = Struck.At(stood, null, 0, from, to, (from.Item1, 0, 11.4), (to.Item1, 0, 9.4));
        Assert.Equal(stood.At, share, 6);
        Assert.Equal(11.4 - (2 * share), height, 6);
    }

    [Fact]
    public void WhatTheServerSaysTookItIsShown()
    {
        // As this window has the two there is nothing between them: he is beside the shoe.
        var (from, to) = (In(-1_700, 230), In(100, 230));
        Assert.Equal(Covered.Open, Car.Stands(null, from, to, Figures.Reach).By);
        var shots = new ShotsShown();
        shots.Take(Told(Shot(Him, 3, FightHeft.Graze, Covered.Solid)), Me, 1_000);
        var shot = Assert.Single(shots.Now(1_000));
        Assert.Equal(Covered.Solid, shot.By);
        var stood = By(from, to, shot);
        Assert.Equal((Covered.Solid, "M"), (stood.By, NameOf(stood)));
        Assert.Equal(2, Taken(ShotsShown.Rounds, stood.By).Length);
        Assert.InRange(stood.At, 0.8, 1);

        // The other way round too: told open, and the window would say that all is taken.
        (from, to) = (In(-1_600, 1_400), In(100, 1_400));
        Assert.Equal(Covered.Open, By(from, to, shot with { By = Covered.Open }).By);

        // What is thin is not struck where the server says solid, nor the other way round.
        (from, to) = (In(-3_000, 60), In(-1_150, 60));
        Assert.Equal("W1", NameOf(By(from, to, shot with { By = Covered.Thin })));
        Assert.Equal(Stood.Nothing, By(from, to, shot with { By = Covered.Solid }));
        Assert.Equal(Stood.Nothing, By(In(-1_700, 0), In(100, 0), shot with { By = Covered.Thin }));

        // And where nothing of the kind is near the line, or near him, no round is drawn to end in the air.
        Assert.Equal(Stood.Nothing, By(In(-1_700, 700), In(-400, 700), shot with { By = Covered.Thin }));
        Assert.Equal(Stood.Nothing, By(In(-1_700, 0), In(1_000, 0), shot with { By = Covered.Solid }));
    }

    [Fact]
    public void AnOwnQuickOneIsShownAtThePress()
    {
        // Before any answer: by the window's own rule.
        var shots = new ShotsShown();
        shots.Own(new PressShown(1, FightAbility.ControlledBurst, true, FightRefusal.None), Me, Him, 1_000);
        var pressed = Assert.Single(shots.Now(1_000));
        Assert.Null(pressed.By);
        Assert.True(ShotsShown.IsOwnPress(pressed, Me));
        var (from, to) = (In(-1_700, 0), In(100, 0));
        Assert.Equal((Covered.Solid, "M"), (By(from, to, pressed).By, NameOf(By(from, to, pressed))));

        // The answer adds what the server says took it, and the heft when the last round lands; and it starts nothing over.
        shots.Take(Told(Shot(Me, Him, FightHeft.Graze, Covered.Thin)), Me, 1_060);
        Assert.Equal(pressed with { By = Covered.Thin }, Assert.Single(shots.Now(1_060)));
        var landed = shots.Now(1_000 + ShotsShown.LandsMs);
        Assert.Equal([(true, null), (false, FightHeft.Graze)], landed.Select(s => (s.Fires, s.Heft)));

        // One of whose harm nobody has said that it was taken says nothing of the cover, and the window's own answer stands.
        shots.Own(new PressShown(2, FightAbility.ControlledBurst, true, FightRefusal.None), Me, Him, 3_000);
        shots.Take(Told(Shot(Me, Him, FightHeft.None, Covered.Open)), Me, 3_060);
        Assert.Null(Assert.Single(shots.Now(3_060)).By);

        // Told before it is shown to go, all of that is there from the first.
        shots.Take(Told(Shot(Me, Him, FightHeft.None, Covered.Hidden) with { Ago = 1 }), Me, 5_000);
        shots.Own(new PressShown(3, FightAbility.ControlledBurst, true, FightRefusal.None), Me, Him, 5_010);
        Assert.Equal(Covered.Hidden, Assert.Single(shots.Now(5_010)).By);
    }

    // Of anybody else's, and of an own heavy one, no part is taken before the server has said so: it ends where one is hidden, as before there was cover, and nothing is struck.
    [Fact]
    public void WhatNobodyHasSaidIsDrawnAsBefore()
    {
        var shot = new ShotSeenNow(Him, 3, 0, true, null, 1);
        Assert.Equal(Stood.Nothing, By(In(-1_700, 0), In(100, 0), shot));
        var hidden = By(In(-1_600, 1_400), In(100, 1_400), shot);
        Assert.Equal((Covered.Hidden, Stood.None), (hidden.By, hidden.Thing));
        Assert.Equal(700 / 1_700.0, hidden.At, 6);
        Assert.False(ShotsShown.IsOwnPress(shot, Me));
        Assert.False(ShotsShown.IsOwnPress(shot with { Shooter = Me, Ability = FightAbility.CoveringFire }, Me));

        // Also outside of what is known of the ground, where nobody may ask about it.
        const int beyond = 40_000_000;
        Assert.Equal(Stood.Nothing, Struck.By(Car, Ground.SmallWorld, (beyond, 0), (beyond + 1_000, 0), null, isOwnPress: true, Figures.Reach));
        Assert.Equal(Stood.Nothing, Struck.By(Car, Ground.SmallWorld, (beyond, 0), (beyond + 1_000, 0), null, isOwnPress: false, Figures.Reach));
    }

    // Wiring: the picture and the ear ask the one rule, and both what the server told before what the window finds.
    [Fact]
    public void TheMatchAsksTheOneRuleForBoth()
    {
        var (fight, sound, view) = (ClientProject.RepoFile("client", "Match.Fight.cs"), ClientProject.RepoFile("client", "Match.Sound.cs"), ClientProject.RepoFile("client", "ShotView.cs"));
        Assert.Contains("Struck.By(SolidsHere, Ground.SmallWorld, from, to, shot.By, ShotsShown.IsOwnPress(shot, OwnId), fight!.Figures.Reach)", fight, StringComparison.Ordinal);
        Assert.Contains("Struck.Takes(round, ShotsShown.RoundsOf(shot.Ability), taken.Stood.By, fight!.Figures)", fight, StringComparison.Ordinal);
        Assert.Contains("fightHeard.Things = new StruckThings(fight.Figures, StruckNow);", fight, StringComparison.Ordinal);
        Assert.Contains("TakesOf(shot) is not { Stood.Thing: >= 0 } taken", sound, StringComparison.Ordinal);
        Assert.Contains("way is { Strikes: true, To: { } struckAt } && since >= ShotsShown.FlightMs", view, StringComparison.Ordinal);
        Assert.Contains("StrikeThing(struckAt, struckAt.DirectionTo(from)", view, StringComparison.Ordinal);
        Assert.DoesNotContain("StopsAt", fight, StringComparison.Ordinal);
    }

    private static int[] Taken(int rounds, Covered by) => [.. Enumerable.Range(0, rounds).Where(r => Struck.Takes(r, rounds, by, Figures))];

    private static Stood By((int XCm, int ZCm) from, (int XCm, int ZCm) to, ShotSeenNow shot) =>
        Struck.By(Car, null, from, to, shot.By, ShotsShown.IsOwnPress(shot, Me), Figures.Reach);

    // An own shot on level ground, with the muzzle 60 cm before the shooter and these heights in metres: where it strikes, in centimetres from the car's middle.
    private static ((double Share, double X, double Height) At, Stood Stood) From((int X, int Z) shooter, (int X, int Z) target, double muzzle, double chest)
    {
        var (from, to) = (In(shooter.X, shooter.Z), In(target.X, target.Z));
        var stood = By(from, to, new ShotSeenNow(Me, Him, 0, true, null, 1));
        var solid = Car.Hiding[stood.Thing];
        var (share, height) = Struck.At(stood, solid.On, solid.HeightCm / 100.0, from, to, (from.XCm + 60, from.ZCm, muzzle), (to.XCm, to.ZCm, chest));
        return ((share, from.XCm + 60 + (share * (to.XCm - from.XCm - 60)) - TheCar.Place.XCm, height), stood);
    }

    private static (int XCm, int ZCm) In(int x, int z) => (TheCar.Place.XCm + x, TheCar.Place.ZCm + z);

    private static Obstacle Thing(string name) => TheCar.Place.Things.Single(t => t.Name == name).Solid.On;

    private static string NameOf(Stood stood) => TheCar.Place.Things.Single(t => t.Solid == Car.Hiding[stood.Thing]).Name;

    private static ToldShot Shot(int shooter, int target, FightHeft heft, Covered by) => new(shooter, target, (byte)FightAbility.ControlledBurst, (byte)heft, 0, (byte)by);

    private static ShotsTold Told(ToldShot shot) => new(nextTurn += 10, [shot]);

    private static uint nextTurn = 100;
}
