using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>
/// Where the silo is climbed, worked, splashed and rained on. A cause is where it would be on a thing that has stood out of doors
/// for years: dry dirt from the ground up, streaks of dirt down from every flange, and bare metal only where hands, boots
/// and sliding parts keep it so. The lengths are a hand's and a boot's, however big the silo is.
/// </content>
public static partial class SiloForm
{
    // How far from its cut a torch has burnt the paint. The client's shader works distances out from it: see worn.gdshaderinc.
    private const double ScorchedMm = 110;

    /// <summary>All the places in a state. Each is named for the body it is on.</summary>
    public static IReadOnlyList<WearPlace> WearPlaces(SiloState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return
        [
            .. Splashed(), .. Bolted(), .. Streaked(state), .. Climbed(), .. Hatched(state),
            .. state.IsCut ? Bared(state) : [],
            .. state.Vessel == SiloVessel.Gone ? [] : OnVessel(state),
        ];
    }

    /// <summary>
    /// Where the torch has burnt the paint, along the cut in the front and round the plates that were cut out of it. That comes of
    /// the job and not of use: it is there on a silo as good as new too, and not among <see cref="WearPlaces"/>. The cause is given
    /// as <see cref="WearCause.PowderGas"/>, since it is soot of another fire.
    /// </summary>
    public static IReadOnlyList<WearPlace> Scorched(SiloState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.IsCut
            ? [
                .. Fronts().SelectMany((s, i) => Burnt("cut edge", s.On(Cuts.Both[i].Hole, FrontOut), j => TorchWay[j].Kind != CutKind.Torn && TorchWay[(j + 1) % TorchWay.Length].Kind != CutKind.Torn)),
                .. Fronts().SelectMany((s, i) => Burnt("cut plates' edges", HatchPiece(s).On(Cuts.Both[i].Hatch, -12), j => j < Cuts.Both[i].Fold.From || j >= Cuts.Both[i].Fold.To)
                    .Concat(Burnt("cut plates' edges", StripPiece(s).On(Cuts.Both[i].Strip, -12), _ => true))),
            ]
            : [];

        // Not where it was torn, and not on the corner that stands in the sand, whose soot would be on the foot beside it too.
        static IEnumerable<WearPlace> Burnt(string name, Vec[] outline, Func<int, bool> isCut) =>
            Enumerable.Range(0, outline.Length).Select(i => (Number: i, From: outline[i], To: outline[(i + 1) % outline.Length]))
                .Where(l => isCut(l.Number) && Math.Min(l.From.Y, l.To.Y) > 200).Select(l => ThingWear.Scorch(name, l.From, l.To, ScorchedMm, 1));
    }

    /// <summary>Dry dirt on the feet and up the legs, and on the casing's lower edge; and the feet's and beams' edges, that everything knocks against.</summary>
    private static IEnumerable<WearPlace> Splashed()
    {
        foreach (var (x, z) in Legs)
        {
            var at = new Vec(x * Post, 0, z * Post);
            yield return ThingWear.Dirt("feet", at, at + Up * 40, 330, 1);
            yield return ThingWear.Dirt("frame", at, at + Up * 420, 260, 0.9);
            yield return ThingWear.Knock("feet", new Vec(x * (Half - 20), 30, z * (Half - 20)), new Vec(x * (Half - 20), 30, z * (Half - 20)), 200, 0.8);
            // The height of a shoulder and of what a man carries.
            yield return ThingWear.Knock("frame", at + Up * 700 + new Vec(x * 70, 0, z * 70), at + Up * 1500 + new Vec(x * 70, 0, z * 70), 90, 0.7);
        }

        foreach (var (face, half, _) in CasingSides())
        {
            yield return ThingWear.Dirt("casing", face.At(-half, BaseHigh + 10), face.At(half, BaseHigh + 10), 240, 0.8);
        }

        foreach (var way in Worked)
        {
            // Boots and tools on the ledge under the hatch.
            var ledge = Facing(way);
            yield return ThingWear.Scuff("frame", ledge.At(-700, BaseHigh, LedgeOut - 40), ledge.At(700, BaseHigh, LedgeOut - 40), 110, 1);
            yield return ThingWear.Knock("frame", ledge.At(-800, BaseHigh, LedgeOut), ledge.At(800, BaseHigh, LedgeOut), 60, 0.9);
        }
    }

