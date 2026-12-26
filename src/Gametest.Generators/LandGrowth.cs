namespace Gametest.Generators;

/// <summary>How richly the rules' ground is grown over and strewn.</summary>
/// <param name="ShortStep">From one short tuft to the next, in metres.</param>
/// <param name="TallStep">The same of the tall sort.</param>
public readonly record struct LandRichness(double ShortStep, double TallStep);

/// <summary>
/// What grows and lies on the rules' ground, a cell at a time and only where somebody comes: the ground is four kilometres across. A cell is the same each time and in both windows of a match, for all
/// of its chance comes from its own place. Nothing here stands higher than <see cref="HighestMetres"/>: the rules know of no cover but the ground, and so there is to be none.
/// </summary>
public sealed class LandGrowth
{
    /// <summary>The highest that anything stands over the ground: up to the knee of one who stands, and lower than one who creeps.</summary>
    public const double HighestMetres = 0.38;

    /// <summary>The side of a cell of stones; of grass and gravel see <see cref="HighlandGrass.CellMetres"/>.</summary>
    public const double StoneCellMetres = 24;

    // Boulders that are nearly all in the ground, slabs of bedrock, and small stones: from one to the next in the grid that each is laid by.
    private const double BackStep = 8;
    private const double SlabStep = 1.35;
    private const double SmallStep = 1.7;
    private const double CombStep = 1.15;

    // Nothing lies this near the silo's middle, nor in the wheel tracks.
    private const double SiloMetres = 4.6;

    // How far a tuft reaches from its root.
    private const double TuftMetres = 0.12;

    // Along the way someone has laid stones on each other, knee-high and no higher, so often and so far to its side.
    private const double PileEvery = 137;
    private const double PileAside = 2.4;

    private readonly IHighlandLie ground;
    private readonly HighlandCover cover;
    private readonly HighlandField chance;
    private readonly int seed;
    private readonly IReadOnlyList<LandPlace> places;
    private readonly LandScars? scars;

    /// <summary>What grows on this ground.</summary>
    /// <param name="ground">The ground.</param>
    /// <param name="cover">What is seen of it.</param>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="seed">The seed.</param>
    /// <param name="places">What is built on it besides the silo; nothing grows or lies in that.</param>
    /// <param name="scars">Its craters and beds, for what grows there and nowhere on Earth; without them there is none of that.</param>
    public LandGrowth(IHighlandLie ground, HighlandCover cover, HighlandField chance, int seed, IReadOnlyList<LandPlace>? places = null, LandScars? scars = null) =>
        (this.ground, this.cover, this.chance, this.seed, this.places, this.scars) = (ground, cover, chance, seed, places ?? [], scars);

    /// <summary>The grass of a cell, whose number is how many cells it is east and north of the middle; null where none grows.</summary>
    public HighlandTufts? Grass(int east, int north, bool isTall, LandRichness how) =>
        HighlandGrass.SowCell(ground, cover, chance, east * HighlandGrass.CellMetres, north * HighlandGrass.CellMetres, new HighlandSward(isTall, isTall ? how.TallStep : how.ShortStep, HighestMetres), Number(east, north, isTall ? 1 : 0), Room(east, north));

