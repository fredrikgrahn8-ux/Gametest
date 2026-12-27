using Gametest.Logic.Places;

namespace Gametest.Logic.Tests.Places;

/// <summary>
/// What a good place for a fight is, a method for each rule: empty when the rule holds, otherwise a sentence for each fault.
/// All of it is on level ground, and a distance to a thing is to its nearest side.
/// </summary>
public static class PlaceRules
{
    // As high as low cover is: one who stands behind it is seen over it, and it covers the legs.
    private const int LowestCoverCm = 100;
    private const int HighestCoverCm = 130;

    // Over the one, a thing may hide one who sees over it himself; from the other on it hides everybody.
    private const int SeenOverCm = 140;
    private const int HidesAllCm = 220;

    private const int AtHandCm = 600;
    private const int GridCm = 300;
    private const int BesideCm = 60;

    /// <summary>Every rule, by its name.</summary>
    public static IReadOnlyDictionary<string, Func<FightPlace, IReadOnlyList<string>>> All { get; } =
        new Dictionary<string, Func<FightPlace, IReadOnlyList<string>>>
        {
            [nameof(SpotsApart)] = SpotsApart,
            [nameof(NoHalfHeights)] = NoHalfHeights,
            [nameof(SomethingSolidInTheMiddle)] = SomethingSolidInTheMiddle,
            [nameof(ThinAtHand)] = ThinAtHand,
            [nameof(NothingHighBetween)] = NothingHighBetween,
            [nameof(WhoSeesIsSeen)] = WhoSeesIsSeen,
            [nameof(NothingSolidAtHand)] = NothingSolidAtHand,
            [nameof(OpenGroundToCross)] = OpenGroundToCross,
            [nameof(ThinOutermost)] = ThinOutermost,
            [nameof(NothingOverlaps)] = NothingOverlaps,
        };

    /// <summary>The two spots are 20 to 30 m apart, and each sees the other.</summary>
    public static IReadOnlyList<string> SpotsApart(FightPlace place)
    {
        var apartCm = Length(place.B.XCm - place.A.XCm, place.B.ZCm - place.A.ZCm);
        var hides = Hides(place, place.A, place.B) ?? Hides(place, place.B, place.A);
        return
        [
            .. Fault(apartCm is < 2_000 or > 3_000, $"A and B are {apartCm:0} cm apart, not 2000 to 3000"),
            .. Fault(hides is not null, $"{hides?.Name}, {hides?.Solid.HeightCm} cm high, hides one of A and B from the other"),
        ];
    }

    /// <summary>Nothing is so high that it hides one and not the other.</summary>
    public static IReadOnlyList<string> NoHalfHeights(FightPlace place) =>
    [
        .. place.Things.Where(t => t.Solid.HeightCm is > SeenOverCm and < HidesAllCm)
            .Select(t => $"{t.Name} is {t.Solid.HeightCm} cm high, between {SeenOverCm} and {HidesAllCm}"),
    ];

    /// <summary>Something low, solid and at least 60 cm wide stands 10 to 15 m from both spots, no more than 4 m nearer the one.</summary>
    public static IReadOnlyList<string> SomethingSolidInTheMiddle(FightPlace place)
    {
        var solid = place.Things.Where(t => t.Cover == Cover.Solid)
            .Select(t => (Thing: t, FromA: From(place.A, t), FromB: From(place.B, t), Wide: Math.Min(WideFrom(place.A, t), WideFrom(place.B, t))))
            .ToList();
        return solid.Any(s => IsLow(s.Thing) && s.Wide >= 60 && s.FromA is >= 1_000 and <= 1_500 && s.FromB is >= 1_000 and <= 1_500
                && Math.Abs(s.FromA - s.FromB) <= 400)
            ? []
            :
            [
                "Nothing low and solid stands in the middle",
                .. solid.Select(s =>
                    $"{s.Thing.Name} is {s.Thing.Solid.HeightCm} cm high, {s.Wide:0} cm wide, {s.FromA:0} and {s.FromB:0} cm from A and B"),
            ];
    }

    /// <summary>Each spot has something low and thin within 6 m.</summary>
    public static IReadOnlyList<string> ThinAtHand(FightPlace place) =>
    [
        .. Spots(place).Where(s => !AtHand(place, s.At).Any()).Select(s => $"{s.Name} has nothing thin and low within {AtHandCm} cm"),
    ];

