using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <summary>
/// The harvester's ore silo, standing free: a round vessel with a hopper towards its bottom, in a casing of bolted plates on
/// a frame with four legs. The casing guards what the job is about, at the height of a standing player's hands and on both the
/// east and the west side: a hatch in a front of armour, and behind it the lock with its bar, the clamps and the rails. The lock holds a yoke
/// across the vessel, by rods that go down outside the casing. The vessel's top with its lugs is under a roof of two flaps. There is a ladder on the north side (z over 0) and
/// the pipe that filled it on the south.
/// </summary>
/// <remarks>
/// The silo has two sides to be worked from. How its lock is, is seen from ten metres all round, by the yokes: best from those sides, where they are across, less from the north
/// and the south, where one sees them from their ends.
/// The origin is the middle of the ground under it; x runs east, y up and z north, and it stays inside a box of 3 by 3 by 6 m
/// in every state. The feet reach the box's sides and the ladder its top, so that it fills the box in every state too. The
/// three measures are those of <c>Silo</c> in the rules, which this branch does not have yet; the first branch that has both
/// is to hold them against each other in a test.
/// </remarks>
public static partial class SiloForm
{
    /// <summary>The width, along x, in millimetres.</summary>
    public const int WidthMm = 3000;

    /// <summary>The depth, along z, in millimetres.</summary>
    public const int DepthMm = 3000;

    /// <summary>The height in millimetres.</summary>
    public const int HeightMm = 6000;

    /// <summary>The most triangles that it may have in any state.</summary>
    public const int MostTriangles = 8000;

    // The box's half side; the frame's posts, by their middle and width; and its beams, by their outer and inner side.
    private const double Half = WidthMm / 2.0;
    private const double Post = 1370;
    private const double PostWidth = 150;
    private const double BeamOut = 1430;
    private const double BeamIn = 1302;

    // On the worked sides the lower beam is further in, so that there is a place before it for what falls down there.
    private const double LedgeOut = 1350;

    // The plates that the legs stand on.
    private const double FootHigh = 22;

    // The lower beams carry the casing, the upper ones the grille.
    private const double BaseLow = 760;
    private const double BaseHigh = 900;
    private const double TopLow = 5090;
    private const double TopHigh = 5230;

    // The rungs are where no beam behind them takes the foot's room.
    private const int Rungs = 18;
    private const double FirstRung = 340;
    private const double RungPitch = 290;

    // The pipe on the south side: where it is along the side, the middle of its upper end, and how far north that comes.
    private const double PipeAt = 330;
    private const double PipeTop = 4220;
    private const double PipeEnd = -985;

    private static readonly Vec East = new(1, 0, 0);
    private static readonly Vec North = new(0, 0, 1);

    // The four sides, from the middle of the ground: the two that are worked on, and the two others.
    private static readonly Vec[] Worked = [East, East * -1];
    private static readonly Vec[] Around = [East, North, East * -1, North * -1];

    private static readonly (int X, int Z)[] Legs = [(1, 1), (-1, 1), (-1, -1), (1, -1)];

    /// <summary>Builds the bodies as the job has left them. The lock and the clamps behind the closed casing are left out: nobody sees them.</summary>
    public static IReadOnlyList<ThingPart> Build(SiloState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return
        [
            .. Frame(),
            .. Casing(),
            .. Cradle(),
            .. state.IsCut ? Opened(state) : Shut(),
            .. state.Vessel == SiloVessel.Gone ? [] : Vessel(state),
            .. Top(state),
            .. Yokes(state.Lock),
            new("rod guides", RodGuides(), ThingTreatment.CastMetal),
            new("drifted sand", DriftedSand(), ThingTreatment.Sand),
            .. state.IsCut ? [new ThingPart("thrown sand", ThrownSand(Fronts()), ThingTreatment.Sand)] : Array.Empty<ThingPart>(),
            .. Ladder(),
            new("feed pipe", FeedPipe(), ThingTreatment.PaintedFrame),
            // The cap on the stub, with the bar that it is turned off by.
            new("hose cap", CarbineShapes.Join(
                [
                    Round(new Vec(PipeAt, 1010, -1412), North * -1, 8, (0, 126), (56, 112)),
                    Bar(new Vec(PipeAt - 118, 1040, -1470), new Vec(PipeAt + 118, 980, -1470), Up, 34, 40),
                ]), ThingTreatment.CastMetal),
            // While the vessel is on it nobody sees into it.
            .. state.Vessel == SiloVessel.Held ? Array.Empty<ThingPart>() : [new ThingPart("feed pipe's bore", Round(new Vec(PipeAt, PipeTop, PipeEnd - 20), North, 6, (0, 84), (21, 84)), ThingTreatment.Shade)],
        ];
    }

    /// <summary>The upright side at the silo's middle that looks a way, with heights from the ground.</summary>
    private static Side Facing(Vec way) => Side.Facing(default, way);

