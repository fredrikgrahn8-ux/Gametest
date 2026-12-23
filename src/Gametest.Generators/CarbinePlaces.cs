namespace Gametest.Generators.OwnToTheCarbine;

/// <summary>
/// Where the carbine's own bodies are, as more of its layout. They are only for the carbine's frame: another frame has its grip, its trigger, its port and its magazine
/// elsewhere, and so no part may be built from them. That is why they are in a namespace of their own.
/// </summary>
internal static class CarbinePlaces
{
    /// <summary>Half the magazine well's length, fore and aft of the magazine's middle.</summary>
    internal const double WellHalfLength = 38.7;

    /// <summary>Half the width of the receiver's lower half.</summary>
    internal const double LowerHalf = 18.5;

    extension(CarbineLayout m)
    {
        /// <summary>The receiver's shoulders, over which the spine is raised.</summary>
        public double Shoulder => m.Top - 11;

        /// <summary>The upper edge of the ejection port, and of the tier of the receiver that it is in.</summary>
        public double PortTop => 0.14 * m.Height;

        /// <summary>The lower edge of the same.</summary>
        public double PortBottom => -0.11 * m.Height;

        /// <summary>Where the grip's axis meets the receiver's underside, as in the frozen measures.</summary>
        public double GripX => 0.25 * m.Receiver;

        /// <summary>The middle of the magazine where it leaves the receiver.</summary>
        public double MagazineX => 0.7 * m.Receiver + 10;

        /// <summary>The trigger's place: a finger's breadth ahead of the grip.</summary>
        public double TriggerX => m.GripX + 45;

        /// <summary>The rear end of the ejection port, over the magazine.</summary>
        public double PortBack => m.MagazineX - 30;

        /// <summary>Its front end.</summary>
        public double PortFront => m.MagazineX + 28;

        /// <summary>
        /// The middle of the magazine so far down from the receiver, and its lean there as the sine and cosine: the middle line
        /// is an arc, whose lean grows evenly with the way down.
        /// </summary>
        public (double X, double Y, double Sin, double Cos) MagazineMiddle(double down)
        {
            // The lean at the receiver, and how much more it leans at its foot, whatever its length.
            const double lean = 3 * Math.PI / 180;
            const double more = 5 * Math.PI / 180;
            var bend = more / m.Magazine;
            var (sin, cos) = Math.SinCos(lean + bend * down);
            var (sin0, cos0) = Math.SinCos(lean);
            return (m.MagazineX + (cos0 - cos) / bend, -m.Top - (sin - sin0) / bend, sin, cos);
        }
    }
}
