using System.Globalization;
using Gametest.Logic.Fights.Opponent;
using Xunit.Abstractions;

namespace Gametest.Logic.Tests.Fights.Opponent;

/// <summary>Where he runs when he has been driven out, asked at all of his spots and from each leg that he can have come from.</summary>
public partial class OpponentCoverTests(ITestOutputHelper output)
{
    private const int HalfLeft = 4_500;

    // At N1, and the other has come round to the north of it, where his leg is too: straight home would be towards that one.
    [Fact]
    public void DrivenOutHeRunsToTheEndOfTheLegThatIsAwayFromTheOther()
    {
        var watch = At("N1", new(1, 600), Other(700, -400));
        var it = Other(1_300, 2_200);

        // It goes round by the east, where he can see it, and he has it in the open from there on.
        watch.Next(Other(700, -400));
        watch.Next(Other(2_000, 900));
        Assert.All(watch.Go(9, it), d => Assert.Equal(OpponentGoes.Stands, d.Goes));
        for (var i = 0; i < 25; i++)
        {
            var isOff = CmFromTheRound((watch.Self.XCm, watch.Self.ZCm)) > 5;
            var does = watch.Next(it);
            Assert.Equal((i, isOff ? Round.Corners[2] : null, false), (i, does.To, does.Back));
            Assert.InRange(Math.Abs(Turned(does.HeadingCentiDegrees - watch.WayTo(it))), HalfLeft, 18_000);
        }

        Assert.Equal((null, 2), (watch.Memory.Cover.Leg, watch.Memory.Spot.Leg));
    }

    // At W1 by the third leg, and the other has come round by the north: both ends of that leg lie on its side. The next leg is reached from there too, and
    // it is the one that he goes to and fro on afterwards.
    [Fact]
    public void DrivenOutHeMayLeaveByAnotherLegThanHeCameBy()
    {
        var spot = Covers.Spots.Single(s => s.Name == "W1");
        Assert.Equal([3, 4], spot.Legs);
        var it = Other(-1_800, 1_500);
        var watch = At("W1", new(3, 900), Other(300, 100));

        // It goes round by the north, where he can see it.
        watch.Next(Other(300, 100));
        watch.Next(Other(-1_000, 1_500));
        watch.Until(() => watch.Memory.Cover.DrivenOutIn is not null, it);
        Assert.Equal((4, false), (watch.Memory.Cover.Leg, watch.Memory.Cover.RunsBack));
        var goes = watch.Until(() => watch.Memory.Cover.DrivenOutIn is null, it);
        Assert.All(goes.SkipLast(1), d => Assert.Equal((Round.Corners[5], false), (d.To, d.Back)));
        watch.Until(() => watch.Memory.Cover.Leg is null, it);
        watch.Next(it);
        Assert.Equal((4, 4), (watch.Memory.Spot.Leg, watch.Memory.Fight!.Leg));
    }

    // The other jogs round him, either way and at 12 to 18 m, from where the thing is between them: a second after it is that no longer, as late as he
    // sees, he is driven out. In how many of these ways he comes to have that one before him, within 45 degrees, at any time before he is on his round or
    // the time is over: the other jogs on round the spot meanwhile.
    [Fact]
    public void InHowManyWaysHeRunsAtTheOneWhoDroveHimOut()
    {
        const int Late = 12;
        var (all, atIt) = (0, new Dictionary<string, int>());
        foreach (var spot in Covers.Spots)
        {
            foreach (var leg in spot.Legs)
            {
                var (asked, at, nearest) = (0, 0, 0.0);
                foreach (var cm in Enumerable.Range(12, 7).Select(m => m * 100))
                {
                    foreach (var way in new[] { -1, 1 })
                    {
                        var opens = Enumerable.Range(0, 200).First(t => Covers.Of(On(t).XCm, On(t).ZCm, spot.XCm, spot.ZCm) == Gametest.Logic.Places.Covered.Open);
                        var (to, towards) = To(spot, leg, On(opens + OpponentCover.OpenTurns));
                        Assert.Contains(towards, spot.Legs);
                        var (runs, isAt, he) = (Away((spot.XCm, spot.ZCm), to), false, (spot.XCm, spot.ZCm));
                        var began = Away(he, On(opens + OpponentCover.OpenTurns + Late));
                        for (var i = 0; i < Ours.Cover!.DrivenOutTurns && i * 50 < runs && CmFromLeg(he, towards) > OpponentCover.ThereCm; i++)
                        {
                            var it = On(opens + OpponentCover.OpenTurns + Late + i);
                            isAt |= Math.Abs(Turned(Way(to.XCm - spot.XCm, to.ZCm - spot.ZCm) - Way(it.XCm - he.XCm, it.ZCm - he.ZCm))) < HalfLeft;
                            var gone = Math.Min(1, (i + 1) * 50 / runs);
                            he = (spot.XCm + (int)((to.XCm - spot.XCm) * gone), spot.ZCm + (int)((to.ZCm - spot.ZCm) * gone));
                            nearest = Math.Max(nearest, began - Away(he, it));
                        }

                        asked++;
                        at += isAt ? 1 : 0;

                        // So many turns from behind the middle of the thing.
                        (int XCm, int ZCm) On(int turns)
                        {
                            var thing = Gametest.Logic.Places.TheCar.Place.Things.Single(t => t.Name == spot.Name).Solid.On;
                            var angle = Math.Atan2(((thing.MinZCm + thing.MaxZCm) / 2.0) - spot.ZCm, ((thing.MinXCm + thing.MaxXCm) / 2.0) - spot.XCm) + (way * turns * 50.0 / cm);
                            return (spot.XCm + (int)Math.Round(cm * Math.Cos(angle)), spot.ZCm + (int)Math.Round(cm * Math.Sin(angle)));
                        }
                    }
                }

                output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{spot.Name}/{leg}: {at} of {asked}, nearer by {nearest / 100:0.0} m"));
                all += asked;
                _ = at > 0 && atIt.TryAdd($"{spot.Name}/{leg}", at);
            }
        }

        output.WriteLine($"all: {atIt.Values.Sum()} of {all}");
        Assert.Equal(22 * 14, all);
        Assert.Empty(atIt);
    }

    private static double CmFromLeg((int XCm, int ZCm) place, int leg) => Away(place, RoundWalk.At(Round, RoundWalk.NearestOn(Round, leg, place.XCm, place.ZCm)));

    // Where he says that he goes, and by which leg, in the turn in which he is driven out, when he has last seen the other there.
    private static ((int XCm, int ZCm) Place, int Leg) To(CoverSpot spot, int leg, (int XCm, int ZCm) sees)
    {
        var it = Other(sees.XCm - Round.MiddleXCm, sees.ZCm - Round.MiddleZCm);
        var memory = OpponentMemory.Begins(Start - 20) with
        {
            AskedIn = Start - 1,
            Fight = new(He, Start - 20) { SeenIn = Start - 1, SeenAt = sees },
            Cover = new() { Spot = spot, Leg = leg, ThereSince = Start - 11, OpenSince = Start - 10 },
        };
        var self = new OpponentSelf(spot.XCm, spot.ZCm, Way(sees.XCm - spot.XCm, sees.ZCm - spot.ZCm), IsDown: false, OnlyWalks: false, LockPercent: 0, Marked: 0);
        var (does, now) = OpponentMind.Next(new(Start, self, IsHit: false, [it]), memory, Round, Ours, Covers);
        Assert.Equal(Start, now.Cover.DrivenOutIn);
        return (Assert.NotNull(does.To), Assert.NotNull(now.Cover.Leg));
    }
}