    private static IEnumerable<ThingPart> Frame()
    {
        var feet = new List<Mesh>();
        var frame = new List<Mesh>();
        var bolts = new List<Mesh>();
        foreach (var (x, z) in Legs)
        {
            var at = new Vec(x * Post, 0, z * Post);
            var foot = Side.Level(new Vec(x * (Half - 190), 0, z * (Half - 190)), East);
            feet.Add(Plate(foot, 0, FootHigh, 6, Rectangle(-190, 190, -190, 190)));
            frame.Add(Bar(at + Up * 30, at + Up * (TopHigh + 20), North, PostWidth, PostWidth));
            // A gusset along each side of the leg, on the side towards the silo's middle.
            foreach (var side in new[] { new Side(at, East * -x, Up), new Side(at, North * -z, Up) })
            {
                feet.Add(Plate(side, -9, 9, 0, (70, 190), (70, FootHigh - 2), (235, FootHigh - 2)));
            }

            bolts.Add(Bolt(foot.Moved(0, 0, FootHigh - 2), 130 * x, -130 * z, 24, 15));
        }

        foreach (var way in Around)
        {
            var side = Facing(way);
            const double deep = BeamOut - BeamIn;
            // Those to the north and the south a hair lower, where they meet the others in the corners.
            var (less, middle) = Worked.Contains(way) ? (0, LedgeOut - deep / 2) : (1.5, BeamOut - deep / 2);
            foreach (var (low, high, @out) in new[] { (BaseLow - less, BaseHigh - less, middle), (TopLow - less, TopHigh - less, BeamOut - deep / 2) })
            {
                frame.Add(Bar(side.At(-Post, (low + high) / 2, @out), side.At(Post, (low + high) / 2, @out), Up, deep, high - low));
            }

            // Knee braces, from the legs to the lower beams.
            foreach (var hand in new[] { -1, 1 })
            {
                frame.Add(Bar(side.At(hand * Post, 270, middle), side.At(hand * 760, BaseLow + 20, middle), way, 70, 60));
            }
        }

        yield return new("feet", CarbineShapes.Join(feet), ThingTreatment.PaintedFrame);
        yield return new("frame", CarbineShapes.Join(frame), ThingTreatment.PaintedFrame);
        yield return new("anchor bolts", CarbineShapes.Join(bolts), ThingTreatment.DarkSteel);
    }

    /// <summary>The ladder, a step's depth outside the casing, from the ground up past the grille.</summary>
    private static IEnumerable<ThingPart> Ladder()
    {
        const double half = 215;
        const double @out = 1470;
        var side = Facing(North);
        var stiles = new List<Mesh>();
        foreach (var hand in new[] { -half, half })
        {
            stiles.Add(Bar(side.At(hand, 250, @out), side.At(hand, HeightMm, @out), North, 18, 56));
            foreach (var (up, from) in new[] { ((BaseLow + BaseHigh) / 2, BeamOut - 20), (Seam, Flat - 10), ((TopLow + TopHigh) / 2, BeamOut - 20) })
            {
                stiles.Add(Bar(side.At(hand, up, from), side.At(hand, up, @out), Up, 14, 60));
            }
        }

        yield return new("ladder", CarbineShapes.Join(stiles), ThingTreatment.Galvanised);
        yield return new("rungs", CarbineShapes.Join(Enumerable.Range(0, Rungs).Select(i =>
            Bar(side.At(-half, FirstRung + RungPitch * i, @out), side.At(half, FirstRung + RungPitch * i, @out), Up + North, 24, 24))), ThingTreatment.Galvanised);
    }

    /// <summary>The pipe that the harvester filled it through, from a blind flange at the height of a hand to a coupling on the vessel's side.</summary>
    private static Mesh FeedPipe()
    {
        const double at = -1290;
        Vec P(double up, double @out) => new(PipeAt, up, @out);
        return CarbineShapes.Join(
        [
            Sweep.Along([Metres(P(1080, at)), Metres(P(3985, at)), Metres(P(4098, at + 22)), Metres(P(4186, at + 97)), Metres(P(PipeTop, at + 215)), Metres(P(PipeTop, PipeEnd - 4))], Profiles.Ellipse(0.23f, 0.23f, 8), Crease, North.ToVector3()),
            // Its foot stands on the beam, and there is the stub that a hose is coupled to, with its cap on.
            Round(P(900, at), Up, 8, (0, 128), (180, 118)),
            Round(P(1010, at + 60), North * -1, 8, (0, 84), (190, 84)),
            Round(P(2700, at), Up, 8, (0, 155), (60, 155)),
            // Its half of the coupling, which stays when the vessel is lifted from it, and what it hangs in then.
            Round(P(PipeTop, PipeEnd - 32), North, 8, (0, 168), (32, 168)),
            Bar(P(4060, at - 20), P(TopLow + 40, at - 20), North, 40, 14),
            Bar(P(Seam, at), P(Seam, 10 - Flat), Up, 120, 50),
            Bar(P(3130, at), P(3130, 10 - Flat), Up, 120, 50),
        ]);
    }
}
