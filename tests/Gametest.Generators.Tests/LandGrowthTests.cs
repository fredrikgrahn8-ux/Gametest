namespace Gametest.Generators.Tests;

public class LandGrowthTests
{
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly LandGround World = LandGroundTests.World;
    private static readonly HighlandCover Cover = new(World, Chance, new LandHappened(new HighlandMarks(Chance, HighlandYard.Match), Chance), knollsRise: true);
    private static readonly LandGrowth Growth = new(World, Cover, Chance, HighlandGround.TrialSeed);
    private static readonly LandRichness Rich = new(0.15, 0.5);

    /// <summary>Cells here and there over all of the ground, and those round the silo.</summary>
    private static IEnumerable<(int East, int North)> Cells(double metres, int count) =>
        Enumerable.Range(0, count).Select(i => (Whole(HighlandStone.Chance(i, 5), metres), Whole(HighlandStone.Chance(i, 6), metres)))
            .Concat(from i in Enumerable.Range(-2, 5) from k in Enumerable.Range(-2, 5) select ((int)Math.Floor(LandWay.Silo.X / metres) + i, (int)Math.Floor(LandWay.Silo.Z / metres) + k));

    private static int Whole(double chance, double metres) => (int)(((3900 * chance) - 1950) / metres);

    [Fact]
    public void NoStoneStandsHighEnoughForAnybodyToHideBehind()
    {
        var all = Cells(LandGrowth.StoneCellMetres, 500).SelectMany(c => Growth.Stones(c.East, c.North).All).ToArray();
        Assert.True(all.Length > 5000, $"{all.Length}");
        Assert.All(all, r => Assert.InRange(r.High, 0, LandGrowth.HighestMetres));
    }

    /// <summary>One who stands at the end of the rules' ground sees on over it, and what lies and grows there is on the ground that is drawn there.</summary>
    [Fact]
    public void WhatIsPastTheRulesGroundStandsOnWhatIsDrawnThere()
    {
        var beyond = new LandBeyond(World, HighlandGround.TrialSeed);
        var seen = new SeenGround(beyond.Patches.Select(p => p.Mesh));
        var growth = new LandGrowth(beyond, Cover, Chance, HighlandGround.TrialSeed);
        var (places, apart) = (new List<(double X, double Y, double Z)>(), 0.0);
        for (var i = -80; i < 80; i += 9)
        {
            foreach (var (east, north) in new[] { (84, i), (-86, i), (i, 85), (i, -85) })
            {
                places.AddRange(growth.Stones(east, north).Groups.SelectMany(g => Feet(g.Numbers, 16)));
                places.AddRange(growth.Grass(east * 6, north * 6, false, Rich) is { } tufts ? Feet(tufts.Numbers, HighlandTufts.NumbersEach) : []);
            }
        }

        var past = places.Where(p => Math.Max(Math.Abs(p.X - World.Middle), Math.Abs(p.Z - World.Middle)) > World.Half).ToArray();
        Assert.True(past.Length > 2_000, $"{past.Length}");
        Assert.All(past, p =>
        {
            Assert.InRange(p.Y - seen.Height(p.X, p.Z), -1.2, 0.1);
            apart = Math.Max(apart, Math.Abs(World.Drawn(p.X, p.Z).Height - p.Y));
        });
        // At the height of the end itself some would hang metres up.
        Assert.True(apart > 1, $"{apart}");
        Assert.Contains("new LandGrowth(beyond, ", HighlandShaderTests.Client("LandWork.cs"), StringComparison.Ordinal);

        static IEnumerable<(double, double, double)> Feet(float[] numbers, int each) => Enumerable.Range(0, numbers.Length / each).Select(i => ((double)numbers[(i * each) + 3], (double)numbers[(i * each) + 7], (double)numbers[(i * each) + 11]));
    }

    [Fact]
    public void NoGrassStandsHigherThanTheKnee()
    {
        var tufts = 0;
        foreach (var (east, north) in Cells(HighlandGrass.CellMetres, 280))
        {
            foreach (var isTall in new[] { false, true })
            {
                var cell = Growth.Grass(east, north, isTall, Rich);
                for (var i = 0; i < (cell?.Count ?? 0); i++)
                {
                    tufts++;
                    var at = i * HighlandTufts.NumbersEach;
                    Assert.InRange(cell!.Numbers[at + 5], 0.01, LandGrowth.HighestMetres);
                    Assert.Equal(World.Drawn(cell.Numbers[at + 3], cell.Numbers[at + 11]).Height, cell.Numbers[at + 7], 0.02);
                }
            }
        }

        Assert.True(tufts > 50_000, $"{tufts}");
    }

