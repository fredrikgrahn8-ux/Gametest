using System.Globalization;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Xunit.Abstractions;
using Fight = Gametest.Rules.Tests.Fights.KnownWatchFightsTests.Fight;

namespace Gametest.Rules.Tests.Fights;

/// <summary>
/// Seven more fights, all but one with an end that was reckoned before they were fought, for the one who keeps watch when he gets behind something and comes
/// round who stays there: by the game's own figures (<c>cluster/fight.json</c>), in the cell of <see cref="KnownWatchFightsTests"/>, with him at forty places
/// spread over his round and a seed to each. What each came to is written in the test's output, also when it holds.
/// </summary>
public class KnownSpotsFightsTests(ITestOutputHelper output)
{
    private const int Fights = 40;

    // What the player does in each turn of a fight, by how many turns it has stood there.
    private delegate void Acts(Fight fight, int turns);

    // The upper limit was reckoned for a player who stands anywhere. Here it comes in from outside and stops there, where the outer things cover him from it
    // oftener: for that way in the same reckoning says 28 itself. So a small change of harm or aim can make this red with nothing wrong. Whoever sees it red
    // asks for a ruling, and turns no figure of the game for it.
    [Fact]
    public void HeTakesCoverInAGoodPartOfTheFights()
    {
        var fights = InTheOpen(Fights, Each(18));
        var took = fights.Count(f => f.Took);
        Assert.True(took is >= 8 and <= 28, Says(fights));
    }

    // He stands at a spot and for his long burst, and else he is on his way. Of all his turns in the forty fights, from when he begins to fight; in one
    // fight alone it may be fewer.
    [Fact]
    public void HeMovesForMostOfTheFights()
    {
        var fights = InTheOpen(Fights, Each(18));
        var (moves, turns) = (fights.Sum(f => f.Moves), fights.Sum(f => f.Fought));
        var least = fights.MinBy(f => f.Moves / (double)f.Fought)!;
        var says = string.Create(
            CultureInfo.InvariantCulture,
            $"he moves in {moves} of {turns} turns, {100.0 * moves / turns:0} %; in the fight in which he moves least in {least.Moves} of {least.Fought}; {Says(fights)}");
        output.WriteLine(says);
        Assert.True(fights.All(f => f.Fought > 0) && fights.Any(f => f.Took) && moves * 2 >= turns, says);
    }

    [Fact]
    public void WhoWalksRoundHimLosesNoTime()
    {
        var (with, without) = (InTheOpen(Fights, WalksRound(Each(18))), InTheOpen(Fights, WalksRound(Each(18)), hasSpots: false));
        Assert.True(with.Any(f => f.Took) && with.Count(f => f.IsWon) >= 38 && Middle(with) <= Middle(without) + 4, $"{Says(with)}; without spots {Says(without)}");
    }

    // Only the fights in which he takes cover both when one stands where one is and when one walks round him.
    [Fact]
    public void ToWalkRoundHimPays()
    {
        const int fights = 120;
        var (stands, walks) = (InTheOpen(fights, Each(24)), InTheOpen(fights, WalksRound(Each(24))));
        var both = Enumerable.Range(0, fights).Where(i => stands[i].Took && walks[i].Took).ToList();
        List<Ended> stood = [.. both.Select(i => stands[i])], walked = [.. both.Select(i => walks[i])];
        var says = both.Count == 0 ? "he takes cover in none" : $"in {both.Count} he takes cover both times; who stands: {Says(stood)}; who walks round him: {Says(walked)}";
        output.WriteLine(says);
        Assert.True(both.Count > 0 && walked.Count(f => f.IsWon) >= stood.Count(f => f.IsWon), says);
    }

    [Fact]
    public void WhoStandsStillWaitsALittle()
    {
        var (with, without) = (InTheOpen(Fights, Each(18)), InTheOpen(Fights, Each(18), hasSpots: false));
        Assert.True(with.Any(f => f.Took) && with.Count(f => f.IsWon) >= 30 && Middle(with) <= Middle(without) + 6, $"{Says(with)}; without spots {Says(without)}");
    }

    // From where one begins, in the west and outside what he keeps, while he walks the two legs on that side.
    [Fact]
    public void ShotFromOutsideHeGetsBehindSomething()
    {
        var start = Preset.Parse(ClientProject.RepoFile("cluster", "presets", "fight-alone.json")).PlaceFor(0);
        var acts = Each(18);
        List<Ended> fights = [];
        for (var i = 0; i < Fights; i++)
        {
            var fight = new Fight(i, ShareOfLegs(3, 4, i), _ => start);
            fights.Add(ToTheEnd(fight, acts));
        }

        var says = $"{Says(fights)}; at {string.Join(", ", fights.SelectMany(f => f.Spots).CountBy(s => s).Select(s => $"{s.Key} {s.Value}"))}";
        output.WriteLine(says);
        Assert.True(fights.Count(f => f.Took) >= 30, says);
    }

