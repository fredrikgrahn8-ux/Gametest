namespace Gametest.Generators;

/// <summary>
/// The ground round a silo, and what those who came to it have left there: how the silo is turned, where crates were put down, where people went to and fro, and the way that something heavy was dragged.
/// In metres from the silo's middle, x east and z north.
/// </summary>
public sealed class HighlandYard
{
    private HighlandYard(double turn, double hatchEast, double hatchNorth) => (Turn, HatchEast, HatchNorth) = (turn, hatchEast, hatchNorth);

    /// <summary>The bench's own place: see <see cref="HighlandStead"/>.</summary>
    public static HighlandYard Bench { get; } = new(HighlandStead.SiloTurn, HighlandStead.HatchEast, HighlandStead.HatchNorth)
    {
        Crates = HighlandStead.Crates,
        Ways =
        [
            ((-0.75, -2.3), (0.95, -2.7), 2), ((0.9, -2.9), (1.65, -4.0), 1), ((-0.9, -2.5), (-3.4, -6.9), 2), ((1.5, -4.7), (-2.4, -7.2), 1), ((-1.2, -2.3), (-3.6, -1.3), 1),
        ],
        Dragged = [(-0.62, -1.75), (-0.95, -3.4), (-1.9, -5.2), (-3.7, -7.3)],
        IsDrivenTo = true,
    };

    /// <summary>
    /// The silo of the rules, which stands with its hatches to the east and the west. Nobody's crates are here: those are the server's, and lie where it says.
    /// The old way goes past in the south (<see cref="LandWay"/>).
    /// </summary>
    public static HighlandYard Match { get; } = new(0, 1, 0)
    {
        Crates = [],
        Ways =
        [
            ((2.1, 0.3), (2.6, -3.4), 2), ((2.4, -3.2), (4.6, -7.0), 2), ((-2.1, -0.2), (-2.7, -3.1), 1), ((-2.6, -3.0), (-0.6, -7.2), 1), ((2.2, 0.6), (4.9, 2.4), 1),
        ],
        Dragged = [(1.8, -0.35), (2.9, -1.2), (3.4, -4.2), (5.4, -7.2)],
    };

    /// <summary>How far the silo is turned round the upright, in degrees.</summary>
    public double Turn { get; }

    /// <summary>The way out of one of its hatches; the other is on the other side.</summary>
    public double HatchEast { get; }

    /// <summary>See <see cref="HatchEast"/>.</summary>
    public double HatchNorth { get; }

    /// <summary>The crates that were put down: where, how they are turned in radians, and how far out they reach.</summary>
    public IReadOnlyList<(double X, double Z, double Turn, double Reach)> Crates { get; private init; } = [];

    /// <summary>Where people went, and came back: from and to, and how many times.</summary>
    internal IReadOnlyList<((double X, double Z) From, (double X, double Z) To, int Times)> Ways { get; private init; } = [];

    /// <summary>The way of what was dragged from the hatch: it stood on two runners.</summary>
    internal (double X, double Z)[] Dragged { get; private init; } = [];

    /// <summary>Whether the bench's wheel tracks, its way over the plain and its path come here too.</summary>
    internal bool IsDrivenTo { get; private init; }

    /// <summary>A point in the silo's own two ways: out of the hatch, and across.</summary>
    internal (double Out, double Across) Own(double x, double z) => ((x * HatchEast) + (z * HatchNorth), (x * HatchNorth) - (z * HatchEast));
}