    /// <summary>A knoll of rock is seen where the ground rises to it: on even ground a patch of it a metre wide is only a grey stain.</summary>
    [Fact]
    public void NoRockIsBareOnEvenGround()
    {
        var (even, bare) = (0, 0);
        for (var i = 0; i < 60_000; i++)
        {
            var (x, z) = ((3900 * HighlandStone.Chance(i, 7)) - 1950, (3900 * HighlandStone.Chance(i, 8)) - 1950);
            var isBare = Cover.At(x, z).Granite > 0.5;
            bare += isBare ? 1 : 0;
            if (World.Lie(x, z).Steep < 0.02)
            {
                even++;
                Assert.False(isBare, $"rock on even ground at {x:0}, {z:0}");
            }
        }

        Assert.True(even > 5000, $"{even}");
        Assert.True(bare > 100, $"{bare}");
    }

    [Fact]
    public void NothingLiesInTheSiloNorInTheWheelTracks()
    {
        foreach (var (east, north) in Cells(LandGrowth.StoneCellMetres, 0))
        {
            Assert.All(Growth.Stones(east, north).All, r =>
            {
                Assert.True(Math.Sqrt(Math.Pow(r.X - LandWay.Silo.X, 2) + Math.Pow(r.Z - LandWay.Silo.Z, 2)) > 4.6 + r.Reach);
                Assert.True(LandWay.Worn(r.X, r.Z) < 0.01);
            });
        }
    }

    [Fact]
    public void NoGrassGrowsInTheWheelTracks()
    {
        var (inside, all) = (0, 0);
        for (var east = -400; east < -300; east++)
        {
            var north = (int)Math.Floor(LandWay.At(east * HighlandGrass.CellMetres) / HighlandGrass.CellMetres);
            if (Growth.Grass(east, north, false, Rich) is not { } cell)
            {
                continue;
            }

            for (var i = 0; i < cell.Count; i++)
            {
                all++;
                inside += LandWay.Worn(cell.Numbers[(i * HighlandTufts.NumbersEach) + 3], cell.Numbers[(i * HighlandTufts.NumbersEach) + 11]) > 0.95 ? 1 : 0;
            }
        }

        // Each wheel is some thirty centimetres broad, and the way is half grown over in places.
        Assert.True(inside < 0.045 * all, $"{inside} of {all}");
    }

    [Fact]
    public void PilesOfStoneStandAlongTheWay()
    {
        var piles = 0;
        for (var i = -10; i < 10; i++)
        {
            var x = i * 137;
            var z = LandWay.At(x) + 2.4;
            var all = Growth.Stones((int)Math.Floor(x / LandGrowth.StoneCellMetres), (int)Math.Floor(z / LandGrowth.StoneCellMetres)).All;
            piles += all.Count(r => Math.Abs(r.X - x) < 0.1 && Math.Abs(r.Z - z) < 0.1) >= 3 ? 1 : 0;
        }

        Assert.InRange(piles, 18, 20);
    }

    /// <summary>A house where the grass is at its thickest and stones lie: nothing of either is in it, and all that is outside is as it was.</summary>
    [Fact]
    public void WhatIsBuiltIsLeftFree()
    {
        const double middleX = -1850;
        const double middleZ = 330;
        static double Away(double x, double z) => Math.Max(Math.Abs(x - middleX) - 9, Math.Abs(z - middleZ) - 6);
        var built = new LandGrowth(World, Cover, Chance, HighlandGround.TrialSeed, [new LandPlace((middleX, middleZ), 9, Away)]);
        IEnumerable<(double X, double Z)> Stood(LandGrowth growth, double cell, int reach, Func<LandGrowth, int, int, IEnumerable<(double X, double Z)>> of) =>
            from i in Enumerable.Range(-reach, (2 * reach) + 1)
            from k in Enumerable.Range(-reach, (2 * reach) + 1)
            from one in of(growth, (int)Math.Floor(middleX / cell) + i, (int)Math.Floor(middleZ / cell) + k)
            select one;
        static IEnumerable<(double X, double Z)> Placed(float[] numbers, int each) => Enumerable.Range(0, numbers.Length / each).Select(i => ((double)numbers[(i * each) + 3], (double)numbers[(i * each) + 11]));
        foreach (var (cell, reach, of) in new (double, int, Func<LandGrowth, int, int, IEnumerable<(double X, double Z)>>)[]
        {
            (HighlandGrass.CellMetres, 4, (g, e, n) => g.Grass(e, n, false, Rich) is { } tufts ? Placed(tufts.Numbers, HighlandTufts.NumbersEach) : []),
            (HighlandGrass.CellMetres, 4, (g, e, n) => g.Gravel(e, n).SelectMany(p => Placed(p.Numbers, HighlandRockGroup.NumbersEach))),
            (LandGrowth.StoneCellMetres, 1, (g, e, n) => g.Stones(e, n).Groups.SelectMany(p => Placed(p.Numbers, HighlandRockGroup.NumbersEach))),
        })
        {
            var (before, now) = (Stood(Growth, cell, reach, of).ToHashSet(), Stood(built, cell, reach, of).ToHashSet());
            Assert.Contains(before, p => Away(p.X, p.Z) < 0);
            Assert.DoesNotContain(now, p => Away(p.X, p.Z) < 0);
            Assert.Equal(before.Where(p => Away(p.X, p.Z) > 2).Order(), now.Where(p => Away(p.X, p.Z) > 2).Order());
        }
    }