    /// <summary>Stiff stems with pods in place of the grass, in patches here and there on the open land; null where none grows. The cells are the grass's own.</summary>
    public HighlandTufts? Wires(int east, int north, double step)
    {
        const double cell = HighlandGrass.CellMetres;
        var (number, room, side) = (Number(east, north, 4), Room(east, north), (int)(cell / step));
        var tufts = new List<(double Order, float[] Numbers)>();
        for (var n = 0; n < side * side; n++)
        {
            double Chance(int row) => HighlandStone.Chance((n * 8) + row, number);
            var (x, z) = ((east * cell) + (((n % side) + Chance(0)) * cell / side), (north * cell) + (((n / side) + Chance(1)) * cell / side));
            var often = WiresAt(x, z);
            if (Chance(2) > often || room?.Invoke(x, z) == false || Chance(2) > often * cover.At(x, z).Grown)
            {
                continue;
            }

            var (sin, cos) = Math.SinCos(2 * Math.PI * Chance(3));
            var (wide, high) = (0.24 + (0.14 * Chance(4)), Math.Min((0.2 + (0.17 * Chance(5))) * (0.75 + (0.25 * often)), HighestMetres));
            // Slate-blue, and wine-red where it is ripe.
            var (ripe, bright) = (HighlandGround.Smooth(0.3, 0.7, chance.At(x / 13, z / 13).W), 0.85 + (0.3 * Chance(6)));
            // The stems stand well apart, and so each on the ground's own slope.
            var (order, stands) = (Chance(7), ground.Drawn(x, z));
            tufts.Add((order,
            [
                (float)(wide * cos), 0, (float)(wide * sin), (float)x,
                (float)(wide * ((stands.RiseX * cos) - (stands.RiseZ * sin))), (float)high, (float)(wide * ((stands.RiseX * sin) + (stands.RiseZ * cos))), stands.Height - 0.01f,
                (float)(-wide * sin), 0, (float)(wide * cos), (float)z,
                (float)((0.098 + (0.014 * ripe)) * bright), (float)((0.108 - (0.036 * ripe)) * bright), (float)((0.094 - (0.042 * ripe)) * bright), 1,
                (float)order, 0.35f, 0.8f, 1,
            ]));
        }

        return tufts.Count == 0
            ? null
            : new HighlandTufts((east + 0.5) * cell, ground.Drawn((east + 0.5) * cell, (north + 0.5) * cell).Height, (north + 0.5) * cell, true, [.. tufts.OrderBy(t => t.Order).SelectMany(t => t.Numbers)]);
    }

    /// <summary>What grows without leaves in a cell of <see cref="StoneCellMetres"/>: in the wet beds, in the craters, and in the lee of stones.</summary>
    /// <returns>Of each form those that are there, with sixteen numbers each as in <see cref="HighlandRockGroup"/>: the last four its number of chance, its order in which it is taken away with the distance, how wet its bed is, and its size.</returns>
    public IReadOnlyList<(int Sort, int Form, float[] Numbers)> Fungi(int east, int north) => scars is null ? [] : new FungusCell(this, scars, east, north).Grown();

    /// <summary>The wind combs of a cell of <see cref="StoneCellMetres"/>, in their rows across the wind: of each of <see cref="LandFungus.CombForms"/> forms those that are there, with numbers as in <see cref="Fungi"/>.</summary>
    /// <param name="east">The cell's number.</param>
    /// <param name="north">The cell's number.</param>
    public IReadOnlyList<(int Form, float[] Numbers)> Combs(int east, int north)
    {
        var number = Number(east, north, 6);
        var all = new List<float>[LandFungus.CombForms];
        var side = (int)(StoneCellMetres / CombStep);
        for (var n = 0; n < side * side; n++)
        {
            double Chance(int row) => HighlandStone.Chance((n * 8) + row, number);
            var (x, z) = ((east * StoneCellMetres) + (((n % side) + Chance(0)) * StoneCellMetres / side), (north * StoneCellMetres) + (((n / side) + Chance(1)) * StoneCellMetres / side));
            var row = LandCombs.At(chance, x, z).Row;
            // They come up beside each other, and the wind takes some rows away again: bunches of them, and gaps.
            var bunch = 0.03 + (0.97 * HighlandGround.Smooth(0.42, 0.6, chance.At(x / 19, z / 19).Y));
            if (row < 0.4 || Chance(2) > 1.3 * row * bunch || !IsFree(x, z, 0.2) || cover.At(x, z).Granite > 0.4)
            {
                continue;
            }

            // Many are young and few are large. An old one has lost its colour, leans from the wind and is broken now and then; a young one is folded up as often as not.
            var age = (0.75 * Chance(4)) + (0.25 * Chance(5));
            var size = 0.15 + (0.23 * age * Math.Sqrt(age));
            var form = Chance(6) < 0.45 - (0.4 * age) ? 3 : Chance(6) > 1.12 - (0.42 * age) ? 2 : Chance(6) * 97 % 1 < 0.5 ? 0 : 1;
            // Across the wind, all of them, as near as makes no difference.
            var turn = Math.Atan2(LandCombs.Wind.X, LandCombs.Wind.Z) + (0.36 * (Chance(5) - 0.5));
            var (over, aside) = (0.32 * age * Chance(7), 0.5 * ((Chance(7) * 31 % 1) - 0.5));
            Stand(all[form] ??= [], x, z, size, turn, ((float)age, (float)Chance(3), (float)row), ((over * LandCombs.Wind.X) - (aside * LandCombs.Wind.Z), (over * LandCombs.Wind.Z) + (aside * LandCombs.Wind.X)));
        }

        return [.. all.Select((numbers, form) => (form, numbers)).Where(g => g.numbers is not null).Select(g => (g.form, g.numbers.ToArray()))];
    }

