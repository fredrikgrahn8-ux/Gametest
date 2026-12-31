using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Xunit.Abstractions;

namespace Gametest.Logic.Tests.Places;

/// <summary>
/// The Car on the small world's own ground. The rules see by the coarse ground and the eye by the fine one, so here both are
/// asked: whoever the rules say is seen shall look seen over the low things, and nobody through a half.
/// </summary>
public class TheCarOnTheGroundTests(ITestOutputHelper output)
{
    // How high the camera is, the usual one and the one over the shoulder, and how high the one looked at is.
    private const int CameraCm = 200;
    private const int OverTheShoulderCm = 165;
    private const int ChestCm = 150;
    private const int TopOfHimCm = 180;

    // The boxes are drawn sunk 100 cm, so that no gap shows under one.
    private const int DeepestCornerCm = 90;

    // A jog, the fastest he goes: 5 m a second in one of a client's 15 turns a second.
    private const int JogStepCm = 34;
    private const int ClientTurnsPerSecond = 15;

    private static readonly bool[] BothWays = [false, true];

    private static readonly FightPlace Car = TheCar.Place;
    private static readonly Ground Land = Ground.SmallWorld;

    // From the middle, in centimetres: one on each side, 50 m out.
    private static readonly (int XCm, int ZCm)[] Starts = [(-4_800, 1_400), (4_800, 1_400)];

    [Fact]
    public void OneIsSeenOverEachLowThing()
    {
        var low = LowThings(Car.Things).ToList();
        Assert.Equal(11, low.Count);
        Assert.Empty(low.SelectMany(NotSeenOver));
    }

    [Fact]
    public void AThingOnAMoundIsFound()
    {
        var mound = Car.Things.Select(t => t.Name == "W1" ? Higher(t, 100) : t);
        var faults = LowThings(mound).SelectMany(NotSeenOver).ToList();
        Assert.Equal(4, faults.Count);
        Assert.All(faults, fault => Assert.StartsWith("W1: ", fault, StringComparison.Ordinal));
    }

    // Each thing 50 cm higher than it is, so that it hides him from some places and not from others.
    [Fact]
    public void TheEyeReckonsAsTheRulesDoButForTheGround()
    {
        foreach (var thing in LowThings(Car.Things).Select(t => Higher(t, 50)))
        {
            var lines = LinesOver(thing).ToList();
            var byTheRules = lines.Select(l => RulesPass(thing, l.Eye, l.Man)).ToList();
            Assert.Contains(true, byTheRules);
            Assert.Contains(false, byTheRules);
            Assert.Equal(byTheRules, lines.Select(l => Passes(Land.CoarseHeightCm, thing, l.Eye, CameraCm, l.Man, ChestCm)));
        }
    }

    [Fact]
    public void TheTwoSpotsSeeEachOtherAndNobodyThroughAHalf()
    {
        Assert.NotNull(Named("M").Solid.On.Crossed(Car.A.XCm, Car.A.ZCm, Car.B.XCm, Car.B.ZCm));
        foreach (var (eye, man) in new[] { (Car.A, Car.B), (Car.B, Car.A) })
        {
            Assert.True(Sightline.Clear(Land, eye.XCm, eye.ZCm, man.XCm, man.ZCm));
            Assert.All(Car.Things, thing => Assert.True(RulesPass(thing, eye, man), thing.Name));
            Assert.All(Car.Things, thing => Assert.True(EyePasses(thing, eye, CameraCm, man, ChestCm), thing.Name));
        }

        AssertHides("K1", At(-500, 900), At(-500, 1_800));
        AssertHides("K2", At(500, -1_000), At(500, -1_900));
    }

    [Fact]
    public void NoCornerHangsInTheAir() =>
        Assert.All(Car.Things, thing => Assert.True(UnderItsMiddleCm(thing) <= DeepestCornerCm, $"{thing.Name}: {UnderItsMiddleCm(thing)} cm"));

    [Fact]
    public void OneCanWalkEverywhere()
    {
        const int stepCm = 100;
        var most = Car.EdgeCm / stepCm;
        var inside =
            from x in Enumerable.Range(-most, (2 * most) + 1)
            from z in Enumerable.Range(-most, (2 * most) + 1)
            where (x * x) + (z * z) <= most * most
            select At(x * stepCm, z * stepCm);

        // From the start to the middle. A line of 50 m in 100 steps: no hole of a metre falls between two of them.
        var ways =
            from start in Starts
            from step in Enumerable.Range(0, 101)
            select At(start.XCm * step / 100, start.ZCm * step / 100);

        Assert.DoesNotContain(inside.Concat(ways), spot => !Land.Passable(spot.XCm, spot.ZCm));
    }