    [Fact]
    public void WhatHasHappenedRoundAPlaceIsSeenThereAndNowhereElse()
    {
        var place = new LandPlace((-1850, 330), 10, (_, _) => 1, new Trodden());
        var land = new LandHappened(new HighlandMarks(Chance, HighlandYard.Match), Chance);
        var all = place.Among(land);
        Assert.Equal(1, all.At(-1845, 330).Bare, 0.001);
        Assert.Equal(land.At(-1855, 330), all.At(-1855, 330));
        Assert.Equal(land.At(-1835, 330), all.At(-1835, 330));
        var bytes = place.Bytes()!;
        byte Shown(double x, double z) => bytes[4 * (((int)((z + 64) * 8) * HighlandMarks.Size) + (int)((x + 64) * 8))];
        Assert.Equal((255, 0, 0), (Shown(5, 0), Shown(-5, 0), Shown(15, 0)));
        Assert.Null((place with { Happened = null }).Bytes());
        Assert.Equal(all.At(LandWay.Silo.X + 3, LandWay.Silo.Z), new LandHappened(new HighlandMarks(Chance, HighlandYard.Match), Chance).At(LandWay.Silo.X + 3, LandWay.Silo.Z));
    }

    /// <summary>The rules know no cover but the ground, so what grows is lower than one who creeps; and it stands on the ground.</summary>
    [Fact]
    public void WhatGrowsWithoutLeavesIsLowAndStandsOnTheGround()
    {
        var growth = new LandGrowth(World, Cover, Chance, HighlandGround.TrialSeed, null, LandScarsTests.Scars);
        var forms = Enumerable.Range(0, LandFungus.Sorts * LandFungus.FormsEach).Select(i => LandFungus.Build(i / LandFungus.FormsEach, i % LandFungus.FormsEach)).ToArray();
        var (all, sorts) = (0, new HashSet<int>());
        foreach (var (east, north) in Cells(LandGrowth.StoneCellMetres, 200))
        {
            foreach (var (sort, form, numbers) in growth.Fungi(east, north))
            {
                sorts.Add(sort);
                for (var at = 0; at < numbers.Length; at += HighlandRockGroup.NumbersEach)
                {
                    all++;
                    Assert.InRange(numbers[at + 15] * forms[(sort * LandFungus.FormsEach) + form].High, 0.005, LandGrowth.HighestMetres);
                    Assert.Equal(World.Drawn(numbers[at + 3], numbers[at + 11]).Height, numbers[at + 7], 0.02);
                    Assert.True(LandWay.Worn(numbers[at + 3], numbers[at + 11]) < 0.01);
                }
            }
        }

        Assert.Equal(LandFungus.Sorts, sorts.Count);
        Assert.InRange(all, 2_000, 40_000);
        Assert.Empty(Growth.Fungi(-10, 10));
    }

    /// <summary>They comb the wind, so they stand in rows across it, all turned the same way, and no higher than the knee.</summary>
    [Fact]
    public void WindCombsStandInRowsAcrossTheWind()
    {
        var growth = new LandGrowth(World, Cover, Chance, HighlandGround.TrialSeed);
        var high = Enumerable.Range(0, LandFungus.CombForms).Select(f => LandFungus.Comb(f).High).ToArray();
        var all = 0;
        foreach (var (east, north) in Cells(LandGrowth.StoneCellMetres, 700))
        {
            foreach (var (form, numbers) in growth.Combs(east, north))
            {
                for (var at = 0; at < numbers.Length; at += HighlandRockGroup.NumbersEach, all++)
                {
                    var size = numbers[at + 15];
                    Assert.InRange(size * high[form], 0.1, LandGrowth.HighestMetres);
                    Assert.InRange(((numbers[at + 2] * LandCombs.Wind.X) + (numbers[at + 10] * LandCombs.Wind.Z)) / size, 0.98, 1.001);
                    Assert.True(LandCombs.At(Chance, numbers[at + 3], numbers[at + 11]).Row > 0.35);
                    Assert.Equal(World.Drawn(numbers[at + 3], numbers[at + 11]).Height, numbers[at + 7], 0.02);
                }
            }
        }

        Assert.InRange(all, 1_000, 60_000);
    }