    /// <summary>Puts one down, upright but along the ground's slope at its foot, turned so far from east towards south.</summary>
    /// <param name="others">Those of its form.</param>
    /// <param name="x">The place.</param>
    /// <param name="z">The place.</param>
    /// <param name="size">Its size.</param>
    /// <param name="turn">How far it is turned.</param>
    /// <param name="says">What the shader is told.</param>
    /// <param name="leans">How far it goes east and north for each length up.</param>
    private void Stand(List<float> others, double x, double z, double size, double turn, (float Own, float Order, float Bed) says, (double X, double Z) leans = default)
    {
        var (height, riseX, riseZ) = ground.Drawn(x, z);
        var (sin, cos) = Math.SinCos(turn);
        others.AddRange(
        [
            (float)(size * cos), (float)(size * leans.X), (float)(size * sin), (float)x,
            (float)(size * ((riseX * cos) - (riseZ * sin))), (float)size, (float)(size * ((riseX * sin) + (riseZ * cos))), height,
            (float)(-size * sin), (float)(size * leans.Z), (float)(size * cos), (float)z,
            says.Own, says.Order, says.Bed, (float)size,
        ]);
    }

    /// <summary>How surely the stiff stems grow at a place.</summary>
    private double WiresAt(double x, double z)
    {
        var (large, small) = (chance.At(x / 330, z / 330, 1), chance.At(x / 27, z / 27));
        return HighlandGround.Smooth(0.57, 0.69, large.X + (0.35 * (small.Y - 0.5)));
    }

    /// <summary>The gravel of a cell at one's feet.</summary>
    public IEnumerable<HighlandPebbles> Gravel(int east, int north)
    {
        var number = Number(east, north, 2);
        return Enumerable.Range(0, HighlandGravel.Sorts)
            .Select(sort => HighlandGravel.LayCell(ground, cover, east * HighlandGravel.CellMetres, north * HighlandGravel.CellMetres, HighlandGravel.ShapeOf(HighlandStone.Chance(number, 31), sort), sort, number + sort, Room(east, north)))
            .OfType<HighlandPebbles>();
    }

    /// <summary>The stones of a cell, for the graphics card, and each of them but the smallest.</summary>
    public (IReadOnlyList<HighlandRockGroup> Groups, IReadOnlyList<HighlandRock> All) Stones(int east, int north)
    {
        var cell = new StoneCell(this, east, north);
        cell.LayBacks();
        cell.LaySlabs();
        cell.LaySmall();
        cell.LayPiles();
        return (cell.Groups(), cell.All);
    }

    /// <summary>A number of its own for each cell and sort.</summary>
    private int Number(int east, int north, int sort) => (int)WearNoise.Mixed((((uint)east * 73_856_093u) ^ ((uint)north * 19_349_663u)) + ((uint)sort * 83_492_791u) + (uint)seed);

