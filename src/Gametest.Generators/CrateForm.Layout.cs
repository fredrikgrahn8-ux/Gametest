using Gametest.Logic.Things;
using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>Where everything on a crate is, in millimetres, worked out from its recipe.</content>
public static partial class CrateForm
{
    /// <summary>The crate's measures: its length is the longer of the recipe's width and depth, and the breadth the other.</summary>
    private sealed class Layout
    {
        /// <summary>How deep a pocket is from the end of the crate: the fingers' room behind the grip.</summary>
        public const double PocketDepth = 66;

        /// <summary>How far in the grip's middle is, and how thick it is.</summary>
        public const double GripIn = 16;

        /// <summary>Half the grip's thickness.</summary>
        public const double GripRadius = 12;

        /// <summary>How high all but the corners is over the ground.</summary>
        public const double Clear = 9;

        /// <summary>How far the walls lie inside the box's sides, which only the corner pieces reach.</summary>
        public const double WallIn = 5;

        /// <summary>How far in the floor of a long side's recess is.</summary>
        public const double Sunk = 16;

        /// <summary>The corners, each by its side along the crate and across it.</summary>
        public static readonly (int X, int Z)[] CornerSigns = [(1, 1), (-1, 1), (-1, -1), (1, -1)];

        // Half a hand with a glove.
        private const double HandHalf = 78;

        private readonly Vec along;
        private readonly Vec across;

        public Layout(CrateRecipe recipe)
        {
            ArgumentNullException.ThrowIfNull(recipe);
            var turned = recipe.DepthMm > recipe.WidthMm;
            along = turned ? new Vec(0, 0, -1) : new Vec(1, 0, 0);
            across = along.Cross(Up);
            HalfLength = Math.Max(recipe.WidthMm, recipe.DepthMm) / 2.0;
            HalfBreadth = Math.Min(recipe.WidthMm, recipe.DepthMm) / 2.0;
            Height = recipe.HeightMm;
            Heavy = recipe.WallMm >= HeavyWallMm;
            // As stout as the wall says, as far as a small crate has room for it beside the hand's pocket.
            Edge = Math.Min(15 + 0.8 * recipe.WallMm, Math.Min(0.16 * HalfBreadth * 2, 0.19 * Height));
            Fitting = 1.42 * Edge + 2;
            LidDeep = Math.Min(26 + 0.3 * recipe.WallMm, 0.2 * Height);
        }

        public double HalfLength { get; }

        public double HalfBreadth { get; }

        public double Height { get; }

        public bool Heavy { get; }

        /// <summary>How stout the crate is: the walls' rims and rounded corners go by it.</summary>
        public double Edge { get; }

        /// <summary>How big a corner piece is.</summary>
        public double Fitting { get; }

        /// <summary>How deep the lid is: a shallow cap.</summary>
        public double LidDeep { get; }

        /// <summary>Where the lid begins.</summary>
        public double Seam => Height - LidDeep;

        /// <summary>How wide the rim is round the recess in a long side.</summary>
        public double Rim => 0.75 * Edge;

        /// <summary>How much is cut off the crate's upright corners.</summary>
        public double Cut => 0.5 * Edge;

        /// <summary>Half the pocket's hole: a hand, or what a narrow crate has.</summary>
        public double HoleHalf => Math.Min(HandHalf, HalfBreadth - Fitting - 5);

        public double HoleHigh => Seam - 9;

        public double HoleLow => Math.Max(HoleHigh - 96, Clear + Rim + 3);

        /// <summary>The grip lies high in its pocket, so that the hand comes in under it.</summary>
        public double GripUp => HoleHigh - GripRadius - 7;

        /// <summary>Whether it is so long that one latch cannot hold the lid down.</summary>
        public bool Long => HalfLength >= 330;

        /// <summary>Half a latch's width.</summary>
        public double LatchHalf => Math.Min(52, HalfLength - Fitting - 14);

        /// <summary>Where the latches are along either long side: in its middle, and on a long crate two.</summary>
        public double[] Latches => Long ? [-0.52 * HalfLength, 0.52 * HalfLength] : [0];

        /// <summary>Where the ribs are along a recess: evenly, one for each hand's breadth or so, and none on a heavy crate.</summary>
        public double[] Ribs
        {
            get
            {
                var half = HalfLength - Cut - 7 - Rim;
                var count = Heavy ? 0 : Math.Clamp((int)Math.Round(2 * half / 115) - 1, 1, Long ? 2 : 3);
                return [.. Enumerable.Range(1, count).Select(i => -half + 2 * half * i / (count + 1))];
            }
        }

        /// <summary>Where a heavy crate's uprights are, on either side of the middle.</summary>
        public double UprightAt => 0.24 * HalfLength;

        /// <summary>The ground under the crate, seen from above.</summary>
        public Side Ground => new(default, along, across * -1);

        /// <summary>The long sides: the front with the latches, and the back.</summary>
        public Side[] Fronts => [Side.Facing(across * HalfBreadth, across), Side.Facing(across * -HalfBreadth, across * -1)];

        /// <summary>The two ends.</summary>
        public Side[] Ends => [Side.Facing(along * HalfLength, along), Side.Facing(along * -HalfLength, along * -1)];

        /// <summary>All four sides, each with half its length.</summary>
        public IEnumerable<(Side Face, double Half)> Sides =>
            Fronts.Select(f => (f, HalfLength)).Concat(Ends.Select(e => (e, HalfBreadth)));

        /// <summary>A square in a corner of the plan, so wide, with its outer corner cut off and its outer sides so far in.</summary>
        public (double U, double V)[] Corner(int x, int z, double size, double less, double cut)
        {
            var (u, v) = (HalfLength - less, HalfBreadth - less);
            var (inU, inV) = (HalfLength - size, HalfBreadth - size);
            (double U, double V)[] first = [(u, v - cut), (u - cut, v), (inU, v), (inU, inV), (u, inV)];
            (double U, double V)[] placed = [.. first.Select(p => (x * p.U, z * p.V))];
            return x * z > 0 ? placed : [.. placed.Reverse()];
        }

        /// <summary>An outline made smaller about the middle of a corner piece.</summary>
        public (double U, double V)[] Smaller((double U, double V)[] corner, int x, int z, double times)
        {
            var (u, v) = (x * (HalfLength - 0.52 * Fitting), z * (HalfBreadth - 0.52 * Fitting));
            return [.. corner.Select(p => (u + (p.U - u) * times, v + (p.V - v) * times))];
        }
    }
}