    /// <summary>Nothing that one cannot see over stands on the line between the spots.</summary>
    public static IReadOnlyList<string> NothingHighBetween(FightPlace place) =>
    [
        .. place.Things
            .Where(t => t.Solid.HeightCm > SeenOverCm && t.Solid.On.Crossed(place.A.XCm, place.A.ZCm, place.B.XCm, place.B.ZCm) is not null)
            .Select(t => $"{t.Name} is {t.Solid.HeightCm} cm high and stands between A and B"),
    ];

    /// <summary>
    /// Whoever sees is seen: from the two spots, from a grid over the whole place and from right beside each thing, nobody
    /// sees one who does not see back.
    /// </summary>
    public static IReadOnlyList<string> WhoSeesIsSeen(FightPlace place)
    {
        List<(int XCm, int ZCm)> spots =
        [
            place.A, place.B,
            .. Grid(place).Concat(place.Things.SelectMany(Beside))
                .Where(s => !place.Things.Any(t => t.Solid.On.Contains(s.XCm, s.ZCm))),
        ];
        var unfair = new List<(StandingThing Hides, (int, int) Sees, (int, int) Unseen)>();
        for (var i = 0; i < spots.Count; i++)
        {
            for (var j = i + 1; j < spots.Count; j++)
            {
                var (there, back) = (Hides(place, spots[i], spots[j]), Hides(place, spots[j], spots[i]));
                if (there is null && back is not null)
                {
                    unfair.Add((back, spots[i], spots[j]));
                }
                else if (there is not null && back is null)
                {
                    unfair.Add((there, spots[j], spots[i]));
                }
            }
        }

        return
        [
            .. unfair.GroupBy(u => u.Hides).Select(g =>
                $"{g.Key.Name}, {g.Key.Solid.HeightCm} cm high, hides one who sees over it {g.Count()} times, as at {g.First().Sees} from {g.First().Unseen}"),
        ];
    }

    /// <summary>Nothing solid stands nearer than 10 m to a spot.</summary>
    public static IReadOnlyList<string> NothingSolidAtHand(FightPlace place) =>
    [
        .. from spot in Spots(place)
           from thing in place.Things
           where thing.Cover == Cover.Solid && From(spot.At, thing) < 1_000
           select $"{thing.Name} is {From(spot.At, thing):0} cm from {spot.Name}, nearer than 1000",
    ];

    /// <summary>From the thin thing at hand to the nearest solid one there are at least 6 m to cross.</summary>
    public static IReadOnlyList<string> OpenGroundToCross(FightPlace place) =>
    [
        .. from spot in Spots(place)
           from thin in AtHand(place, spot.At)
           from solid in place.Things
           where solid.Cover == Cover.Solid && Between(thin, solid) < 600
           select $"{solid.Name} is {Between(thin, solid):0} cm from {thin.Name}, nearer than 600",
    ];

    /// <summary>
    /// No solid thing's middle is more than 17 m out, and in each quarter a thin one's is more than 20 m out: behind the best
    /// spot is always somebody's ground.
    /// </summary>
    public static IReadOnlyList<string> ThinOutermost(FightPlace place)
    {
        var things = place.Things.Select(t => (Thing: t, At: FromTheMiddle(place, t))).ToList();
        (int X, int Z)[] quarters = [(1, 1), (1, -1), (-1, 1), (-1, -1)];
        return
        [
            .. things.Where(o => o.Thing.Cover == Cover.Solid && Length(o.At.X, o.At.Z) > 1_700)
                .Select(o => $"{o.Thing.Name} is solid and {Length(o.At.X, o.At.Z):0} cm out, further than 1700"),
            .. quarters
                .Where(q => !things.Any(o => o.Thing.Cover == Cover.Thin && Math.Sign(o.At.X) == q.X && Math.Sign(o.At.Z) == q.Z
                    && Length(o.At.X, o.At.Z) > 2_000))
                .Select(q => $"Nothing thin is more than 2000 cm out toward {(q.X > 0 ? "+x" : "-x")} and {(q.Z > 0 ? "+z" : "-z")}"),
        ];
    }

    /// <summary>Two bodies can pass between any two things, and all of them stand inside the edge.</summary>
    public static IReadOnlyList<string> NothingOverlaps(FightPlace place) =>
    [
        .. from one in place.Things.Index()
           from other in place.Things.Skip(one.Index + 1)
           where Between(one.Item, other) < 120
           select $"{one.Item.Name} and {other.Name} are {Between(one.Item, other):0} cm apart, less than 120",
        .. place.Things.Where(t => Reaches(place, t) > place.EdgeCm)
            .Select(t => $"{t.Name} reaches {Reaches(place, t):0} cm out, past the edge at {place.EdgeCm}"),
    ];

