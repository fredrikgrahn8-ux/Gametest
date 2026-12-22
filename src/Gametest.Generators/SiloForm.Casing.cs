using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>The casing: two tiers of plates with eight sides, their ribs and bolts, and the shoulder up to the vessel.</content>
public static partial class SiloForm
{
    // The casing's plan is a square with its corners cut: the four flat sides' distance from the middle and half width.
    private const double Flat = 1140;
    private const double FlatHalf = 780;
    private const double Thick = 20;

    // The lower tier is worked on. Over the upper one a shoulder leans in to the vessel.
    private const double Seam = 2350;
    private const double CasingTop = 3130;
    private const double ShoulderTop = 3262;

    // Where the bolts are along the broad plates.
    private static readonly double[] PlateBolts = [-690, -230, 230, 690];

    /// <summary>The eight sides, each with half its width, and whether it is one of the two that are worked on.</summary>
    private static IEnumerable<(Side Face, double Half, bool Worked)> CasingSides()
    {
        foreach (var way in Around)
        {
            var side = Facing(way);
            yield return (side.Moved(0, 0, Flat), FlatHalf, Worked.Contains(way));
            var aslant = (side.Out + side.Right).Unit();
            yield return (Facing(aslant).Moved(0, 0, (Flat + FlatHalf) / Math.Sqrt(2)), (Flat - FlatHalf) / Math.Sqrt(2), false);
        }
    }

    private static IEnumerable<ThingPart> Casing()
    {
        var plates = new List<Mesh>();
        var ribs = new List<Mesh>();
        var bolts = new List<Mesh>();
        foreach (var (face, half, worked) in CasingSides())
        {
            // The seams of the narrow sides are a hair wider, so that no two plates' ends are in one plane.
            var gap = half > 500 ? 5 : 7;
            var width = half - gap;
            plates.Add(Plate(face, -Thick, 0, 0, Rectangle(-width, width, Seam + gap, CasingTop - gap)));
            if (half > 500)
            {
                // Those on the narrow sides would be behind the posts.
                Row(face, Seam + 80);
                Row(face, CasingTop - 80);
            }

            if (worked)
            {
                // Round the hole behind the front of armour.
                Vec[] On((double U, double V)[] points, double @out) => [.. points.Select(p => face.At(p.U, p.V, @out))];
                var outer = CutRectangle(-width, width, BaseHigh + gap - 4, Seam - gap, 2);
                var hole = CutRectangle(-HoleHalf, HoleHalf, HoleLow, HoleHigh, 50);
                plates.Add(Band(On(outer, 0), On(hole, 0), On(hole, -Thick), On(outer, -Thick)));
            }
            else
            {
                plates.Add(Plate(face, -Thick, 0, 0, Rectangle(-width, width, BaseHigh + gap - 4, Seam - gap)));
            }

            if (!worked && half > 500)
            {
                Row(face, BaseHigh + 80);
                Row(face, Seam - 80);
            }

            // Upright stiffeners on the broad plates.
            if (half > 500)
            {
                foreach (var u in new[] { -0.36 * half, 0.36 * half })
                {
                    ribs.Add(Plate(face, -4, 46, 0, Rectangle(u - 7, u + 7, Seam + 150, CasingTop - 150)));
                    if (!worked)
                    {
                        ribs.Add(Plate(face, -4, 46, 0, Rectangle(u - 7, u + 7, BaseHigh + 150, Seam - 150)));
                    }
                }
            }

            // An angle bar over the seam at the side's right end.
            var corner = face.At(half, 0);
            var (from, to) = (corner + Up * (BaseHigh - 10), corner + Up * CasingTop);
            var outwards = new Vec(corner.X, 0, corner.Z).Unit();
            ribs.Add(Bar(from, to, outwards, 78, 34));
        }

        // The flanges where the tiers meet and under the shoulder.
        ribs.AddRange([Flange(Seam - 22, Seam + 22, 58), Flange(CasingTop - 22, CasingTop + 22, 58)]);
        // What the casing stands on, from beam to beam, and what ties it to the posts.
        ribs.AddRange(Worked.Select(w => Bar(w * 1096 + North * -(BeamIn + 20) + Up * 834, w * 1096 + North * (BeamIn + 20) + Up * 834, Up, 110, 128)));
        ribs.AddRange(Legs.SelectMany(l => new[] { Seam, CasingTop }.Select(up =>
        {
            var way = new Vec(l.X, 0, l.Z).Unit();
            return Bar(way * 1340 + Up * up, way * (Post * Math.Sqrt(2)) + Up * up, Up, 70, 70);
        })));
        yield return new("casing", Join(plates), ThingTreatment.PaintedCasing);
        yield return new("shoulder", Shoulder(), ThingTreatment.PaintedCasing);
        yield return new("casing ribs", Join(ribs), ThingTreatment.PaintedFrame);
        yield return new("casing bolts", Join(bolts), ThingTreatment.DarkSteel);

        void Row(Side face, double up) => bolts.AddRange(PlateBolts.Select(u => Bolt(face, u, up, 17, 13)));
    }

    private static Mesh Flange(double low, double high, double proud) => Band(
        Plan(Flat + proud, FlatHalf + 0.41 * proud, high), Plan(Flat + proud, FlatHalf + 0.41 * proud, low),
        Plan(Flat - 10, FlatHalf - 4, low), Plan(Flat - 10, FlatHalf - 4, high));

    /// <summary>The plates that lean in to the vessel. They leave room for it to be turned out, which its own skirt covers.</summary>
    private static Mesh Shoulder() => Band(
        Plan(Flat, FlatHalf, CasingTop), Plan(1076, 610, ShoulderTop), Plan(1076 - 24, 610 - 10, ShoulderTop - 6), Plan(Flat - 24, FlatHalf - 10, CasingTop));

    /// <summary>The casing's plan at a height.</summary>
    private static Vec[] Plan(double flat, double half, double up) =>
        [new(flat, up, half), new(half, up, flat), new(-half, up, flat), new(-flat, up, half), new(-flat, up, -half), new(-half, up, -flat), new(half, up, -flat), new(flat, up, -half)];
}