    /// <summary>A spanner has slipped at every bolt that is in reach, and chipped the paint round it.</summary>
    private static IEnumerable<WearPlace> Bolted()
    {
        foreach (var side in Fronts())
        {
            foreach (var (u, v) in BoltsAcross.SelectMany(u => new[] { (u, FrontLow + 28), (u, FrontHigh - 28) }).Concat(BoltsUp.SelectMany(v => new[] { (28 - FrontHalf, v), (FrontHalf - 28, v) })))
            {
                yield return ThingWear.Knock("front plates", side.At(u, v, 16), side.At(u + 14, v - 6, 16), 62, 0.8);
            }

            foreach (var u in PlateBolts)
            {
                yield return ThingWear.Knock("casing", side.At(u, Seam + 80), side.At(u - 12, Seam + 74), 58, 0.7);
            }
        }
    }

    /// <summary>What the rain has carried down from the flanges and the bolts: dirt, not rust.</summary>
    private static IEnumerable<WearPlace> Streaked(SiloState state)
    {
        foreach (var (face, half, _) in CasingSides().Where(s => s.Half > 500))
        {
            for (var i = 0; i < PlateBolts.Length; i++)
            {
                // Of unlike lengths, as they are.
                var length = 260 + 90 * ((i * 5 + 2) % 4);
                yield return ThingWear.Dirt("casing", face.At(PlateBolts[i], CasingTop - 90), face.At(PlateBolts[i] + 6, CasingTop - 90 - length), 46, 0.8);
            }

            yield return ThingWear.Dirt("casing", face.At(-half, CasingTop - 30), face.At(half, CasingTop - 30), 70, 0.7);
            yield return ThingWear.Dirt("casing", face.At(-half, Seam + 30), face.At(half, Seam + 30), 60, 0.9);
        }

        foreach (var face in Fronts())
        {
            foreach (var u in BoltsAcross)
            {
                yield return ThingWear.Dirt("front plates", face.At(u, FrontHigh - 40, 16), face.At(u, FrontHigh - 120, 60), 50, 0.7);
            }

            yield return ThingWear.Dirt("front plates", face.At(-FaceHalf, FrontLow + 30, 30), face.At(FaceHalf, FrontLow + 30, 30), 80, 0.8);
        }

        yield return ThingWear.Dirt("feed pipe", new Vec(330, 1060, -1290), new Vec(330, 1200, -1290), 190, 0.8);
        foreach (var way in Worked.Where(_ => state.Vessel == SiloVessel.Held))
        {
            yield return ThingWear.Dirt("grille", Facing(way).At(-1200, 5246, 1440), Facing(way).At(1200, 5246, 1440), 70, 0.7);
        }
    }

    /// <summary>The ladder: boots on the middle of the rungs, and hands on its two sides from where one takes hold.</summary>
    private static IEnumerable<WearPlace> Climbed()
    {
        var side = Facing(North);
        for (var i = 0; i < Rungs; i++)
        {
            yield return ThingWear.Touch("rungs", side.At(-90, FirstRung + RungPitch * i, 1482), side.At(90, FirstRung + RungPitch * i, 1482), 70, 1);
        }

        foreach (var hand in new[] { -215, 215 })
        {
            yield return ThingWear.Touch("ladder", side.At(hand, 1100, 1480), side.At(hand, 5900, 1480), 50, 0.8);
        }

        yield return ThingWear.Dirt("ladder", side.At(-215, 250, 1470), side.At(215, 250, 1470), 260, 0.9);
    }

    /// <summary>The hatch: its handle, the edge that is taken hold of, and its hinges; and the lock's outside while the front is whole.</summary>
    private static IEnumerable<WearPlace> Hatched(SiloState state)
    {
        foreach (var plate in HatchPlates(state.IsCut))
        {
            yield return ThingWear.Touch("hatch handle", plate.At(150, 480, 82), plate.At(150, 730, 82), 60, 1);
            yield return ThingWear.Touch("hatch", plate.At(170, 420, 28), plate.At(170, 780, 28), 90, 0.7);
            yield return ThingWear.Knock("hatch", plate.At(222, 230, 26), plate.At(222, 820, 26), 50, 1);
            yield return ThingWear.Knock("hatch", plate.At(-150, 153, 26), plate.At(150, 153, 26), 45, 0.7);
            foreach (var up in HingesUp)
            {
                yield return ThingWear.Slide("hatch hinges", plate.At(-240, up - 50, 30), plate.At(-240, up + 50, 30), 36, 0.8, plate.Up);
                yield return ThingWear.Dirt("hatch", plate.At(-150, up - 30, 28), plate.At(-150, up - 140, 28), 40, 0.8);
            }

        }

        foreach (var boss in Bosses(state.IsCut))
        {
            yield return ThingWear.Touch("lock boss", boss.At(0, 20, 50), boss.At(0, -20, 50), 70, 0.9);
            yield return ThingWear.Slide("lock boss", boss.At(-180, 0, 40), boss.At(-80, 0, 40), 40, 1, boss.Right);
            yield return ThingWear.Dirt(state.IsCut ? "cut plates" : "front plates", boss.At(0, -130), boss.At(4, -300), 60, 0.9);
        }
    }

