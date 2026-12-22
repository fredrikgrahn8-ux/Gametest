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

        /// <summary>How far the panels lie inside the box's sides.</summary>
        public const double Sunk = 12;

        /// <summary>The corners, each by its side along the crate and across it.</summary>
        public static readonly (int X, int Z)[] CornerSigns = [(1, 1), (-1, 1), (-1, -1), (1, -1)];

        // Half a hand with a glove.
        private const double HandHalf = 72;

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
            Strapped = recipe.WallMm >= StrappedWallMm;
            // As stout as the wall says, as far as a small crate has room for it beside the hand's pocket.
            Edge = Math.Min(15 + 0.8 * recipe.WallMm, Math.Min(0.16 * HalfBreadth * 2, 0.19 * Height));
            Fitting = 1.42 * Edge + 2;
            LidDeep = Math.Min(1.15 * Edge + 6, 0.24 * Height);
        }

        public double HalfLength { get; }

        public double HalfBreadth { get; }

        public double Height { get; }

        public bool Strapped { get; }

        /// <summary>How wide the frame's edges are.</summary>
        public double Edge { get; }

        /// <summary>How big a corner fitting is.</summary>
        public double Fitting { get; }

        /// <summary>How far down the lid goes.</summary>
        public double LidDeep { get; }

        public double PanelLow => Clear + Edge;

        public double PanelHigh => Height - LidDeep - 2;

        /// <summary>Half the pocket's hole: a hand, or what a narrow crate has.</summary>
        public double HoleHalf => Math.Min(HandHalf, HalfBreadth - Fitting - 6);

        public double HoleHigh => PanelHigh - 6;

        public double HoleLow => Math.Max(HoleHigh - 96, PanelLow + 4);

        /// <summary>The grip lies high in its pocket, so that the hand comes in under it.</summary>
        public double GripUp => HoleHigh - GripRadius - 7;

        /// <summary>Where the latches are along the front, and the hinges along the back.</summary>
        public double[] Fastened => !Strapped ? [-0.5 * HalfLength, 0.5 * HalfLength]
            // Between the straps, where a short crate has room for only one.
            : HalfLength < 235 ? [0] : [-0.32 * HalfLength, 0.32 * HalfLength];

        public double StrapAt => 0.58 * HalfLength;

        /// <summary>Half a strap's width.</summary>
        public double StrapHalf => Math.Min(30, 0.2 * HalfLength);

        /// <summary>The ground under the crate, seen from above.</summary>
        public Side Ground => new(default, along, across * -1);

        /// <summary>The long sides: the front with the latches, and the back.</summary>
        public Side[] Fronts => [Side.Facing(across * HalfBreadth, across), Side.Facing(across * -HalfBreadth, across * -1)];

        /// <summary>The two ends.</summary>
        public Side[] Ends => [Side.Facing(along * HalfLength, along), Side.Facing(along * -HalfLength, along * -1)];

        /// <summary>All four sides, each with half its length.</summary>
        public IEnumerable<(Side Face, double Half)> Sides =>
            Fronts.Select(f => (f, HalfLength)).Concat(Ends.Select(e => (e, HalfBreadth)));

        /// <summary>A square in a corner of the plan, so wide, its outer corner cut off and its outer sides so far in.</summary>
        public (double U, double V)[] Corner(int x, int z, double size, double less)
        {
            var (u, v) = (HalfLength - less, HalfBreadth - less);
            var (inU, inV) = (HalfLength - size, HalfBreadth - size);
            var cut = 0.24 * size;
            (double U, double V)[] first = [(u, v - cut), (u - cut, v), (inU, v), (inU, inV), (u, inV)];
            (double U, double V)[] placed = [.. first.Select(p => (x * p.U, z * p.V))];
            return x * z > 0 ? placed : [.. placed.Reverse()];
        }

        /// <summary>
        /// The beads pressed out of a side, one over the other from the lowest: long ones, as on a can, that keep the sheet from
        /// drumming. Each is given by its lower and upper side.
        /// </summary>
        public IEnumerable<(double Low, double High)> Beads(double low, double high)
        {
            var count = Math.Clamp((int)Math.Round((high - low) / 58), 2, Strapped ? 2 : 3);
            var pitch = (high - low) / count;
            return Enumerable.Range(0, count).Select(i => (low + (i + 0.24) * pitch, low + (i + 0.76) * pitch));
        }
    }
}