    [Fact]
    public void NoLegOfTheWatchIsBlocked()
    {
        var obstacles = Car.Things.Select(t => t.Solid.On).ToList();
        var faults =
            from leg in Enumerable.Range(0, TheCar.Watch.Corners.Count)
            from back in BothWays
            from step in StepsAlong(leg, back)
            let verdict = StepCheck.Check(
                Land, step.From.XCm, step.From.ZCm, step.To.XCm, step.To.ZCm, 1, ClientTurnsPerSecond, FootSpeeds.WalkCmPerSecond, obstacles)
            where verdict != StepVerdict.Taken
            select $"leg {leg}{(back ? " back" : "")}, {step.From} to {step.To}: {verdict}";
        Assert.Empty(faults);
    }

    [Fact]
    public void TheWatchKeepsWithinTheCar()
    {
        var watch = TheCar.Watch;
        Assert.Equal((Car.XCm, Car.ZCm), (watch.MiddleXCm, watch.MiddleZCm));
        Assert.Equal(8, watch.Corners.Count);
        Assert.All(watch.Corners, corner => Assert.InRange(Math.Sqrt(Square(corner.XCm - Car.XCm) + Square(corner.ZCm - Car.ZCm)), 0, 2_400));

        foreach (var leg in Enumerable.Range(0, watch.Corners.Count))
        {
            var spots = SpotsAlong(leg, everyCm: 1, back: false);
            var (nearestCm, name) = spots.SelectMany(spot => Car.Things.Select(t => (Cm: AwayCm(t.Solid.On, spot), t.Name))).Min();
            var (rise, at) = spots.Select(spot => (Rise: RiseCm(spot), spot)).Max();
            output.WriteLine($"leg {leg}: {spots.Count - 1} cm, nearest {name} at {nearestCm:0} cm, "
                + $"steepest {rise} cm in {Ground.SlopeRunCm} at ({at.XCm - Car.XCm}, {at.ZCm - Car.ZCm})");
            Assert.True(nearestCm >= 100, $"leg {leg}: {name} at {nearestCm:0} cm");
        }
    }

    // One leg from end to end in steps of a jog, the last of them as short as it has to be.
    private static IEnumerable<((int XCm, int ZCm) From, (int XCm, int ZCm) To)> StepsAlong(int leg, bool back)
    {
        var spots = SpotsAlong(leg, JogStepCm, back);
        return spots.Zip(spots.Skip(1));
    }

    private static List<(int XCm, int ZCm)> SpotsAlong(int leg, int everyCm, bool back)
    {
        var watch = TheCar.Watch;
        var (from, to) = (new RoundSpot(leg, 0), new RoundSpot((leg + 1) % watch.Corners.Count, 0));
        if (back)
        {
            (from, to) = (to, from);
        }

        var spots = new List<(int XCm, int ZCm)> { RoundWalk.At(watch, from) };
        for (var spot = from; spot != to;)
        {
            var next = RoundWalk.Step(watch, spot, everyCm, back, stopsAtPosts: false);
            var pastTheEnd = back ? next.Leg != leg : next.Leg == to.Leg;
            spot = pastTheEnd ? to : next;
            spots.Add(RoundWalk.At(watch, spot));
        }

        return spots;
    }

    // The larger of the two rises that the walking rule asks about.
    private static int RiseCm((int XCm, int ZCm) spot)
    {
        var here = Land.HeightCm(spot.XCm, spot.ZCm);
        return Math.Max(
            Math.Abs(Land.HeightCm(spot.XCm + Ground.SlopeRunCm, spot.ZCm) - here),
            Math.Abs(Land.HeightCm(spot.XCm, spot.ZCm + Ground.SlopeRunCm) - here));
    }

    private static double AwayCm(Obstacle box, (int XCm, int ZCm) spot) =>
        Math.Sqrt(Square(spot.XCm - Math.Clamp(spot.XCm, box.MinXCm, box.MaxXCm)) + Square(spot.ZCm - Math.Clamp(spot.ZCm, box.MinZCm, box.MaxZCm)));

    private static double Square(double cm) => cm * cm;

    // A sentence for each way that one who stands at the thing is not seen over it, with the thing's name and the share that is seen.
    // The top of him is asked for from the lower of the two cameras: what it sees, the higher one sees too.
    private IEnumerable<string> NotSeenOver(StandingThing thing)
    {
        var lines = LinesOver(thing).ToList();
        (string What, double Least, Func<((int, int) Eye, (int, int) Man), bool> Seen)[] ways =
        [
            ("by the rules", 1, l => RulesPass(thing, l.Eye, l.Man)),
            ("his chest from the camera", 0.98, l => EyePasses(thing, l.Eye, CameraCm, l.Man, ChestCm)),
            ("his chest from over the shoulder", 0.97, l => EyePasses(thing, l.Eye, OverTheShoulderCm, l.Man, ChestCm)),
            ("the top of him from over the shoulder", 1, l => EyePasses(thing, l.Eye, OverTheShoulderCm, l.Man, TopOfHimCm)),
        ];
        foreach (var (what, least, seen) in ways)
        {
            // Without a line there is no share, and that is a fault too.
            var share = (double)lines.Count(seen) / lines.Count;
            var says = $"{thing.Name}: {what}, seen in {100 * share:0.00} % of {lines.Count} lines";
            output.WriteLine(says);
            if (!(share >= least))
            {
                yield return $"{says}, not {100 * least:0} %";
            }
        }
    }