    /// <summary>Where there is room for a tuft or a pebble in a cell of theirs; null where there is everywhere.</summary>
    private Func<double, double, bool>? Room(int east, int north)
    {
        const double cell = HighlandGrass.CellMetres;
        var near = places.Where(p => !p.HasRoom((east + 0.5) * cell, (north + 0.5) * cell, 0.75 * cell)).ToArray();
        return near.Length == 0 ? null : (x, z) => near.All(p => p.HasRoom(x, z, TuftMetres));
    }

    private bool IsFree(double x, double z, double reach)
    {
        var (dx, dz) = (x - LandWay.Silo.X, z - LandWay.Silo.Z);
        return (dx * dx) + (dz * dz) > (SiloMetres + reach) * (SiloMetres + reach) && Math.Abs(LandWay.From(x, z) - HighlandTracks.HalfGauge) > reach + 0.35 && places.All(p => p.HasRoom(x, z, reach));
    }

    /// <summary>One cell of fungus while it is sown.</summary>
    private sealed class FungusCell(LandGrowth land, LandScars scars, int east, int north)
    {
        // From one place where a bunch may stand to the next; and stones smaller than this give no lee.
        private const double BunchStep = 2.2;
        private const double LeeReach = 0.3;

        private readonly int number = land.Number(east, north, 5);
        private readonly SortedDictionary<(int Sort, int Form), List<float>> groups = [];

        public IReadOnlyList<(int Sort, int Form, float[] Numbers)> Grown()
        {
            var side = (int)(StoneCellMetres / BunchStep);
            for (var i = 0; i < side * side; i++)
            {
                var (x, z) = ((east * StoneCellMetres) + (((i % side) + Chance(i, 0)) * BunchStep), (north * StoneCellMetres) + (((i / side) + Chance(i, 1)) * BunchStep));
                var bed = scars.At(x, z).Bed;
                if (Chance(i, 2) < 0.5 * bed)
                {
                    Bunch(x, z, i, bed);
                }
            }

            foreach (var (stone, i) in land.Stones(east, north).All.Where(r => r.Reach > LeeReach).Select((r, i) => (r, 1000 + i)))
            {
                // The wind comes from the west-south-west: on the other side it is still and damp.
                var damp = 0.4 + (0.9 * Math.Max(land.ground.Lie(stone.X, stone.Z).Hollow, 0));
                if (Chance(i, 2) < damp)
                {
                    var turn = 0.4 + (1.6 * (Chance(i, 3) - 0.5));
                    Bunch(stone.X + (0.95 * stone.Reach * Math.Cos(turn)), stone.Z + (0.95 * stone.Reach * Math.Sin(turn)), i, 0.5 * damp);
                }
            }

            return [.. groups.Select(g => (g.Key.Sort, g.Key.Form, g.Value.ToArray()))];
        }

        private double Chance(int n, int row) => HighlandStone.Chance((n * 48) + row, number);

        /// <summary>A few of one sort close together, the largest in the middle.</summary>
        private void Bunch(double x, double z, int n, double bed)
        {
            var sort = (int)(LandFungus.Sorts * (0.999 * land.chance.At(x / 37, z / 37).Y) * 0.6) + (Chance(n, 4) > 0.6 ? 1 : 0);
            var count = 1 + (int)(4 * Chance(n, 5) * (0.4 + bed));
            for (var i = 0; i < count; i++)
            {
                var turn = (2.4 * i) + (6.28 * Chance(n, 6));
                var size = (0.2 + (0.42 * Chance(n, 8 + i) * (0.6 + (0.4 * bed)))) / (1 + (0.35 * i));
                var away = i == 0 ? 0 : (0.22 * Math.Sqrt(i)) + (0.5 * size);
                Put(x + (away * Math.Cos(turn)), z + (away * Math.Sin(turn)), Math.Min(sort, LandFungus.Sorts - 1), size, Chance(n, 16 + i), Chance(n, 24 + i), bed);
            }
        }