    /// <summary>Behind the front: where the bar has been drawn, the clamps set and the vessel shifted.</summary>
    private static IEnumerable<WearPlace> Bared(SiloState state)
    {
        foreach (var side in Fronts())
        {
            var open = state.Lock == SiloLock.Open;
            var lever = Lever(side, state.Lock);
            var (hub, way) = (lever.At(0, 0, -7), lever.Right);
            if (state.Lock == SiloLock.Broken)
            {
                // The coat has cracked off where the steel was drawn, and is scraped from the way out.
                var fallen = Fallen(side);
                yield return ThingWear.Knock("lock bar", fallen.At(BarRest - 60, -90, 25), fallen.At(BarRest - 60, 90, 25), 150, 1);
                yield return ThingWear.Knock("lock bar", hub + way * (BarStub - 20), hub + way * (BarStub - 20), 90, 1);
                yield return ThingWear.Scuff("lock bar", fallen.At(60, 80, 35), fallen.At(BarRest - 60, 80, 35), 70, 1);
            }

            yield return ThingWear.Touch("lock bar", hub + way * (state.Lock == SiloLock.Broken ? 118 : 250), hub + way * (state.Lock == SiloLock.Broken ? 135 : 500), 70, 0.9);
            yield return ThingWear.Slide("lock hub", side.At(HubAt, LockUp, (open ? BarDrawn : BarOut) + 40), side.At(HubAt, LockUp, (open ? BarDrawn : BarOut) + 40), 90, 0.8, side.Out);
            yield return ThingWear.Slide("lock keepers", side.At(KeeperAt, LockUp - 78, 80), side.At(KeeperAt, LockUp + 78, 80), 70, 1, side.Out);
            // Whoever worked in there has been over the lower edge with sleeves and tools.
            yield return ThingWear.Knock("cut edge", side.At(-360, 1130, FrontOut), side.At(380, 1130, FrontOut), 60, 0.4);

            yield return ThingWear.Slide("rails", side.At(-830, RailTop, RailOut - Flat - 55), side.At(830, RailTop, RailOut - Flat - 55), 70, 1, side.Right);
            foreach (var u in ClampsAt)
            {
                yield return ThingWear.Touch("clamps", side.At(u, RailTop + 80, RailOut - Flat + 40), side.At(u, RailTop + 30, RailOut - Flat + 50), 60, 0.9);
            }

            // Slag and boots' dust on the floor, right inside the hole.
            yield return ThingWear.Dirt("casing's inside", side.At(-520, BaseHigh + 14, -110), side.At(520, BaseHigh + 14, -110), 230, 1);
            yield return ThingWear.Dirt("casing's inside", side.At(-150, BaseHigh + 14, -330), side.At(260, BaseHigh + 14, -330), 210, 0.8);
            yield return ThingWear.Dirt("lock posts", side.At(390, HoleLow + 10, -20), side.At(390, HoleLow + 90, -20), 130, 0.8);
        }

        foreach (var cover in Covers(state.Lock))
        {
            yield return ThingWear.Touch("lock cover", cover.At(-80, 108, 10), cover.At(-80, 142, 10), 70, 0.8);
        }
    }

    /// <summary>The vessel: rain down from the lap of its two courses and off its shoulder, and the lugs' eyes where a hook has been.</summary>
    private static IEnumerable<WearPlace> OnVessel(SiloState state)
    {
        var (middle, east) = VesselAt(state.Vessel);
        foreach (var degrees in Quarters.SelectMany(q => new[] { q + 14, q + 38, q + 67 }))
        {
            var wall = east.Swung(degrees);
            yield return ThingWear.Dirt("vessel", wall.At(0, 5000, DrumRadius - 8), wall.At(0, 4700 + degrees % 7 * 30, DrumRadius - 8), 60, 0.7);
            yield return ThingWear.Dirt("vessel", wall.At(60, 4225, DrumRadius), wall.At(60, 3850 + degrees % 5 * 40, DrumRadius), 60, 0.8);
        }

        yield return ThingWear.Dirt("vessel", middle + Up * 5320, middle + Up * 5320, 480, 0.8);
        yield return ThingWear.Dirt("gate", middle + Up * 440, middle + Up * 480, 280, 0.8);
        yield return ThingWear.Touch("gate", east.At(0, 484, 400), east.At(0, 484, 500), 60, 0.7);
        foreach (var z in new[] { -LugAt, LugAt })
        {
            yield return ThingWear.Slide("lugs", east.At(-z, 5270 + 350, 0), east.At(-z, 5270 + 350, 0), 90, 1, Up);
        }
    }
}