    private static IEnumerable<string> Fault(bool isOne, string says) => isOne ? [says] : [];

    private static (string Name, (int XCm, int ZCm) At)[] Spots(FightPlace place) => [("A", place.A), ("B", place.B)];

    private static bool IsLow(StandingThing thing) => thing.Solid.HeightCm is >= LowestCoverCm and <= HighestCoverCm;

    private static IEnumerable<StandingThing> AtHand(FightPlace place, (int, int) spot) =>
        place.Things.Where(t => t.Cover == Cover.Thin && IsLow(t) && From(spot, t) <= AtHandCm);

    // The first thing that hides the one at a spot from the eye at another, by the rules' own sight; null when none does.
    private static StandingThing? Hides(FightPlace place, (int XCm, int ZCm) eye, (int XCm, int ZCm) target)
    {
        foreach (var thing in place.Things)
        {
            if (!Sightline.Passes(null, eye.XCm, eye.ZCm, target.XCm, target.ZCm, thing.Solid.On, thing.Solid.HeightCm))
            {
                return thing;
            }
        }

        return null;
    }

    private static IEnumerable<(int XCm, int ZCm)> Grid(FightPlace place) =>
        from x in Steps(-place.EdgeCm, place.EdgeCm, GridCm)
        from z in Steps(-place.EdgeCm, place.EdgeCm, GridCm)
        where Length(x, z) <= place.EdgeCm
        select (place.XCm + x, place.ZCm + z);

    // All the way round, as far from the sides as a body stands and as close together.
    private static IEnumerable<(int XCm, int ZCm)> Beside(StandingThing thing)
    {
        var on = thing.Solid.On;
        var (minX, minZ, maxX, maxZ) = (on.MinXCm - BesideCm, on.MinZCm - BesideCm, on.MaxXCm + BesideCm, on.MaxZCm + BesideCm);
        return Steps(minX, maxX, BesideCm).SelectMany(x => new[] { (x, minZ), (x, maxZ) })
            .Concat(Steps(minZ, maxZ, BesideCm).SelectMany(z => new[] { (minX, z), (maxX, z) }))
            .Distinct();
    }

    // Both ends, whether or not the last step is a whole one.
    private static IEnumerable<int> Steps(int from, int to, int step) =>
        Enumerable.Range(0, (to - from + step - 1) / step).Select(n => from + (n * step)).Append(to);

    private static double From((int XCm, int ZCm) spot, StandingThing thing) =>
        Between(new Obstacle(spot.XCm, spot.ZCm, spot.XCm, spot.ZCm), thing.Solid.On);

    private static double Between(StandingThing one, StandingThing other) => Between(one.Solid.On, other.Solid.On);

    // From side to side; 0 when they touch or lie over each other.
    private static double Between(Obstacle one, Obstacle other) => Length(
        Math.Max(0, Math.Max(one.MinXCm - other.MaxXCm, other.MinXCm - one.MaxXCm)),
        Math.Max(0, Math.Max(one.MinZCm - other.MaxZCm, other.MinZCm - one.MaxZCm)));

    // How wide it looks: both its sides, as they lie across the line from the spot to its middle.
    private static double WideFrom((int XCm, int ZCm) spot, StandingThing thing)
    {
        var on = thing.Solid.On;
        var (x, z) = (((on.MinXCm + on.MaxXCm) / 2.0) - spot.XCm, ((on.MinZCm + on.MaxZCm) / 2.0) - spot.ZCm);
        return (((on.MaxXCm - on.MinXCm) * Math.Abs(z)) + ((on.MaxZCm - on.MinZCm) * Math.Abs(x))) / Length(x, z);
    }

    private static (double X, double Z) FromTheMiddle(FightPlace place, StandingThing thing)
    {
        var on = thing.Solid.On;
        return (((on.MinXCm + on.MaxXCm) / 2.0) - place.XCm, ((on.MinZCm + on.MaxZCm) / 2.0) - place.ZCm);
    }

    // How far out its furthest corner is.
    private static double Reaches(FightPlace place, StandingThing thing)
    {
        var on = thing.Solid.On;
        return Length(
            Math.Max(Math.Abs(on.MinXCm - place.XCm), Math.Abs(on.MaxXCm - place.XCm)),
            Math.Max(Math.Abs(on.MinZCm - place.ZCm), Math.Abs(on.MaxZCm - place.ZCm)));
    }

    private static double Length(double x, double z) => Math.Sqrt((x * x) + (z * z));
}