    /// <summary>What stands as evenly as posts, all as large and all alike, is taken for something that people have put there.</summary>
    [Fact]
    public void WindCombsAreOfAllAgesAndStandInBunches()
    {
        var growth = new LandGrowth(World, Cover, Chance, HighlandGround.TrialSeed);
        var cells = Cells(LandGrowth.StoneCellMetres, 700).Select(c => growth.Combs(c.East, c.North)).Where(c => c.Count > 0).ToArray();
        var sizes = cells.SelectMany(c => c).SelectMany(g => Enumerable.Range(0, g.Numbers.Length / HighlandRockGroup.NumbersEach).Select(i => g.Numbers[(i * HighlandRockGroup.NumbersEach) + 15])).Order().ToArray();
        Assert.True(sizes[sizes.Length * 95 / 100] > 1.7f * sizes[sizes.Length * 5 / 100], $"{sizes[0]} to {sizes[^1]}");
        foreach (var form in Enumerable.Range(0, LandFungus.CombForms))
        {
            Assert.InRange(cells.SelectMany(c => c).Where(g => g.Form == form).Sum(g => g.Numbers.Length) / (double)(sizes.Length * HighlandRockGroup.NumbersEach), 0.05, 0.6);
        }

        var many = cells.Select(c => (double)c.Sum(g => g.Numbers.Length / HighlandRockGroup.NumbersEach)).ToArray();
        var mean = many.Average();
        // Spread by chance alone, the variance would be as large as the mean.
        Assert.True(many.Average(m => (m - mean) * (m - mean)) > 2 * mean, $"{mean} in each");
    }

    /// <summary>From some way off they are leaves of a few triangles and not ribs.</summary>
    [Fact]
    public void AWindCombIsSimplerFromAfar() => Assert.True(LandFungus.Comb(0, true).Mesh.Indices.Length * 8 < LandFungus.Comb(0).Mesh.Indices.Length);

    [Fact]
    public void StiffStemsStandInPatchesAndNoHigherThanTheKnee()
    {
        var (cells, all) = (0, 0);
        foreach (var (east, north) in Cells(HighlandGrass.CellMetres, 1500))
        {
            var cell = Growth.Wires(east, north, 0.5);
            cells += cell is null ? 0 : 1;
            for (var i = 0; i < (cell?.Count ?? 0); i++, all++)
            {
                Assert.InRange(cell!.Numbers[(i * HighlandTufts.NumbersEach) + 5], 0.1, LandGrowth.HighestMetres);
            }
        }

        Assert.InRange(cells, 100, 700);
        Assert.True(all > 1_500, $"{all}");
        Assert.InRange(HighlandGrass.WireTuft().Mesh.Positions.Where((_, i) => i % 3 == 1).Max(), 0.6f, 1f);
    }

    [Fact]
    public void ACellIsTheSameEachTimeAndNotAsTheNext()
    {
        var once = Growth.Grass(-60, 75, false, Rich)!;
        Assert.Equal(once.Numbers, new LandGrowth(World, Cover, Chance, HighlandGround.TrialSeed).Grass(-60, 75, false, Rich)!.Numbers);
        Assert.NotEqual(once.Count, Growth.Grass(-59, 75, false, Rich)!.Count);
        Assert.Equal(Growth.Stones(-46, 2).Groups.SelectMany(g => g.Numbers), Growth.Stones(-46, 2).Groups.SelectMany(g => g.Numbers));
        Assert.Equal(Growth.Gravel(-270, 3).SelectMany(g => g.Numbers), Growth.Gravel(-270, 3).SelectMany(g => g.Numbers));
    }

    [Fact]
    public void WhatStandsRoundTheSiloStandsOnTheGroundThere()
    {
        var stead = new LandStead(World, LandWay.Silo);
        Assert.Equal(0, stead.Drawn(0, 0).Height, 0.001);
        Assert.InRange(stead.Sunk, HighlandStead.SunkMetres, 0.3);
        foreach (var (x, z) in new[] { (1.37, 1.37), (-1.37, 1.37), (1.37, -1.37), (-1.37, -1.37) })
        {
            Assert.True(stead.Drawn(x, z).Height > -stead.Sunk, $"({x}, {z}) hangs in the air");
        }

        Assert.NotEmpty(HighlandBanks.Build(stead, Chance, HighlandYard.Match).Indices);
        Assert.NotEmpty(HighlandDebris.Build(stead, 7, HighlandYard.Match).Mesh.Indices);
    }

    /// <summary>Bare to the east of its own middle.</summary>
    private sealed class Trodden : IHighlandHappened
    {
        public HighlandMark At(double x, double z) => new(x > 0 ? 1 : 0, 0, 0, 0);
    }
}
