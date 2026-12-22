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
    private static readonly double[] PlateBolts = [-690, 0, 690];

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
                var outer = Rectangle(-width, width, BaseHigh + gap - 4, Seam - gap);
                var hole = Rectangle(-HoleHalf, HoleHalf, HoleLow, HoleHigh);
                plates.Add(Band(face.On(outer, 0), face.On(hole, 0), face.On(hole, -Thick), face.On(outer, -Thick)));
            }
            else
            {
                plates.Add(Plate(face, -Thick, 0, 0, Rectangle(-width, width, BaseHigh + gap - 4, Seam - gap)));
            }

            if (!worked && half > 500)
            {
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
        ribs.AddRange(Legs.Select(l =>
        {
            var way = new Vec(l.X, 0, l.Z).Unit();
            return Bar(way * 1340 + Up * CasingTop, way * (Post * Math.Sqrt(2)) + Up * CasingTop, Up, 70, 70);
        }));
        // The floor that keeps the dust out: two leaves that the vessel's hopper goes down between, and that close when it is lifted. And across the middle, on either
        // side of the hopper, a wall between the two sides that are worked from.
        const double wall = Flat - Thick + 4;
        var floor = Side.Level(default, East);
        var inside = new List<Mesh>();
        foreach (var hand in new[] { -1, 1 })
        {
            (double U, double V)[] leaf = [(-wall, hand < 0 ? 9 : -9), (wall, hand < 0 ? 9 : -9), (wall, FlatHalf * hand), (FlatHalf, wall * hand), (-FlatHalf, wall * hand), (-wall, FlatHalf * hand)];
            // One goes in under the other, so that nothing falls through between them.
            var under = hand > 0 ? 9 : 0;
            inside.Add(Plate(floor, BaseHigh + 6 - under, BaseHigh + 14 - under, 0, hand > 0 ? leaf : [.. leaf.Reverse()]));
            // To the north the vessel needs room to be turned out.
            var clear = hand > 0 ? TurnedOut + 22 : 24;
            double Beside(double up) => 190 + (up - 600) * 740 / 1020 + clear;
            (double U, double V)[] half = [(-hand * (wall + 3), 1500), (-hand * Beside(1500), 1500), (-hand * Beside(BaseHigh - 1), BaseHigh - 1), (-hand * (wall + 3), BaseHigh - 1)];
            inside.Add(Plate(Side.Facing(default, East), -6, 6, 0, hand < 0 ? half : [.. half.Reverse()]));
        }

        yield return new("casing's inside", CarbineShapes.Join(inside), ThingTreatment.PaintedInside);
        yield return new("casing", CarbineShapes.Join(plates), ThingTreatment.PaintedCasing);
        yield return new("shoulder", Shoulder(), ThingTreatment.PaintedCasing);
        yield return new("casing ribs", CarbineShapes.Join(ribs), ThingTreatment.PaintedFrame);
        yield return new("casing bolts", CarbineShapes.Join(bolts), ThingTreatment.DarkSteel);

        void Row(Side face, double up) => bolts.AddRange(PlateBolts.Select(u => Rivet(face, u, up, 19, 14)));
    }

    private static Mesh Flange(double low, double high, double proud) => Band(
        Plan(Flat + proud, FlatHalf + 0.41 * proud, high), Plan(Flat + proud, FlatHalf + 0.41 * proud, low), Plan(Flat - 14, FlatHalf - 6, (low + high) / 2));

    /// <summary>The plates that lean in to the vessel. They leave room for it to be turned out, which its own skirt covers.</summary>
    private static Mesh Shoulder() => Band(
        Plan(Flat, FlatHalf, CasingTop), Plan(1076, 610, ShoulderTop), Plan(Flat - 24, FlatHalf - 10, CasingTop));

    /// <summary>The casing's plan at a height.</summary>
    private static Vec[] Plan(double flat, double half, double up) =>
        [new(flat, up, half), new(half, up, flat), new(-half, up, flat), new(-flat, up, half), new(-flat, up, -half), new(-half, up, -flat), new(half, up, -flat), new(flat, up, -half)];
}