        private void Put(double x, double z, int sort, double size, double own, double order, double bed)
        {
            if (!land.IsFree(x, z, size / 2))
            {
                return;
            }

            var form = (int)(own * 7) % LandFungus.FormsEach;
            if (!groups.TryGetValue((sort, form), out var others))
            {
                groups[(sort, form)] = others = [];
            }

            land.Stand(others, x, z, size, 6.28 * own, ((float)own, (float)order, (float)bed));
        }
    }

    /// <summary>One cell of stones while it is laid.</summary>
    private sealed class StoneCell(LandGrowth land, int east, int north)
    {
        private readonly int number = land.Number(east, north, 3);
        private readonly SortedDictionary<(int Shape, int Level, HighlandRockClass Class), List<float>> groups = [];
        private readonly List<HighlandRock> all = [];

        public IReadOnlyList<HighlandRock> All => all;

        public IReadOnlyList<HighlandRockGroup> Groups() => [.. groups.Select(g => new HighlandRockGroup(g.Key.Shape, g.Key.Level, g.Key.Class, [.. g.Value]))];

        /// <summary>The backs of boulders that the ice left and the turf has grown up round: one sees that they are large, and not much of them.</summary>
        public void LayBacks() => Each(BackStep, 100, (x, z, n) =>
        {
            var (hollow, steep, red, scree) = land.ground.Lie(x, z);
            // In hollows, under slopes and on the bare ridge; and hardly any on the even plain.
            if (Chance(n, 1) > 0.05 + (0.5 * Math.Max(hollow, 0)) + (1.6 * steep) + (0.5 * scree))
            {
                return;
            }

            var size = 0.45 + (1.5 * Math.Pow(Chance(n, 2), 1.7));
            var others = (int)(5 * Chance(n, 3));
            Lay(x, z, size, 0.6, n, Chance(n, 4) < 1.6 * red ? 1 : 0);
            for (var i = 0; i < others; i++)
            {
                var (away, turn) = (size * (0.9 + (0.8 * i * Chance(n, 10 + i))), 2 * Math.PI * Chance(n, 20 + i));
                Lay(x + (away * Math.Cos(turn)), z + (away * Math.Sin(turn)), size * (0.12 + (0.3 * Chance(n, 30 + i))), 0.42, n + i + 1, Chance(n, 4) < 1.6 * red ? 1 : 0);
            }
        });

        /// <summary>The bedrock comes up in low slabs where the ground's shader shows it bare, all lying one way.</summary>
        public void LaySlabs() => Each(SlabStep, 5_000, (x, z, n) =>
        {
            var bare = land.cover.At(x, z).Granite;
            var size = (0.6 + (0.75 * Chance(n, 2))) * (0.55 + (0.45 * bare));
            if (bare > 0.35 && land.IsFree(x, z, size))
            {
                Put(x, z, new((float)size, (float)(size * (0.4 + (0.3 * Chance(n, 3)))), (float)(size * 0.85)), 0.55, n, n % 2, (0.7 + (0.5 * (Chance(n, 4) - 0.5)), 0.05 * (Chance(n, 5) - 0.5), 0.05 * (Chance(n, 6) - 0.5)), 0);
            }
        });

        /// <summary>Small ones where there is gravel for them to have come out of, and where the turf gives way.</summary>
        public void LaySmall() => Each(SmallStep, 20_000, (x, z, n) =>
        {
            var seen = land.cover.At(x, z);
            if (Chance(n, 1) < 0.006 + (0.12 * (1 - seen.Grown)) + (0.4 * seen.Grown * (1 - seen.Grown)))
            {
                Lay(x, z, 0.07 + (0.24 * Math.Pow(Chance(n, 2), 2.4)), 0.46 + (0.28 * Chance(n, 5)), n, Chance(n, 4) < 1.4 * land.ground.Lie(x, z).Red ? 1 : 0);
            }
        });