    // At the west side of the brake shoe, and does nothing at all. The seconds are from when he begins to fight.
    [Fact]
    public void NobodyStandsStillBehindTheShoeInPeace()
    {
        var shoe = new State(TheCar.Watch.MiddleXCm - 120, TheCar.Watch.MiddleZCm, 0);
        var (falls, comes, late) = (new List<double>(), new List<double>(), new List<string>());
        var still = 0;
        for (var i = 0; i < Fights; i++)
        {
            var fight = new Fight(i, i / (double)Fights, _ => shoe);
            var leg = -1;
            while (!fight.YouFell && fight.Turns < 3_000)
            {
                fight.Run();
                leg = leg < 0 && Began(fight) is not null ? RoundWalk.Nearest(TheCar.Watch, fight.Him.XCm, fight.Him.ZCm).Leg : leg;
            }

            still += fight.YouFell ? 0 : 1;
            var began = Began(fight) ?? fight.Turn;
            falls.Add((fight.Turn - began) / 10.0);
            double? first = fight.Said.Where(s => s.Said.Did == WatchDid.ComesRound).Select(s => (double?)(s.Turn - began) / 10.0).FirstOrDefault();
            if (leg is 0 or 7)
            {
                comes.Add(first ?? double.PositiveInfinity);
                if (first is not <= 30)
                {
                    late.Add(string.Create(CultureInfo.InvariantCulture, $"fight {i}, on leg {leg}: {first:0.0}, and it falls after {falls[^1]:0.0}"));
                }
            }
        }

        var says = string.Create(
            CultureInfo.InvariantCulture,
            $"falls in {Fights - still} of {Fights}, after {falls.Min():0.0} to {falls.Max():0.0} s, the middle one {falls.Order().ElementAt(Fights / 2):0.0}; of {comes.Count} that he begins on leg 0 or 7 he sets out after {comes.Min():0.0} to {comes.Max():0.0} s{string.Concat(late.Select(l => $"; {l}"))}");
        output.WriteLine(says);
        Assert.True(still == 0 && falls.Max() <= 110 && comes.Count > 0 && late.Count == 0, says);

        static uint? Began(Fight fight) => fight.Said.Where(s => s.Said.Did == WatchDid.Fights).Select(s => (uint?)s.Turn).FirstOrDefault();
    }

    // The quick one each time that so many turns have gone.
    private static Acts Each(int every) => (fight, turns) =>
    {
        if (turns % every == 0)
        {
            fight.Presses(FightAbility.ControlledBurst);
        }
    };

    // And while anything covers him, round him.
    private static Acts WalksRound(Acts acts) => (fight, turns) =>
    {
        acts(fight, turns);
        if (fight.HeIsCovered)
        {
            fight.GoesRoundHim();
        }
    };

    // The player goes in to 18 m from him in the open, and has him marked from then.
    private List<Ended> InTheOpen(int count, Acts acts, bool hasSpots = true)
    {
        List<Ended> fights = [];
        for (var i = 0; i < count; i++)
        {
            fights.Add(ToTheEnd(new Fight(i, i / (double)count, Fight.Outside, hasSpots), acts, goesIn: true));
        }

        output.WriteLine($"{(hasSpots ? "" : "without spots: ")}{Says(fights)}");
        return fights;
    }

    private static Ended ToTheEnd(Fight fight, Acts acts, bool goesIn = false)
    {
        var (stands, moves, fought) = (-1, 0, 0);
        while (!fight.HeFell && !fight.YouFell && fight.Turns < 3_000)
        {
            stands += stands >= 0 || !goesIn || fight.GoesIn() ? 1 : 0;
            if (stands >= 0)
            {
                fight.Marks();
                acts(fight, stands);
            }

            var was = fight.Him;
            fight.Run();
            if (fight.Said.Any(s => s.Said.Did == WatchDid.Fights))
            {
                fought++;
                moves += Cell.DistanceCm(was, fight.Him) > 0 ? 1 : 0;
            }
        }

        return new(
            fight.HeFell, fight.YouFell, (fight.Turn - fight.FirstShot) / 10.0, fight.Left,
            [.. fight.Said.Where(s => s.Said.Did == WatchDid.TakesCover).Select(s => s.Said.At!)], fight.Said.Count(s => s.Said.Did == WatchDid.ComesRound), moves, fought);
    }

    // Where he is on his round in one of the fights when they are spread over two legs in a row.
    private static double ShareOfLegs(int first, int second, int number)
    {
        var corners = TheCar.Watch.Corners;
        var legs = corners.Select((c, i) => (double)Cell.DistanceCm(new(c.XCm, c.ZCm, 0), new(corners[(i + 1) % corners.Count].XCm, corners[(i + 1) % corners.Count].ZCm, 0))).ToArray();
        return (legs[..first].Sum() + ((legs[first] + legs[second]) * number / Fights)) / legs.Sum();
    }

    // Of an even number the later of the two in the middle.
    private static double Middle(List<Ended> fights) => fights.Select(f => f.Seconds).Order().ElementAt(fights.Count / 2);

    private static string Says(List<Ended> fights) => string.Create(
        CultureInfo.InvariantCulture,
        $"of {fights.Count} the player wins {fights.Count(f => f.IsWon)}; {fights.Min(f => f.Seconds):0.0} to {fights.Max(f => f.Seconds):0.0} s, the middle one {Middle(fights):0.0}, with {fights.Select(f => f.IsWon ? f.Left : 0).Order().ElementAt(fights.Count / 2):0} of 360 left; he takes cover in {fights.Count(f => f.Took)}, {fights.Sum(f => f.Spots.Count)} times, and comes round {fights.Sum(f => f.ComesRound)} times");

    private sealed record Ended(bool HeFalls, bool YouFall, double Seconds, double Left, IReadOnlyList<string> Spots, int ComesRound, int Moves, int Fought)
    {
        // Where both fall nobody has won.
        public bool IsWon => this is { HeFalls: true, YouFall: false };

        public bool Took => Spots.Count > 0;
    }
}