    // From an eye 8 to 35 m off, all the way round, to one who stands at the thing: at the middle of each side and at each corner,
    // 60 to 150 cm out. Only the lines that cross the thing.
    private static IEnumerable<((int XCm, int ZCm) Eye, (int XCm, int ZCm) Man)> LinesOver(StandingThing thing)
    {
        var box = thing.Solid.On;
        var (midX, midZ) = ((box.MinXCm + box.MaxXCm) / 2, (box.MinZCm + box.MaxZCm) / 2);
        return
            from x in Enumerable.Range(-1, 3)
            from z in Enumerable.Range(-1, 3)
            where (x, z) != (0, 0)
            from outCm in Enumerable.Range(0, 4).Select(n => 60 + (30 * n))
            let each = outCm / Math.Sqrt((x * x) + (z * z))
            let man = (XCm: midX + (x * (box.MaxXCm - midX)) + Whole(x * each), ZCm: midZ + (z * (box.MaxZCm - midZ)) + Whole(z * each))
            from offCm in Enumerable.Range(0, 10).Select(n => 800 + (300 * n))
            from degrees in Enumerable.Range(0, 72).Select(n => 5 * n)
            let turned = Math.SinCos(degrees * Math.PI / 180)
            let eye = (XCm: man.XCm + Whole(offCm * turned.Cos), ZCm: man.ZCm + Whole(offCm * turned.Sin))
            where box.Crossed(eye.XCm, eye.ZCm, man.XCm, man.ZCm) is not null
            select (eye, man);

        static int Whole(double cm) => (int)Math.Round(cm, MidpointRounding.AwayFromZero);
    }

    private static void AssertHides(string half, (int XCm, int ZCm) one, (int XCm, int ZCm) other)
    {
        var thing = Named(half);
        foreach (var (eye, man) in new[] { (one, other), (other, one) })
        {
            Assert.False(RulesPass(thing, eye, man), half);
            Assert.False(EyePasses(thing, eye, CameraCm, man, TopOfHimCm), half);
        }
    }

    private static bool RulesPass(StandingThing thing, (int XCm, int ZCm) eye, (int XCm, int ZCm) man) =>
        Sightline.Passes(Land, eye.XCm, eye.ZCm, man.XCm, man.ZCm, thing.Solid.On, thing.Solid.HeightCm);

    private static bool EyePasses(StandingThing thing, (int, int) eye, int eyeCm, (int, int) man, int manCm) =>
        Passes(Land.HeightCm, thing, eye, eyeCm, man, manCm);

    // Sightline.Passes once more, with the ground and the two heights to choose. Both ends are outside the thing.
    private static bool Passes(
        Func<int, int, int> ground, StandingThing thing, (int XCm, int ZCm) eye, int eyeCm, (int XCm, int ZCm) man, int manCm)
    {
        var on = thing.Solid.On;
        if (on.Crossed(eye.XCm, eye.ZCm, man.XCm, man.ZCm) is not { } across)
        {
            return true;
        }

        double fromCm = ground(eye.XCm, eye.ZCm) + eyeCm;
        double toCm = ground(man.XCm, man.ZCm) + manCm;
        var topCm = ground((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2) + thing.Solid.HeightCm;
        return Math.Min(LineAt(across.Enter), LineAt(across.Leave)) >= topCm;

        double LineAt(double share) => fromCm + ((toCm - fromCm) * share);
    }

    // How far its lowest corner is under the ground at its middle, where its top is measured from.
    private static int UnderItsMiddleCm(StandingThing thing)
    {
        var on = thing.Solid.On;
        return Land.HeightCm((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2)
            - new[] { (on.MinXCm, on.MinZCm), (on.MinXCm, on.MaxZCm), (on.MaxXCm, on.MinZCm), (on.MaxXCm, on.MaxZCm) }
                .Min(corner => Land.HeightCm(corner.Item1, corner.Item2));
    }

    private static IEnumerable<StandingThing> LowThings(IEnumerable<StandingThing> things) => things.Where(t => t.Name is not ("K1" or "K2"));

    private static StandingThing Higher(StandingThing thing, int byCm) =>
        thing with { Solid = thing.Solid with { HeightCm = thing.Solid.HeightCm + byCm } };

    private static StandingThing Named(string name) => Car.Things.Single(t => t.Name == name);

    private static (int XCm, int ZCm) At(int xCm, int zCm) => (Car.XCm + xCm, Car.ZCm + zCm);
}