        /// <summary>A few flat stones on each other beside the way, so that one finds it in fog.</summary>
        public void LayPiles()
        {
            var west = east * StoneCellMetres;
            for (var i = (int)Math.Ceiling(west / PileEvery); i * PileEvery < west + StoneCellMetres; i++)
            {
                var (x, z) = (i * PileEvery, LandWay.At(i * PileEvery) + PileAside);
                if ((int)Math.Floor(z / StoneCellMetres) != north || !land.IsFree(x, z, 0.4))
                {
                    continue;
                }

                var over = -0.05;
                foreach (var (size, shape) in new[] { (0.27, HighlandStone.FirstSmall + 3), (0.22, HighlandStone.FirstSmall + 2), (0.14, HighlandStone.FirstSmall + 7) })
                {
                    var half = size * HighlandStone.HalfHeight(shape);
                    Put(x + (0.05 * (Chance(i, 7) - 0.5)), z + (0.05 * (Chance(i, 8) - 0.5)), new((float)size), 0, i + shape, shape, (2.4 * (i + shape), 0, 0), 0, over + half);
                    over += 1.7 * half;
                }
            }
        }

        private double Chance(int n, int row) => HighlandStone.Chance((n * 40) + row, number);

        /// <summary>Goes through the cell by a grid of its own, with a place of chance in each.</summary>
        private void Each(double step, int from, Action<double, double, int> lay)
        {
            var side = (int)(StoneCellMetres / step);
            var wide = StoneCellMetres / side;
            for (var i = 0; i < side * side; i++)
            {
                var n = from + (i * 8);
                lay((east * StoneCellMetres) + (((i % side) + Chance(n, 38)) * wide), (north * StoneCellMetres) + (((i / side) + Chance(n, 39)) * wide), n);
            }
        }

        private void Lay(double x, double z, double size, double sunk, int n, double red)
        {
            if (!land.IsFree(x, z, size))
            {
                return;
            }

            var pick = Chance(n, 35);
            var shape = size > 0.3 ? (int)(pick * 2.99) : HighlandStone.FirstSmall + ((Math.Abs(number) + (int)(3 * pick)) % (HighlandStone.Shapes - HighlandStone.FirstSmall));
            var sides = new System.Numerics.Vector3((float)size, (float)(size * (0.75 + (0.4 * Chance(n, 36)))), (float)(size * (0.75 + (0.4 * Chance(n, 37)))));
            Put(x, z, sides, sunk, n, shape, (2 * Math.PI * Chance(n, 34), 0.3 * (Chance(n, 33) - 0.5), 0.3 * (Chance(n, 32) - 0.5)), red);
        }

        private void Put(double x, double z, System.Numerics.Vector3 size, double sunk, int n, int shape, (double Round, double Forth, double Aside) turns, double red, double? middle = null)
        {
            // However large it is, no more of it than this is over the ground; where it leans, one end of it is a little higher than its middle.
            var half = size.Y * HighlandStone.HalfHeight(shape);
            var lifts = 0.6 * Math.Max(size.X, size.Z) * (Math.Abs(turns.Forth) + Math.Abs(turns.Aside));
            var most = HighestMetres - 0.02 - lifts;
            var deep = middle is null ? Math.Max(sunk, 1 - (most / (2 * half))) : sunk;
            var (numbers, top) = HighlandStone.Laid(land.ground, (x, z), size, deep, shape, turns, Chance(n, 31), red, middle);
            var isBig = size.X > 0.5f;
            var key = (shape, size.X > 1.4f ? 0 : isBig ? 1 : 2, isBig ? HighlandRockClass.Big : HighlandRockClass.Small);
            if (!groups.TryGetValue(key, out var others))
            {
                groups[key] = others = [];
            }

            others.AddRange(numbers);
            if (size.X > 0.12f)
            {
                all.Add(new HighlandRock(x, z, 0.85 * size.X, top + lifts, red > 0.5));
            }
        }
    }
}
